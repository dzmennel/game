import {chromium} from 'playwright-core'
import assert from 'node:assert/strict'
import {fileURLToPath} from 'node:url'

// Start from an empty inventory and use the offline player controls throughout.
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
  await shot('Survival')
  await page.keyboard.press('e')
  await tick(13)
  await shot('Harvest')
  await tick(30)
  await page.keyboard.press('f')
  await tick(44)
  await page.keyboard.press('b')
  await tick()
  await shot('Craft')
  await click('[data-cmd="0"]')
  await tick()
  await shot('Place')
  await page.keyboard.press('Enter')
  await tick(2)
  await shot('Built')
  await click('#save')
  const snapshot=()=>page.evaluate(()=>JSON.parse(localStorage['genesis.save']).world.camp)
  const camp=await snapshot()
  assert.equal(camp.wood,4)
  assert.equal(camp.stone,5)
  assert.equal(camp.buildings[0].kind,0)
  assert.equal(camp.cooldown.filter(x=>x>0).length,2)
  await page.reload()
  await page.waitForFunction(()=>!document.querySelector('#loading'),null,{polling:100})
  await click('#survival')
  await tick()
  await click('#save')
  assert.deepEqual((await snapshot()).buildings,camp.buildings)
  assert.deepEqual(errors,[])
  console.log('PASS gathering, inventory, construction and reload')
}finally{await browser.close()}
