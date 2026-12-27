'use strict';
// Rechenregeln aus Core/Plan.cs. Nur ganze Stückzahlen und Credits.
const Planung = (() => {
  const norm = s => s.toLowerCase().normalize('NFKC').replaceAll('ß','ss')
    .replaceAll('ä','ae').replaceAll('ö','oe').replaceAll('ü','ue')
    .replace(/[^\p{L}\p{N}_]+/gu,' ').trim();
  const cmp = (a,b) => a<b ? -1 : a>b ? 1 : 0;
  const sort = (a,b) => cmp(norm(a.rezept),norm(b.rezept)) || cmp(a.ort,b.ort) || cmp(a.bild,b.bild);
  const max = (a,b) => a>b?a:b;
  const min = (a,b) => a<b?a:b;
  const sum = (m,k,n) => m.set(k,(m.get(k)??0n)+n);
  const scale = (m,n) => new Map(Array.from(m,([k,x])=>[k,x*n]));
  const ceil = (n,k) => (max(0n,n)+k-1n)/k;
  const cycle = 'Kreis im Herstellungsweg. Bitte einen anderen Weg auswählen.';

  function katalog(daten) {
    const rezepte=new Map(), quellen=new Map();
    function paare(list) {
      const m=new Map();
      for(const [k,n] of list) {
        if(!k || m.has(k) || !Number.isSafeInteger(n) || n<=0) throw Error('Ungültige Menge im Katalog');
        m.set(k,BigInt(n));
      }
      return m;
    }
    for(const row of daten.rezepte) {
      const r={...row,zutaten:paare(row.zutaten),produkte:paare(row.produkte)};
      if(!r.produkte.size || rezepte.has(r.bild)) throw Error('Ungültiges Rezept im Katalog');
      rezepte.set(r.bild,r);
      for(const k of r.produkte.keys()) {
        if(!quellen.has(k)) quellen.set(k,[]);
        quellen.get(k).push(r);
      }
    }
    return {rezepte,quellen};
  }

  function standard(optionen,bord) {
    const ort=bord?'Schmelze an Bord':'Raffinerie CEN';
    const spezial=r=>['Beschädigte','Wrackteile','Bio-Treibstoff','Metallsplitter einschmelzen','aus Hanf'].some(s=>r.rezept.includes(s));
    const fern=r=>r.ort!=='Fabrik CEN' && r.ort!==ort;
    return [...optionen].sort((a,b)=>spezial(a)-spezial(b) || fern(a)-fern(b) ||
      a.produkte.size-b.produkte.size || sort(a,b))[0];
  }

  function reihenfolge(rezepte) {
    const liste=[...rezepte].sort(sort), grad=new Map(), folge=new Map();
    // Reihenfolge der ersten Registrierung entscheidet bei gleichzeitig möglichen Schritten.
    for(const r of liste) {
      if(!grad.has(r)) grad.set(r,0);
      for(const vor of liste) {
        if(![...vor.produkte.keys()].some(k=>r.zutaten.has(k))) continue;
        if(!grad.has(vor)) grad.set(vor,0);
        grad.set(r,grad.get(r)+1);
        if(!folge.has(vor)) folge.set(vor,[]);
        folge.get(vor).push(r);
      }
    }
    const queue=Array.from(grad.keys()).filter(r=>grad.get(r)===0);
    for(const r of queue) for(const next of folge.get(r)??[]) {
      grad.set(next,grad.get(next)-1);
      if(!grad.get(next)) queue.push(next);
    }
    if(queue.length!==liste.length) throw Error(cycle);
    return queue;
  }

  function plan(katalog,root,ziel,menge,bord=false,wahl=new Map()) {
    if(!root?.produkte.has(ziel) || menge<1n || menge>999999999n) throw Error('Bitte Ziel und Stückzahl von 1 bis 999.999.999 wählen.');
    const ende=ceil(menge,root.produkte.get(ziel));
    const wege=new Map(), rezepte=new Set(), pending=[...root.zutaten.keys()];
    while(pending.length) {
      const k=pending.pop(), optionen=katalog.quellen.get(k);
      if(wege.has(k) || !optionen) continue;
      const r=wahl.has(k)?optionen.find(o=>o.bild===wahl.get(k)):standard(optionen,bord);
      if(!r) throw Error('Unbekannter Weg für '+k);
      if(r===root) throw Error(cycle);
      wege.set(k,r);
      if(!rezepte.has(r)) {
        rezepte.add(r);
        pending.push(...r.zutaten.keys());
      }
    }
    const order=reihenfolge(rezepte), rueck=[...order].reverse();
    const bedarf=scale(root.zutaten,ende), laeufe=new Map();
    function buche(r,n) {
      for(const [k,v] of r.zutaten) sum(bedarf,k,v*n);
      for(const [k,v] of r.produkte) sum(bedarf,k,-v*n);
    }
    for(const r of rueck) {
      let n=0n;
      for(const [k,v] of r.produkte) if(wege.get(k)===r) n=max(n,ceil(bedarf.get(k)??0n,v));
      laeufe.set(r,n);
      buche(r,n);
    }
    // Überproduktion aus anderen Zweigen kann ganze Durchgänge ersetzen.
    for(const r of rueck) {
      let abzug=laeufe.get(r);
      for(const [k,v] of r.produkte) abzug=min(abzug,max(0n,-bedarf.get(k))/v);
      laeufe.set(r,laeufe.get(r)-abzug);
      buche(r,-abzug);
    }
    const alphabet=m=>[...m].sort(([a],[b])=>cmp(norm(a),norm(b)));
    const roh=new Map(alphabet(bedarf).filter(([,n])=>n>0n));
    for(const k of roh.keys()) if(wege.has(k)) throw Error('Fehlendes Zwischenprodukt '+k);
    const lager=new Map(roh), produziert=new Map(), verbraucht=new Map(), schritte=[];
    let kosten=0n,dauer=0n;
    laeufe.set(root,ende);
    for(const r of [...order,root]) {
      const n=laeufe.get(r);
      if(!n) continue;
      const s={r,n,einsatz:scale(r.zutaten,n),ergebnis:scale(r.produkte,n),
        kosten:n*BigInt(r.credits),dauer:n*BigInt(r.dauer_s)};
      for(const [k,v] of s.einsatz) {
        if((lager.get(k)??0n)<v) throw Error('Zu wenig '+k+' für '+r.rezept);
        sum(lager,k,-v);
        sum(verbraucht,k,v);
      }
      for(const [k,v] of s.ergebnis) {
        sum(lager,k,v);
        sum(produziert,k,v);
      }
      kosten+=s.kosten;
      dauer+=s.dauer;
      schritte.push(s);
    }
    sum(lager,ziel,-menge);
    const rest=new Map(alphabet(lager).filter(([,v])=>v!==0n));
    const quellen=new Map(alphabet(wege).filter(([k])=>verbraucht.has(k)));
    return {ziel,menge,roh,schritte,kosten,dauer,rest,quellen,produziert,verbraucht};
  }

  function preise(plan,preise) {
    let einkauf=0n;
    const offen=[];
    for(const [k,n] of plan.roh) {
      if(!preise.has(k)) offen.push(k);
      else einkauf+=n*preise.get(k);
    }
    return {einkauf,offen,gesamt:offen.length?null:einkauf+plan.kosten};
  }
  return {norm,katalog,standard,plan,preise};
})();
if(typeof module!=='undefined') module.exports=Planung;
