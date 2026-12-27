const {chromium}=require('playwright-core');
const fs=require('node:fs'),http=require('node:http'),path=require('node:path');
const assert=require('node:assert/strict');
const root=path.resolve(__dirname,'../docs');
const server=http.createServer((req,res)=>{
  const name=req.url.replace(/^\/sg-kosmos\//,'')||'index.html';
  const file=path.resolve(root,name);
  if(!file.startsWith(root+path.sep)||!fs.existsSync(file)||!fs.statSync(file).isFile())return res.writeHead(404).end();
  res.setHeader('content-type',({'.html':'text/html; charset=utf-8','.css':'text/css','.js':'text/javascript','.png':'image/png','.json':'application/json','.svg':'image/svg+xml'})[path.extname(file)]);
  fs.createReadStream(file).pipe(res);
});
(async()=>{
  await new Promise(resolve=>server.listen(0,'127.0.0.1',resolve));
  const browser=await chromium.launch({executablePath:process.env.CHROME||'C:/Program Files/Google/Chrome/Application/chrome.exe',headless:true});
  try{
    const url=process.argv[2]||'http://127.0.0.1:'+server.address().port+'/sg-kosmos/';
    const page=await browser.newPage();
    page.setDefaultTimeout(7500);
    const errors=[];
    page.on('pageerror',e=>errors.push(e.message));
    page.on('response',r=>{if(r.status()>=400)errors.push(r.url())});
    await page.goto(url);
    await page.waitForSelector('small:has-text("MB")');
    const data=JSON.parse(fs.readFileSync(path.join(root,'version.json')));
    for(const attr of ['Msi','Portable'])assert.equal(await page.getAttribute('[data-file="'+attr+'"]','href'),data.Programm[attr].Url);
    for(const [width,height,file] of [[1280,820,'Web'],[390,844,'Mobil'],[320,600],[768,800],[1024,700]]){
      await page.setViewportSize({width,height});
      await page.evaluate(()=>new Promise(res=>requestAnimationFrame(()=>requestAnimationFrame(()=>res()))));
      if(file)await page.screenshot({path:'Release/'+file+'.png',fullPage:true});
      const fits=async()=>assert(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),'Überbreite bei '+width+' '+page.url());
      await fits();
      for(const tab of ['vorschau','anleitung','versionen','hilfe','feedback','uebersicht']){
        await page.click('nav a[href="#'+tab+'"]');
        await page.waitForSelector('#'+tab+':visible');
        await fits();
        if(tab==='vorschau'){
          await page.click('figure a');
          await page.waitForSelector('dialog[open]');
          await page.keyboard.press('Escape');
        }
      }
      await page.click('#start');
      await page.waitForSelector('#startmenu:visible');
      await page.keyboard.press('Escape');
      assert(await page.isHidden('#startmenu'));
      if(width>715){await page.click('#size');await fits();await page.click('#size')}
      console.log(width+' px OK');
    }
    assert.deepEqual(errors,[]);
  }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1}).finally(()=>server.close());
