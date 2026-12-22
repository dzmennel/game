"""Build the Genesis land scene from Builds/land.bin. Run inside Blender 4.3."""
from pathlib import Path
from math import sin, cos, pi, exp
from mathutils import Vector
import bpy, struct, random, os
import numpy as np

root=Path(__file__).resolve().parents[1]
out=root/'Builds'
quick=os.getenv('GENESIS_DRAFT')=='1'
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.render.engine='CYCLES'
sc.cycles.samples=9 if quick else 36
sc.cycles.use_denoising=False
sc.cycles.max_bounces=4
sc.cycles.volume_bounces=1
sc.cycles.sample_clamp_indirect=4
sc.render.resolution_x=864 if quick else 1920
sc.render.resolution_y=486 if quick else 1080
sc.render.resolution_percentage=100
sc.render.fps=20
sc.view_settings.view_transform='AgX'
sc.view_settings.exposure=-.72
sc.view_settings.look='AgX - Medium High Contrast'
rng=random.Random(137)
r=rng.uniform
def nodes(mat):
    mat.use_nodes=True
    return mat.node_tree.nodes,mat.node_tree.links.new

def material(name,color=None,rough=.65,detail=0,scales=False,emit=0):
    m=bpy.data.materials.new(name)
    n,link=nodes(m)
    shader=n['Principled BSDF']
    shader.inputs['Roughness'].default_value=rough
    if color is None:
        vc=n.new('ShaderNodeVertexColor')
        vc.layer_name='pigment'
        pigment=vc.outputs[0]
    else:
        rgb=n.new('ShaderNodeRGB')
        rgb.outputs[0].default_value=(*color,1)
        pigment=rgb.outputs[0]
    def multiply(a,b):
        mul=n.new('ShaderNodeMixRGB')
        mul.blend_type='MULTIPLY'
        mul.inputs[0].default_value=1
        link(a,mul.inputs[1]);link(b,mul.inputs[2])
        return mul.outputs[0]
    def colors(field,low,high,a=.18,b=.82):
        ramp=n.new('ShaderNodeValToRGB')
        for el,pos,col in zip(ramp.color_ramp.elements,[a,b],[low,high]):
            el.position=pos;el.color=(*col,1)
        link(field,ramp.inputs[0])
        return ramp.outputs[0]
    def bump(field,strength,depth):
        b=n.new('ShaderNodeBump')
        b.inputs[0].default_value=strength
        b.inputs['Distance'].default_value=depth
        link(field,b.inputs['Height'])
        link(b.outputs[0],shader.inputs['Normal'])
    if detail:
        tex=n.new('ShaderNodeTexCoord')
        noise=n.new('ShaderNodeTexNoise')
        noise.inputs['Scale'].default_value=detail
        noise.inputs['Detail'].default_value=5
        noise.inputs['Roughness'].default_value=.68
        link(tex.outputs['Object'],noise.inputs[0])
        pigment=multiply(pigment,colors(noise.outputs[0],(.15,.11,.08),(1.6,1.42,1.12),.23,.73))
        bump(noise.outputs[0],.49,.045)
    if scales:
        tc=n.new('ShaderNodeTexCoord')
        vor=n.new('ShaderNodeTexVoronoi')
        vor.feature='DISTANCE_TO_EDGE'
        vor.inputs['Scale'].default_value=41
        vor.inputs['Randomness'].default_value=.55
        link(tc.outputs['Generated'],vor.inputs[0])
        field=vor.outputs['Distance']
        pigment=multiply(pigment,colors(field,(.07,.08,.08),(1.3,1.37,1.24),.008,.08))
        bump(colors(field,(0,0,0),(1,1,1),.01,.22),.62,.043)
    link(pigment,shader.inputs['Base Color'])
    if emit:
        link(pigment,shader.inputs['Emission Color'])
        shader.inputs['Emission Strength'].default_value=emit
    return m

def mesh(name,verts,faces,mat,pigment=None,smooth=False):
    data=bpy.data.meshes.new(name)
    data.from_pydata(verts,[],faces)
    data.update()
    obj=bpy.data.objects.new(name,data)
    sc.collection.objects.link(obj)
    data.materials.append(mat)
    if pigment is not None:
        col=data.color_attributes.new(name='pigment',type='FLOAT_COLOR',domain='POINT')
        rgba=np.ones((len(verts),4),dtype='f')
        rgba[:,:3]=np.asarray(pigment)
        col.data.foreach_set('color',rgba.ravel())
    if smooth:data.polygons.foreach_set('use_smooth',np.ones(len(faces),dtype=bool))
    return obj

src=open(out/'land.bin','rb')
def number():
    return struct.unpack('<i',src.read(4))[0]
def array(count,dtype='f'):
    return np.fromfile(src,dtype=dtype,count=count)
def readmesh(name,mat,smooth=True):
    count=number()
    coords=array(count*3).reshape(-1,3)
    faces=array(number(),'i').reshape(-1,3)
    colors=array(count*3).reshape(-1,3)**2.12
    tag=array(count,'i')
    obj=mesh(name,coords.tolist(),faces.tolist(),mat,colors,smooth)
    return obj,tag[faces[:,0]]

land,_=readmesh('River basin',material('Moss and granite',detail=8))
house,_=readmesh('Homestead',material('Weathered cedar',detail=13),False)
parts=[struct.unpack('<iffff',src.read(20)) for _ in range(number())]
frames=number()
animal,tags=readmesh('Lumira',material('Horn and claws',rough=.38,detail=22))
animal.data.materials.append(material('Scutes',rough=.33,detail=48,scales=True))
animal.data.materials.append(material('Amber iris',rough=.15,emit=1.5))
animal.data.polygons.foreach_set('material_index',np.where(tags==7,2,np.isin(tags,[1,2,3,4,5,11])).astype('i'))
sc.frame_end=frames
animal.shape_key_add(name='Rest')
for i in range(2,frames+1):
    count=number()
    if count!=len(animal.data.vertices):raise ValueError('Pose topology changed')
    key=animal.shape_key_add(name=f'Gait {i:02}')
    key.data.foreach_set('co',array(count*3))
    for j in [i-1,i,i+1]:
        key.value=float(j==i)
        key.keyframe_insert(data_path='value',frame=j)
src.close()
sc.frame_set(min(24,frames))
# The reference topography remains available for planting below.
def ground(x,y):
    hit,point,_,_=land.ray_cast((x,y,34),(0,0,-1))
    return point.z if hit else 0
def light(name,kind,power,color,pos,target=None,size=1):
    data=bpy.data.lights.new(name,kind)
    data.energy=power;data.color=color
    obj=bpy.data.objects.new(name,data)
    sc.collection.objects.link(obj);obj.location=pos
    if target is not None:obj.rotation_euler=(Vector(target)-Vector(pos)).to_track_quat('-Z','Y').to_euler()
    if kind=='AREA':data.shape='DISK';data.size=size
    if kind=='POINT':data.shadow_soft_size=size
    return obj

def globe(name,center,rad,mat):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=1,location=center)
    obj=bpy.context.object
    obj.name=name;obj.scale=rad;obj.data.materials.append(mat)
    return obj
glow=material('Hot coals',(1,.225,.025),emit=7)
for kind,x,y,z,yaw in parts:
    if kind==7:
        for i in [-1,1]:
            p=(x+i*2.52*cos(yaw)+.45*sin(yaw),y+i*2.52*sin(yaw)-.45*cos(yaw),3.96)
            globe('Lantern',p,(.135,.135,.194),glow)
            light('Oil flame','POINT',60,(1,.32,.045),p,size=.33)
    if kind==0:
        light('Campfire','POINT',230,(1,.24,.046),(x,y,z+.78),size=.52)
        for k in range(21):
            p=(x+r(-.31,.31),y+r(-.31,.31),z+r(.37,.72))
            obj=globe('Flame',p,(.11,.12,r(.21,.62)),glow)
            obj.rotation_euler.y=r(-.44,.44)
            for v in obj.data.vertices:
                f=max(.01,.7-v.co.z*.91)
                v.co.x=v.co.x*f+.33*sin(v.co.z*4+k)
                v.co.y*=f
        for k in range(44):
            h=r(.4,2.4)
            globe('Cinder',(x+r(-.36,.36)+h*.18,y+r(-.32,.32),z+h),(.008,.009,r(.01,.038)),glow)

def batch():
    return [],[],[]
def tri(b,a,x,y,c):
    verts,faces,colors=b
    i=len(verts)
    verts.extend([a,x,y]);faces.append((i,i+1,i+2));colors.extend([c]*3)
def vec(angle):return Vector((cos(angle),sin(angle),0))
up=Vector((0,0,1))
def twig(b,base,end,width,color):
    axis=(end-base).normalized()
    right=axis.orthogonal().normalized()*width
    side=axis.cross(right)
    def point(a):return right*cos(a)+side*sin(a)
    for k in range(5):
        d=point(2*pi*k/5);e=point(2*pi*(k+1)/5)
        tri(b,base+d,base+e,end+e*.29,color)
        tri(b,end+e*.29,end+d*.29,base+d,color)

pine=material('Silver fir',rough=.79,detail=6)
def plant(name,b,mat):
    return mesh(name,b[0],b[1],mat,b[2])
# Linked conifers carry fans of drooping secondary branchlets.
def fir():
    b=batch()
    twig(b,-up*.8,up*12,.275,(.136,.064,.03))
    for k in range(139):
        h=r(1.65,11.86);f=h/12
        d=vec(k*2.4+r(-.26,.26));side=up.cross(d)
        length=(1.03-f)**.72*r(1.5,3.8)
        start=up*h;end=start+d*length+up*(f-.68)*length
        twig(b,start,end,.044,(.095,.045,.02))
        for j in range(11):
            a=start.lerp(end,(j+.35)/11)
            for s in [-1,1]:
                span=(1.28-j/12)*min(1,length)*r(.42,.94)
                tip=a+(side*s*.44+d*.47+up*r(-.83,.23))*span
                tone=r(.4,1.3)*(.72+f)
                c=(.036*tone,.116*tone,.074*tone)
                tri(b,a,tip,a+d*.38,c)
                for m in range(4):
                    p=a.lerp(tip,m*.21)
                    tri(b,p-d*.07,p+d*.15,p+span*(d*r(.05,.4)+side*s*r(.1,.38)-up*r(.12,.7)),c)
    return plant('Mountain fir',b,pine)
trees=[fir(),fir(),fir()]
for obj in trees:obj.hide_render=True
for i in range(196):
    phi=r(0,2*pi);dist=r(10,44)
    x=cos(phi)*dist;y=sin(phi)*dist
    if x-y>6 and abs(x+y)<18:continue
    z=ground(x,y)
    if z<.5:continue
    obj=rng.choice(trees).copy();sc.collection.objects.link(obj)
    obj.hide_render=False;obj.location=(x,y,z)
    obj.scale=(r(.65,1.35),)*3;obj.rotation_euler.z=phi

# The grass follows terrain normals in dense patches around the paths.
foliage=batch()
for i in range(15100):
    x=r(-9,13);y=r(-11,9)
    z=ground(x,y)
    if z<.22 or any(k==5 and abs(x-a)<3.05 and abs(y-b)<3.05 for k,a,b,_,_ in parts):continue
    if (x-2.2)**2+(y+5.1)**2<1.6:continue
    h=(.45+.32*sin(1.66*x+sin(2.4*y))+.21*cos(y))*r(.12,.61)
    rootp=Vector((x,y,z-.025))
    for j in range(6):
        d=vec(r(0,6.28));s=up.cross(d)*r(.009,.028)
        p=rootp+d*r(0,.1)
        q=p+up*h*r(.62,1.2)+d*h*r(.13,.78)
        tint=r(.28,1.15)
        tri(foliage,p-s,p+s,q,(.16*tint,.24*tint,.056*tint))
plant('Meadow grass',foliage,material('Grass'))
bracken=batch()
for i in range(190):
    x=r(-9,11);y=r(-10,5);z=ground(x,y)
    if z<.25 or abs(x)<3.16 and abs(y)<3.16 or 3<x<7 and -6<y<1:continue
    p=Vector((x,y,z))
    for k in range(9):
        d=vec(k*2.4);s=up.cross(d);size=r(.42,1.11)
        def arc(t):return p+(d*t+up*(1.64*t-1.42*t*t))*size
        for j in range(10):
            a=arc(.1*j);b=arc(.1*j+.115)
            tri(bracken,a+s*.018,a-s*.018,b,(.13,.25,.04))
            for sign in [-1,1]:
                q=b+(d*.089+sign*s*.19)*(1-j*.081)*size
                tri(bracken,a,b,q,(.044+j*.012,.187+j*.016,.049))
plant('Ferns',bracken,material('Bracken'))
stone=material('Basalt',(.13,.16,.17),detail=6)
for i in range(250):
    x=r(-8,12);y=r(-11,10);z=ground(x,y)
    if z<.05 or abs(x)<3.1 and abs(y)<3.1:continue
    size=r(.03,.31) if abs(x)+abs(y)<10 else r(.24,1.29)
    obj=globe('Scree',(x,y,z-.17*size),(size,size*.65,size*.49),stone)
    obj.rotation_euler.z=r(0,6.28)
    for v in obj.data.vertices:v.co*=r(.87,1.16)
water=material('Spring water',(.028,.12,.17),rough=.14,detail=1.7)
mesh('River',[(-60,-60,0),(60,-60,0),(60,60,0),(-60,60,0)],[(0,1,2,3)],water)

sc.world=bpy.data.worlds.new('Evening')
n,link=nodes(sc.world)
sky=n.new('ShaderNodeTexSky');sky.sky_type='NISHITA'
sky.sun_elevation=.33;sky.sun_rotation=2.06;sky.sun_disc=False
link(sky.outputs[0],n['Background'].inputs[0])
n['Background'].inputs[1].default_value=.18
sun=light('Setting sun','SUN',7.9,(1,.62,.31),(-14,-4,10),(2,-2,1))
sun.data.angle=.086
light('Soft sky','AREA',1040,(.46,.74,1),(8,-6,9),(3,0,1),8)
light('Rim','AREA',1610,(1,.53,.23),(6,4,6),(5,-1,2),5)
light('Catchlight','AREA',460,(1,.81,.62),(6,-8,4),(5,-1,2),5)
bpy.ops.mesh.primitive_cube_add(size=100,location=(0,0,12))
mist=bpy.context.object;mist.name='Valley mist';mist.display_type='WIRE'
m=bpy.data.materials.new('Haze')
n,link=nodes(m)
n.remove(n['Principled BSDF'])
vol=n.new('ShaderNodeVolumeScatter');vol.inputs[0].default_value=(.69,.82,1,1)
vol.inputs[1].default_value=.004;vol.inputs[2].default_value=.44
link(vol.outputs[0],n['Material Output'].inputs['Volume'])
mist.data.materials.append(m)
cam=bpy.data.cameras.new('Dusk camera')
eye=bpy.data.objects.new('Dusk camera',cam);sc.collection.objects.link(eye);sc.camera=eye
eye.location=(14,-12.5,5.05)
aim=Vector((2.4,-.9,3.05))
eye.rotation_euler=(aim-eye.location).to_track_quat('-Z','Y').to_euler()
cam.lens=37
cam.dof.use_dof=True;cam.dof.focus_distance=13.8;cam.dof.aperture_fstop=2
sc.use_nodes=True
n=sc.node_tree.nodes
glare=n.new('CompositorNodeGlare');glare.glare_type='FOG_GLOW';glare.quality='HIGH'
glare.threshold=1.65;glare.size=7;glare.mix=-.78
sc.node_tree.links.new(n['Render Layers'].outputs[0],glare.inputs[0])
sc.node_tree.links.new(glare.outputs[0],n['Composite'].inputs[0])
sc.render.filepath=str(out/('Draft.png' if quick else 'Outpost.png'))
if not quick:bpy.ops.wm.save_as_mainfile(filepath=str(out/'Genesis-Outpost.blend'),compress=True)
bpy.ops.render.render(write_still=True)
