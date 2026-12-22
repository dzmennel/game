import {hide} from './hide'
import * as T from 'three'

// The deep-water backdrop is sampled in world space, with slower parallax at depth.
const backdrop=`
varying vec2 screen;
uniform vec2 center,extent;
uniform float t,edge,title;
float hash(vec2 p){
  vec3 p3=fract(vec3(p.xyx)*.1031);
  p3+=dot(p3,p3.yzx+33.33);
  return fract((p3.x+p3.y)*p3.z);
}
float noise(vec2 p){
  vec2 i=floor(p), u=fract(p);
  u=u*u*(3.-2.*u);
  return mix(mix(hash(i),hash(i+vec2(1,0)),u.x),mix(hash(i+vec2(0,1)),hash(i+1.),u.x),u.y);
}
void main(){
  vec2 uv=screen;
  vec2 p=(uv-.5)*extent;
  vec2 q=p*.45+center*.12;
  float h=uv.y;
  float shafts=uv.x+.33*(1.-h)+.025*sin(t*.23+uv.x*12.)+center.x*.004;
  float streak=noise(vec2(shafts*23.,t*.19))*.72+noise(vec2(shafts*77.,t*.15))*.28;
  float cloud=noise(q+vec2(0,t*.04))*.6+noise(q*2.-t*.03)*.4;
  float sun=exp(-3.4*length(vec2((uv.x-.76)*1.28,h-1.12)));
  float beam=(streak*.82+.12)*sun*(.9+cloud);
  vec3 col=mix(vec3(.006,.014,.032),vec3(.014,.115,.145),h*.68+cloud*.38);
  col+=vec3(.22,.73,.79)*beam;
  col+=vec3(.019,.143,.163)*exp(-7.*length((uv-vec2(.68,.51))))*title;
  col+=vec3(.32,.021,.036)*exp(-4.3*length((uv-vec2(.78,.15))*vec2(.86,1.4)))*cloud;
  col+=.013*(hash(gl_FragCoord.xy)-.5);
  col*=mix(1.,.5+.53*smoothstep(.12,.76,uv.x),title);
  col*=.55+.48*(1.-smoothstep(.30,.77,length(uv-.5)));
  float wall=length(p+center)-edge;
  col+=vec3(.18,.65,.7)*exp(-abs(wall)*9.);
  col*=1.-.76*smoothstep(0.,2.,wall);
  gl_FragColor=vec4(col,1.);
}`

function texture(bubble=false){
  const c=document.createElement('canvas')
  c.width=c.height=128
  const ctx=c.getContext('2d')
  const grad=ctx.createRadialGradient(64,64,0,64,64,64)
  for(const [r,a] of (bubble?[[0,.01],[.73,.04],[.89,.17],[.945,.58],[.99,.03],[1,0]]:
    [[0,1],[.09,.86],[.22,.44],[.45,.14],[.8,.022],[1,0]])){
    grad.addColorStop(r,'rgba(255,255,255,'+a+')')
  }
  ctx.fillStyle=grad
  ctx.fillRect(0,0,128,128)
  if(bubble){
    ctx.lineWidth=6
    ctx.strokeStyle='white'
    ctx.beginPath();ctx.arc(64,64,54,3.72,4.36);ctx.stroke()
  }
  return new T.CanvasTexture(c)
}

// Pack hundreds of translucent lights into one draw call.
function luminous(scene,capacity,map,opacity,blending=T.AdditiveBlending){
  const material=new T.MeshBasicMaterial({map,transparent:true,depthWrite:false,blending,opacity})
  const batch=new T.InstancedMesh(new T.PlaneGeometry(),material,capacity)
  batch.frustumCulled=false
  scene.add(batch)
  const m=new T.Matrix4(), c=new T.Color()
  return {
    reset(){batch.count=0},
    put(x,y,z,size,tint){
      batch.setMatrixAt(batch.count,m.makeScale(size,size,1).setPosition(x,y,z))
      batch.setColorAt(batch.count++,c.setHex(tint))
    },
    upload(){
      batch.instanceMatrix.needsUpdate=true
      if(batch.instanceColor)batch.instanceColor.needsUpdate=true
    }
  }
}

// Curving fronds form silhouettes along the edges. The tips move more than the roots.
function garden(scene,random,clock){
  const geo=new T.BufferGeometry(), positions=[],indices=[],colors=[],sway=[]
  const glass=new T.MeshBasicMaterial({vertexColors:true,side:T.DoubleSide})
  glass.onBeforeCompile=shader=>{
    shader.uniforms.drift=clock
    shader.vertexShader='uniform float drift;attribute float sway;\n'+shader.vertexShader
      .replace('#include <begin_vertex>',`#include <begin_vertex>
        transformed.x+=sin(3.*position.y+position.z+drift)*.015*sway;`)
  }
  const bed=new T.Mesh(geo,glass)
  scene.add(bed)
  for(let layer=0;layer<3;layer++)for(let i=0;i<56;i++){
    const x=random()*1.42-.71
    const high=Math.pow(Math.abs(x)*1.48,3)
    const y=-.56-random()*.04
    const height=(.065+high*.34)*(.55+random())+.1-layer*.027
    const width=.005+random()*.013, dx=(random()-.5)*.12
    const z=-9+layer, bend=random()*6
    const start=positions.length/3
    const base=new T.Color([0x071421,0x040c16,0x02070c][layer])
    const tip=new T.Color([0x183a40,0x0b252f,0x081820][layer])
    for(let k=0;k<=14;k++){
      const u=k/14
      const mid=x+dx*u+.013*Math.sin(u*6+bend)
      const w=.0001+width*Math.sin(u*Math.PI)**.67
      const color=base.clone().lerp(tip,u)
      for(const side of [-1,1]){
        positions.push(mid+side*w,y+height*u,z)
        colors.push(color.r,color.g,color.b)
        sway.push(u*u)
      }
      const a=start+2*k
      if(k)indices.push(a-2,a-1,a,a,a-1,a+1)
    }
  }
  for(const [key,list,n] of [['position',positions,3],['color',colors,3],['sway',sway,1]])
    geo.setAttribute(key,new T.Float32BufferAttribute(list,n))
  geo.setIndex(indices)
  return bed
}

export function createOceanView(renderer){
  const scene=new T.Scene()
  const camera=new T.OrthographicCamera(-1,1,1,-1,.1,80)
  let seed=57349
  const random=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)>>>8)/16777216
  const clock={value:0}
  const uniforms={center:{value:new T.Vector2()},extent:{value:new T.Vector2()},t:clock,edge:{value:45},title:{value:1}}
  const backdropMesh=new T.Mesh(new T.PlaneGeometry(2,2),new T.ShaderMaterial({
    uniforms,vertexShader:'varying vec2 screen;void main(){screen=uv;gl_Position=vec4(position.xy,1.,1.);}',
    fragmentShader:backdrop,depthWrite:false,depthTest:false
  }))
  backdropMesh.frustumCulled=false
  backdropMesh.renderOrder=-100
  scene.add(backdropMesh)
  const bed=garden(scene,random,clock)
  const key=new T.DirectionalLight(0xffedda,2.25),rim=new T.DirectionalLight(0x68e8fe,3.8)
  key.position.set(-3,5,5)
  rim.position.set(4,2,-3)
  scene.add(key,rim,new T.HemisphereLight(0xa2d7ee,0x974251,1.25))
  const material=new T.MeshPhongMaterial({vertexColors:true,specular:0x676c78,shininess:51})
  material.onBeforeCompile=shader=>{
    hide(shader)
    shader.fragmentShader=shader.fragmentShader.replace('#include <opaque_fragment>',`
      float edge=pow(1.-clamp(normal.z,0.,1.),3.);
      outgoingLight+=smoothstep(.48,.97,diffuseColor.g)*diffuseColor.rgb*.61;
      outgoingLight+=vec3(.074,.006,.003)*max(0.,-normal.y);
      outgoingLight+=edge*(.19*diffuseColor.rgb+vec3(.01,.055,.086));
      #include <opaque_fragment>`)
  }
  const glow=texture()
  const dust=luminous(scene,650,glow,.78)
  const bubbles=luminous(scene,140,texture(true),.38)
  const blood=luminous(scene,16*52,glow,1,T.NormalBlending)
  const clots=luminous(scene,16*18,texture(true),.83,T.NormalBlending)
  const trail=[]
  let lastTime=-1
  const sparks=Array.from({length:225},()=>[random(),random(),random(),random()])
  const food=new T.InstancedMesh(new T.IcosahedronGeometry(.144,1),new T.MeshPhongMaterial({
    color:0xffbe31,emissive:0xff9a0b,emissiveIntensity:.72,specular:0xffeb93
  }),300)
  food.frustumCulled=false
  scene.add(food)
  const cells=[],data=new Float32Array(768),m=new T.Matrix4()
  function add(obj,i){
    cells[i]=obj
    obj.castShadow=obj.receiveShadow=false
    scene.add(obj)
  }
  let zoom=1
  function zoomBy(delta){
    zoom=T.MathUtils.clamp(zoom*Math.exp(delta*.001),.52,1.3)
  }
  function measure(title){
    const ratio=innerWidth/innerHeight
    const h=title?Math.max(5.1,(innerWidth<700&&innerHeight>570?6.7:10.65)/ratio):zoom*Math.max(14.5,12/ratio)
    return [h*ratio,h]
  }
  function render(title,time){
    const [w,h]=measure(title)
    const mobile=innerWidth<700&&innerHeight>570
    const x=title?(mobile ? .94 : -w*.123):data[0],y=title?(mobile?-h*.245:-.16):data[1]
    const t=title?time:data[7]
    clock.value=t
    uniforms.title.value=title?1:0
    uniforms.edge.value=title?100:data[17]
    uniforms.center.value.set(x,y)
    uniforms.extent.value.set(w,h)
    Object.assign(camera,{left:-w/2,right:w/2,top:h/2,bottom:-h/2})
    camera.position.set(x,y,22)
    camera.updateProjectionMatrix()
    bed.visible=title
    bed.scale.set(w,h,1)
    bed.position.set(x,y,0)
    dust.reset()
    bubbles.reset()
    blood.reset()
    clots.reset()
    if(title||t<lastTime||t-lastTime>.5)trail.length=0
    if(!title){
      // Drifting bubbles mark the actual stroke path through a turn.
      if(!trail.length||t-trail.at(-1).time>.028){
        trail.push({x,y,time:t,phase:data[19]})
        if(trail.length>40)trail.shift()
      }
      for(const point of trail){
        const age=t-point.time
        if(age>1.12||Math.hypot(x-point.x,y-point.y)<1.1)continue
        for(const side of [-1,1]){
          const a=point.phase+age*1.6
          const reach=side*(.35+age*.51)
          bubbles.put(point.x+reach*Math.sin(a),point.y+age*.62+reach*Math.cos(a),
                      -1,.16*(1.12-age),0x68d4ca)
        }
      }
      for(let i=0;i<data[18];i++){
        const j=720+3*i, age=data[j+2], scale=1-age
        const surge=1-Math.exp(-age*5)
        for(let k=0;k<52;k++){
          const a=k*2.4+i+age*(.28+Math.sin(k)*.35)
          const r=surge*(.23+.053*k)*(.8+.24*Math.cos(k*11))
          const px=data[j]+r*Math.cos(a)+.21*Math.sin(k+age*6)
          const py=data[j+1]+r*Math.sin(a)+.65*age
          const tint=k%3?0x9e0017:0xe12226
          const size=(k<18?2.45:1.04)*(.4+age)*scale
          blood.put(px,py,k<11?-.7:1.67,size,tint)
          if(k%3===0)clots.put(px,py,1.72,.124*scale,0xe31624)
        }
      }
    }
    lastTime=t
    // Particles follow the current at several depths.
    const wrap=n=>n-Math.floor(n)
    for(let i=0;i<sparks.length;i++){
      const [u,v,depth,s]=sparks[i]
      const a=x+w*1.14*(wrap(u-x/w*.77+Math.sin(t*.25+depth*30)*.008)-.5)
      const b=y+h*1.14*(wrap(v-y/h*.78+t*(.005+depth*.017))-.5)
      if(i<43)bubbles.put(a,b,-4,h*(.005+.046*s**4),0x5795a4)
      else dust.put(a,b,depth>.9?3:-3,h*(.003+.009*s+(i%13===0?.065:0)),i%6?0x428797:0xf78950)
    }
    for(let i=0;i<cells.length;i++){
      if(!cells[i])continue
      const j=20+4*i
      cells[i].visible=title?i===0:(i<data[14]&&data[j+3]>0)
      if(!cells[i].visible)continue
      if(title)dust.put(0,0,-2,5.7,0x046373)
      else dust.put(data[j],data[j+1],-2,data[j+3]*5,[0x119786,0x78359a,0xff1a36,0x248fbd][data[j+2]])
    }
    food.count=0
    if(!title){
      for(let i=0;i<data[15];i++){
        const a=data[120+2*i],b=data[121+2*i]
        if(Math.abs(a-x)>w*.5+1||Math.abs(b-y)>h*.5+1)continue
        const pulse=1+.14*Math.sin(t*3+a+b)
        food.setMatrixAt(food.count++,m.makeScale(pulse,pulse,pulse).setPosition(a,b,0))
        dust.put(a,b,.21,pulse*1.6,0xffab27)
      }
      food.instanceMatrix.needsUpdate=true
    }else{
      for(let i=0;i<17;i++){
        const a=.47*i,b=1.6+.4*Math.cos(i*13+t*.3)
        dust.put(Math.cos(a)*b,Math.sin(a)*b,-1,.04+.16*(i%4)/3,0xce573d)
      }
    }
    blood.upload()
    clots.upload()
    bubbles.upload()
    dust.upload()
    renderer.render(scene,camera)
  }
  return {add,data,material,render,zoomBy,halfWidth:()=>measure(false)[0]/2}
}
