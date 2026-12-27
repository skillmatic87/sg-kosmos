'use strict';
(()=>{
  const $=s=>document.querySelector(s), all=s=>[...document.querySelectorAll(s)];
  const P=Planung, catalog=P.katalog(katalogDaten), key='kosmos.plan.v1';
  const products=[...catalog.quellen.keys()].sort((a,b)=>a.localeCompare(b,'de'));
  const fmt=new Intl.NumberFormat('de-DE'), num=n=>fmt.format(n), cr=n=>num(n)+' Cr';
  const time=s=>[s>=3600n?num(s/3600n)+' Std.':'',s/60n%60n?num(s/60n%60n)+' Min.':'',
    s%60n||!s?num(s%60n)+' Sek.':''].filter(Boolean).join(' ');
  const esc=s=>String(s).replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;').replaceAll('"','&quot;');
  const icon=k=>{
    const i=katalogDaten.items.indexOf(k);
    if(i<0) return '';
    const x=i%12,y=Math.floor(i/12),rows=Math.ceil(katalogDaten.items.length/12);
    return '<span class="item" aria-hidden="true" style="background-size:1200% '+rows*100+'%;background-position:'+x*100/11+'% '+y*100/(rows-1)+'%"></span>';
  };
  const named=k=>icon(k)+'<span>'+esc(k)+'</span>';
  const list=m=>[...m].map(([k,n])=>num(n)+' × '+k).join(', ')||'–';
  const first=products.includes('Frachtraumerweiterung II')?'Frachtraumerweiterung II':products[0];
  let target=first,board=false,root=null,plan,choices=new Map(),prices=new Map(),done=new Set(),timer;
  const auto=k=>P.standard(catalog.quellen.get(k),board);
  const selected=()=>catalog.rezepte.get(root)??auto(target);
  const valid=(k,id)=>catalog.rezepte.get(id)?.produkte.has(k);
  const positive=s=>/^\d{1,9}$/.test(s)&&Number(s)>0;
  const validPrice=s=>/^\d{1,12}$/.test(s);
  function save() {
    try {
      localStorage.setItem(key,JSON.stringify({target,board,root,qty:$('#qty').value,choices:[...choices],
        prices:[...prices].map(([k,n])=>[k,String(n)]),done:[...done],steps:plan.schritte.map(s=>[s.r.bild,String(s.n)])}));
    } catch { /* Auch mit gesperrtem Browserspeicher nutzbar. */ }
  }
  function restore() {
    try {
      const o=JSON.parse(localStorage.getItem(key));
      if(!o || !products.includes(o.target) || !positive(o.qty)) return;
      const savedPrices=new Map(o.prices.filter(([,v])=>validPrice(v)).map(([k,v])=>[k,BigInt(v)]));
      const savedChoices=new Map(o.choices.filter(([k,id])=>valid(k,id)));
      const r=valid(o.target,o.root)?catalog.rezepte.get(o.root):null;
      const p=P.plan(catalog,r??P.standard(catalog.quellen.get(o.target),!!o.board),o.target,BigInt(o.qty),!!o.board,savedChoices);
      if(JSON.stringify(o.steps)===JSON.stringify(p.schritte.map(s=>[s.r.bild,String(s.n)])))
        done=new Set(o.done.filter(i=>Number.isInteger(i)&&i>=0&&i<p.schritte.length));
      prices=savedPrices;choices=savedChoices;target=o.target;board=!!o.board;root=r?.bild??null;
      $('#qty').value=o.qty;
    } catch { /* Ungültigen alten Stand ignorieren. */ }
  }
  function toast(msg) {
    clearTimeout(timer);
    $('#toast').textContent=msg; $('#toast').hidden=false;
    timer=setTimeout(()=>$('#toast').hidden=true,2600);
  }
  function costs() {
    const {offen,gesamt,einkauf}=P.preise(plan,prices);
    $('#purchase').textContent=offen.length===plan.roh.size && offen.length?'Offen':cr(einkauf)+(offen.length?' + …':'');
    $('#total').textContent=gesamt===null?'Offen':cr(gesamt);
    $('#priceHint').textContent=offen.length?'Für die Gesamtkosten fehlen noch '+(offen.length===1?'ein Stückpreis.':offen.length+' Stückpreise.')+' Selbst beschafft? Trage 0 ein.':
      'Die Gesamtkosten enthalten Einkauf und Rezeptkosten.';
    $('#free').textContent=[...plan.roh.keys()].every(k=>prices.get(k)===0n)?'Preise leeren':'Alles selbst beschafft';
    save();
  }
  function materials() {
    $('#raw').innerHTML=[...plan.roh].map(([k,n])=>'<tr><td><div class="named">'+named(k)+'</div></td><td>'+num(n)+'</td>'+
      '<td><input inputmode="numeric" autocomplete="off" aria-label="Stückpreis für '+esc(k)+'" placeholder="–" value="'+(prices.get(k)??'')+'"></td></tr>').join('');
    all('#raw input').forEach((input,i)=>{
      const k=[...plan.roh.keys()][i];
      input.oninput=()=>{
        if(input.value && !validPrice(input.value)){
          prices.delete(k);
          input.setAttribute('aria-invalid','true');
          toast('Stückpreis in ganzen Credits mit höchstens 12 Ziffern eingeben.');
        }else{
          input.removeAttribute('aria-invalid');
          if(input.value) prices.set(k,BigInt(input.value)); else prices.delete(k);
        }
        costs();
      };
    });
    $('#remaining').hidden=!plan.rest.size;
    $('#rest').innerHTML=[...plan.rest].map(([k,n])=>'<div class="named">'+named(k)+'<b>'+num(n)+'</b></div>').join('');
    costs();
  }
  $('#free').onclick=()=>{
    const clear=[...plan.roh.keys()].every(k=>prices.get(k)===0n);
    for(const k of plan.roh.keys()) if(clear) prices.delete(k); else prices.set(k,0n);
    materials();
  };
  function progress() {
    const n=plan.schritte.length;
    $('#done').max=n;$('#done').value=done.size;
    $('#progress').textContent=done.size+' von '+n+' erledigt';
    $('#clear').disabled=!done.size;
    save();
  }
  function groups(label,m) {
    return '<div class="group"><div>'+label+'</div><div>'+[...m].map(([k,n])=>
      '<span class="named">'+icon(k)+'<span><b>'+num(n)+' ×</b> '+esc(k)+'</span></span>').join('')+'</div></div>';
  }
  function expandLabel(){
    $('#expand').textContent=$('#steps details:not([open])')?'Alle aufklappen':'Alle zuklappen';
  }
  function steps() {
    $('#steps').innerHTML=plan.schritte.map((s,i)=>'<div class="row"><input type="checkbox" aria-label="Schritt '+(i+1)+' erledigt" '+(done.has(i)?'checked':'')+'>'+
      '<details '+(i===0?'open':'')+'><summary><span class="step"><b>'+(i+1)+'. '+esc(s.r.rezept)+'</b>'+
      '<small><strong>'+num(s.n)+' ×</strong> '+esc(s.r.ort)+'</small></span><span class="amount">'+time(s.dauer)+'<small>'+cr(s.kosten)+'</small></span>'+
      '<svg><use href="#down"/></svg></summary><div class="flow">'+groups('Einsatz',s.einsatz)+groups('Ergebnis',s.ergebnis)+'</div></details></div>').join('');
    all('#steps input').forEach((input,i)=>input.onchange=()=>{
      if(input.checked) done.add(i); else done.delete(i);
      progress();
    });
    all('#steps details').forEach(el=>el.ontoggle=expandLabel);
    progress(); expandLabel();
  }
  $('#expand').onclick=()=>{
    const open=!!$('#steps details:not([open])');
    all('#steps details').forEach(d=>d.open=open);
    expandLabel();
  };
  $('#clear').onclick=()=>{
    done.clear();
    all('#steps input').forEach(el=>el.checked=false);
    progress();
  };

  function render(reset=true) {
    $('#target').innerHTML=named(target);
    $('#board').setAttribute('aria-pressed',board);
    $('#cen').setAttribute('aria-pressed',!board);
    const qty=$('#qty').value;
    $('#minus').disabled=Number(qty)<=1;
    $('#plus').disabled=Number(qty)>=999999999;
    try {
      if(!positive(qty)) throw Error('Gib eine ganze Stückzahl von 1 bis 999.999.999 ein.');
      plan=P.plan(catalog,selected(),target,BigInt(qty),board,choices);
    } catch(e) {
      $('#error').textContent=e.message; $('#error').hidden=false;
      $('#metrics').hidden=$('#result').hidden=$('#copyPlan').disabled=true;
      $('#routes').disabled=!positive(qty);
      return;
    }
    if(reset) done.clear();
    for(const k of choices.keys()) if(!plan.quellen.has(k)) choices.delete(k);
    $('#error').hidden=true;
    $('#metrics').hidden=$('#result').hidden=$('#copyPlan').disabled=$('#routes').disabled=false;
    $('#routes').classList.toggle('changed',!!root||choices.size>0);
    $('#duration').textContent=time(plan.dauer);
    $('#fees').textContent=cr(plan.kosten);
    materials();
    steps();
  }
  $('#qty').oninput=()=>render();
  for(const [id,d] of [['#minus',-1],['#plus',1]]) $(id).onclick=()=>{
    const v=Number($('#qty').value)||0;
    $('#qty').value=Math.min(999999999,Math.max(1,Math.trunc(v)+d));
    render();
  };
  for(const [id,b] of [['#board',true],['#cen',false]]) $(id).onclick=()=>{
    if(board===b)return;
    board=b; choices.clear(); render();
  };
  function search() {
    const q=P.norm($('#query').value),tokens=q.split(' ');
    const rank=k=>{
      const name=P.norm(k);
      if(name===q)return 0;
      if(tokens.every(t=>name.includes(t)))return 1;
      if(catalog.quellen.get(k).some(r=>tokens.every(t=>P.norm(r.rezept+' '+r.ort+' '+k).includes(t))))return 2;
      return 3;
    };
    const hits=products.map(k=>[k,rank(k)]).filter(([,n])=>n<3).sort((a,b)=>a[1]-b[1]);
    $('#hits').innerHTML=hits.map(([k])=>{
      const n=catalog.quellen.get(k).length;
      return '<button class="hit">'+named(k)+'<small>'+esc(n>1?n+' Wege':auto(k).ort)+'</small></button>';
    }).join('')||'<p class="hint">Kein passendes Produkt gefunden.</p>';
    all('.hit').forEach((el,i)=>el.onclick=()=>{
      const [k,rank]=hits[i];
      const match=catalog.quellen.get(k).filter(r=>tokens.every(t=>P.norm(r.rezept+' '+r.ort+' '+k).includes(t)));
      const id=rank===2?P.standard(match,board).bild:null;
      if(target!==k||id!==null&&id!==root) {
        target=k; root=id; choices.clear(); render();
      }
      $('#picker').close();
    });
  }
  $('#choose').onclick=()=>{
    $('#query').value='';search();$('#picker').showModal();$('#query').focus();$('#hits').scrollTop=0;
  };
  $('#query').oninput=search;
  $('#query').onkeydown=e=>{
    if(e.key==='Enter'){e.preventDefault();$('.hit')?.click()}
    if(e.key==='ArrowDown'){e.preventDefault();$('.hit')?.focus()}
  };
  $('#hits').onkeydown=e=>{
    if(!['ArrowUp','ArrowDown'].includes(e.key))return;
    e.preventDefault();
    if(e.key==='ArrowUp')(e.target.previousElementSibling??$('#query')).focus();
    else e.target.nextElementSibling?.focus();
  };
  function routes() {
    const keys=[target,...plan.quellen.keys()].filter(k=>catalog.quellen.get(k).length>1);
    $('#options').innerHTML=keys.map(k=>{
      const active=k===target?root:choices.get(k);
      const option=(r,id)=>'<option value="'+esc(id)+'" '+(active===id?'selected':'')+'>'+
        (id?'':'Auto · ')+esc(r.rezept+' · '+r.ort)+' ('+num(r.produkte.get(k))+' ×)</option>';
      return '<label><span class="named">'+named(k)+(k===target?' (Ziel)':'')+'</span><select aria-label="Weg für '+esc(k)+'">'+
        option(auto(k),'')+catalog.quellen.get(k).map(r=>option(r,r.bild)).join('')+'</select></label>';
    }).join('')||'<p>Für dieses Produkt gibt es keine alternativen Wege.</p>';
    all('#options select').forEach((el,i)=>el.onchange=()=>{
      const k=keys[i];
      if(k===target) root=el.value||null;
      else if(el.value) choices.set(k,el.value); else choices.delete(k);
      render(); routes();
      all('#options select').find(x=>x.getAttribute('aria-label')==='Weg für '+k)?.focus({preventScroll:true});
    });
  }
  $('#routes').onclick=()=>{routes();$('#paths').showModal()};
  $('#auto').onclick=()=>{root=null;choices.clear();render();routes()};
  $('#resetPlan').onclick=()=>$('#confirmReset').showModal();
  $('#confirm').onclick=()=>{
    target=first;board=false;root=null;choices.clear();$('#qty').value='1';
    render();$('#confirmReset').close();
  };
  all('.close').forEach(b=>b.onclick=()=>b.closest('dialog').close());
  all('dialog').forEach(d=>d.onclick=e=>{
    const r=d.getBoundingClientRect();
    if(e.target===d&&(e.clientX<r.left||e.clientX>r.right||e.clientY<r.top||e.clientY>r.bottom))d.close();
  });
  $('#copyPlan').onclick=async()=>{
    const cost=P.preise(plan,prices);
    const lines=['KOSMOS · '+num(plan.menge)+' × '+target,'Dauer gesamt   '+time(plan.dauer),
      'Rezeptkosten   '+cr(plan.kosten),'Erfasste Einkaufskosten   '+cr(cost.einkauf),
      'Gesamtkosten   '+(cost.gesamt===null?'Offen, fehlende Preise für '+cost.offen.join(', '):cr(cost.gesamt)),'','Rohstoffe'];
    for(const [k,n] of plan.roh) lines.push(num(n)+' × '+k+'   '+(prices.has(k)?cr(prices.get(k))+' pro Stück':'Preis offen'));
    lines.push('','Vorgangsliste');
    plan.schritte.forEach((s,i)=>lines.push('['+(done.has(i)?'x':' ')+'] '+(i+1)+'. '+num(s.n)+' × '+s.r.rezept+' · '+s.r.ort,
      'Einsatz   '+list(s.einsatz),'Ergebnis   '+list(s.ergebnis),time(s.dauer)+' · '+cr(s.kosten),''));
    lines.push('Überschüsse',list(plan.rest));
    const text=lines.join('\n');
    try{await navigator.clipboard.writeText(text);toast('Plan kopiert')}
    catch{$('#output textarea').value=text;$('#output').showModal();$('#output textarea').select()}
  };
  restore(); render(false);
})();
