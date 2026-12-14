// Verify actual viewport positions and hit testing, without Playwright scrolling the close button.
const fs=require('fs'),path=require('path'),assert=require('assert/strict');
const {chromium}=require(process.env.PLAYWRIGHT_MODULE_PATH||'playwright'),root=path.resolve(__dirname,'../android/assets'),C=require(path.join(root,'core.js'));
const fixture=C.decode(fs.readFileSync(path.join(root,'demo.json'),'utf8'));
for(const mode of [22,12]){const b=fixture.Battles.find(b=>b.Mode===mode);fixture.Battles.push(...Array.from({length:45},(_,i)=>({...C.copy(b),Id:'demo-toggle-'+mode+'-'+i,OriginalId:'demo-toggle-'+mode+'-'+i,Start:b.Start-i})));}C.validate(fixture);
const evidence=path.resolve(__dirname,'../.build/record-toggle-'+Date.now());fs.mkdirSync(evidence,{recursive:true});
const frame=page=>page.evaluate(()=>new Promise(resolve=>requestAnimationFrame(()=>requestAnimationFrame(resolve))));
async function position(button){return button.evaluate(b=>{const r=b.getBoundingClientRect(),top=document.getElementById('topControls').getBoundingClientRect().bottom,bottom=document.querySelector('nav').getBoundingClientRect().top,e=document.elementFromPoint(r.x+r.width/2,r.y+r.height/2);return {top:r.top,bottom:r.bottom,limitTop:top,limitBottom:bottom,hit:!!e&&(e===b||b.contains(e)),scroll:scrollY};});}
(async()=>{const browser=await chromium.launch({executablePath:process.env.PC_TEST_BROWSER,headless:true});try{
 for(const lang of ['zh','ja'])for(const theme of ['light','dark']){
  const page=await browser.newPage({viewport:{width:393,height:852},isMobile:true}),errors=[];page.on('pageerror',e=>errors.push(e.message));
  await page.addInitScript(({fixture,lang,theme})=>{window.lang=lang;window.Android={readDatabase:()=>JSON.stringify({Format:'XZY-BattleArchive',Version:1,Snapshots:[fixture]}),getLanguage:()=>window.lang,setLanguage:v=>window.lang=v,getFontScale:()=> '1',getColorTheme:()=>theme,getBackgroundImage:()=> 'babel',getThemeTransparency:()=>30,getExportProgress:()=>'',readRankCache:()=> '{"Version":1,"Seasons":[],"Boards":[]}',backgroundStatus:()=> '[]',backgroundResults:()=> '[]',backgroundRunning:()=>false,readOfficialInbox:()=> '[]'};},{fixture,lang,theme});
  await page.goto('file:///'+path.join(root,'index.html').replaceAll('\\','/'));await page.locator('nav [data-tab=records]').click();await frame(page);
  assert.equal(await page.locator('.battleRecord .settlement').count(),0,'closed rows do not pre-render settlement boards');
  for(const mode of [22,12]){await page.locator('[data-mode="'+mode+'"]').click();
   for(const width of [320,393,852])for(const [i,scale] of ['0.5','0.6','0.75','0.9','1','1.25','1.5'].entries()){
    await page.setViewportSize({width,height:i%2?480:852});await page.evaluate(s=>setFontScale(s),scale);await frame(page);
    const index=[0,12,39][i%3],article=page.locator('.battleRecord').nth(index),button=article.locator('[data-record-detail]');
    assert(await button.evaluate(b=>b.parentElement.classList.contains('recordOutcome')),'button belongs to score column');
    assert(await button.evaluate(b=>b.getBoundingClientRect().top>=b.parentElement.querySelector('.recordDelta').getBoundingClientRect().bottom-1),'button is below score');
    await button.evaluate(b=>{const top=document.getElementById('topControls').getBoundingClientRect().bottom+10,bottom=document.querySelector('nav').getBoundingClientRect().top-10,r=b.getBoundingClientRect();window.scrollBy({top:r.top-(top+bottom-r.height)/2,behavior:'instant'});});await frame(page);
    const before=await position(button);assert(before.hit,'open control is directly clickable');await button.click();await frame(page);
    assert.equal(await article.locator('.settlement').count(),1,'reopen must not duplicate details');
    assert.equal(await article.locator('[data-picture-action]').count(),2,'share and save available on first open');
    const opened=await position(button);assert.equal(await button.getAttribute('aria-expanded'),'true');assert(await article.locator('details').evaluate(e=>e.open));assert(opened.hit&&opened.top>=opened.limitTop-1&&opened.bottom<=opened.limitBottom+1,'expanded close control remains outside fixed menus');assert(Math.abs(opened.top-before.top)<=1,'opening must not move the button to put the board at the top');assert(Math.abs(opened.scroll-before.scroll)<=1,'opening preserves page scroll position');assert.equal(await article.locator('summary:visible').count(),0,'only one visible detail control');
    // Use physical viewport coordinates: a locator click would hide an offscreen regression.
    const center=await button.evaluate(b=>{const r=b.getBoundingClientRect();return{x:r.x+r.width/2,y:r.y+r.height/2};});await page.mouse.click(center.x,center.y);await frame(page);assert.equal(await button.getAttribute('aria-expanded'),'false');assert.equal(await article.locator('details').evaluate(e=>e.open),false);assert((await position(button)).hit,'close does not strand the action outside the viewport');
   }
  }
  await page.setViewportSize({width:393,height:852});await page.evaluate(()=>setFontScale('1'));const article=page.locator('.battleRecord').first(),button=article.locator('[data-record-detail]');await button.click();await frame(page);await page.evaluate(()=>renderRecords());assert.equal(await button.getAttribute('aria-expanded'),'true','rerender keeps action state');assert(await article.locator('details').evaluate(e=>e.open));
  await page.locator('nav [data-tab=data]').click();await page.locator('#language').selectOption(lang==='zh'?'ja':'zh');await page.locator('nav [data-tab=records]').click();assert.equal(await button.getAttribute('aria-label'),lang==='zh'?'詳細を閉じる':'收起详情');assert.equal(await button.getAttribute('aria-expanded'),'true');
  await button.evaluate(b=>{window.scrollBy({top:b.getBoundingClientRect().top-document.getElementById('topControls').getBoundingClientRect().bottom-120,behavior:'instant'});});await frame(page);await page.screenshot({path:path.join(evidence,'record-toggle-'+lang+'-'+theme+'.png')});assert.deepEqual(errors,[]);await page.close();
  console.log('PASS '+lang+'/'+theme+': under-score button, unchanged open scroll/position, direct-coordinate close, fixed-menu hit testing, first/middle/last cards, 1v1/2v2, portrait/landscape, seven font sizes, restored open state and translated close label.');
 }
}finally{await browser.close();}console.log('Evidence: '+evidence);})().catch(e=>{console.error(e);process.exitCode=1});
