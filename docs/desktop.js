'use strict';
const one=s=>document.querySelector(s),all=s=>[...document.querySelectorAll(s)];
const menu=one('#startmenu'),start=one('#start'),zoom=one('#size'),dialog=one('dialog');
function closeMenu(){
  menu.hidden=true;
  start.setAttribute('aria-expanded','false');
}
function navigate(){
  const pages=all('main section');
  const current=pages.find(page=>page.id===location.hash.slice(1))||pages[0];
  for(const page of pages)page.hidden=page!==current;
  for(const a of all('nav a')){
    if(a.hash==='#'+current.id)a.setAttribute('aria-current','page');
    else a.removeAttribute('aria-current');
  }
  closeMenu();
  window.scrollTo(0,0);
}
addEventListener('hashchange',navigate);
navigate();
start.onclick=()=>{
  menu.hidden=!menu.hidden;
  start.setAttribute('aria-expanded',String(!menu.hidden));
};
document.addEventListener('click',e=>{if(!start.contains(e.target))closeMenu()});
document.addEventListener('keydown',e=>{if(e.key==='Escape'){if(!menu.hidden)start.focus();closeMenu()}});
zoom.onclick=()=>{
  const large=one('main').classList.toggle('large');
  zoom.setAttribute('aria-pressed',String(large));
  zoom.title=large?'Fenster verkleinern':'Fenster vergrößern';
  zoom.setAttribute('aria-label',zoom.title);
};
for(const a of all('figure a'))a.onclick=e=>{
  e.preventDefault();
  one('dialog img').src=a.href;
  one('dialog img').alt=one('img[src="'+a.getAttribute('href')+'"]').alt;
  one('dialog b').textContent=one('dialog img').alt;
  dialog.showModal();
};
dialog.onclick=()=>dialog.close();
function clock(){one('time').textContent=new Date().toLocaleTimeString('de-DE',{hour:'2-digit',minute:'2-digit'})}
clock();setInterval(clock,10000);
fetch('./version.json').then(r=>r.json()).then(({Programm:p,Katalog:k})=>{
  const valid=v=>/^\d+\.\d+\.\d+$/.test(v);
  if(!valid(p.Version)||!valid(k.Version))return;
  const url='https://github.com/skillmatic87/sg-kosmos/releases/download/v'+p.Version+'/';
  for(const a of all('[data-file]')){
    const f=p[a.dataset.file];
    if(!f.Url.startsWith(url))continue;
    a.href=f.Url;
    a.querySelector('small').append(' · '+Math.ceil(f.Bytes/1048576)+' MB');
  }
  one('#stand').textContent='KOSMOS '+p.Version;
  one('#daten').textContent='Katalog '+k.Version;
  one('#sums').href=url+'SHA256.txt';
}).catch(()=>{});
