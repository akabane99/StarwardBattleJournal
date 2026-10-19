// Optional full browser test: requires Playwright; PC_TEST_BROWSER selects an installed browser.
const fs=require('fs'),path=require('path'),assert=require('assert/strict');
const {chromium}=require(process.env.PLAYWRIGHT_MODULE_PATH||'playwright');
const root=path.resolve(__dirname,'..'),origin='https://xzy.shengtiangames.com',pageUrl=origin+'/gamerecords_2/dist/index.html',apiPath='/mini-game/xzy/battle-record/',core=require(root+'/android/assets/core.js');
const scratch=path.join(root,'.build','pc-catalog-'+Date.now());fs.mkdirSync(scratch,{recursive:true});
const uid='TEST-PC',now=Math.floor(Date.now()/1000),start=now-10000;
function player(id,mode){return {UserInfo:{Id:id,Name:id,ScoreBefore:8000,ScoreAfter:8020},BattleInfo:{RoleId:1,Name:'小玲',ExportDamage:10,Debarrass:1,BeatCnt:2,BeatedCnt:1,BeatFreidnCnt:0,BeatAwakeCnt:1},RoleDamageList:[{RoleId:1,Name:'小玲'}],ExportInfo:{DamageCnt:10,AliveCnt:1,BeatAwakeAneryCnt:1}};}
function detail(mode){return mode<20?{BattleType:mode,WinnerDetail:player(uid,mode),LoserDetail:player('TEST-OPPONENT',mode)}:{BattleType:mode,WinnerDetails:[player(uid,mode),player('TEST-MATE',mode)],LoserDetails:[player('TEST-ENEMY-A',mode),player('TEST-ENEMY-B',mode)]};}
async function scenario(browser,{label,manual=false,legacy=false,catalog401=false,detail401=false,list401=false,bookmark}){
 const context=await browser.newContext({acceptDownloads:true}),calls=[];let failure;
 await context.addCookies([{name:'synthetic_session',value:'PC_SESSION',domain:'xzy.shengtiangames.com',path:apiPath,httpOnly:true,secure:true,sameSite:'Lax'}]);
 await context.route(origin+'/**',async route=>{try{
  const url=new URL(route.request().url());if(!url.pathname.startsWith(apiPath))return await route.fulfill({contentType:'text/html',body:'<!doctype html><meta charset="utf-8"><body></body>'});
  const endpoint=url.pathname.slice(apiPath.length),headers=route.request().headers();calls.push(endpoint);assert.equal(headers.token,'PC_SYNTHETIC_TOKEN');assert.equal(headers['game-code'],'XZY');assert.equal(headers.lang,'zh-cn');assert(headers.cookie.includes('synthetic_session=PC_SESSION'));
  let code=0,data;
  if(endpoint==='season_list')data=[{Code:15,Name:'S15',StartTime:start,EndTime:now+10000}];
  else if(endpoint==='battle_list'){assert.equal(url.searchParams.get('role_id'),uid);if(list401)code=401;const mode=Number(url.searchParams.get('match_type'));data=!list401&&Number(url.searchParams.get('page'))===1&&Number(url.searchParams.get('time_end'))>now-100?[{BattleId:'17916127370000000'+mode,BattleType:mode,StartTime:now-100,BattleResult:true,TotalDamage:10,BeatHeroNum:2,DeathHeroNum:1,IsMvp:false}]:[];}
  else if(endpoint==='battle_seasonsummary')data={T1:{TotalCnt:1},T2:{TotalCnt:1}};
  else if(endpoint==='roles'||(endpoint==='role_list'&&catalog401)){code=401;data='';}
  else if(endpoint==='role_list')data=[{id:1,name:'小玲'}];
  else if(endpoint.startsWith('battle_detail')){if(detail401)code=401;else {const id=url.searchParams.get('id');assert.equal(id.length,19);data=detail(Number(id.slice(-2)));}}
  else throw Error('unexpected endpoint '+endpoint);
  await route.fulfill({contentType:'application/json',body:JSON.stringify({code,msg:code?'not login':'success',data:data??''})});
 }catch(e){failure=e;await route.abort();}});
 const page=await context.newPage();await page.goto(pageUrl);await page.evaluate(({uid,manual})=>{localStorage.setItem('token','PC_SYNTHETIC_TOKEN');localStorage.setItem('selected_role_id',uid);localStorage.setItem('userInfo',JSON.stringify({role_id:uid,role_name:uid}));localStorage.setItem('i18nextLng','zh-CN');localStorage.setItem('xzy_select_lang','zh-CN');if(!manual){window.__xzyAutoRefresh={Uid:uid,Name:uid,GameCode:'XZY',SeasonCode:15,SeasonName:'S15',FetchStrategy:'full'};window.XzyExport={knownRecords:()=>JSON.stringify({Enabled:true,Records:[]}),receiveExport:text=>{window.received=text;return '';},autoFinished:(Ok,Message,Auth)=>{window.result={Ok,Message,Auth};}};}},{uid,manual});
 let script=fs.readFileSync(path.join(root,'tools/official',manual?'官网导出助手.js':'自动刷新战绩.js'),'utf8');if(legacy)script=script.replace("raw.Roles=await call('role_list')","raw.Roles=await call('roles')");
 const download=manual&&bookmark!=='legacy'?page.waitForEvent('download',{timeout:30000}):null;
 if(bookmark){
  const errors=[];page.on('pageerror',e=>errors.push(e.message));
  const url=bookmark==='legacy'?'javascript:void(async()=>{'+script+'})();':JSON.parse(fs.readFileSync(process.env.PC_TEST_BOOKMARK_URLS,'utf8'))[bookmark];
  await page.evaluate(url=>{const a=document.createElement('a');a.id='bookmark-fixture';a.href=url;a.textContent='Execute saved bookmark';document.body.append(a);},url);
  // A real user click on the exact stored javascript: URL exercises browser URL
  // normalization; injecting the source as a script tag cannot catch this bug.
  await page.locator('#bookmark-fixture').click();
  if(bookmark==='legacy'){await page.waitForTimeout(250);assert.equal(await page.locator('#xzy-season-export-progress').count(),0);assert(errors.some(e=>e.includes('Unexpected end of input')));assert.equal(calls.length,0);console.log('PASS legacy bookmark reproduces newline/comment truncation.');await context.close();return;}
 }
 else await page.addScriptTag({content:script});
 if(manual){await page.getByRole('button',{name:/^(开始导出|取得開始)$/}).click();const d=await download;const saved=path.join(scratch,label+'.json');await d.saveAs(saved);await page.evaluate(text=>window.received=text,fs.readFileSync(saved,'utf8'));}
 else await page.waitForFunction(()=>window.result,{timeout:30000});
 if(failure)throw failure;const state=await page.evaluate(()=>({result:window.result,received:window.received,failedToken:window.__xzyAutoFailedToken}));
 if(detail401||list401){assert.equal(state.result.Ok,false);assert.equal(state.result.Auth,true);assert.equal(state.failedToken,'PC_SYNTHETIC_TOKEN');if(list401)assert(!calls.some(c=>c.startsWith('battle_detail')));}
 else {if(!manual)assert.equal(state.result.Ok,true);const raw=JSON.parse(state.received);assert.equal(raw.Matches.length,4);assert(raw.Matches.every(m=>m.Detail));assert.equal(calls.filter(c=>c.startsWith('battle_detail')).length,4);const decoded=core.decode(state.received);assert(decoded.Battles.every(b=>b.DetailStatus==='ok'));assert.equal(decoded.Battles.length,4);assert.equal(state.failedToken,undefined);if(catalog401||legacy)assert(raw.Warnings.some(w=>w.includes('角色目录')));else assert.equal(raw.Roles[0].name,'小玲');}
 assert.equal(calls.includes('roles'),legacy);console.log('PASS '+label+': '+calls.filter(c=>c.startsWith('battle_detail')).length+' detail requests; actual full desktop script, browser session, four modes and long IDs.');await context.close();
}
(async()=>{const browser=await chromium.launch({executablePath:process.env.PC_TEST_BROWSER,headless:true});try{const scenarios=process.argv[2]==='bookmarks'?[{label:'legacy-bookmark',manual:true,bookmark:'legacy'},{label:'encoded-bookmark-zh',manual:true,bookmark:'zh'},{label:'encoded-bookmark-ja',manual:true,bookmark:'ja'}]:[{label:'old-pc-auto-roles401',legacy:true},{label:'new-pc-auto'},{label:'new-pc-auto-catalog401',catalog401:true},{label:'new-pc-detail401',detail401:true},{label:'new-pc-list401',list401:true},{label:'new-pc-manual',manual:true}];for(const options of scenarios)if(!process.argv[2]||process.argv[2]==='bookmarks'||options.label===process.argv[2])await scenario(browser,options);}finally{await browser.close();}})().catch(e=>{console.error(e);process.exitCode=1});
