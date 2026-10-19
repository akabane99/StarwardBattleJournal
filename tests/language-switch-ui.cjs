// Actual Android UI regression; optional Playwright and an installed browser.
const fs=require('fs'),path=require('path'),assert=require('assert/strict');
const root=path.resolve(__dirname,'../android/assets'),C=require(path.join(root,'core.js'));
const demo=C.decode(fs.readFileSync(path.join(root,'demo.json'),'utf8'));
const {chromium}=require(process.env.PLAYWRIGHT_MODULE_PATH||'playwright');
const texts=JSON.parse(fs.readFileSync(path.resolve(__dirname,'../tools/localization/ja-ui.json'),'utf8')).Texts;
const menus=['赛季概览','逐场记录','队伍组合','队友战绩','对手战绩','对手角色','排行榜','设置'];
(async()=>{const browser=await chromium.launch({executablePath:process.env.PC_TEST_BROWSER,headless:true});try{
for(const initial of ['zh','ja']){
 const page=await browser.newPage({viewport:{width:393,height:852},isMobile:true}),errors=[];let navigations=0;
 page.on('pageerror',e=>errors.push(e.message));page.on('framenavigated',f=>{if(f===page.mainFrame())navigations++;});
 await page.addInitScript(({demo,initial})=>{
  window.languagePreference=initial;window.languageWrites=[];window.documentMarker=Math.random();window.tasks=[];
  window.Android={readDatabase:()=>JSON.stringify({Format:'XZY-BattleArchive',Version:1,Snapshots:[demo]}),getLanguage:()=>languagePreference,setLanguage:v=>{languagePreference=v;languageWrites.push(v);},getFontScale:()=> '1',getColorTheme:()=> 'light',getBackgroundImage:()=> 'babel',getThemeTransparency:()=>30,getExportProgress:()=>'',readRankCache:()=> '{"Version":1,"Seasons":[],"Boards":[]}',backgroundStatus:()=>JSON.stringify(tasks),backgroundResults:()=> '[]',backgroundRunning:()=>tasks.some(t=>t.State==='running'),readOfficialInbox:()=> '[]'};
 },{demo,initial});
 await page.goto('file:///'+path.join(root,'index.html').replaceAll('\\','/'));
 await page.waitForFunction(()=>document.querySelector('#language').value===I18n.language());
 await page.locator('nav [data-tab=records]').click();
 const mine=await page.locator('#recordMine option').evaluateAll(os=>os.find(o=>o.value)?.value||'');
 if(mine)await page.locator('#recordMine').selectOption(mine);
 await page.locator('#sortBy').selectOption('WinRate');await page.locator('#sortDir').selectOption('asc');
 await page.locator('nav [data-tab=data]').click();
 await page.evaluate(()=>{tasks=[{Id:'language-task',Uid:'OTHER_PRIVATE_UID',GameCode:'XZY',SeasonCode:15,SeasonName:'S15',Name:'设置',State:'running',Message:'正在后台获取…',UpdatedAtMillis:Date.now()}];return BackgroundSync.poll();});
 const before=await page.evaluate(()=>({marker:documentMarker,season:document.querySelector('#season').value,mode:document.querySelector('#modeButtons .active').dataset.mode,filter:document.querySelector('#recordMine').value,background:document.querySelector('#backgroundChoice').value}));
 for(const lang of [initial==='zh'?'ja':'zh',initial,initial==='zh'?'ja':'zh',initial]){
  await page.locator('#language').selectOption(lang);
  await page.waitForFunction(l=>I18n.language()===l,lang);
  await page.evaluate(()=>new Promise(r=>requestAnimationFrame(()=>requestAnimationFrame(r))));
  assert.equal(navigations,1,'language change must not reload the WebView');
  const expected=s=>lang==='ja'?texts[s]:s;
  assert.deepEqual(await page.locator('nav button[data-tab]').allTextContents(),menus.map(expected));
  assert.equal(await page.locator('#topControls').getAttribute('aria-label'),expected('统计筛选'));
  assert.equal(await page.locator('nav').getAttribute('aria-label'),expected('分析菜单'));
  assert.equal(await page.locator('#sortBy option[value=Games]').textContent(),expected('按场次'));
  assert.equal(await page.locator('#sortDir option[value=desc]').textContent(),expected('从高到低'));
  const modeText=await page.locator('#modeButtons .active').innerText();
  assert(modeText.startsWith(expected(C.label(Number(before.mode)))));
  assert((await page.locator('#topControls').innerText()).includes(expected('账号 / 赛季 / 跨账号汇总')));
  assert.equal(await page.locator('#backgroundChoice option[value=none]').textContent(),expected('无背景'));
  assert.equal(await page.locator('#backgroundPreview').getAttribute('alt'),expected('背景预览'));
  assert.equal(await page.locator('#operationText').textContent(),'设置 · '+expected('正在后台获取…'));
  assert.equal(await page.locator('#syncJobs b').textContent(),'设置 · S15','nickname must not be translated');
  assert.equal(await page.locator('#syncJobs button').textContent(),expected('停止获取'));
  assert.equal(await page.locator('#sortBy').inputValue(),'WinRate');assert.equal(await page.locator('#sortDir').inputValue(),'asc');
  assert.equal(await page.locator('nav .active').getAttribute('data-tab'),'data');
  assert.deepEqual(await page.evaluate(()=>({marker:documentMarker,season:document.querySelector('#season').value,mode:document.querySelector('#modeButtons .active').dataset.mode,filter:document.querySelector('#recordMine').value,background:document.querySelector('#backgroundChoice').value})),before);
  const sizes=await page.evaluate(()=>({top:document.querySelector('#topControls').getBoundingClientRect().height,nav:document.querySelector('nav').getBoundingClientRect().height,topSpace:parseFloat(document.documentElement.style.getPropertyValue('--top-controls-height')),navSpace:parseFloat(document.documentElement.style.getPropertyValue('--bottom-nav-height'))}));
  assert(Math.abs(sizes.top-sizes.topSpace)<1&&Math.abs(sizes.nav-sizes.navSpace)<1,'fixed menu space follows translated text');
  await page.locator('nav [data-tab=records]').click();
  assert.equal(await page.locator('#recordMine').inputValue(),mine);
  const chosen=C.rows(demo,Number(before.mode)).flatMap(b=>b.MyRoles).find(r=>r.Id===mine);
  if(chosen)assert.equal(await page.locator('#recordMine option:checked').textContent(),await page.evaluate(r=>I18n.role(r),chosen));
  await page.locator('nav [data-tab=data]').click();
 }
 // Repeated observer applications and new text must also use the selected language.
 await page.evaluate(()=>{nativeStatus('已加载本机缓存。可继续导入合并或获取官网战绩。');I18n.apply();I18n.apply();});
 assert.equal(await page.locator('#status').textContent(),initial==='ja'?texts['已加载本机缓存。可继续导入合并或获取官网战绩。']:'已加载本机缓存。可继续导入合并或获取官网战绩。');
 await page.evaluate(()=>{tasks[0].State='done';tasks[0].Message='后台获取完成，已保存待导入记录';return BackgroundSync.poll();});
 for(const lang of [initial==='zh'?'ja':'zh',initial]){await page.locator('#language').selectOption(lang);const message=lang==='ja'?texts['后台获取完成，已保存待导入记录']:'后台获取完成，已保存待导入记录';assert.equal(await page.locator('#operationText').textContent(),'设置 · '+message);}
 // A blocked operation must leave every menu and the persisted language unchanged.
 await page.evaluate(()=>{ExportFiles.busy=true;});await page.locator('#language').selectOption(initial==='ja'?'zh':'ja');
 assert.equal(await page.locator('#language').inputValue(),initial);assert.equal(await page.evaluate(()=>languagePreference),initial);
 assert.deepEqual(errors,[]);await page.close();
 console.log('PASS initial '+initial+': four live language switches, fixed menus/labels, no reload, retained scope/filter/sort/background, roles, spacing and operation guard.');
}
}finally{await browser.close();}})().catch(e=>{console.error(e);process.exitCode=1;});
