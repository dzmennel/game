import {createIcons,Play,Dna,Settings,ChevronRight,Globe,Volume2,VolumeX,Dices,ArrowLeft,
  Pause,RotateCcw,Heart,Zap,Sparkles,Shield,Magnet,Sun,Wind,Save,House,FolderOpen,Plus} from 'lucide'
import './campaign.css'

const $=s=>document.querySelector(s)
const icon=name=>`<i data-lucide="${name}"></i>`
const drawIcons=()=>createIcons({icons:{Play,Dna,Settings,ChevronRight,Globe,Volume2,VolumeX,Dices,ArrowLeft,
  Pause,RotateCcw,Heart,Zap,Sparkles,Shield,Magnet,Sun,Wind,Save,House,FolderOpen,Plus}})
const AUTO='genesis.ocean.auto', MANUAL='genesis.ocean.save'
const adaptations=[
  ['wind','Zweepstaart|Flagellum','+18% zwemsnelheid|+18% swim speed'],
  ['shield','Pantser|Armor','+35% bescherming|+35% protection'],
  ['magnet','Voedselfilter|Food filter','+0,55 bereik|+0.55 reach'],
  ['sun','Fotosynthese|Photosynthesis','+1,5 leven en +5 energie/s|+1.5 health and +5 energy/s']
]

export function createCampaign({Lab,sea,canvas,tr,notify,language,enterLab}){
  const root=$('#campaign'), d=sea.data, keys=new Set()
  let mode, seed=7319, difficulty=1, pointer, boost=false, audio, sound=localStorage.sound!=='off'
  let elapsed=0, redraw=true
  function tone(hz,delay=0){
    if(!sound||!window.AudioContext)return
    audio??=new AudioContext()
    if(audio.state==='suspended')audio.resume()
    const t=audio.currentTime+delay, osc=audio.createOscillator(), gain=audio.createGain()
    osc.frequency.value=hz
    osc.frequency.exponentialRampToValueAtTime(hz*1.35,t+.15)
    gain.gain.setValueAtTime(.055,t)
    gain.gain.exponentialRampToValueAtTime(.0001,t+.4)
    osc.connect(gain).connect(audio.destination)
    osc.start(t)
    osc.stop(t+.42)
  }
  function stop(){
    pointer=null
    keys.clear()
    boost=false
  }
  function save(key=AUTO){
    if(mode==='title'||mode==='lab'||d[9]===3)return
    try{
      const data=Lab.OceanSave()
      if(!data)throw Error()
      localStorage.setItem(key,data)
      if(key===MANUAL)notify('Spel opgeslagen|Game saved')
      elapsed=0
    }catch{notify('Opslaan mislukt|Save failed')}
  }
  function action(id,symbol,text,primary=false){
    return `<button id="${id}" class="seaAction ${primary?'primary':''}">${icon(symbol)}${tr(text)}${icon('chevron-right')}</button>`
  }
  function lab(design){
    mode='lab'
    stop()
    root.hidden=true
    canvas.style.cursor=''
    enterLab(design)
  }
  function home(){
    stop()
    mode='title'
    root.hidden=false
    canvas.style.cursor='default'
    const auto=localStorage.getItem(AUTO), manual=localStorage.getItem(MANUAL)
    root.innerHTML=`
      <div id="seaTop">
        <button id="sLang" title="${tr('Taal wijzigen|Change language')}">${icon('globe')}${tr('NL|EN')}</button>
        <button id="sSound" title="${tr('Geluid|Sound')}">${icon(sound?'volume-2':'volume-x')}</button>
      </div>
      <div id="seaMenu">
        <div id="seaLogo">${$('#brand svg').outerHTML}</div>
        <h1>GENESIS</h1>
        <div id="seaTag">ECHOES OF LIFE</div>
        <div id="seaActions">
          ${auto?action('resumeLife','play','Doorgaan|Continue',true):''}
          ${action('newLife',auto?'plus':'play','Nieuw leven|New life',!auto)}
          ${manual?action('loadLife','folder-open','Handmatig laden|Load manual save'):''}
          ${action('goLab','dna','Wezenlab|Creature lab')}
          ${action('seaOptions','settings','Instellingen|Settings')}
        </div>
      </div>
      <div id="seaVersion">${tr('MICROKOSMOS|MICROCOSM')}　/　1.2</div>
      <div id="seaModal" hidden></div>`
    $('#sLang').onclick=()=>{language();home()}
    $('#sSound').onclick=()=>{
      sound=!sound
      localStorage.sound=sound?'on':'off'
      tone(590)
      home()
    }
    $('#newLife').onclick=setup
    $('#goLab').onclick=()=>lab()
    $('#seaOptions').onclick=settings
    if(auto)$('#resumeLife').onclick=()=>begin(localStorage.getItem(AUTO)||'null')
    if(manual)$('#loadLife').onclick=()=>begin(localStorage.getItem(MANUAL)||'null')
    drawIcons()
  }
  function panel(title,body,wide=false){
    const modal=$('#seaModal')
    modal.hidden=false
    modal.innerHTML=`<div class="seaPanel ${wide?'wide':''}" role="dialog" aria-modal="true">
      <h2>${tr(title)}</h2>${body}</div>`
    for(const element of root.children)element.inert=element!==modal
    drawIcons()
    modal.querySelector('button,input')?.focus({preventScroll:true})
  }
  function setup(){
    panel('Nieuw leven|New life',`
      <form id="seaForm">
      <label for="seaSeed">${tr('Wereldseed|World seed')}</label>
      <div class="row"><input id="seaSeed" type="number" min="-2147483648" max="2147483647" required value="${seed}">
      <button id="randomSeed" type="button" title="${tr('Willekeurig|Random')}">${icon('dices')}</button></div>
      <label>${tr('Moeilijkheid|Difficulty')}
        <select id="difficulty"><option>${tr('Rustig|Easy')}</option><option>${tr('Normaal|Normal')}</option><option>${tr('Zwaar|Hard')}</option></select>
      </label>
      <p>${tr('Volg het gouden spoor naar rechts. Eet paarse grazers en ontwijk rode jagers.|Follow the golden trail to the right. Eat purple grazers and avoid red hunters.')}</p>
      ${localStorage.getItem(AUTO)?`<p class="warning">${tr('Je vervangt de automatische opslag.|This replaces your autosave.')}</p>`:''}
      ${action('beginLife','play','Begin evolutie|Begin evolution',true)}
      </form>${action('seaBack','arrow-left','Terug|Back')}`)
    $('#difficulty').selectedIndex=difficulty
    $('#randomSeed').onclick=()=>$('#seaSeed').value=Math.floor(Math.random()*1e8)
    $('#seaForm').onsubmit=e=>{
      e.preventDefault()
      seed=$('#seaSeed').valueAsNumber
      difficulty=$('#difficulty').selectedIndex
      begin()
    }
    $('#seaBack').onclick=home
  }
  function settings(){
    panel('Instellingen|Settings',`
      <label>${tr('Taal|Language')}<select id="seaLang"><option>Nederlands</option><option>English</option></select></label>
      <label>${tr('Geluidseffecten|Sound effects')}<select id="seaAudio"><option>${tr('Aan|On')}</option><option>${tr('Uit|Off')}</option></select></label>
      <p>${tr('Zwem met WASD, de pijltjestoetsen of door het scherm ingedrukt te houden. Sprint met Shift. Met Esc pauzeer je het spel en kun je opslaan.|Swim with WASD, the arrow keys or by pressing and holding the screen. Sprint with Shift. Press Esc to pause and save.')}</p>
      ${action('seaBack','arrow-left','Terug|Back',true)}`)
    $('#seaLang').selectedIndex=Number(tr('0|1'))
    $('#seaLang').onchange=()=>{language();home();settings()}
    $('#seaAudio').selectedIndex=Number(!sound)
    $('#seaAudio').onchange=()=>{sound=!sound;localStorage.sound=sound?'on':'off';tone(440)}
    $('#seaBack').onclick=home
  }
  function begin(json=''){
    if(!Lab.OpenOcean(json,seed,difficulty)){
      notify('Ongeldige spelstand|Invalid save')
      return
    }
    if(json)({seed,difficulty}=JSON.parse(json))
    tone(370)
    mode='game'
    canvas.style.cursor='crosshair'
    root.innerHTML=`<div id="injury"></div>
      <div id="seaVitals" class="seaBox">${[['heart','Gezondheid|Health'],['zap','Energie|Energy'],['sparkles','Biomassa|Biomass']].map(([symbol,label],i)=>
        `<div id="gauge${i}">${icon(symbol)}<span>${tr(label)}</span><b></b><div><div></div></div></div>`).join('')}</div>
      <button id="seaPause" class="seaBox" title="${tr('Pauze|Pause')} (Esc)">${icon('pause')}</button>
      <div id="seaProgress" class="seaBox"></div>
      <canvas id="radar" width="270" height="270"></canvas>
      <button id="sprint" class="seaBox" title="Sprint">${icon('zap')}</button>
      <div id="seaGuide"></div><div id="seaModal" hidden></div>`
    $('#seaPause').onclick=pause
    $('#sprint').onpointerdown=e=>{e.currentTarget.setPointerCapture(e.pointerId);boost=true}
    $('#sprint').onlostpointercapture=()=>boost=false
    drawIcons()
    frame(0,0)
    save()
  }
  function pause(){
    if(mode!=='game')return
    mode='pause'
    stop()
    save()
    panel('Pauze|Paused',`
      <p>Seed ${seed}　·　${tr('Mutaties|Mutations')} ${d[6]} / 4</p>
      ${action('unpause','play','Verder spelen|Resume',true)}
      ${action('saveLife','save','Opslaan|Save')}
      ${action('toTitle','house','Hoofdmenu|Main menu')}`)
    $('#unpause').onclick=resume
    $('#saveLife').onclick=()=>save(MANUAL)
    $('#toTitle').onclick=home
  }
  function resume(){
    mode='game'
    for(const element of root.children)element.inert=false
    $('#seaModal').hidden=true
    $('#seaModal').replaceChildren()
  }
  function result(){
    stop()
    mode='result'
    const back=action('toTitle','house','Hoofdmenu|Main menu')
    if(d[9]===1){
      tone(660,.1)
      panel('Kies een mutatie|Choose a mutation',`
        <p>${tr('Mutatie|Mutation')} ${d[6]+1} / 4　·　${tr('Een nieuwe nakomeling helpt je eten zoeken.|A new offspring will help you gather food.')}</p>
        <div id="adaptations">${adaptations.map(([symbol,name,info],i)=>
          `<button data-trait="${i}">${icon(symbol)}<strong>${tr(name)} · ${d[10+i]+1}</strong><span>${tr(info)}</span></button>`).join('')}</div>${back}`,true)
      root.querySelectorAll('[data-trait]').forEach(button=>button.onclick=()=>{
        if(Lab.Evolve(+button.dataset.trait)){
          tone(520)
          resume()
          frame(0,0)
          save()
        }
      })
    }else if(d[9]===2){
      tone(880,.2)
      const g=JSON.parse(Lab.Descendant())
      panel('Klaar voor land|Ready for land',`
        <p>${tr('Vier mutaties, vier nakomelingen. Je afstammeling heeft|Four mutations, four offspring. Your descendant has')} ${g.legs} ${tr('poten. Neem de nieuwe bouw en kleur over in het wezenlab. Gebruik Ongedaan maken om je vorige ontwerp terug te halen.|legs. Apply its shape and color in the creature lab. Use Undo to restore your previous design.')}</p>
        ${action('descendant','dna','Open in wezenlab|Open in creature lab',true)}${back}`)
      $('#descendant').onclick=()=>lab(g)
    }else{
      panel('Je cel is gestorven|Your cell died',`
        <p>${tr('Biomassa|Biomass')} ${d[4]} / 32　·　${tr('Mutaties|Mutations')} ${d[6]} / 4</p>
        ${action('retry','rotate-ccw','Opnieuw spelen|Try again',true)}${back}`)
      $('#retry').onclick=()=>begin()
    }
    $('#toTitle').onclick=home
    save()
  }
  function radar(){
    const ctx=$('#radar').getContext('2d')
    ctx.clearRect(0,0,270,270)
    function dot(x,y,r,color){
      ctx.fillStyle=color
      ctx.beginPath()
      ctx.arc(135+129*x/d[17],135-129*y/d[17],r,0,Math.PI*2)
      ctx.fill()
    }
    for(let i=0;i<d[15];i++)dot(d[120+2*i],d[121+2*i],1.6,'#ffcb71aa')
    for(let i=16;i<21;i++)dot(d[20+i*4],d[21+i*4],6,'#ff5d70')
    dot(d[0],d[1],11,'#123747')
    dot(d[0],d[1],7,'#72ffde')
  }
  function update(){
    for(let i=0;i<3;i++){
      const n=Math.ceil(d[2+i]),max=i===2?d[5]:100
      $('#gauge'+i+' b').textContent=i===2?n+' / '+max:n
      $('#gauge'+i+' div div').style.width=Math.min(100,n*100/max)+'%'
    }
    $('#injury').style.opacity=Math.max(0,d[8]-.4)
    $('#seaProgress').textContent=tr('Mutaties|Mutations')+'  '+d[6]+' / 4　·　'+tr('Nakomelingen|Offspring')+'  '+d[16]
    $('#seaGuide').textContent=d[6]?tr('Eet paarse grazers  ·  Ontwijk rode jagers|Eat purple grazers  ·  Avoid red hunters'):
      tr('Volg het gouden spoor →|Follow the golden trail →')+'   '+(matchMedia('(pointer:coarse)').matches?tr('Houd ingedrukt|Press and hold'):'WASD  ·  Shift')
    radar()
  }
  const key=(a,b)=>Number(keys.has(a)||keys.has(b))
  function frame(dt,time){
    if(mode==='title'){
      Lab.Mascot(time)
      sea.render(true,time)
      return
    }
    if(mode!=='game'&&!redraw)return
    redraw=false
    const x=key('KeyD','ArrowRight')-key('KeyA','ArrowLeft')
    const y=key('KeyW','ArrowUp')-key('KeyS','ArrowDown')
    const mass=d[4], health=d[2]
    const [dx,dy]=pointer&&!x&&!y?pointer:[x,y]
    Lab.Swim(mode==='game'?dt:0,dx,dy,boost||!!key('ShiftLeft','ShiftRight'),sea.halfWidth())
    sea.render(false,0)
    update()
    if(mode!=='game')return
    if(dt&&mass<d[4])tone(440+20*d[4])
    if(dt&&health>d[2])tone(90)
    elapsed+=dt
    if(d[9])result()
    else if(elapsed>=20)save()
  }
  addEventListener('keydown',e=>{
    if(mode==='lab')return
    if(mode==='title'){
      if(e.code==='Escape')home()
      return
    }
    if(e.ctrlKey||e.metaKey){
      if(e.code==='KeyS'){e.preventDefault();save(MANUAL)}
      return
    }
    if(['Escape','KeyP','Space'].includes(e.code)){
      if(e.code==='Space'&&e.target.closest('button'))return
      e.preventDefault()
      if(!e.repeat){
        if(mode==='game')pause()
        else if(mode==='pause')resume()
      }
    }else if(mode==='game')keys.add(e.code)
  })
  addEventListener('keyup',e=>keys.delete(e.code))
  function steer(e){
    if(mode!=='game'||!canvas.hasPointerCapture(e.pointerId))return
    const x=e.clientX-innerWidth/2,y=innerHeight/2-e.clientY
    pointer=Math.hypot(x,y)>12?[x,y]:null
  }
  canvas.addEventListener('pointerdown',e=>{
    if(mode!=='game')return
    canvas.setPointerCapture(e.pointerId)
    steer(e)
  })
  canvas.addEventListener('pointermove',steer)
  canvas.addEventListener('lostpointercapture',()=>pointer=null)
  addEventListener('blur',stop)
  document.addEventListener('visibilitychange',()=>{if(document.hidden)pause()})
  addEventListener('pagehide',()=>save())
  addEventListener('resize',()=>redraw=true)
  home()
  return {frame,home}
}
