import {createIcons,House,Dna,Earth,Activity,Save,Settings,Pencil,Undo2,Redo2,Bone,Palette,Dices,Sun,Moon,Maximize,RotateCcw,Pause,Play,Mouse,Check,GitFork,History,ChevronLeft,ChevronRight,ArrowRight,StepForward} from 'lucide'
import {createLineage} from './lineage'
import {createCampaign} from './campaign'
import {start} from './renderer'

const $=s=>document.querySelector(s), all=s=>[...document.querySelectorAll(s)]
const icons=()=>createIcons({icons:{House,Dna,Earth,Activity,Save,Settings,Pencil,Undo2,Redo2,Bone,Palette,Dices,Sun,Moon,Maximize,RotateCcw,Pause,Play,Mouse,Check,GitFork,History,ChevronLeft,ChevronRight,ArrowRight,StepForward}})
const canvas=$('#world'),dialog=$('#dialog')
let en=localStorage.lang==='en',timer
const tr=s=>s.split('|')[en?1:0]
function notify(s){
  clearTimeout(timer)
  $('#toast').textContent=tr(s)
  $('#toast').hidden=false
  timer=setTimeout(()=>$('#toast').hidden=true,2500)
}
const traits={size:'Grootte|Size',length:'Lichaamslengte|Body length',height:'Pootlengte|Leg length',tail:'Staartlengte|Tail length'}
const colors=['39c6bb','709af2','b28aea','f29071','e7bb59','93cc66']
const names=['Turkoois|Turquoise','Blauw|Blue','Paars|Purple','Koraal|Coral','Goud|Gold','Groen|Green']
$('#traits').innerHTML=Object.entries(traits).map(([id,t])=>`<label><div class="row"><span data-t="${t}"></span><output></output></div><input id="${id}" type="range" min="70" max="135"></label>`).join('')
$('#colors').innerHTML=colors.map((c,i)=>`<button style="--swatch:#${c}" data-tip="${names[i]}"><i data-lucide="check"></i></button>`).join('')
icons()
async function init(){
  const {Lab,view,data,render,resize,portrait,resetFood,stats,sea}=await start(canvas)
  let inLab=false, labLoaded=false
  let mode='editor',title='Lumira',seed,gene,paused=false,rate=1,gait=0,dirty=true,repaint=true
  let last=performance.now(),sample=last,frames=0,fps=0,lastFood=-1
  const past=[],future=[],keys=new Set()
  const snap=()=>Lab.Save(title)
  const family=createLineage({Lab,view,portrait,snap,tr,icons,colors,names,confirmChild(partner,variant){
    Lab.Succeed(partner,variant)
    past.length=future.length=0
    switchMode('editor')
    const generation=JSON.parse(snap()).world.generation
    notify(`Generatie ${generation} gestart|Generation ${generation} started`)
  }})
  function store(key){
    try{localStorage.setItem(key,snap());return true}
    catch{notify('Opslaan mislukt|Save failed');return false}
  }
  function load(json='',number=7319){
    if(!Lab.Load(json,number)){notify('Ongeldige opslag|Invalid save');return false}
    const state=JSON.parse(Lab.Save(''))
    seed=state.world.seed
    $('#rename b').textContent=title=state.name
    resetFood(state.world.food)
    past.length=future.length=0
    lastFood=data[7]
    setGait(0)
    pause(false)
    reset()
    if(mode==='lineage')switchMode('editor')
    refresh()
    return true
  }
  function refresh(){
    dirty=true
    const world=JSON.parse(snap()).world
    gene=world.animals[0].gene
    if(mode!=='lineage')view.compareScale=0
    const caption=$('#editor small')
    caption.dataset.t=world.generation?`GENERATIE ${world.generation}|GENERATION ${world.generation}`:'JOUW WEZEN|YOUR CREATURE'
    caption.textContent=tr(caption.dataset.t)
    $('#undo').disabled=!past.length
    $('#redo').disabled=!future.length
    all('#legs button').forEach(b=>b.classList.toggle('active',Number(b.textContent)===gene.legs))
    all('#colors button').forEach((b,i)=>b.classList.toggle('active',i===gene.color))
    for(const id in traits){
      const el=$('#'+id)
      el.value=Math.round(gene[id]*100)
      el.style.setProperty('--v',(el.value-70)/.65+'%')
      el.parentNode.querySelector('output').textContent=el.value+'%'
    }
  }
  function edit(values,remember=true){
    if(remember){
      past.push(JSON.stringify(gene))
      if(past.length>50)past.shift()
      future.length=0
    }
    Lab.Edit(typeof values==='string'?values:JSON.stringify({...gene,...values}))
    refresh()
  }
  function history(from,to){
    if(!from.length)return
    to.push(JSON.stringify(gene))
    edit(from.pop(),false)
  }
  $('#undo').onclick=()=>history(past,future)
  $('#redo').onclick=()=>history(future,past)
  $('#mutate').onclick=()=>edit('mutate')
  all('#colors button').forEach((b,color)=>b.onclick=()=>edit({color}))
  all('#legs button').forEach(b=>b.onclick=()=>edit({legs:Number(b.textContent)}))
  for(const id in traits){
    const el=$('#'+id)
    let first=true
    el.oninput=()=>{edit({[id]:Number(el.value)/100},first);first=false}
    el.onchange=()=>first=true
  }
  function translate(){
    document.documentElement.lang=en?'en':'nl'
    all('[data-t]').forEach(el=>el.textContent=tr(el.dataset.t))
    all('[data-tip]').forEach(el=>{
      el.title=tr(el.dataset.tip)
      el.setAttribute('aria-label',el.title)
    })
    $('#hint span').textContent=mode==='lineage'?tr('3D-vergelijking　·　Wereld gepauzeerd|3D comparison　·　World paused'):mode==='editor'?tr('Slepen om te draaien　·　Scrollen om te zoomen|Drag to orbit　·　Scroll to zoom'):tr('WASD  bewegen　·　Shift  sprint　·　Slepen  camera|WASD  move　·　Shift  sprint　·　Drag  camera')
  }
  function switchMode(next){
    mode=next
    all('nav button').forEach(el=>el.classList.toggle('active',el.dataset.mode===mode))
    $('#editor').hidden=mode!=='editor'
    $('#stats').hidden=mode==='editor'||mode==='lineage'
    $('#step').hidden=mode!=='lab'
    $('#motion').hidden=mode==='lineage'
    $('#lineage').hidden=$('#compare').hidden=mode!=='lineage'
    if(mode==='lineage'){keys.clear();family.open()}
    setGait(0)
    translate()
    refresh()
    updateHUD()
  }
  all('nav button').forEach(el=>el.onclick=()=>switchMode(el.dataset.mode))
  function pause(on){
    paused=on
    $('#pause').innerHTML='<i data-lucide="'+(on?'play':'pause')+'"></i>'
    icons()
    repaint=true
  }
  function setGait(n){
    gait=n
    all('#gaits button').forEach((b,i)=>b.classList.toggle('active',i===gait))
  }
  all('#gaits button').forEach((b,i)=>b.onclick=()=>{setGait(i);pause(false)})
  $('#pause').onclick=()=>pause(!paused)
  $('#step').onclick=()=>{
    pause(true)
    Lab.Tick(1/60,0,0,false,gait)
    updateHUD()
  }
  $('#rate').onclick=()=>{
    rate=rate===2?.25:rate*2
    $('#rate').textContent=rate+'×'
  }
  function reset(){Object.assign(view,{yaw:1.04,pitch:.14,zoom:1});repaint=true}
  $('#reset').onclick=reset
  $('#full').onclick=async()=>{
    try{if(document.fullscreenElement)await document.exitFullscreen();else await document.documentElement.requestFullscreen()}
    catch{notify('Volledig scherm niet beschikbaar|Fullscreen unavailable')}
  }
  $('#save').onclick=()=>{if(store('genesis.save'))notify('Wereld opgeslagen|World saved')}
  function popup(html){
    dialog.innerHTML=html
    if(!dialog.open)dialog.showModal()
    keys.clear()
  }
  $('#rename').onclick=()=>{
    popup(`<form><h2>${tr('Naam wijzigen|Rename creature')}</h2>
      <label>${tr('Naam|Name')}<input required maxlength="24" id="title"></label>
      <div class="row"><button type="button">${tr('Annuleren|Cancel')}</button><button class="mint">OK</button></div></form>`)
    $('#title').value=title
    $('#title').select()
    $('dialog button').onclick=()=>dialog.close()
    $('form').onsubmit=e=>{
      e.preventDefault()
      const name=$('#title').value.trim()
      if(!name)return
      $('#rename b').textContent=title=name
      dialog.close()
    }
  }
  function settings(){
    popup(`<h2>${tr('Instellingen|Settings')}</h2>
      <label>${tr('Taal|Language')}<select id="lang"><option>Nederlands</option><option>English</option></select></label>
      <label>${tr('Tijdstip|Time of day')}<input id="day" type="range" min="0" max="1439"></label>
      <label>${tr('Beeldkwaliteit|Image quality')}<select id="quality"><option value=".75">${tr('Laag|Low')}</option><option value="1.5">${tr('Normaal|Normal')}</option><option value="2">${tr('Hoog|High')}</option></select></label>
      <hr><div class="row"><button id="restore">${tr('Laden|Load save')}</button><button id="auto">Autosave</button></div>
      <div class="row files"><button id="export">${tr('Exporteren|Export')}</button>
        <button id="import">${tr('Importeren|Import')}</button></div>
      <input hidden id="file" type="file" accept=".json,application/json">
      <div id="fileError" role="alert"></div>
      <label>${tr('Wereldseed|World seed')}<input id="seed" type="number" min="-2147483648" max="2147483647" value="${seed}" required></label>
      <div class="row"><button id="new">${tr('Nieuwe wereld|New world')}</button><button class="mint" id="close">${tr('Sluiten|Close')}</button></div>`)
    $('#lang').selectedIndex=Number(en)
    $('#lang').onchange=e=>{
      en=!!e.target.selectedIndex
      localStorage.lang=en?'en':'nl'
      translate()
      if(mode==='lineage')family.draw()
      settings()
    }
    $('#quality').value=view.quality
    $('#quality').onchange=e=>{view.quality=Number(e.target.value);resize();repaint=true}
    const day=$('#day')
    day.value=Math.floor(data[4]*1440)
    day.oninput=()=>{
      day.style.setProperty('--v',day.value/14.4+'%')
      Lab.SetDay(day.value/1440)
      dirty=true
    }
    day.style.setProperty('--v',day.value/14.4+'%')
    $('#close').onclick=()=>dialog.close()
    for(const [id,key] of [['#restore','genesis.save'],['#auto','genesis.auto']]){
      $(id).disabled=!localStorage.getItem(key)
      $(id).onclick=()=>{
        if(load(localStorage.getItem(key)))dialog.close()
        else $(id).textContent=tr('Ongeldig|Invalid')
      }
    }
    $('#export').onclick=()=>{
      const link=document.createElement('a')
      link.href=URL.createObjectURL(new Blob([snap()],{type:'application/json'}))
      link.download='Genesis-'+seed+'.json'
      link.click()
      setTimeout(()=>URL.revokeObjectURL(link.href),30000)
    }
    $('#import').onclick=()=>$('#file').click()
    $('#file').onchange=async e=>{
      const file=e.target.files[0]
      if(!file)return
      e.target.value=''
      const warning=$('#fileError')
      let json=''
      try{
        if(file.size<=1024*1024)json=Lab.CheckSave(await file.text())
      }catch{ /* A failed read cannot replace the world. */ }
      if(!dialog.open||!warning.isConnected)return
      if(!json){
        warning.textContent=tr('Kies een geldig Genesis-bestand tot 1 MB.|Choose a valid Genesis file up to 1 MB.')
        return
      }
      const saved=JSON.parse(json)
      const design=saved.world.animals[0].gene
      popup(`<h2>${tr('Importeren|Import')}</h2>
        <div class="row import-card"><canvas></canvas><div><strong></strong>
          <p>${tr('Generatie|Generation')} ${saved.world.generation} · ${design.legs} ${tr('poten|legs')}</p>
          Seed ${saved.world.seed}</div></div>
        <p>${tr('Neem alleen de lichaamsbouw en kleur over, of vervang de hele wereld inclusief de stamboom.|Apply just the body and color, or replace your entire world including its lineage.')}</p>
        <div class="row"><button id="apply">${tr('Alleen wezen|Creature only')}</button>
        <button id="replace" class="mint">${tr('Hele wereld|Entire world')}</button></div>
        <button id="back">${tr('Annuleren|Cancel')}</button>`)
      $('.import-card strong').textContent=saved.name
      portrait($('.import-card canvas'),design)
      $('#back').onclick=settings
      $('#apply').onclick=()=>{
        switchMode('editor')
        edit(design)
        dialog.close()
      }
      $('#replace').onclick=()=>{if(load(json))dialog.close()}
    }
    $('#new').onclick=()=>{
      if(!$('#seed').reportValidity())return
      if(!confirm(tr('Huidige wereld vervangen? Bewaar eerst je voortgang.|Replace current world? Save your progress first.')))return
      if(load('',Number($('#seed').value)))dialog.close()
    }
  }
  $('#settings').onclick=settings
  addEventListener('keydown',e=>{
    if(!inLab||dialog.open||e.ctrlKey||e.metaKey||e.altKey)return
    if(e.code==='Space')e.preventDefault()
    if(e.repeat)return
    if(e.code==='Escape')settings()
    if(e.code==='Space'&&mode!=='lineage')pause(!paused)
    if(e.code==='F3'){e.preventDefault();switchMode(mode==='lab'?'editor':'lab')}
    if(mode==='lineage')return
    if(['KeyW','KeyA','KeyS','KeyD'].includes(e.code)){
      setGait(0)
      if(mode==='editor')switchMode('play')
    }
    keys.add(e.code)
  })
  addEventListener('keyup',e=>keys.delete(e.code))
  addEventListener('blur',()=>keys.clear())
  addEventListener('resize',()=>repaint=true)
  canvas.oncontextmenu=e=>e.preventDefault()
  canvas.onpointerdown=e=>inLab&&canvas.setPointerCapture(e.pointerId)
  canvas.onpointermove=e=>{
    if(!inLab||!canvas.hasPointerCapture(e.pointerId))return
    view.yaw-=e.movementX*.007
    view.pitch=Math.max(-.08,Math.min(1.45,view.pitch+e.movementY*.006))
    repaint=true
  }
  canvas.onwheel=e=>{if(!inLab)return;view.zoom=Math.min(3,Math.max(.45,view.zoom*Math.exp(e.deltaY*.001)));repaint=true}
  const key=s=>Number(keys.has(s))
  function updateHUD(){
    const hour=Math.floor(data[4]*1440)
    const icon=hour>=360&&hour<1080?'sun':'moon'
    if(!$('#clock .lucide-'+icon)){
      $('#clock svg').outerHTML=`<i data-lucide="${icon}"></i>`
      icons()
    }
    $('#clock span').textContent=[Math.floor(hour/60),hour%60].map(n=>String(n).padStart(2,'0')).join(':')
    if(data[7]!==lastFood){
      if(lastFood>=0&&lastFood<data[7])notify('Zonnebes gegeten|Sunfruit eaten')
      lastFood=data[7]
      refresh()
    }
    if(mode==='editor'||mode==='lineage')return
    const rows=mode==='lab'?
      [['FPS',paused?'Ⅱ':fps],[tr('Driehoeken|Triangles'),stats.triangles],['Draw calls',stats.calls],
       [tr('Dieren|Animals'),8],['X / Z',data[0].toFixed(1)+' / '+data[1].toFixed(1)],['Seed',seed]]:
      [[tr('Energie|Energy'),Math.round(data[5])+'%'],[tr('Snelheid|Speed'),data[6].toFixed(1)+' m/s'],
       [tr('Zonnebessen|Sunfruit'),data[7]],[tr('Groei|Growth'),Math.round(data[10]*100)+'%']]
    $('#stats').innerHTML='<strong></strong>'+rows.map(([k,v])=>`<div class="row">${k}<output>${v}</output></div>`).join('')+(mode==='play'?'<hr>'+tr('Eet oranje bessen om te groeien.|Eat orange berries to grow.'):'')
    $('#stats strong').textContent=mode==='play'?title:'BioMotion'
    if(mode==='lab'){
      $('#stats').insertAdjacentHTML('beforeend',`<div class="row">${tr('Paslengte|Stride')}<output>${data[72].toFixed(2)} m</output></div><hr>
        <small data-ground></small>`+
        Array.from({length:gene.legs},(_,i)=>`<div class="foot"><span>${i%2?'R':'L'}${1+(i>>1)}</span><meter min="0" max="0.4"></meter><output></output></div>`).join(''))
      updateFeet()
    }
  }
  function updateFeet(){
    let grounded=0
    all('.foot').forEach((el,i)=>{
      const value=data[64+i]
      if(value<.001)grounded++
      el.classList.toggle('lifted',value>=.001)
      el.querySelector('meter').value=value
      el.querySelector('output').textContent=Math.round(value*100)+' cm'
    })
    $('[data-ground]').textContent=tr('GRONDCONTACT|ON GROUND')+'  '+grounded+'/'+gene.legs
  }
  function frame(now){
    const dt=Math.min(.12,(now-last)/1000)
    last=now
    if(!inLab){
      campaign.frame(dt,now/1000)
      requestAnimationFrame(frame)
      return
    }
    const f=key('KeyW')-key('KeyS'),r=key('KeyD')-key('KeyA')
    const c=Math.cos(view.yaw),s=Math.sin(view.yaw),len=Math.max(1,Math.hypot(r,f))
    const running=(!paused||mode==='lineage')&&!dialog.open
    if(mode==='lineage')Lab.Preview(dialog.open?0:dt)
    else if(running)Lab.Tick(dt*rate,(r*c-f*s)/len,(-r*s-f*c)/len,keys.has('ShiftLeft')||keys.has('ShiftRight'),gait)
    else if(dirty)Lab.Tick(0,0,0,false,gait)
    const offset=innerWidth>=740&&mode!=='play'?($('aside:not([hidden])').offsetWidth)/2+14:0
    if(running||dirty||repaint||Math.abs(offset-view.offset)>.1){
      if(mode==='lab')updateFeet()
      view.offset+=(offset-view.offset)*(1-Math.exp(-dt*10))
      document.documentElement.style.setProperty('--shift',offset+'px')
      render(mode==='lab')
      frames++
      dirty=repaint=false
    }
    if(now-sample>500){
      fps=Math.round(frames*1000/(now-sample))
      sample=now
      frames=0
      updateHUD()
    }
    requestAnimationFrame(frame)
  }
  const campaign=createCampaign({Lab,sea,canvas,tr,notify,
    language(){
      en=!en
      localStorage.lang=en?'en':'nl'
      translate()
    },
    enterLab(design){
      inLab=true
      $('#lab').hidden=false
      if(!labLoaded){
        const auto=localStorage.getItem('genesis.auto')
        if(!auto||!load(auto))load()
        labLoaded=true
      }
      switchMode('editor')
      if(design)edit(design)
      view.offset=innerWidth<740?0:$('#editor').offsetWidth/2+14
      dirty=repaint=true
    }
  })
  $('#home').onclick=()=>{
    keys.clear()
    store('genesis.auto')
    inLab=false
    $('#lab').hidden=true
    campaign.home()
  }
  translate()
  $('#loading').remove()
  setInterval(()=>{if(inLab&&!dialog.open)store('genesis.auto')},45000)
  addEventListener('pagehide',()=>{if(inLab)store('genesis.auto')})
  requestAnimationFrame(frame)
}
init().catch(error=>{
  console.error(error)
  $('#loading').textContent='Genesis · '+error.message
})
