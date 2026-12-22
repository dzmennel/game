import {chromium} from 'playwright-core'
import assert from 'node:assert/strict'
import {fileURLToPath} from 'node:url'

// Exercise the actual offline shaders. Compare the same pixels on the same
// device, since absolute pixel values can vary across graphics drivers.
const browser=await chromium.launch({
  executablePath:process.env.CHROMIUM||'/usr/bin/chromium',
  args:['--enable-unsafe-swiftshader']
})
try{
  const page=await browser.newPage({viewport:{width:1024,height:640}})
  const errors=[]
  page.on('pageerror',e=>errors.push(String(e)))
  page.on('console',m=>{if(m.type()==='error')errors.push(m.text())})
  const url='http://localhost/Genesis.html'
  await page.route('**/*',route=>route.request().url()===url?route.fulfill({
    path:fileURLToPath(new URL('../Builds/Genesis.html',import.meta.url)),contentType:'text/html'
  }):route.abort())
  // Drive the game loop explicitly so nothing moves between two captures.
  await page.addInitScript(()=>{
    let frame
    window.requestAnimationFrame=f=>{frame=f}
    window.drawFrame=()=>frame(5000)
  })
  await page.goto(url)
  await page.waitForFunction(()=>!document.querySelector('#loading'),null,{polling:100})
  const changes=await page.evaluate(()=>{
    const click=selector=>document.querySelector(selector).click()
    const canvas=document.querySelector('#world')
    const ctx=document.createElement('canvas').getContext('2d',{willReadFrequently:true})
    ctx.canvas.width=canvas.width
    ctx.canvas.height=canvas.height
    const render=()=>{
      window.drawFrame()
      ctx.drawImage(canvas,0,0)
      return ctx.getImageData(0,0,canvas.width,canvas.height).data
    }
    const difference=(a,b)=>{
      let changed=0
      for(let i=0;i<a.length;i+=4)
        if(Math.abs(a[i]-b[i])+Math.abs(a[i+1]-b[i+1])+Math.abs(a[i+2]-b[i+2])>30)changed++
      return changed
    }
    window.drawFrame()
    click('#goLab')
    click('#pause')
    const stripes=render()
    click('#patterns button:nth-child(2)')
    const spots=render()
    click('#patterns button:last-child')
    const marble=render()
    click('#patterns button:first-child')
    const restored=render()
    click('#home')
    click('#newLife')
    click('#beginLife')
    const wide=render()
    canvas.dispatchEvent(new WheelEvent('wheel',{deltaY:-900}))
    const zoomed=render()
    return [difference(stripes,spots),difference(spots,marble),difference(marble,stripes),
            difference(stripes,restored),difference(wide,zoomed)]
  })
  assert.deepEqual(errors,[])
  assert.ok(changes.slice(0,3).every(n=>n>3000),'Markings did not visibly change the creature')
  assert.ok(changes[3]<100,'Reselecting stripes failed to restore the initial appearance')
  assert.ok(changes[4]>10000,'Ocean zoom had no visible effect')
  console.log('PASS distinct skin patterns, restored stripes and ocean zoom',changes)
}finally{await browser.close()}
