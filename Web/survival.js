import {createIcons,Axe,Pickaxe,Logs,Mountain,Hammer,Flame,TentTree,Fence,RotateCw,Check,X,Zap,Pause,Play,Recycle,Heart,Skull,Swords,Backpack,ShieldPlus,Layers,BrickWall,DoorOpen,House,Eye,ArrowRight,Droplets,Beef,Utensils} from 'lucide'
import './survival.css'

const $=s=>document.querySelector(s)
const icon=name=>'<i data-lucide="'+name+'"></i>'
const icons=()=>createIcons({icons:{Axe,Pickaxe,Logs,Mountain,Hammer,Flame,TentTree,Fence,RotateCw,Check,X,Zap,Pause,Play,Recycle,Heart,Skull,Swords,Backpack,ShieldPlus,Layers,BrickWall,DoorOpen,House,Eye,ArrowRight,Droplets,Beef,Utensils}})
const symbols=['flame','tent-tree','fence','axe','pickaxe','layers','brick-wall','door-open','house']
const descriptions=['Recover 4 energy/s nearby','Recover 8 energy/s nearby','Block animals with sharpened logs','+3 wood per hit · stronger bite','Mine faster · +3 stone per hit',
  'Snap a 6 × 6 m floor to the grid','Seal a free foundation edge','Sliding entrance · V to use','Needs two walls or doors']
const recipeCmd=i=>i>=5?i+10:i
const control=(cmd,symbol,label,key)=>'<button data-cmd="'+cmd+'">'+icon(symbol)+'<span>'+label+'</span><kbd>'+key+'</kbd></button>'

export function survival({Lab,view,data:d,project,notify,pause,save}){
  const field=$('#field'),bar=$('#fieldBar')
  const recipes=symbols.map((_,i)=>Lab.Recipe(i).split('|'))
  field.innerHTML=`
    <div id="pack" class="glass">
      <div class="row"><small>INVENTORY</small><span id="rest"></span></div>
      <div id="stock"><span>${icon('logs')}Wood <b id="wood">0</b></span><span>${icon('mountain')}Stone <b id="stone">0</b></span></div>
      <div class="vital" id="health">${icon("heart")} Health <div><div></div></div><b></b></div>
      <div class="vital" id="stamina">${icon('zap')} Energy <div><div></div></div><b></b></div>
    </div>
    <div class="glass" id="provisions">
      <div id="ration"><span>${icon('utensils')} Food <b></b></span><span>${icon('droplets')} Water <b></b></span></div>
      <div id="stockMeals">${icon('beef')}<span></span></div>
      <div id="useSupplies">${control(22,'droplets','Drink','X')}${control(23,'flame','Roast','C')}${control(24,'utensils','Eat','Z')}</div>
    </div>
    <div id="threat" class="glass">
      ${icon('skull')}<div><div class="row"><strong>Ashmaw</strong><small></small></div>
        <div class="enemyBar"><div></div></div><span></span></div>
      <button data-cmd="12" title="Lure Ashmaw into combat">Roar <kbd>G</kbd></button>
    </div>
    <button class="glass" id="repair" data-cmd="13" hidden>${icon('shield-plus')}<span></span><kbd>T</kbd></button>
    <div class="glass" id="packPin" hidden>${icon('backpack')}<span></span></div>
    <div id="fallen" hidden>
      <section class="glass">${icon('skull')}<h2>Fallen</h2><p></p><button class="mint" data-cmd="14"></button></section>
    </div>
    <div id="homeTools" hidden>
      <button class="glass" data-cmd="21">${icon('eye')}<span></span><kbd>H</kbd></button>
      <button class="glass" data-cmd="19">${icon('door-open')}<span></span><kbd>V</kbd></button>
    </div>
    <div id="craft" class="glass" hidden>
      <div class="row"><strong>Build & craft</strong><button data-cmd="menu" aria-label="Close">${icon('x')}</button></div>
      <div id="buildTabs"><button class="chosen" data-cmd="camp">Camp & tools</button><button data-cmd="base">Base</button></div>
      ${recipes.map(([name,wood,stone],i)=>`<button data-cmd="${recipeCmd(i)}" class="recipe">
        ${icon(symbols[i])}<span>${name}<em>${descriptions[i]}</em></span>
        <span class="cost"><span>${icon('logs')}${wood}</span><span>${icon('mountain')}${stone}</span></span></button>`).join('')}
      <div id="baseGuide"></div>
      <div id="salvageRow"><button data-cmd="10" id="salvage">${icon('recycle')}<span></span></button>
        <button data-cmd="20" title="Next nearby piece" aria-label="Next nearby piece">${icon('arrow-right')}</button></div>
    </div>
    <button class="node" data-cmd="5">${icon('axe')}<span></span></button>
    <button class="node" data-cmd="6">${icon('pickaxe')}<span></span></button>`
  bar.innerHTML=`
    <div id="fieldStatus"></div>
    <div id="belt" class="glass">
      <button data-cmd="pause" aria-label="Pause or resume">${icon('pause')}</button>
      ${control(5,'axe','Chop','E')}${control(6,'pickaxe','Mine','F')}${control(11,'swords','Bite','Q')}${control('menu','hammer','Build','B')}
    </div>
    <div id="placing" class="glass" hidden>${control(8,'rotate-cw','Rotate','R')}${control(7,'check','Place','Enter')}${control(9,'x','Cancel','Esc')}</div>`
  icons()
  const menu=$('#craft'),status=$('#fieldStatus')
  const markers=[...field.querySelectorAll('.node')]
  let baseTab=false,paused=false,previous=-1,previousChips=0,lastEvent=-1,audio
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
  function growl(roar){
    if(!audio||localStorage.sound==='off')return
    const t=audio.currentTime,duration=roar?.96:.2
    const filter=audio.createBiquadFilter(),gain=audio.createGain()
    filter.frequency.value=roar?540:860
    filter.frequency.exponentialRampToValueAtTime(95,t+duration)
    gain.gain.setValueAtTime(.0001,t)
    gain.gain.exponentialRampToValueAtTime(.1,t+duration*.13)
    gain.gain.exponentialRampToValueAtTime(.0001,t+duration)
    filter.connect(gain).connect(audio.destination)
    for(const f of [58,72,93]){
      const osc=audio.createOscillator()
      osc.type='sawtooth'
      osc.frequency.value=f
      osc.frequency.exponentialRampToValueAtTime(f*1.52,t+duration*.22)
      osc.frequency.exponentialRampToValueAtTime(f*.55,t+duration)
      osc.connect(filter)
      osc.start(t)
      osc.stop(t+duration)
    }
  }
  function command(cmd){
    if(!d[100]&&+cmd!==14)return
    if(cmd==='camp'||cmd==='base'){
      baseTab=cmd==='base'
      for(const b of menu.querySelectorAll('#buildTabs button'))b.classList.toggle('chosen',b.dataset.cmd===cmd)
      return
    }
    if(cmd==='pause'){pause(!paused);return}
    if(cmd==='menu'){
      if(d[79]>=0)Lab.Action(9)
      menu.hidden=!menu.hidden
      if(!menu.hidden)Lab.Action(9)
      return
    }
    const i=Number(cmd)
    if(i===10&&!confirm('Dismantle '+Lab.DismantleLabel()+' and recover half its materials, rounded down?'))return
    if(i===5||i===6||i===11||i===12){
      if(window.AudioContext && localStorage.sound!=='off'){
        audio??=new AudioContext()
        if(audio.state==='suspended')audio.resume()
      }
    }
    if(paused)pause(false)
    Lab.Field(true,view.yaw)
    const error=Lab.Action(i)
    if(error){notify(error);return}
    if(i===12||i===11&&!d[104])growl(i===12)
    if(i===13||i===14||i===19||i===23||i===24)save()
    if(i!==3&&i!==4&&i!==10&&i!==20)menu.hidden=true
    if(i===3||i===4||i===7||i===10){
      notify(i===10?'Materials recovered':i===7?(recipes[d[79]]?.[0]||'Structure')+' built':recipes[i][0]+' equipped')
      save()
    }
  }
  for(const root of [field,bar])root.onclick=e=>{
    const button=e.target.closest('button[data-cmd]')
    if(button)command(button.dataset.cmd)
  }
  function keyboard(code){
    if(d[100]&&(code==='KeyP'||code==='Escape'&&$('#lab').classList.contains('photo'))){
      $('#lab').classList.toggle('photo')
      return true
    }
    if(!d[100]){
      if(code==='Enter')command(14)
      return true
    }
    if(code==='Escape'&&!menu.hidden){menu.hidden=true;return true}
    let cmd=({KeyE:5,KeyF:6,KeyB:'menu',KeyQ:11,KeyG:12,KeyT:13,KeyV:19,KeyH:21,KeyX:22,KeyC:23,KeyZ:24,Digit1:15,Digit2:16,Digit3:17,Digit4:18})[code]
    if(d[79]>=0)cmd=({KeyR:8,Enter:7,Escape:9})[code]??cmd
    else if(d[78]>=0&&code==='Escape')cmd=9
    if(cmd===undefined)return false
    command(cmd)
    return true
  }
  function bearing(x,z){
    const dx=x-d[0],dz=z-d[1]
    const angle=Math.atan2(dx,-dz)+view.yaw
    return ['↑','↗','→','↘','↓','↙','←','↖'][(Math.round(angle*4/Math.PI)+8)%8]
  }
  function updateCombat(){
    const dead=!d[100],fighting=!!d[106],warning=d[103]>0
    const threat=$('#threat'),bite=$('#belt [data-cmd="11"]')
    if(lastEvent!==d[117]){
      if(lastEvent>=0&&d[117]&&!dead)notify(Lab.Report())
      if(lastEvent>=0)save()
      lastEvent=d[117]
    }
    $('#health b').textContent=Math.ceil(d[100])
    $('#health div div').style.width=d[100]+'%'
    field.style.boxShadow=d[105]?'inset 0 0 100px rgba(182,10,26,'+d[105]+')':''
    $('#fallen').hidden=!dead
    if(dead){
      $('#lab').classList.remove('photo')
      menu.hidden=true
      $('#fallen p').textContent=(d[112]+d[113]?'Recover '+d[112]+' wood and '+d[113]+' stone from your pack. ':'')+'Your tools and remaining buildings are safe.'
      $('#fallen button').textContent='Respawn at '+(d[123]===2?'base':d[123]?'shelter':'clearing')+' · Enter'
    }
    bite.disabled=!!(d[104]||d[107]||d[125])
    bite.style.setProperty('--ready',(1-d[104]/.82)*100+'%')
    threat.classList.toggle('danger',warning)
    threat.classList.toggle('hunting',fighting)
    $('#threat button').hidden=fighting||!!d[107]
    $('#threat small').textContent=d[107]?'Slain':bearing(d[109],d[111])+' '+d[102].toFixed(1)+' m'
    $('#threat .enemyBar div').style.width=d[101]+'%'
    $('#threat span').textContent=d[107]?'Returns in '+Math.ceil(d[107])+'s':warning?
      (d[108]?'Siege':'Strike')+' in '+d[103].toFixed(1)+'s':d[119]?'Protected · '+Math.ceil(d[119])+'s':
      fighting?(d[124]?'Recovering':'Hunting')+' · '+d[101]+' HP':'Patrolling'
    $('#repair').hidden=d[120]<0
    if(d[120]>=0)$('#repair span').textContent='Repair '+recipes[d[120]][0]+' · '+d[121]+' HP · 1 wood + 1 stone'
    const pin=$('#packPin')
    pin.hidden=dead||!d[112]&&!d[113]
    if(!pin.hidden){
      const point=project(d[114],d[115],d[116])
      const dist=Math.hypot(d[114]-d[0],d[116]-d[1])
      pin.style.left=Math.max(80,Math.min(innerWidth-80,point?point[0]:innerWidth/2))+'px'
      pin.style.top=Math.max(225,Math.min(innerHeight-190,point?point[1]:innerHeight-190))+'px'
      $('#packPin span').textContent=bearing(d[114],d[116])+' Pack · '+dist.toFixed(1)+' m'
    }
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
    updateCombat()
    const bank=Math.abs(d[141]-d[0])<=2.25
    const fire=d[140]>=0
    const busy=d[142]>0||d[143]>0
    $('#provisions').hidden=!menu.hidden
    $('#ration span b').textContent=Math.ceil(d[136])
    $('#ration span+span b').textContent=Math.ceil(d[137])
    $('#ration span').classList.toggle('low',d[136]<25)
    $('#ration span+span').classList.toggle('low',d[137]<25)
    $('#stockMeals').hidden=!d[138]&&!d[139]&&!fire
    $('#stockMeals span').textContent=d[138]+' raw meat  ·  '+d[139]+' roast'
    const drink=$('[data-cmd="22"]'),cook=$('[data-cmd="23"]'),eat=$('[data-cmd="24"]')
    drink.hidden=!bank
    drink.disabled=busy
    cook.hidden=!fire
    cook.disabled=d[140]>0||!d[138]||!d[73]
    cook.querySelector('span').textContent=d[140]>0?'Roasting '+Math.ceil(d[140])+'s':'Roast'
    cook.title='1 meat + 1 wood'
    eat.hidden=!d[139]
    eat.disabled=busy
    const active=d[78],plan=d[79]
    $('#homeTools').hidden=plan>=0||(!d[130]&&!d[129])
    const door=$('#homeTools [data-cmd="19"]')
    door.hidden=d[126]<0
    door.querySelector('span').textContent=(d[126]?'Close':'Open')+' door'
    $('#homeTools [data-cmd="21"] span').textContent=d[129]?'Return to creature':'View base'
    $('#placing [data-cmd="8"] span').textContent=plan===5?'Next site':plan===6||plan===7?'Next edge':'Rotate'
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
      pin.hidden=busy||!!d[127]||!!d[129]||!!d[106]||plan>=0||!menu.hidden||!point||point[1]<86||point[1]>innerHeight-126||active>=0&&active!==i
      if(!pin.hidden){
        const bounds=$('#provisions').getBoundingClientRect()
        const side=point[1]<bounds.bottom+46?bounds.right+68:63
        pin.style.left=Math.max(63,Math.min(innerWidth-63,Math.max(side,point[0])))+'px'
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
      message=error||recipes[plan][0]+(plan===5?' · Walk or cycle sites':plan===6||plan===7?' · R to switch edges':plan===8?' · R to turn the ridge':' · Drag to aim')
      $('#placing [data-cmd="7"]').disabled=!!error
      status.classList.toggle('blocked',!!error)
    }else status.classList.remove('blocked')
    if(!menu.hidden){
      for(const [i,[,wood,stone]] of recipes.entries()){
        const btn=$('#craft [data-cmd="'+recipeCmd(i)+'"]')
        btn.hidden=baseTab!==(i>=5)
        const equipped=(i===3||i===4) && !!d[i+72]
        btn.disabled=equipped||wood>d[73]||stone>d[74]
        btn.querySelector('em').textContent=equipped?'Equipped':descriptions[i]
      }
      $('#baseGuide').hidden=!baseTab
      $('#baseGuide').textContent=d[128]?'Enclosed · Warmth and respawn active':!d[127]?'Start with a foundation. Walk onto it to attach walls and a roof.':'Seal every outside edge and roof each room to create a warm respawn point.'
      $('#salvageRow').hidden=d[91]<0
      if(d[91]>=0)$('#salvage span').textContent='Dismantle '+Lab.DismantleLabel()
    }
    if(!paused&&plan<0&&d[106]&&active<0)
      message=d[103]>0?(d[108]?'Under siege · Draw it away':'Sprint out of the ring · Shift + WASD'):
        d[125]?'Barrier blocks bites · Move around it':d[102]>d[118]?'Close in to bite or sprint away':d[104]>0?'Biting…':'Bite · Q'
    if(!message&&busy)message=d[142]>0?'Drinking · Stay still':'Eating roast'
    if(!message&&d[137]<26)message=bank?'Drink fresh water · X':bearing(d[141],d[1])+' River · '+Math.abs(d[141]-d[0]).toFixed(0)+' m · Drink with X'
    if(!message&&d[140]>0)message='Roasting · '+Math.ceil(d[140])+'s remaining'
    if(!message&&d[136]<26)message=d[139]?'Eat roast · Z':'Hungry · Find orange sunfruit or cook meat'
    if(!message&&fire&&d[138]&&d[140]===0)message='C · Roast meat for 1 wood'
    if(!message&&d[129])message='Base view · Drag to orbit · H to return'
    if(!message&&d[128])message='Enclosed · Warmth and respawn active'
    if(!message&&d[127]&&menu.hidden)message='1 Floor　2 Wall　3 Door　4 Roof'
    if(!message&&d[99])message='Cold drains energy · Stay near a campfire or shelter'
    if(!message&&plan<0&&menu.hidden&&d[92]===0){
      message=d[73]>=4&&d[74]>=3?'Build your first campfire':'Campfire  ·  '+Math.min(4,d[73])+'/4 wood  ·  '+Math.min(3,d[74])+'/3 stone'
    }
    status.textContent=message
    status.hidden=!message
  }
  function show(on){
    $('#lab').classList.remove('photo')
    field.hidden=bar.hidden=!on
    view.field=on
    menu.hidden=true
    previous=-1
    lastEvent=-1
    Lab.Field(on,view.yaw)
  }
  return {show,update,keyboard}
}
