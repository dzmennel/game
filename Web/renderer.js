import {hide} from './hide'
import * as T from 'three'
import {createOceanView} from './oceanView'

export async function start(canvas) {
  const renderer=new T.WebGLRenderer({canvas,antialias:true})
  renderer.shadowMap.enabled=true
  renderer.shadowMap.type=T.PCFSoftShadowMap
  const scene=new T.Scene(), camera=new T.PerspectiveCamera(33,1,.05,190)
  const light=new T.DirectionalLight(0xfff2cf,2)
  light.castShadow=true
  light.shadow.mapSize.set(1536,1536)
  Object.assign(light.shadow.camera,{left:-12,right:12,bottom:-12,top:12,near:1,far:55})
  light.shadow.normalBias=.023
  light.shadow.bias=-.00018
  const hemi=new T.HemisphereLight(0xbde2fa,0xb07e74,1.85)
  const rim=new T.DirectionalLight(0x7ed7f2,1.1)
  rim.position.set(-5,3,-5)
  scene.add(light,light.target,hemi,rim)
  scene.fog=new T.FogExp2(0x759ca0,.022)
  const skyMat=new T.ShaderMaterial({
    side:T.BackSide,depthWrite:false,
    uniforms:{horizon:{value:scene.fog.color},topColor:{value:new T.Color()}},
    vertexShader:`varying vec3 dir;
      void main(){dir=position;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}`,
    fragmentShader:`varying vec3 dir; uniform vec3 horizon,topColor;
      void main(){
        gl_FragColor=vec4(mix(horizon,topColor,smoothstep(-.04,.35,normalize(dir).y)),1.);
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
    shader.vertexShader='varying vec2 river;\n'+shader.vertexShader.replace('#include <begin_vertex>','#include <begin_vertex>\n river=position.xy;')
    shader.fragmentShader='varying vec2 river;uniform float clock;\n'+shader.fragmentShader.replace('#include <color_fragment>',`
      float waves=sin(river.x*5.+2.*cos(river.y*7.+clock))+cos(17.*river.y+sin(river.x*9.)+clock);
      diffuseColor.rgb+=.05*waves+.4*smoothstep(1.67,2.,waves);`)
  }
  scene.add(water)
  const skin=new T.MeshPhongMaterial({vertexColors:true,shininess:28,specular:0x575766})
  const terrain=new T.MeshLambertMaterial({vertexColors:true,side:T.DoubleSide})
  const focus={value:new T.Vector3()}
  terrain.onBeforeCompile=shader=>{
    shader.uniforms.focus=focus
    shader.vertexShader='varying vec3 groundPos;\n'+shader.vertexShader.replace('#include <begin_vertex>','#include <begin_vertex>\n groundPos=position;')
    shader.fragmentShader='varying vec3 groundPos;uniform vec3 focus;\n'+shader.fragmentShader.replace('#include <color_fragment>',`
      #include <color_fragment>
      vec2 pos=groundPos.xz-focus.xy;
      float s=sin(focus.z),c=cos(focus.z);
      vec2 local=vec2(c*pos.x-s*pos.y,s*pos.x+c*pos.y)*vec2(1.3,.69);
      float grain=fract(52.982*.01*fract(dot(floor(groundPos.xz*86.),vec2(.06711056,.00583715)))*100.);
      float tuft=sin(groundPos.x*4.+sin(groundPos.z*6.))*sin(groundPos.z*2.+cos(groundPos.x*7.));
      float textureFade=1.-smoothstep(7.,20.,length(pos));
      diffuseColor.rgb*=vec3(.53,.48,.56)*(1.+textureFade*(.33*(grain-.5)+.17*tuft));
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
  const meshes={}, data=new Float32Array(73)
  const bytes=a=>new Uint8Array(a.buffer,a.byteOffset,a.byteLength)
  function mesh(id,positions,colors,indices,marks) {
    let obj=meshes[id]
    if(!obj){
      obj=meshes[id]=new T.Mesh(new T.BufferGeometry(),id>=10?sea.material:id===8?bones:id<0?terrain:skin)
      obj.frustumCulled=false
      obj.castShadow=id!==-2&&id!==8
      obj.renderOrder=id===8?10:0
      obj.receiveShadow=true
      if(id>=10) sea.add(obj,id-10)
      else if(id===9) studio.add(obj)
      else scene.add(obj)
    }
    let g=obj.geometry
    if(!g.index||g.index.array.byteLength!==indices.byteLength||g.attributes.position.array.byteLength!==positions.byteLength){
      g.dispose()
      g=obj.geometry=new T.BufferGeometry()
      for(const key of ['position','color'])g.setAttribute(key,new T.BufferAttribute(new Float32Array(positions.byteLength/4),3))
      if(marks.byteLength)g.setAttribute('markings',new T.BufferAttribute(new Float32Array(marks.byteLength/4),4))
      g.setIndex(new T.BufferAttribute(new Uint32Array(indices.byteLength/4),1))
      indices.copyTo(bytes(g.index.array))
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
  const day=new T.Color(0x88aaae),night=new T.Color(0x141d2c),dusk=new T.Color(0xb85436)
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
    clock.value=time
    focus.value.set(x,z,angle)
    const sunlight=-Math.cos(t*2*Math.PI)
    const k=T.MathUtils.smoothstep(sunlight,-.34,.38)
    scene.fog.color.copy(night).lerp(day,k).lerp(dusk,.74*Math.exp(-sunlight*sunlight*17))
    skyMat.uniforms.topColor.value.copy(midnight).lerp(topSky,k)
    hemi.intensity=.67+1.12*k
    hemi.color.set(0xbde2fa).lerp(midnight,.65*(1-k))
    light.intensity=.44+2.37*k
    light.color.set(0xffdeac).lerp(dusk,1-Math.abs(sunlight))
    rim.intensity=1.04+1.09*k
    light.position.set(x+13*Math.sin(t*6.28),7+14*Math.abs(sunlight),z+10)
    light.target.position.set(x,0,z)
    for(let i=0;i<8;i++)if(meshes[i])meshes[i].visible=!!data[56+i]
    berries()
    const {yaw,pitch,zoom,offset}=view
    const space=innerWidth-offset*2
    const r=zoom*(view.compareScale||Math.max(.91,size*.99))*Math.max(8.45,10.6*innerHeight/Math.max(240,space))
    target.set(x-.42*size*Math.sin(angle),y+1.32*size,z-.42*size*Math.cos(angle))
    camera.position.setFromSphericalCoords(r,Math.PI/2-pitch,yaw).add(target)
    camera.position.y=Math.max(camera.position.y,.3+Lab.Height(camera.position.x,camera.position.z))
    camera.lookAt(target)
    camera.setViewOffset(innerWidth,innerHeight,-offset,innerWidth<740?innerHeight*.095:0,innerWidth,innerHeight)
    sky.position.copy(camera.position)
    renderer.render(scene,camera)
  }
  return {sea,Lab,view,data,render,resize,portrait,resetFood,stats:renderer.info.render}
}
