// Synthetic official page and bridge; no real accounts or network access are used.
const fs=require('fs'),path=require('path'),assert=require('assert/strict');
const {chromium}=require(process.env.PLAYWRIGHT_MODULE_PATH||'playwright');
const source=fs.readFileSync(path.resolve(__dirname,'../android/assets/export-mobile.js'),'utf8');
const texts=require('../tools/localization/ja-ui.json').Texts;
const url='https://xzy.shengtiangames.com/gamerecords_2/dist/index.html';
(async()=>{const browser=await chromium.launch({headless:true,executablePath:process.env.PC_TEST_BROWSER});try{
for(const lang of ['zh','ja'])for(const automatic of [false,true])for(const width of [320,393,852]){
 const page=await browser.newPage({viewport:{width,height:640},isMobile:true}),errors=[];page.on('pageerror',e=>errors.push(e.message));
 await page.route('https://xzy.shengtiangames.com/**',route=>route.fulfill(route.request().url().includes('/season_list')?{contentType:'application/json',body:JSON.stringify({code:0,data:[{Code:15,Name:'S15',StartTime:1,EndTime:9007199254740991},{Code:14,Name:'S14',StartTime:1,EndTime:2}]})}:{contentType:'text/html',body:'<button id="site-action" style="position:fixed;right:30px;top:50px;width:200px;height:100px" onclick="window.siteClicks++">官网操作</button>'}));
 await page.addInitScript(({lang,automatic})=>{
  localStorage.setItem('token','SYNTHETIC_CREDENTIAL');localStorage.setItem('selected_role_id','100');localStorage.setItem('userInfo',JSON.stringify({role_id:'100',role_name:'测试账号'}));localStorage.setItem('i18nextLng','ja');localStorage.setItem('xzy_select_lang','en');window.siteClicks=0;window.states=[];window.stopped=[];window.finished=[];window.started=[];
  window.XzyExport={getLanguage:()=>lang,setExportPanel:(message,minimized,exists)=>states.push({message,minimized,exists}),startBackground:text=>{started.push(JSON.parse(text));return '{"Id":"00000000-0000-0000-0000-000000000001"}';},stopBackground:id=>stopped.push(id),receiveExport:()=>{throw Error('native handoff must not use browser download');},autoFinished:(...args)=>finished.push(args)};
  if(automatic)window.__xzyAutoRefresh={Uid:'100',GameCode:'XZYSteam',SeasonCode:15,RequestId:'synthetic-refresh'};
 },{lang,automatic});
 await page.goto(url);await page.evaluate(code=>{(0,eval)(code);},source);
 const box=page.locator('#xzy-season-export-progress'),begin=lang==='ja'?texts['开始导出']:'开始导出';
 if(!automatic){
  await page.waitForFunction(()=>!!document.querySelector('#xzy-season-export-progress select'));
  await box.locator('select').selectOption('14');await page.locator('#xzy-export-minimize').click();assert(await box.isHidden());
  await page.locator('#site-action').click();assert.equal(await page.evaluate(()=>siteClicks),1);
  await page.evaluate(()=>__xzyExportPanel.toggle());assert(await box.isVisible());assert.equal(await box.locator('select').inputValue(),'14');
  // Re-invoking the helper reuses the existing selection and never starts a second collection.
  await page.evaluate(code=>{(0,eval)(code);},source);assert.equal(await box.count(),1);await box.getByText(begin,{exact:true}).click();
 }
 await page.waitForFunction(()=>started.length===1&&states.at(-1)?.minimized);assert(await box.isHidden());
 assert.deepEqual(await page.evaluate(()=>finished),[]);const spec=await page.evaluate(()=>started[0]);assert.equal(spec.GameCode,'XZYSteam');assert.equal(spec.UiGameCode,'XZYJP');assert.equal(spec.Lang,'ja-jp');assert.equal(spec.SeasonCode,automatic?15:14);assert(!JSON.stringify(spec).includes('CREDENTIAL'));
 await page.locator('#site-action').click();const before=await page.evaluate(()=>siteClicks);
 // Native progress updates do not restore an overlay or intercept the official page.
 await page.evaluate(()=>__xzyExportPanel.background('正在获取详情 23 / 100',false));assert(await box.isHidden());await page.locator('#site-action').click();assert.equal(await page.evaluate(()=>siteClicks),before+1);
 await page.evaluate(()=>__xzyExportPanel.toggle());assert(await box.isVisible());assert((await box.innerText()).includes('23 / 100'));
 await box.getByText(lang==='ja'?texts['停止后台获取']:'停止后台获取',{exact:true}).click();assert.equal(await page.evaluate(()=>stopped.length),1);assert(await box.locator('button').last().isDisabled());
 await page.locator('#xzy-export-minimize').click();await page.evaluate(()=>__xzyExportPanel.background('获取未完成：模拟接口错误',true));assert(await box.isHidden(),'failure does not reopen the panel');await page.evaluate(()=>__xzyExportPanel.background('后台获取完成，已保存待导入记录',true));assert(await box.isHidden());
 await page.locator('#site-action').click();await page.evaluate(()=>__xzyExportPanel.show());await box.getByText(lang==='ja'?texts['关闭提示']:'关闭提示',{exact:true}).click();assert.equal(await box.count(),0);assert.equal(await page.evaluate(()=>states.at(-1).exists),false);assert.equal(await page.evaluate(()=>typeof __xzyExportPanel),'undefined');assert.deepEqual(errors,[]);await page.close();
}
// Older Android bridges keep the previous usable stop/close controls.
const page=await browser.newPage();await page.route('**/*',r=>r.fulfill(r.request().url().includes('season_list')?{contentType:'application/json',body:'{"code":0,"data":[{"Code":15,"Name":"S15","StartTime":1,"EndTime":9007199254740991}]}'}:{body:'<body>mock</body>'}));await page.goto(url);await page.evaluate(()=>{localStorage.setItem('token','SYNTHETIC');localStorage.setItem('selected_role_id','100');window.XzyExport={startBackground:()=>'{"Id":"mock"}',stopBackground:()=>{}};});await page.evaluate(code=>{(0,eval)(code);},source);await page.getByText('开始导出',{exact:true}).click();await page.waitForFunction(()=>document.querySelector('#xzy-season-export-progress')?.dataset.finished==='true');assert(await page.locator('#xzy-season-export-progress').isVisible());assert.equal(await page.locator('#xzy-export-minimize').count(),0);await page.close();
console.log('PASS export overlay: zh/ja, manual/auto, 320/393/852px, preserved season selection, no duplicate collection, automatic/minimized background progress, clickable official page, stop, completion, clean close and older-bridge fallback.');
}finally{await browser.close();}})().catch(e=>{console.error(e);process.exitCode=1});
