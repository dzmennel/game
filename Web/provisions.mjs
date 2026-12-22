import {chromium} from 'playwright-core'
import assert from 'node:assert/strict'
import {fileURLToPath} from 'node:url'

// Start on the bank, then cook, reload and eat using actual Survival controls.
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
  const reload=async()=>{
    await page.reload()
    await page.waitForFunction(()=>!document.querySelector('#loading'),null,{polling:100})
    await click('#survival')
    await tick()
  }
  await shot('Valley')
  await click('#home')
  await page.evaluate(()=>{
    const snap=JSON.parse(localStorage['genesis.auto'])
    Object.assign(snap.world.animals[0],{x:-7.1,z:0,yaw:-Math.PI/2})
    Object.assign(snap.world.supplies,{water:12,meat:1,food:23})
    localStorage['genesis.auto']=JSON.stringify(snap)
  })
  await reload()
  await page.keyboard.press('x')
  await tick(8)
  await shot('Drink')
  await tick(9)
  await click('#save')
  const get=()=>page.evaluate(()=>JSON.parse(localStorage['genesis.save']).world)
  assert.ok((await get()).supplies.water>99)
  await click('#home')
  await page.evaluate(()=>{
    const snap=JSON.parse(localStorage['genesis.save'])
    Object.assign(snap.world.animals[0],{x:0,z:0,yaw:0})
    Object.assign(snap.world.camp,{wood:3,buildings:[{kind:0,x:1,z:3}]})
    localStorage['genesis.auto']=JSON.stringify(snap)
  })
  await reload()
  await page.keyboard.press('c')
  await tick(3)
  await shot('Roasting')
  await click('#save')
  const fire=(await get()).camp.buildings[0]
  assert.ok(fire.cooking>4)
  await page.evaluate(()=>{
    const snap=JSON.parse(localStorage['genesis.save'])
    snap.world.camp.buildings[0].cooking=.18
    document.querySelector('#home').click()
    localStorage['genesis.auto']=JSON.stringify(snap)
  })
  await reload()
  await tick(2)
  await page.keyboard.press('z')
  await tick(2)
  await click('#save')
  const world=await get()
  assert.equal(world.camp.wood,2)
  assert.equal(world.supplies.meat+world.supplies.meals,0)
  assert.ok(world.supplies.food>80)
  assert.deepEqual(errors,[])
  console.log('PASS river, drinking, campfire cooking, saved timer and meal')
}finally{await browser.close()}
