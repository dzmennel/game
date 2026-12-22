import {chromium} from 'playwright-core'
import assert from 'node:assert/strict'
import {fileURLToPath} from 'node:url'
const browser=await chromium.launch({
  executablePath:process.env.CHROMIUM||'/usr/bin/chromium',
  args:['--enable-unsafe-swiftshader']
})
try{
  const page=await browser.newPage({viewport:{width:1280,height:800}})
  const errors=[]
  page.on('pageerror',e=>{errors.push(String(e));console.error(e)})
  page.on('console',m=>{if(m.type()==='error'){errors.push(m.text());console.error(m.text())}})
  const url='http://localhost/Genesis.html'
  await page.route('**/*',route=>{
    if(route.request().url()===url)return route.fulfill({
      path:fileURLToPath(new URL('../Builds/Genesis.html',import.meta.url)),contentType:'text/html'
    })
    errors.push(route.request().url())
    return route.abort()
  })
  await page.goto(url)
  const wait=s=>page.waitForSelector(s,{timeout:15000})
  await page.waitForSelector('#loading',{state:'detached'})
  const click=selector=>page.locator(selector).click()
  await page.screenshot({path:'../Builds/Title.png'})
  await click('#sLang')
  assert.equal(await page.textContent('#newLife'),'New life')
  await click('#sLang')
  await click('#newLife')
  await page.fill('#seaSeed','17')
  await click('#beginLife')
  await wait('#seaVitals')
  await page.screenshot({path:'../Builds/Ocean.png'})
  await page.keyboard.down('Shift')
  await page.keyboard.down('d')
  await page.waitForSelector('[data-trait="2"]',{timeout:45000})
  await page.keyboard.up('d')
  await page.keyboard.up('Shift')
  await page.screenshot({path:'../Builds/Mutatie.png'})
  await click('[data-trait="2"]')
  await page.keyboard.press('Escape')
  await click('#saveLife')
  const state=key=>page.evaluate(k=>JSON.parse(localStorage.getItem('genesis.ocean.'+k)),key)
  const saved=await state('save')
  assert.equal(saved.level,1)
  assert.equal(saved.seed,17)
  assert.equal(saved.offspring,1)
  assert.deepEqual(saved.traits,[0,0,1,0])
  await page.reload()
  await wait('#resumeLife')
  await click('#resumeLife')
  await wait('#seaProgress')
  assert.match(await page.textContent('#seaProgress'),/1 \/ 4/)
  await click('#seaPause')
  await click('#toTitle')
  await page.evaluate(()=>localStorage.setItem('genesis.ocean.auto','{'))
  await click('#resumeLife')
  await wait('#toast')
  await click('#loadLife')
  await wait('#seaProgress')
  assert.match(await page.textContent('#seaProgress'),/1 \/ 4/)
  assert.deepEqual(await state('save'),saved)
  await click('#seaPause')
  await click('#toTitle')

  // The unmodified four-stage journey runs in OceanTests. Restore a final
  // choice here to cover the UI bridge and the two independent save slots.
  const finalChoice=structuredClone(saved)
  Object.assign(finalChoice,{biomass:32,level:3,offspring:3,traits:[0,1,2,0],choice:true})
  finalChoice.cells[0].radius=1.47
  finalChoice.cells.push(finalChoice.cells[21],finalChoice.cells[21])
  await page.evaluate(w=>localStorage.setItem('genesis.ocean.auto',JSON.stringify(w)),finalChoice)
  await click('#resumeLife')
  await click('[data-trait="0"]')
  await click('#descendant')
  await wait('#editor')
  assert.equal(await page.textContent('#legs button.active'),'8')
  assert.equal(await page.inputValue('#length'),'112')
  await click('#undo')
  assert.equal(await page.textContent('#legs button.active'),'4')
  await click('#home')
  assert.equal((await state('auto')).complete,true)
  assert.deepEqual(await state('save'),saved)
  await click('#resumeLife')
  await wait('#descendant')
  assert.deepEqual(errors,[])
  console.log('PASS offline ocean, language, keyboard, mutation, offspring, autosave, invalid save, manual reload and descendant transfer')
}finally{await browser.close()}
