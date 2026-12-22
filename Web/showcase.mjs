import {chromium} from 'playwright-core'
import {fileURLToPath} from 'node:url'
import {mkdirSync,writeFileSync} from 'node:fs'

// Reproducible captures from the offline renderer. Only the starting saves
// and camera positions are staged. All subsequent poses run in the game.
const browser=await chromium.launch({
  executablePath:process.env.CHROMIUM||'/usr/bin/chromium',
  args:['--enable-unsafe-swiftshader']
})
try{
  const page=await browser.newPage({viewport:{width:1024,height:576}})
  const url='http://localhost/Genesis.html'
  const errors=[]
  page.on('pageerror',error=>errors.push(String(error)))
  page.on('console',m=>{if(m.type()==='error')errors.push(m.text())})
  await page.route('**/*',route=>route.request().url()===url?route.fulfill({
    path:fileURLToPath(new URL('../Builds/Genesis.html',import.meta.url)),contentType:'text/html'
  }):route.abort())
  await page.addInitScript(()=>{
    let frame,now=4000
    window.requestAnimationFrame=f=>{frame=f}
    window.drawFrame=()=>frame(now+=1000/18)
  })
  const click=s=>page.evaluate(sel=>document.querySelector(sel).click(),s)
  const ready=async()=>{
    await page.waitForFunction(()=>!document.querySelector('#loading'),null,{polling:100})
    await click('#survival')
    await page.evaluate(()=>window.drawFrame())
  }
  await page.goto(url)
  await ready()
  await click('#home')
  const template=await page.evaluate(()=>localStorage['genesis.auto'])
  mkdirSync('../Builds/Reel',{recursive:true})
  const shoot=async(label,setup,yaw,pitch,zoom,frames,events,pan=0)=>{
    const snap=JSON.parse(template)
    setup(snap.world,snap.world.animals[0])
    await page.evaluate(s=>localStorage['genesis.auto']=s,JSON.stringify(snap))
    await page.reload()
    await ready()
    await page.keyboard.press('p')
    await page.mouse.move(543,296)
    await page.mouse.down()
    await page.mouse.move(543+(1.04-yaw)/.007,296+(pitch-.14)/.006)
    await page.mouse.wheel(0,1000*Math.log(zoom))
    for(let i=0;i<frames;i++){
      if(events[i])await events[i]()
      if(pan)await page.mouse.move(543+(1.04-yaw)/.007+i*pan,296+(pitch-.14)/.006)
      const png=await page.evaluate(()=>{
        window.drawFrame()
        return document.querySelector('#world').toDataURL('image/jpeg',.965).split(',')[1]
      })
      if(errors.length)throw Error(errors.join('\n'))
      writeFileSync('../Builds/Reel/'+label+'-'+String(i).padStart(3,'0')+'.jpg',Buffer.from(png,'base64'))
    }
    await page.mouse.up()
    await click('#home')
    console.log('Captured',label)
  }
  const key=k=>()=>page.keyboard.press(k)
  await shoot('bank',(w,a)=>{
    w.day=.33;a.x=-7.08;a.z=0;a.yaw=-1.57;w.supplies.water=28
  },.03,-.05,.82,40,{3:key('x')},-.86)
  await shoot('stride',(w,a)=>{
    w.day=.45;a.x=1.3;a.z=-1.6;a.yaw=-.53
  },1.04,-.055,.79,42,{0:()=>page.keyboard.down('a'),18:()=>page.keyboard.down('Shift')})
  await page.keyboard.up('a');await page.keyboard.up('Shift')
  await shoot('hunt',(w,a)=>{
    w.day=.34;a.yaw=2.6
    Object.assign(w.hunt.beast,{x:2.75,z:-4.41,yaw:-.56})
  },1.02,-.06,.92,36,{8:key('q'),28:key('q')},.65)
  await shoot('hearth',(w,a)=>{
    a.yaw=1.57;w.day=.768;w.hunt.grace=10
    w.camp.buildings=[[5,0,0,0],[6,-3,0,3*Math.PI/2],[6,0,3,0],[6,0,-3,Math.PI],
      [7,3,0,Math.PI/2],[8,0,0,0],[0,4.2,3.8,0]].map(([kind,x,z,yaw])=>({kind,x,z,yaw,cooking:kind===0?4:0}))
  },.89,.025,.9,48,{0:key('h'),13:key('v')},-1.6)
}finally{await browser.close()}
