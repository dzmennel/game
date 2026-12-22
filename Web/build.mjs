import {execFileSync} from 'node:child_process'
import {cpSync,rmSync,readFileSync,writeFileSync} from 'node:fs'
// Discard stale fingerprinted runtime modules before bundling the player.
rmSync('obj/player/wwwroot/_framework',{recursive:true,force:true})
execFileSync('dotnet',['publish','Lab.csproj','-c','Release','-o','obj/player'],{stdio:'inherit'})
rmSync('public/_framework',{recursive:true,force:true})
cpSync('obj/player/wwwroot/_framework','public/_framework',{recursive:true,filter:p=>!/[.](br|gz)$/.test(p)})
const deps=JSON.parse(readFileSync('obj/project.assets.json'))
const pack=deps.project.frameworks['net8.0'].downloadDependencies.find(p=>p.name.endsWith('Runtime.Mono.browser-wasm'))
const root=Object.keys(deps.packageFolders)[0]+'/'+pack.name.toLowerCase()+'/'+pack.version.slice(1).split(',')[0]
writeFileSync('obj/runtime-notices.txt',['LICENSE.TXT','THIRD-PARTY-NOTICES.TXT'].map(f=>readFileSync(root+'/'+f,'utf8')).join('\n'))
