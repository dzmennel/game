import {chromium} from 'playwright-core'
import assert from 'node:assert/strict'
import {fileURLToPath} from 'node:url'

// Supply only the starting inventory. Build through the offline controls.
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
  await click('#home')
  await page.evaluate(()=>{
    const snap=JSON.parse(localStorage['genesis.auto'])
    Object.assign(snap.world.camp,{wood:36,stone:22})
    localStorage['genesis.auto']=JSON.stringify(snap)
  })
  await reload()
  const key=async code=>{await page.keyboard.press(code);await tick()}
  const build=async code=>{
    await key(code)
    assert.ok(await page.isEnabled('#placing [data-cmd="7"]'),await page.textContent('#fieldStatus'))
    await key('Enter')
  }
  await key('b')
  await click('[data-cmd="base"]')
  await tick()
  await shot('Planner')
  await click('[data-cmd="15"]')
  await tick()
  await shot('Footing')
  assert.ok(await page.isEnabled('#placing [data-cmd="7"]'))
  await key('Enter')
  await build('3')
  await key('2')
  await key('r')
  await shot('Snap')
  await key('Enter')
  await build('2')
  await build('2')
  await build('4')
  assert.match(await page.textContent('#fieldStatus'),/Enclosed/)
  await shot('Interior')
  await key('h')
  await shot('Homestead')
  await key('v')
  await tick(4)
  assert.match(await page.textContent('#homeTools [data-cmd="19"]'),/Close/)
  await shot('Open')
  await reload()
  assert.match(await page.textContent('#homeTools [data-cmd="19"]'),/Close/)
  await key('v')
  await tick(4)
  assert.match(await page.textContent('#fieldStatus'),/Enclosed/)
  await click('#save')
  const camp=await page.evaluate(()=>JSON.parse(localStorage['genesis.save']).world.camp)
  assert.deepEqual(camp.buildings.map(b=>b.kind),[5,7,6,6,6,8])
  assert.equal(camp.wood,15)
  assert.equal(camp.stone,12)
  assert.equal(camp.buildings[1].open,false)
  await click('#home')
  await page.evaluate(()=>{
    const snap=JSON.parse(localStorage['genesis.auto'])
    snap.world.day=.82
    snap.world.hunt.grace=10
    localStorage['genesis.auto']=JSON.stringify(snap)
  })
  await reload()
  await key('h')
  await shot('NightBase')
  assert.match(await page.textContent('#rest'),/Resting/)
  assert.deepEqual(errors,[])
  console.log('PASS foundation, snapped walls, roof, indoor warmth, sliding door, reload and costs')
}finally{await browser.close()}
