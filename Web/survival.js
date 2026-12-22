import {createIcons,Axe,Pickaxe,Logs,Mountain,Hammer,Flame,TentTree,Fence,RotateCw,Check,X,Zap,Pause,Play,Recycle} from 'lucide'
import './survival.css'

const $=s=>document.querySelector(s)
const icon=name=>'<i data-lucide="'+name+'"></i>'
const icons=()=>createIcons({icons:{Axe,Pickaxe,Logs,Mountain,Hammer,Flame,TentTree,Fence,RotateCw,Check,X,Zap,Pause,Play,Recycle}})
const symbols=['flame','tent-tree','fence','axe','pickaxe']
const descriptions=['Recover 4 energy/s nearby','Recover 8 energy/s nearby','Block animals with sharpened logs','Cut faster · +3 wood per hit','Mine faster · +3 stone per hit']
const control=(cmd,symbol,label,key)=>'<button data-cmd="'+cmd+'">'+icon(symbol)+'<span>'+label+'</span><kbd>'+key+'</kbd></button>'

export function survival({Lab,view,data:d,project,notify,pause,save}){
  const field=$('#field'),bar=$('#fieldBar')
  const recipes=symbols.map((_,i)=>Lab.Recipe(i).split('|'))
  field.innerHTML=`
    <div id="pack" class="glass">
      <div class="row"><small>INVENTORY</small><span id="rest"></span></div>
      <div id="stock"><span>${icon('logs')}Wood <b id="wood">0</b></span><span>${icon('mountain')}Stone <b id="stone">0</b></span></div>
      <div id="stamina">${icon('zap')} Energy <div><div></div></div><b></b></div>
    </div>
    <div id="craft" class="glass" hidden>
      <div class="row"><strong>Build & craft</strong><button data-cmd="menu" aria-label="Close">${icon('x')}</button></div>
      ${recipes.map(([name,wood,stone],i)=>`<button data-cmd="${i}" class="recipe">
        ${icon(symbols[i])}<span>${name}<em>${descriptions[i]}</em></span>
        <span class="cost"><span>${icon('logs')}${wood}</span><span>${icon('mountain')}${stone}</span></span></button>`).join('')}
      <button data-cmd="10" id="salvage">${icon('recycle')}<span></span></button>
    </div>
    <button class="node" data-cmd="5">${icon('axe')}<span></span></button>
    <button class="node" data-cmd="6">${icon('pickaxe')}<span></span></button>`
  bar.innerHTML=`
    <div id="fieldStatus"></div>
    <div id="belt" class="glass">
      <button data-cmd="pause" aria-label="Pause or resume">${icon('pause')}</button>
      ${control(5,'axe','Chop','E')}${control(6,'pickaxe','Mine','F')}${control('menu','hammer','Build','B')}
    </div>
    <div id="placing" class="glass" hidden>${control(8,'rotate-cw','Rotate','R')}${control(7,'check','Place','Enter')}${control(9,'x','Cancel','Esc')}</div>`
  icons()
  const menu=$('#craft'),status=$('#fieldStatus')
  const markers=[...field.querySelectorAll('.node')]
  let paused=false,previous=-1,previousChips=0,audio
  function sound(stone){
    if(localStorage.sound==='off'||!audio)return
    const osc=audio.createOscillator(),gain=audio.createGain(),t=audio.currentTime
    osc.type=stone?'triangle':'sine'
    osc.frequency.value=stone?1030:180
    osc.frequency.exponentialRampToValueAtTime(stone?360:51,t+.11)
    gain.gain.value=.14
    gain.gain.exponentialRampToValueAtTime(.0001,t+.19)
    osc.connect(gain).connect(audio.destination)
    osc.start();osc.stop(t+.2)
  }
  function command(cmd){
    if(cmd==='pause'){pause(!paused);return}
    if(cmd==='menu'){
      if(d[79]>=0)Lab.Action(9)
      menu.hidden=!menu.hidden
      if(!menu.hidden)Lab.Action(9)
      return
    }
    const i=Number(cmd)
    if(i===10&&!confirm('Dismantle the nearest structure and recover half its materials, rounded down?'))return
    if(i===5||i===6){
      if(window.AudioContext && localStorage.sound!=='off'){
        audio??=new AudioContext()
        if(audio.state==='suspended')audio.resume()
      }
    }
    if(paused)pause(false)
    Lab.Field(true,view.yaw)
    const error=Lab.Action(i)
    if(error){notify(error);return}
    if(i!==3&&i!==4&&i!==10)menu.hidden=true
    if(i===3||i===4||i===7||i===10){
      notify(i===10?'Materials recovered':i===7?'Structure built':recipes[i][0]+' equipped')
      save()
    }
  }
  for(const root of [field,bar])root.onclick=e=>{
    const button=e.target.closest('button[data-cmd]')
    if(button)command(button.dataset.cmd)
  }
  function keyboard(code){
    if(code==='Escape'&&!menu.hidden){menu.hidden=true;return true}
    let cmd=({KeyE:5,KeyF:6,KeyB:'menu'})[code]
    if(d[79]>=0)cmd=({KeyR:8,Enter:7,Escape:9})[code]??cmd
    else if(d[78]>=0&&code==='Escape')cmd=9
    if(cmd===undefined)return false
    command(cmd)
    return true
  }
  function update(isPaused){
    if(paused!==isPaused){
      paused=isPaused
      $('#belt button').innerHTML=icon(paused?'play':'pause')
      icons()
    }
    $('#wood').textContent=d[73]
    $('#stone').textContent=d[74]
    $('#stamina b').textContent=Math.ceil(d[5])
    $('#stamina div div').style.width=d[5]+'%'
    $('#rest').textContent=d[77]?'Resting +'+d[77]+'/s':d[99]?'Cold night':d[5]<10?'Find sunfruit':''
    const active=d[78],plan=d[79]
    if(previous>=0 && active<0)save()
    if(d[94]>previousChips)sound((active<0?previous:active)===1)
    previousChips=d[94]
    previous=active
    $('#belt').hidden=plan>=0
    $('#placing').hidden=plan<0
    let message=paused?'Paused · Space to resume':d[5]<2?'Eat orange sunfruit or rest by camp':''
    for(let i=0;i<2;i++){
      const n=81+5*i,pin=markers[i],distance=d[n]
      const point=distance<=d[93]&&project(d[n+1],d[n+2],d[n+3])
      pin.hidden=plan>=0||!menu.hidden||!point||point[1]<86||point[1]>innerHeight-126||active>=0&&active!==i
      if(!pin.hidden){
        pin.style.left=Math.max(63,Math.min(innerWidth-63,point[0]))+'px'
        pin.style.top=point[1]+'px'
        pin.querySelector('span').textContent=(i?'Stone':'Wood')+' · '+distance.toFixed(1)+' m'
      }
      const btn=$('#belt [data-cmd="'+(5+i)+'"]')
      btn.classList.toggle('busy',active===i)
      btn.querySelector('span').textContent=active===i?'Stop':i?'Mine':'Chop'
      if(active===i&&!paused){
        const type=i?'stone':'wood'
        message=(d[80]||d[n+4]?(i?'Mining':'Chopping')+' · '+d[n+4]+' / 4':'Approaching '+(i?'boulder':'tree'))+'  ·  +'+(d[75+i]?3:2)+' '+type+' per hit'
      }
    }
    if(plan>=0){
      const error=Lab.PlacementError()
      message=error||recipes[plan][0]+' · Drag to aim'
      $('#placing [data-cmd="7"]').disabled=!!error
      status.classList.toggle('blocked',!!error)
    }else status.classList.remove('blocked')
    if(!menu.hidden){
      for(const [i,[,wood,stone]] of recipes.entries()){
        const btn=$('#craft [data-cmd="'+i+'"]')
        const equipped=i>=3 && !!d[i+72]
        btn.disabled=equipped||wood>d[73]||stone>d[74]
        btn.querySelector('em').textContent=equipped?'Equipped':descriptions[i]
      }
      $('#salvage').hidden=d[91]<0
      if(d[91]>=0)$('#salvage span').textContent='Dismantle '+recipes[d[91]][0].toLowerCase()
    }
    if(!message&&d[99])message='Cold drains energy · Stay near a campfire or shelter'
    if(!message&&plan<0&&menu.hidden&&d[92]===0){
      message=d[73]>=4&&d[74]>=3?'Build your first campfire':'Campfire  ·  '+Math.min(4,d[73])+'/4 wood  ·  '+Math.min(3,d[74])+'/3 stone'
    }
    status.textContent=message
    status.hidden=!message
  }
  function show(on){
    field.hidden=bar.hidden=!on
    view.field=on
    menu.hidden=true
    previous=-1
    Lab.Field(on,view.yaw)
  }
  return {show,update,keyboard}
}
