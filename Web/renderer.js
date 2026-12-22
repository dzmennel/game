import detailMap from './ground.png?inline'
import {hide} from './hide'
import * as T from 'three'
import {createOceanView} from './oceanView'

export async function start(canvas) {
  const renderer=new T.WebGLRenderer({canvas,antialias:true})
  renderer.shadowMap.enabled=true
  renderer.shadowMap.type=T.PCFSoftShadowMap
  // The packed channels are authored in Blender and repeat without a seam.
  const groundMap=await new T.TextureLoader().loadAsync(detailMap)
  groundMap.wrapS=groundMap.wrapT=T.RepeatWrapping
  groundMap.anisotropy=Math.min(4,renderer.capabilities.getMaxAnisotropy())
  const scene=new T.Scene(), camera=new T.PerspectiveCamera(33,1,.05,190)
  const light=new T.DirectionalLight(0xfff2cf,2)
  light.castShadow=true
  const shadowSize=devicePixelRatio<.8?768:1536
  light.shadow.mapSize.set(shadowSize,shadowSize)
  Object.assign(light.shadow.camera,{left:-12,right:12,bottom:-12,top:12,near:1,far:55})
  light.shadow.normalBias=.023
  light.shadow.bias=-.00018
  const hemi=new T.HemisphereLight(0xbde2fa,0xb07e74,1.85)
  const rim=new T.DirectionalLight(0x7ed7f2,1.1)
  rim.position.set(-5,3,-5)
  scene.add(light,light.target,hemi,rim)
  scene.fog=new T.FogExp2(0x759ca0,.022)
  const sunDir={value:new T.Vector3()},weather={value:0}
  const skyMat=new T.ShaderMaterial({
    side:T.BackSide,depthWrite:false,
    uniforms:{sunDir,weather,groundMap:{value:groundMap},horizon:{value:scene.fog.color},topColor:{value:new T.Color()}},
    vertexShader:`varying vec3 dir;
      void main(){dir=position;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}`,
    fragmentShader:`varying vec3 dir;uniform vec3 horizon,topColor,sunDir;uniform float weather;uniform sampler2D groundMap;
      void main(){
      vec3 D=normalize(dir);
      vec3 color=mix(horizon,topColor,smoothstep(-.04,.47,D.y));
      float day=smoothstep(-.2,.3,sunDir.y);
      vec2 uv=D.xz/(max(.03,D.y)+.11)*.14+vec2(weather*.002,0.);
      float banks=texture2D(groundMap,uv).r*.68+texture2D(groundMap,uv*.62).r*.32;
      color=mix(color,mix(vec3(.08,.095,.135),vec3(.84,.72,.56),day),
        .56*smoothstep(.43,.76,banks)*smoothstep(.01,.24,D.y));
      float disc=max(dot(D,sunDir),0.);
      color+=vec3(1.,.56,.26)*(pow(disc,9.)*.35+pow(disc,170.)+.95*smoothstep(.9993,.9998,disc))*day;
      gl_FragColor=vec4(color,1.);
        #include <colorspace_fragment>
      }`
  })
  const sky=new T.Mesh(new T.SphereGeometry(145,32,16),skyMat)
  scene.add(sky)
  const water=new T.Mesh(new T.PlaneGeometry(145,145),new T.MeshPhongMaterial({color:0x1e535b,shininess:70}))
  water.rotation.x=-Math.PI/2
  const clock={value:0}
  water.material.onBeforeCompile=shader=>{
    shader.uniforms.clock=clock
    shader.uniforms.groundMap={value:groundMap}
    shader.vertexShader='varying vec2 river;\n'+shader.vertexShader.replace('#include <begin_vertex>','#include <begin_vertex>\n river=position.xy;')
    shader.fragmentShader='varying vec2 river;uniform float clock;uniform sampler2D groundMap;\n'+shader.fragmentShader.replace('#include <color_fragment>',`
      float channel=river.x+9.+2.*sin(.12*river.y)-.9*sin(.24*river.y);
      float drift=river.y*3.+clock*1.6;
      float waves=sin(channel*9.+cos(drift)+cos(channel*3.+drift*.38))+cos(drift+sin(channel*6.));
      float ripple=cos(channel*29.+sin(drift*2.)*1.5+clock*1.3);
      float foam=smoothstep(1.74,2.1,waves+.38*ripple);
      vec2 current=vec2(channel,river.y);
      vec3 flow=texture2D(groundMap,current*vec2(.21,.081)+vec2(.011,-.051)*clock).rgb;
      vec3 wavelets=texture2D(groundMap,current*vec2(.32,.23)+vec2(-.024,.082)*clock).rgb;
      float shine=smoothstep(.57,.98,.44*flow.g+.45*wavelets.r+.19*foam);
      float bank=smoothstep(.65,1.94,abs(channel)+.25*flow.r);
      diffuseColor.rgb=mix(vec3(.005,.042,.063),vec3(.031,.158,.15),bank);
      diffuseColor.rgb+=vec3(.025,.079,.084)*(.44+.25*waves+.23*ripple+.55*flow.r);
      diffuseColor.rgb+=vec3(.36,.52,.58)*(shine+.22*foam*wavelets.b);`)
  }
  scene.add(water)
  const skin=new T.MeshPhongMaterial({vertexColors:true,shininess:28,specular:0x575766})
  const grass=new T.MeshLambertMaterial({vertexColors:true,side:T.DoubleSide})
  grass.onBeforeCompile=shader=>{
    shader.uniforms.wind=clock
    shader.vertexShader='uniform float wind;attribute vec4 markings;\n'+shader.vertexShader.replace('#include <begin_vertex>',`
      #include <begin_vertex>
      float gust=sin(position.x*1.84+position.z*1.17+wind*2.12);
      transformed.xz+=markings.x*vec2(.19*gust+.11*sin(wind*3.1+position.z*3.7),.12*gust);`)
  }
  const terrain=new T.MeshLambertMaterial({vertexColors:true,side:T.DoubleSide})
  const focus={value:new T.Vector3()}
  terrain.onBeforeCompile=shader=>{
    shader.uniforms.focus=focus
    shader.uniforms.groundMap={value:groundMap}
    shader.vertexShader='varying vec3 groundPos;\n'+shader.vertexShader.replace('#include <begin_vertex>','#include <begin_vertex>\n groundPos=position;')
    shader.fragmentShader='varying vec3 groundPos;uniform vec3 focus;uniform sampler2D groundMap;\n'+shader.fragmentShader.replace('#include <color_fragment>',`
      #include <color_fragment>
      vec2 pos=groundPos.xz-focus.xy;
      float s=sin(focus.z),c=cos(focus.z);
      vec2 local=vec2(c*pos.x-s*pos.y,s*pos.x+c*pos.y)*vec2(1.3,.69);
      float grain=fract(52.982*.01*fract(dot(floor(groundPos.xz*86.),vec2(.06711056,.00583715)))*100.);
      float tuft=sin(groundPos.x*4.+sin(groundPos.z*6.))*sin(groundPos.z*2.+cos(groundPos.x*7.));
      float textureFade=1.-smoothstep(7.,20.,length(pos));
      vec2 patchUV=groundPos.xz*.17;
      vec3 patchNoise=texture2D(groundMap,patchUV).rgb;
      float grit=texture2D(groundMap,groundPos.xz*.83).b;
      float soil=smoothstep(.49,.81,patchNoise.r+.1*tuft);
      vec3 moss=mix(vec3(.48,.53,.34),vec3(.87,.41,.275),soil);
      diffuseColor.rgb*=mix(vec3(.62,.67,.68),moss*(.57+.92*patchNoise.b)*(.64+.76*grit),textureFade);
      diffuseColor.rgb*=1.+textureFade*(.21*(grain-.5)+.13*tuft+.45*(patchNoise.g-.5));
      diffuseColor.rgb*=1.-.82*exp(-dot(local,local));`)
  }
  skin.onBeforeCompile=shader=>{
    hide(shader)
    shader.fragmentShader=shader.fragmentShader.replace('#include <opaque_fragment>',`
      float edge=1.-clamp(dot(normal,normalize(vViewPosition)),0.,1.);
      outgoingLight+=vec3(.09,.17,.22)*edge*edge*max(0.,normal.y+.28);
      outgoingLight+=diffuseColor.rgb*vec3(.16,.18,.2);
      outgoingLight+=vec3(.19,.109,.043)*max(0.,-normal.y)*edge*edge;
      #include <opaque_fragment>`)
  }
  const bones=new T.MeshBasicMaterial({vertexColors:true,depthTest:false,depthWrite:false})
  const sea=createOceanView(renderer)
  const resources=new T.MeshLambertMaterial({vertexColors:true,side:T.DoubleSide})
  const playerFocus={value:new T.Vector4()},exterior={value:0}
  resources.onBeforeCompile=shader=>{
    shader.uniforms.playerFocus=playerFocus
    shader.uniforms.exterior=exterior
    shader.uniforms.groundMap={value:groundMap}
    shader.vertexShader='varying vec3 surfacePos;\n'+shader.vertexShader.replace('#include <begin_vertex>', '#include <begin_vertex>\n surfacePos=position;')
    shader.fragmentShader='uniform sampler2D groundMap; uniform float exterior; uniform vec4 playerFocus; varying vec3 surfacePos;\n'+shader.fragmentShader.replace('#include <color_fragment>',`
      #include <color_fragment>
      vec3 p=surfacePos;
      // Open a sight line when the orbit camera backs into a tree or a wall.
      vec3 ray=normalize(cameraPosition-playerFocus.xyz);
      vec3 relative=(p-playerFocus.xyz)/playerFocus.w;
      float depth=dot(relative,ray);
      float lateral=length(relative-depth*ray);
      float fade=smoothstep(1.05,2.1,depth)*(1.-smoothstep(2.1,3.55,lateral));
      float hatch=fract(52.982*fract(dot(floor(gl_FragCoord.xy),vec2(.06711,.005837))));
      if(hatch<fade && exterior<.5)discard;
      float grain=fract(52.982*fract(dot(floor(p*71.),vec3(.06711,.005837,.01123))));
      float bark=sin(p.x*54.+sin(p.y*8.)+p.z*41.+sin(p.z*18.));
      float veins=sin(p.y*37.+p.z*11.+3.*sin(4.*p.x+sin(7.*p.z)));
      float wood=step(diffuseColor.b*1.4,diffuseColor.r);
      vec3 veining=texture2D(groundMap,(p.xz+vec2(.37,p.y)*p.y*.28)*.39).rgb;
      float cracks=texture2D(groundMap,(p.xz+vec2(.63,.85)*p.y)*.86).g;
      diffuseColor.rgb*=1.04+.21*(grain-.5)+mix(.14*veins,.14*bark,wood);
      diffuseColor.rgb*=.64+.62*veining.g+.23*cracks;
      diffuseColor.rgb+=vec3(.038,.052,.009)*smoothstep(.67,.89,veining.r)*(1.-wood);
      diffuseColor.rgb+=vec3(.023,.037,.045)*smoothstep(.88,1.,veins)*(1.-wood);`)
  }
  const ghost=new T.MeshBasicMaterial({vertexColors:true,side:T.DoubleSide,transparent:true,opacity:.43,depthWrite:false})
  const effects=new T.MeshBasicMaterial({vertexColors:true,side:T.DoubleSide})
  effects.onBeforeCompile=shader=>{
    shader.fragmentShader=shader.fragmentShader.replace('#include <color_fragment>',`
      #include <color_fragment>
      if(diffuseColor.r<.7 && diffuseColor.g<.21)
        diffuseColor.rgb*=.49+.58*max(.0,dot(normalize(cross(dFdx(varyWorld),dFdy(varyWorld))),normalize(vec3(.4,.8,.42))));
    `)
    shader.vertexShader='varying vec3 varyWorld;\n'+shader.vertexShader.replace('#include <begin_vertex>','#include <begin_vertex>\n varyWorld=position;')
    shader.fragmentShader='varying vec3 varyWorld;\n'+shader.fragmentShader
  }
  const flame=new T.PointLight(0xff8430,0,6)
  const lanterns=[new T.PointLight(0xff9439,0,5),new T.PointLight(0xff9439,0,5)]
  scene.add(flame,...lanterns)
  const meshes={}, data=new Float32Array(144)
  const bytes=a=>new Uint8Array(a.buffer,a.byteOffset,a.byteLength)
  function mesh(id,positions,colors,indices,marks) {
    let obj=meshes[id]
    if(!positions.byteLength){
      if(obj)obj.visible=false
      return
    }
    if(!obj){
      obj=meshes[id]=new T.Mesh(new T.BufferGeometry(),id>=10?sea.material:id===8?bones:id===-8?grass:id===-7?skin:id===-6?ghost:id===-5?effects:id<=-3?resources:id<0?terrain:skin)
      obj.frustumCulled=false
      obj.castShadow=id===-7||id>=-4&&id!==-2&&id!==8
      obj.renderOrder=id===8?10:0
      obj.receiveShadow=true
      if(id>=10) sea.add(obj,id-10)
      else if(id===9) studio.add(obj)
      else scene.add(obj)
    }
    obj.visible=true
    let g=obj.geometry
    if(!g.index||g.index.array.byteLength!==indices.byteLength||g.attributes.position.array.byteLength!==positions.byteLength){
      g.dispose()
      g=obj.geometry=new T.BufferGeometry()
      for(const key of ['position','color'])g.setAttribute(key,new T.BufferAttribute(new Float32Array(positions.byteLength/4),3))
      if(marks.byteLength)g.setAttribute('markings',new T.BufferAttribute(new Float32Array(marks.byteLength/4),4))
      g.setIndex(new T.BufferAttribute(new Uint32Array(indices.byteLength/4),1))
      indices.copyTo(bytes(g.index.array))
    }else if(id<0){
      // A replacement resource or structure may have the same triangle count.
      indices.copyTo(bytes(g.index.array))
      g.index.needsUpdate=true
    }
    const {position,color}=g.attributes
    if(marks.byteLength){
      const texture=g.attributes.markings
      marks.copyTo(bytes(texture.array))
      texture.needsUpdate=true
    }
    positions.copyTo(bytes(position.array))
    colors.copyTo(bytes(color.array))
    const a=color.array
    for(let i=0;i<a.length;i++)a[i]=a[i]*a[i]*(.72+.28*a[i])
    position.needsUpdate=color.needsUpdate=true
    g.computeVertexNormals()
  }
  const url=new URL('./_framework/dotnet.js',location.href).href
  const {dotnet}=globalThis.genesisOffline ?? await import(/* @vite-ignore */url)
  const runtime=await dotnet.create()
  runtime.setModuleImports('renderer',{mesh,reef:frame=>frame.copyTo(bytes(sea.data)),state:frame=>frame.copyTo(bytes(data))})
  const {Lab}=await runtime.getAssemblyExports('Lab.dll')
  const studio=new T.Scene()
  const key=new T.DirectionalLight(0xfff3df,2.6)
  key.position.set(3,6,4)
  studio.add(key,new T.HemisphereLight(0xf2fbff,0xffdfca,2.1))
  const w=200,h=150
  const targetImage=new T.WebGLRenderTarget(w,h,{samples:4})
  targetImage.texture.colorSpace=T.SRGBColorSpace
  const lens=new T.OrthographicCamera(-2.8,2.8,2.1,-2.1,.1,50)
  const pixels=new Uint8Array(w*h*4)
  function portrait(canvas,gene){
    Lab.Portrait(JSON.stringify(gene))
    const model=meshes[9]
    model.scale.setScalar(1/gene.size)
    model.position.y=-Lab.Height(0,0)/gene.size
    const center=1.32*gene.height
    lens.position.set(7,center+1.6,3.7)
    lens.lookAt(0,center,-.4)
    lens.zoom=1/Math.max(1,gene.height*.88,(gene.tail+gene.length)*.45)
    lens.updateProjectionMatrix()
    renderer.setRenderTarget(targetImage)
    renderer.setClearAlpha(0)
    renderer.render(studio,lens)
    renderer.readRenderTargetPixels(targetImage,0,0,w,h,pixels)
    renderer.setRenderTarget(null)
    renderer.setClearAlpha(1)
    canvas.width=w
    canvas.height=h
    const ctx=canvas.getContext('2d'), image=ctx.createImageData(w,h)
    for(let y=0;y<h;y++)image.data.set(pixels.subarray(y*w*4,(y+1)*w*4),(h-y-1)*w*4)
    ctx.putImageData(image,0,0)
  }
  const fruit=new T.InstancedMesh(new T.SphereGeometry(.13,9,7),new T.MeshPhongMaterial({color:0xff7834,emissive:0x8a2302}),135)
  const leaves=new T.InstancedMesh(new T.SphereGeometry(.25,9,6),new T.MeshLambertMaterial({color:0x548a45}),45)
  fruit.castShadow=leaves.castShadow=true
  fruit.frustumCulled=leaves.frustumCulled=false
  scene.add(fruit,leaves)
  let food=[],visible=''
  function resetFood(list){
    food=list.map(({x,z})=>({x,z,y:Lab.Height(x,z)}))
    visible=''
  }
  function berries(){
    const key=data.subarray(11,56).map(n=>n>0).join('')
    if(key===visible)return
    visible=key
    let n=0
    const m=new T.Matrix4()
    food.forEach(({x,y,z},i)=>{
      if(data[11+i]>0)return
      leaves.setMatrixAt(n,m.makeScale(1,.71,1).setPosition(x,y+.16,z))
      for(let j=0;j<3;j++){
        const a=i+j*2.094
        fruit.setMatrixAt(3*n+j,m.makeTranslation(x+.13*Math.sin(a),y+.32+.05*j,z+.13*Math.cos(a)))
      }
      n++
    })
    fruit.count=3*n
    leaves.count=n
    fruit.instanceMatrix.needsUpdate=leaves.instanceMatrix.needsUpdate=true
  }
  const day=new T.Color(0x9caeb2),night=new T.Color(0x141d2c),dusk=new T.Color(0xb85436)
  const topSky=new T.Color(0x0f2940),midnight=new T.Color(0x081128)
  const target=new T.Vector3()
  const view={yaw:1.04,pitch:.14,zoom:1,offset:0,quality:1.5}
  function resize(){
    renderer.setPixelRatio(Math.min(devicePixelRatio,view.quality))
    renderer.setSize(innerWidth,innerHeight,false)
  }
  addEventListener('resize',resize)
  resize()
  function render(debug=false){
    if(debug)Lab.Skeleton()
    if(meshes[8])meshes[8].visible=debug
    const [x,z,y,angle,t,,,,size,time]=data
    clock.value=weather.value=time
    sunDir.value.set(Math.sin(t*6.28),-Math.cos(t*6.28),.38).normalize()
    focus.value.set(x,z,angle)
    const sunlight=-Math.cos(t*2*Math.PI)
    const k=T.MathUtils.smoothstep(sunlight,-.34,.38)
    scene.fog.color.copy(night).lerp(day,k).lerp(dusk,.74*Math.exp(-sunlight*sunlight*17))
    skyMat.uniforms.topColor.value.copy(midnight).lerp(topSky,k)
    hemi.intensity=.62+.86*k
    hemi.color.set(0xbde2fa).lerp(midnight,.65*(1-k))
    light.intensity=.45+2.85*k
    light.color.set(0xffdaa4).lerp(dusk,1-Math.abs(sunlight))
    rim.intensity=.96+.93*k
    light.position.set(x+13*Math.sin(t*6.28),7+14*Math.abs(sunlight),z+10)
    light.target.position.set(x,0,z)
    for(let i=0;i<8;i++)if(meshes[i])meshes[i].visible=!!data[56+i]
    berries()
    flame.position.set(data[95],data[96],data[97])
    flame.intensity=data[98]*(8+Math.sin(time*8)+Math.sin(time*13))
    for(let i=0;i<2;i++){
      const c=Math.cos(data[135]),s=Math.sin(data[135]),x=i?2.52:-2.52
      lanterns[i].position.set(data[133]+c*x+s*.82,3.96,data[134]-s*x+c*.82)
      lanterns[i].intensity=view.field&&data[126]>=0?3.5+.24*Math.sin(time*7+i):0
    }
    const {yaw,zoom,offset}=view
    if(!view.field)for(const id of [-7,-6,-5])if(meshes[id])meshes[id].visible=false
    const combat=view.field&&data[106]?1-T.MathUtils.smoothstep(data[102],5.9,9):0
    const placing=view.field&&data[79]>=5,inspect=view.field&&data[129]&&!placing
    exterior.value=inspect?1:0
    const inside=view.field&&data[127]&&!inspect
    const pitch=placing?Math.min(1.43,Math.max(.5,view.pitch+.73)):inside?Math.min(1.43,Math.max(.4,view.pitch+.62)):view.field?Math.min(1.46,Math.max(.22,view.pitch+.31)):view.pitch
    const space=innerWidth-offset*2
    const r=zoom*(placing?2.45:inspect?2.53:inside?1.95:view.field?1.52+.29*combat:1)*(placing||inspect?1:view.compareScale||Math.max(.91,size*.99))*Math.max(8.45,10.6*innerHeight/Math.max(240,space))
    target.set(x-.42*size*Math.sin(angle),y+1.32*size,z-.42*size*Math.cos(angle))
    if(placing||inspect){
      const blend=placing?.53:1
      target.x+=(data[131]-target.x)*blend
      target.z+=(data[132]-target.z)*blend
      target.y=3.45
    }else if(combat){
      const blend=.48*T.MathUtils.smoothstep(data[102],0,2.2)*combat
      target.x+=(data[109]-x)*blend
      target.z+=(data[111]-z)*blend
    }
    camera.position.setFromSphericalCoords(r,Math.PI/2-pitch,yaw).add(target)
    camera.position.y=Math.max(camera.position.y,.3+Lab.Height(camera.position.x,camera.position.z))
    camera.lookAt(target)
    playerFocus.value.set(target.x,target.y,target.z,size)
    camera.setViewOffset(innerWidth,innerHeight,-offset,innerWidth<740?innerHeight*.095:0,innerWidth,innerHeight)
    sky.position.copy(camera.position)
    renderer.render(scene,camera)
  }
  const pin=new T.Vector3()
  function project(x,y,z){
    pin.set(x,y,z).project(camera)
    if(pin.z>1||pin.z< -1)return null
    return [(pin.x+1)*innerWidth/2,(1-pin.y)*innerHeight/2]
  }
  return {sea,Lab,view,data,project,render,resize,portrait,resetFood,stats:renderer.info.render}
}
