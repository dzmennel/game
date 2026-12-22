import {chromium} from 'playwright-core'
import assert from 'node:assert/strict'
import {fileURLToPath} from 'node:url'

// Stage saved encounters and exercise the offline combat controls.
const browser=await chromium.launch({
  executablePath:process.env.CHROMIUM||'/usr/bin/chromium',
  args:['--enable-unsafe-swiftshader']
})
try{
  const page=await browser.newPage({viewport:{width:1280,height:800},deviceScaleFactor:Number(process.env.GENESIS_TEST_SCALE||1)})
  const errors=[]
  page.on('pageerror',e=>console.error(e)||errors.push(String(e)))
  page.on('console',m=>{if(m.type()==='error')console.error(m.text())||errors.push(m.text())})
  const url='http://localhost/Genesis.html'
  await page.route('**/*',route=>route.request().url()===url?route.fulfill({
    path:fileURLToPath(new URL('../Builds/Genesis.html',import.meta.url)),contentType:'text/html'
  }):route.abort())
  // Keep the simulation reproducible across hardware and software WebGL.
  await page.addInitScript(()=>{
    let frame,now=4000
    window.requestAnimationFrame=f=>{frame=f}
    window.drawFrame=()=>frame(now+=120)
  })
  await page.goto(url)
  await page.waitForFunction(()=>!document.querySelector('#loading'),null,{polling:100})

  const tick=async(n=1)=>page.evaluate(n=>{for(let i=0;i<n;i++)window.drawFrame()},n)
  const click=async selector=>page.evaluate(s=>document.querySelector(s).click(),selector)
  const shot=async label=>{
    // The screenshot waits for all fixed steps queued on software WebGL.
    await page.screenshot({timeout:120000,path:'../Builds/'+label+'.png'})
    console.log(label,await page.evaluate(()=>['#wood','#stone','#fieldStatus','#toast'].map(s=>document.querySelector(s).textContent)))
  }
  await tick()
  await click('#survival')
  await tick()
  await click('#save')
  const source=await page.evaluate(()=>localStorage["genesis.save"])
  const stage=async (health,fence=false)=>{
    await click('#home')
    await page.evaluate(({source,health,fence})=>{
      const snap=JSON.parse(source)
      Object.assign(snap.world.camp,{wood:8,stone:10})
      const x=health===25?6:0
      snap.world.animals[0].x=x
      for(const fruit of snap.world.food)fruit.cooldown=8
      if(fence)snap.world.camp.buildings=[{kind:2,x:1.6,z:-2.54,yaw:-.56,damage:0}]
      Object.assign(snap.world.hunt.beast,{x:x+2.75,z:-4.41,yaw:-.56})
      snap.world.animals[0].yaw=2.6
      snap.world.hunt.health=health
      localStorage['genesis.auto']=JSON.stringify(snap)
    },{source,health,fence})
    await page.reload()
    await page.waitForFunction(()=>!document.querySelector('#loading'),null,{polling:100})
    await click('#survival')
    await tick(3)
  }
  const read=async()=>{
    await click('#save')
    return page.evaluate(()=>JSON.parse(localStorage['genesis.save']).world)
  }
  await page.keyboard.press('g')
  await tick()
  assert.match(await page.textContent('#threat span'),/Hunting/)
  await stage(100)
  await shot('Fight')
  assert.match(await page.textContent('#threat span'),/Strike/)
  for(let i=0;i<4;i++){
    await page.keyboard.press('q')
    await tick(7)
  }
  await shot('Slain')
  const victory=await read()
  assert.equal(victory.hunt.kills,1)
  assert.equal(victory.supplies.meat,2)
  await stage(100,true)
  assert.match(await page.textContent('#threat span'),/Siege/)
  await tick(6)
  assert.ok(await page.isVisible('#repair'))
  assert.ok(await page.isDisabled('#belt [data-cmd="11"]'))
  assert.match(await page.textContent('#fieldStatus'),/Barrier blocks bites/)
  await shot('Siege')
  await page.keyboard.press('t')
  await tick()
  const repaired=await read()
  assert.equal(repaired.hunt.health,100)
  assert.equal(repaired.camp.buildings[0].damage,0)
  assert.equal(repaired.camp.wood,7)
  assert.equal(repaired.camp.stone,9)
  await stage(25)
  await tick(6)
  await shot('Fallen')
  assert.ok(await page.isVisible('#fallen'))
  await page.keyboard.press('Enter')
  await tick(2)
  assert.ok(await page.isVisible('#packPin'))
  await shot('Recovery')
  const w=await read()
  assert.equal(w.hunt.packWood,4)
  assert.equal(w.hunt.packStone,5)
  assert.equal(w.hunt.health,100)
  assert.equal(w.camp.wood+w.hunt.packWood,8)
  assert.equal(w.camp.stone+w.hunt.packStone,10)
  assert.ok(w.hunt.grace>8)
  assert.deepEqual(errors,[])
  console.log('PASS roar, warning, bite, victory, siege, repair, defeat, respawn and dropped pack')
}finally{await browser.close()}
