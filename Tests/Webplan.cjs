const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const P=require('../docs/plan.js');
const data=JSON.parse(fs.readFileSync(path.join(__dirname,'../docs/katalog.js'),'utf8').trim().slice('const katalogDaten = '.length,-1));
const katalog=P.katalog(data);
const referenz=require('./Vergleich.json');
const manifest=require('../docs/version.json');
assert.equal(katalog.rezepte.size,manifest.Katalog.Anzahl);
const checked=new Set();
for(const f of referenz) {
  const name=[f.root,f.target,f.amount,f.board,JSON.stringify(f.choices)].join(' ');
  checked.add(f.root);
  const p=P.plan(katalog,katalog.rezepte.get(f.root),f.target,BigInt(f.amount),f.board,new Map(Object.entries(f.choices)));
  for(const [m,w] of [[p.roh,f.raw],[p.produziert,f.made],[p.verbraucht,f.used],[p.rest,f.remaining]]) {
    assert.deepEqual(Object.fromEntries(m),Object.fromEntries(Object.entries(w).map(([k,n])=>[k,BigInt(n)])),name);
  }
  assert.deepEqual(p.schritte.map(s=>[s.r.bild,s.n]),f.steps.map(([k,n])=>[k,BigInt(n)]),name);
  assert.deepEqual(Object.fromEntries([...p.quellen].map(([k,r])=>[k,r.bild])),f.sources,name);
  assert.equal(p.kosten,BigInt(f.credits),name);
  assert.equal(p.dauer,BigInt(f.seconds),name);
}
console.log(referenz.length+' vollständige Vergleiche für '+checked.size+' Rezeptvarianten bestanden.');
for(const r of katalog.rezepte.values()) for(const k of r.produkte.keys()) for(const bord of [false,true]) {
  const p=P.plan(katalog,r,k,1n,bord);
  assert(p.produziert.get(k)>=1n);
}
const root=katalog.rezepte.get('Vorlagen/221357.png');
const fracht=n=>P.plan(katalog,root,'Frachtraumerweiterung II',n);
const gross=fracht(999999999n);
const mitPreis=v=>P.preise(gross,new Map([...gross.roh.keys()].map(k=>[k,v])));
assert.equal(mitPreis(999999999999n).gesamt,145714285658807035675683n);
assert.equal(mitPreis(0n).gesamt,gross.kosten);
assert.equal(P.preise(gross,new Map()).gesamt,null);
for(const n of [0n,-1n,1000000000n]) assert.throws(()=>fracht(n));
assert.throws(()=>P.plan(katalog,root,'Eisen',1n));
const kreis=P.katalog({rezepte:[{bild:'x',rezept:'X',zutaten:[['X',1]],produkte:[['X',1]]}]});
assert.throws(()=>P.plan(kreis,kreis.rezepte.get('x'),'X',1n),/Kreis/);
console.log('Alle Produkte, beide Orte, Preisgrenzen, ungültige Auswahl und Kreisprüfung OK.');
