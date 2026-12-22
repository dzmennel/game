// The world stays frozen during comparison. Only Succeed changes the lineage.
export function createLineage({Lab,view,portrait,snap,tr,icons,colors,names,confirmChild}){
  const $=s=>document.querySelector(s)
  const panel=$('#lineage'), comparison=$('#compare')
  const mates=['','Nori','Iris','Kora','Sol','Milo','Aster','Vega']
  const letters='ABC'
  const dot=i=>`<i class="dot" style="--tone:#${colors[i]}" title="${tr(names[i])}"></i>`
  let partner=1,variant=0,record=null,world,models
  function inspect(index){
    Lab.Inspect(JSON.stringify(models[index]))
    document.querySelectorAll('[data-compare]').forEach(el=>{
      el.classList.toggle('active',Number(el.dataset.compare)===index)
    })
  }
  function attributes(hidden){
    const fields=[['legs','Poten|Legs'],['size','Grootte|Size'],['length','Lengte|Length'],['height','Pootlengte|Leg length'],['tail','Staart|Tail']]
    const members=[tr('Ouder|Parent'),mates[partner],tr('Kind|Child')]
    comparison.innerHTML=members.map((name,i)=>`<button data-compare="${i}">${dot(models[i].color)}${name}</button>`).join('')
    $('#details').innerHTML=`<table>
      <thead><tr><th>${tr('Kenmerk|Trait')}</th>${members.map((v,i)=>`<th data-compare="${i}">${v}</th>`).join('')}</tr></thead>
      <tbody>${fields.map(([field,t])=>`<tr><td>${tr(t)}</td>${models.map((g,i)=>`<td data-compare="${i}">${field==='legs'?g[field]:Math.round(100*g[field])+'%'}</td>`).join('')}</tr>`).join('')}</tbody>
      </table>
      <div class="genes">${tr('Kleur van het kind|Offspring color')}
        <div class="row"><span>${dot(models[2].color)}${tr(names[models[2].color])}</span><span>${dot(hidden)}${tr(names[hidden])} · ${tr('drager|carried')}</span></div>
      </div>`
    comparison.querySelectorAll('button').forEach((b,i)=>b.onclick=()=>inspect(i))
    inspect(2)
  }
  function draw(){
    const history=world.lineage
    const saved=record===null?null:history[record]
    if(saved){partner=saved.partner;variant=saved.variant}
    const generation=saved?saved.generation:world.generation+1
    const mate=saved?saved.mate:world.animals[partner].gene
    const parent=saved?saved.parent:world.animals[0].gene
    const offspring=saved?[saved.child]:[0,1,2].map(i=>JSON.parse(Lab.Child(partner,i)))
    view.compareScale=Math.max(.94,...[parent,mate,...offspring].map(g=>g.size*Math.max(1,g.height*.92)))
    const heading=tr('Generatie|Generation')
    panel.innerHTML=`
      <div class="row">
        <div><small>${saved?tr('STAMBOOM|FAMILY TREE'):tr('AFSTAMMING|LINEAGE')}</small>
        <h2>${heading} ${generation}</h2></div>
        <button id="family" ${history.length?'':'disabled'} title="${tr('Stamboom|Family tree')}"><i data-lucide="history"></i>${history.length}</button>
      </div>
      <hr>
      <div class="row" id="mate">
        <canvas></canvas>
        <div><label>${tr('Partner|Mate')} · ${partner}/7</label><strong>${dot(mate.color)}${mates[partner]}</strong></div>
        ${saved?'':`<button aria-label="${tr('Vorige partner|Previous mate')}"><i data-lucide="chevron-left"></i></button><button aria-label="${tr('Volgende partner|Next mate')}"><i data-lucide="chevron-right"></i></button>`}
      </div>
      ${saved?`<p>${tr('Gekozen nakomeling|Selected offspring')} ${letters[variant]} · ${Math.floor(saved.time)} s</p>`:
        `<p>${tr('Kies een nakomeling|Choose an offspring')}</p>
         <div id="children">${offspring.map((_,i)=>`<button><canvas></canvas><span>${letters[i]}</span></button>`).join('')}</div>`}
      <div id="details"></div>
      <button class="mint" id="succeed">${saved?tr('Terug naar selectie|Back to selection'):tr('Speel als nakomeling|Play as offspring')}<i data-lucide="arrow-right"></i></button>`
    icons()
    portrait($('#mate canvas'),mate)
    $('#mate').querySelectorAll('button').forEach((b,i)=>b.onclick=()=>{
      partner=(partner+(i?0:5))%7+1
      draw()
    })
    const cards=[...panel.querySelectorAll('#children button')]
    function choose(i){
      variant=i
      cards.forEach((c,j)=>c.setAttribute('aria-pressed',i===j))
      models=[parent,mate,saved?saved.child:offspring[i]]
      attributes(saved?saved.hiddenColor:Lab.CarriedColor(partner,i))
    }
    cards.forEach((b,i)=>{
      portrait(b.querySelector('canvas'),offspring[i])
      b.onclick=()=>choose(i)
    })
    choose(variant)
    $('#succeed').onclick=()=>{
      if(saved){record=null;draw();return}
      confirmChild(partner,variant)
    }
    $('#family').onclick=()=>{
      const dialog=$('#dialog')
      dialog.innerHTML=`<div class="row"><h2>${tr('Stamboom|Family tree')}</h2><button id="done">${tr('Sluit|Close')}</button></div>
        <p>${tr('Bekijk de laatste 12 generaties in 3D.|Review the latest 12 generations in 3D.')}</p>
        <div class="ancestors">${history.map(e=>`<button>${dot(e.child.color)}${heading} ${e.generation}<span>${mates[e.partner]} · ${letters[e.variant]}</span><i data-lucide="chevron-right"></i></button>`).join('')}</div>`
      icons()
      $('#done').onclick=()=>dialog.close()
      dialog.querySelectorAll('.ancestors button').forEach((b,i)=>b.onclick=()=>{
        dialog.close()
        record=i
        draw()
      })
      dialog.showModal()
    }
  }
  function open(){
    world=JSON.parse(snap()).world
    record=null
    draw()
    panel.scrollTop=0
  }
  return {open,draw}
}
