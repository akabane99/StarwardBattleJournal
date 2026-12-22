const fs=require('fs'),path=require('path'),assert=require('assert/strict');
const {chromium}=require(process.env.PLAYWRIGHT_MODULE_PATH||'playwright');
const root=path.resolve(__dirname,'../android/assets'),C=require(path.join(root,'core.js'));
const demo=C.decode(fs.readFileSync(path.join(root,'demo.json'),'utf8'));
const out=process.argv[2];
(async()=>{
 const browser=await chromium.launch({executablePath:process.env.PC_TEST_BROWSER,headless:true});
 try{
 const p=await browser.newPage({viewport:{width:393,height:852},isMobile:true,deviceScaleFactor:1.4}),errors=[];
 p.on('pageerror',e=>errors.push(e.message));
 await p.addInitScript(demo=>{
  window.la=sessionStorage.language||'zh';window.opened=[];window.calls=0;
  window.Android={readDatabase:()=>JSON.stringify({Format:'XZY-BattleArchive',Version:1,Snapshots:[demo]}),
   getLanguage:()=>la,setLanguage:v=>{sessionStorage.language=la=v;},getFontScale:()=> '1',getColorTheme:()=> 'light',
   getBackgroundImage:()=> 'babel',getThemeTransparency:()=>30,getExportProgress:()=>'',
   readRankCache:()=> '{"Version":1,"Seasons":[],"Boards":[]}',backgroundStatus:()=> '[]',backgroundResults:()=> '[]',
   backgroundRunning:()=>false,readOfficialInbox:()=> '[]',currentVersion:()=> '1.53.1',
   getStartupUpdate:()=>sessionStorage.startup!=="false",setStartupUpdate:value=>{sessionStorage.startup=String(value);},
   checkRelease:()=>calls++,openRelease:v=>opened.push(v)};
 },demo);
 await p.goto(require('url').pathToFileURL(path.join(root,'index.html')).href);
 const dl=p.locator('#downloadUpdate'),check=p.locator('#checkUpdate'),startup=p.locator('#startupUpdate');
 const notice=p.locator('#updateNotice'),settings=p.locator('nav [data-tab=data]');
 const finish=data=>p.evaluate(x=>JournalUpdate.finish(x),data);
 const newer={state:'newer',number:'1.54.0',date:'',size:5000000,notes:'测试版本 · ダウンロードの確認'};
 assert.equal(await p.evaluate(()=>calls),1);
 assert(await check.isDisabled());
 await finish(newer);
 assert(await notice.isVisible());
 assert.match(await notice.innerText(),/1\.54\.0/);
 assert.deepEqual(await p.evaluate(()=>opened),[]);
 if(out)await p.screenshot({path:path.join(out,'Android-startup.png')});
 await p.locator('#viewUpdate').click();
 assert(await notice.isHidden());assert(await dl.isVisible());assert(await startup.isChecked());
 assert.deepEqual(await p.evaluate(()=>opened),[]);
 assert.equal(await p.evaluate(()=>calls),1);
 if(out)await p.screenshot({path:path.join(out,'Android-settings.png')});
 await p.reload();
 await finish(newer);await p.locator('#laterUpdate').click();
 assert(await notice.isHidden());assert(await p.locator('#overview').isVisible());
 await settings.click();assert(await dl.isVisible());
 for(const state of ['missing','error','limited','same','older']){
  await p.reload();await finish({state});
  assert(await notice.isHidden());assert(await check.isEnabled());
 }
 await p.reload();await settings.click();await startup.uncheck();await finish(newer);
 assert(await notice.isHidden());assert(await dl.isHidden());
 await p.reload();await settings.click();
 assert.equal(await p.evaluate(()=>calls),0);
 assert(!(await startup.isChecked()));
 await check.click();assert(await check.isDisabled());
 assert.equal(await p.evaluate(()=>calls),1);
 for(const state of ['missing','error','limited','same','older']){
  await finish({state});assert(await dl.isHidden());assert(await check.isEnabled());
 }
 await p.locator('#releasePage').click();
 if(out&&fs.existsSync(path.join(out,'public-releases.json'))){
  const release=JSON.parse(fs.readFileSync(path.join(out,'public-releases.json'),'utf8'))[0];
  const apk=release.assets.find(a=>a.name.endsWith('.apk'));
  await finish({state:'older',number:apk.name.match(/-v([\d.]+)\.apk/)[1],size:apk.size,date:release.published_at.slice(0,10),notes:release.body});
  await p.screenshot({path:path.join(out,'Android.png')});
 }
 await finish({state:'newer',number:'1.54.0',date:'',size:5000000,notes:'<script>bad()</script>\n测试版本 · ダウンロードの確認'});
 assert(await dl.isVisible());
 if(out)await p.screenshot({path:path.join(out,'Android-new-example.png')});
 await dl.click();
 assert.deepEqual(await p.evaluate(()=>opened),[false,true]);
 await p.locator('#releaseNotes summary').click();
 assert.equal(await p.locator('#releaseNotes script').count(),0);
 await p.locator('#language').selectOption('ja');
 assert.equal(await check.innerText(),'更新を確認');
 assert.equal(await p.locator('#startupLabel').innerText(),'起動時に更新を確認');
 assert.equal(await p.evaluate(()=>calls),1);
 await p.setViewportSize({width:320,height:720});
 assert(await p.evaluate(()=>document.body.scrollWidth<=innerWidth));
 await startup.check();
 await p.reload();await finish(newer);
 assert(await notice.isVisible());
 assert.equal(await p.locator('#viewUpdate').innerText(),'詳細を見る');
 assert.equal(await p.evaluate(()=>calls),1);
 assert(await p.evaluate(()=>document.body.scrollWidth<=innerWidth));
 assert.deepEqual(errors,[]);
 console.log('PASS Android startup check, opt-out, dismissal, update UI, release states, browser handoff, Japanese and text escaping');
 }finally{await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
