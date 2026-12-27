// Eigenes, deterministisches Pixelbild für beide Fenstergrößen.
(()=>{
  const canvas=document.querySelector('#sky');
  const g=canvas.getContext('2d',{alpha:false});
  function zeichnen(){
    const w=Math.round(canvas.clientWidth/2), h=Math.round(canvas.clientHeight/2);
    if(w<2||h<2)return;
    canvas.width=w;canvas.height=h;
    let seed=3819;
    const random=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296);
    const grid=Array.from({length:65536},random);
    const at=(x,y)=>grid[(x&255)+256*(y&255)];
    const lerp=(a,b,t)=>a+(b-a)*t;
    function noise(x,y){
      const i=Math.floor(x),j=Math.floor(y);
      return lerp(lerp(at(i,j),at(i+1,j),x-i),lerp(at(i,j+1),at(i+1,j+1),x-i),y-j);
    }
    const sky=['#060823','#0c1040','#11175b','#182075','#252d92','#49399d','#7842ad','#b750b1','#ed83bc','#ffbddc'];
    const planet=['#211438','#301947','#462052','#64295f','#833162','#a54261','#cf5760','#ec765a','#ff9762','#ffb772','#ffd590','#ffe5ac','#fff4ce'];
    const rings=['#453063','#aa6693','#ffe8b3','#e5a377','#ffc585','#8d506a','#ffcb8d','#fff4bd','#da9288','#714374'];
    const mobile=w/h<3;
    const cx=w*(mobile?.795:.76),cy=h*.475,r=Math.min(h*.365,w*(mobile?.103:.111));
    const pixel=(x,y,c)=>{g.fillStyle=c;g.fillRect(x,y,1,1)};
    const palette=(colors,v)=>colors[Math.max(0,Math.min(colors.length-1,Math.floor(v)))];
    for(let y=0;y<h;y++)for(let x=0;x<w;x++){
      const n=noise(x/34,y/31)+noise(x/13,y/13)*.45+noise(x/4,y/4)*.23+random()*.12;
      const lane=(y/h+x/w*.97-1.13+(n-.87)*.38);
      const nebula=Math.exp(-lane*lane*15)*(3.1+n*2.35);
      const halo=Math.max(0,1.3-Math.hypot(x-cx,y-cy)/r);
      const light=n*.9+nebula*Math.min(1,(x/w)**2*3.1)+halo*7+random()*.7;
      pixel(x,y,palette(sky,light));
    }
    for(let i=0;i<w*h/96;i++){
      const x=Math.floor(random()*w),y=Math.floor(random()*h);
      pixel(x,y,['#515db0','#8381ca','#a7d8ff','#ffeeb7','#fff'][Math.floor(random()*5)]);
      if(random()<.034){
        for(let l=-2;l<=2;l++){
          const c=Math.abs(l)===2?'#888bc7':'#ffffff';
          pixel(x+l,y,c);pixel(x,y+l,c);
        }
      }
    }
    for(let y=0;y<h;y++)for(let x=Math.floor(cx-r*2.1);x<w;x++){
      const dx=(x-cx)/r,dy=(y-cy)/r,u=dx*.94-dy*.341,v=dx*.341+dy*.94;
      const d=u*u+v*v,t=Math.hypot(u,v*4.4);
      if(d<1){
        const z=Math.sqrt(1-d),light=-.55*u-.72*v+.41*z;
        const latitude=v+.16*z+.02*Math.sin(6*u+v*18);
        const bands=.75*Math.sin(latitude*19)+.47*Math.sin(latitude*47)+.32*Math.sin(latitude*87)+.27*noise(x/6,y/2);
        let shade=4.8+light*6.6+bands+random()*.82;
        if(v>.18*z+.06&&v<.23*z+.35)shade-=3;
        if(d>.935)shade+=light>0?3:1.75;
        pixel(x,y,palette(planet,shade));
      }
      if(t>1.17&&t<2.02&&(d>1||v>0)){
        const k=(t-1.17)/.85;
        if(k>.6&&k<.675||k>.89&&k<.94)continue;
        let color=rings[k<.08?0:k<.18?1:k<.26?3:k<.44?4:k<.51?2:k<.56?8:k<.6?5:k<.73?6:k<.82?7:k<.89?3:8];
        if(u>.3&&u<1.17&&v<0)color='#693762';
        pixel(x,y,color);
      }
    }
    for(let i=0;i<3;i++)for(let x=0;x<w;x++){
      const f=noise(x/19,i+31)*.68+noise(x/6,15+i)*.3+random()*.08;
      const height=h*(.12-i*.032+.085*Math.cos(x/w*6.28))*f;
      g.fillStyle=['#382472','#1e164c','#080922'][i];
      g.fillRect(x,h-Math.round(height),1,h);
    }
  }
  new ResizeObserver(zeichnen).observe(canvas);
})();
