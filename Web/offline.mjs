// Inline .NET modules, WASM, fonts and notices for one portable player.
import {readFileSync,readdirSync,writeFileSync,mkdirSync} from 'node:fs'
const read=p=>readFileSync(p,'utf8')
const base64=p=>readFileSync(p).toString('base64')
const dir='dist/_framework/'
const loader=read(dir+'dotnet.js')
const alias=loader.match(/(\w+) as dotnet\b/)[1]
const files=Object.fromEntries(readdirSync(dir).filter(n=>n!=='dotnet.js').map(n=>[n,base64(dir+n)]))
// A blob URL has no path for the native bootstrap to resolve its WASM URL.
const native=Object.keys(files).find(n=>n.startsWith("dotnet.native.")&&n.endsWith(".js"))
files[native]=Buffer.from(read(dir+native).replace('new URL("dotnet.native.wasm",import.meta.url)','new URL("dotnet.native.wasm",document.baseURI)')).toString("base64")
const boot=`
${loader}
const resources=${JSON.stringify(files)}
globalThis.genesisOffline={dotnet:${alias}.withResourceLoader((type,name)=>{
  if(!resources[name])throw Error(name)
  const mime=name.endsWith('.js')?'text/javascript':name.endsWith('.wasm')?'application/wasm':'application/json'
  const binary=Uint8Array.from(atob(resources[name]),c=>c.charCodeAt(0))
  const blob=new Blob([binary],{type:mime})
  if(name.endsWith('.js'))return URL.createObjectURL(blob)
  return Promise.resolve(new Response(blob))
})}
`
const script=js=>'<script type="module">'+js.replace(/<\/script/gi,'<\\/script')+'</script>'
const licenses=['three','lucide','@fontsource-variable/space-grotesk','@fontsource-variable/manrope']
const legal=licenses.map(p=>read('node_modules/'+p+'/LICENSE')).concat(read('obj/runtime-notices.txt')).join('\n')
const page=read('dist/index.html')
 .replace(/<script [^>]*src="([^"]+)"><\/script>/,(_,src)=>script(boot)+script(read('dist'+src)))
 .replace(/<link rel="stylesheet" [^>]*href="([^"]+)">/,(_,src)=>{
   const css=read('dist'+src).replace(/url\((\/assets\/[^)]+)\)/g,(_,font)=>'url(data:font/woff2;base64,'+base64('dist'+font)+')')
   return '<style>'+css+'</style>'
 })
 .replace('</body>',()=>'<pre hidden>'+legal.replaceAll('&','&amp;').replaceAll('<','&lt;')+'</pre></body>')
mkdirSync('../Builds',{recursive:true})
writeFileSync('../Builds/Genesis.html',page)
