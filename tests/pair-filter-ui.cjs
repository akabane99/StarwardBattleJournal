// Actual Android UI regression with synthetic data; requires Playwright.
const fs=require('fs'),path=require('path'),assert=require('assert/strict'),root=path.resolve(__dirname,'../android/assets');
const C=require(path.join(root,'core.js')),{chromium}=require(process.env.PLAYWRIGHT_MODULE_PATH||'playwright');
const fixture=C.decode(fs.readFileSync(path.join(root,'demo.json'),'utf8'));
const base=fixture.Battles.find(b=>b.Mode===22);
for(let i=0;i<90;i++){const b=C.copy(base),r={Id:String(900+i),Name:i===0?'BLACK★ROCK SHOOTER':'测试角色'+i,Avatar:''};b.Id='demo-pair-filter-'+i;b.OriginalId=b.Id;b.EnemyRoles=[r];b.EnemyTeamRoles=[r,r];b.EnemyTeamPlayers.forEach(p=>p.Roles=[r]);fixture.Battles.push(b);}
C.validate(fixture);const second=C.copy(fixture);second.Uid='DEMO-ACCOUNT-SECOND';second.Battles=second.Battles.filter(b=>b.Id==='demo-pair-filter-89');
async function expected(page,mode){const filter=await page.evaluate(()=>({mine:document.querySelector('#myRole').value,enemy:document.querySelector('#enemyRole').value,min:Number(document.querySelector('#pairMin').value),source:document.querySelector('#season').value}));
 const s=filter.source==='@aggregate'?C.aggregate([fixture,second]):filter.source===C.key(second)?second:fixture;
 const all=C.sortStats(C.pairs(s,mode),'Games','desc').filter(r=>(!filter.mine||r.Mine.Id===filter.mine)&&(!filter.enemy||r.Enemy.Id===filter.enemy)&&r.Games>=filter.min);
 const cards=page.locator('#pairList .card');assert.equal(await cards.count(),Math.min(80,all.length));
 for(let i=0;i<Math.min(80,all.length);i++){const r=all[i],card=cards.nth(i);assert.equal(await card.locator('.rolePill b').first().textContent(),await page.evaluate(r=>I18n.role(r),r.Mine));assert.equal(await card.locator('.versus .rolePill b').textContent(),await page.evaluate(r=>I18n.role(r),r.Enemy));assert.equal(await card.locator('.stats b').textContent(),r.Rate);assert.equal((await card.locator('.stats span').textContent()).match(/\d+/g).join('/'),[r.Games,r.Wins,r.Losses].join('/'));}
 if(!all.length)assert(await page.locator('#pairList .empty').count());
 return all;
}
(async()=>{const browser=await chromium.launch({executablePath:process.env.PC_TEST_BROWSER,headless:true});try{for(const initial of ['zh','ja']){
 const page=await browser.newPage({viewport:{width:393,height:852},isMobile:true}),errors=[];page.on('pageerror',e=>errors.push(e.message));
 await page.addInitScript(({fixture,second,initial})=>{window.language=initial;window.Android={readDatabase:()=>JSON.stringify({Format:'XZY-BattleArchive',Version:1,Snapshots:[fixture,second]}),getLanguage:()=>language,setLanguage:v=>language=v,getFontScale:()=> '1',getColorTheme:()=> 'light',getBackgroundImage:()=> 'babel',getThemeTransparency:()=>30,getExportProgress:()=>'',readRankCache:()=> '{"Version":1,"Seasons":[],"Boards":[]}',backgroundStatus:()=> '[]',backgroundResults:()=> '[]',backgroundRunning:()=>false,readOfficialInbox:()=> '[]'};},{fixture,second,initial});
 await page.goto('file:///'+path.join(root,'index.html').replaceAll('\\','/'));await page.locator('nav [data-tab=pairs]').click();
 assert(await page.locator('#enemyRole').isVisible());assert.equal(await page.locator('#opponents #opponentRole').count(),0,'player menu unchanged');
 await expected(page,22);assert(await page.locator('#morePairs').isVisible());await page.locator('#morePairs').click();assert((await page.locator('#pairList .card').count())>80);
 await page.locator('#enemyRole').selectOption('900');assert.equal((await expected(page,22)).length,1);assert(await page.locator('#morePairs').isHidden());
 for(const [width,scale] of [[384,.5],[360,1],[320,1.5]]){
  await page.setViewportSize({width,height:852});
  const layout=await page.locator('#pairList .card').evaluate((card,scale)=>{
   document.documentElement.style.setProperty('--font-scale',scale);
   const [mine,enemy]=Array.from(card.querySelectorAll('.avatarWrap'),el=>el.getBoundingClientRect());
   const rate=card.querySelector('.stats b').getBoundingClientRect();
   return {aligned:Math.abs(mine.y-enemy.y)<1 && mine.right<enemy.left,
    fits:card.scrollWidth<=card.clientWidth,inline:rate.top<enemy.bottom && rate.left>enemy.right};
  },scale);
  assert(layout.aligned && layout.fits,'Both portraits share a row without horizontal scrolling');
  if(scale===.5)assert(layout.inline,'Compact mode keeps the rate alongside the portraits');
 }
 await page.evaluate(()=>document.documentElement.style.setProperty('--font-scale','1'));
 await page.setViewportSize({width:393,height:852});
 const own=await page.locator('#myRole option').evaluateAll(os=>os.find(o=>o.value)?.value);
 await page.locator('#myRole').selectOption(own);await expected(page,22);await page.locator('#pairMin').fill('2');await page.locator('#pairMin').dispatchEvent('change');assert.equal((await expected(page,22)).length,0);
 await page.locator('#pairMin').fill('1');await page.locator('#pairMin').dispatchEvent('change');await page.locator('#myRole').selectOption('');
 await page.locator('nav [data-tab=data]').click();await page.locator('#language').selectOption(initial==='zh'?'ja':'zh');await page.locator('nav [data-tab=pairs]').click();assert.equal(await page.locator('#enemyRole').inputValue(),'900');await expected(page,22);
 for(const mode of [12,11,21,0]){await page.locator('#modeButtons [data-mode="'+mode+'"]').click();await expected(page,mode);const ids=await page.locator('#enemyRole option').evaluateAll(os=>os.map(o=>o.value).filter(Boolean));const valid=[...new Set(C.rows(fixture,mode).filter(b=>b.DetailStatus==='ok').flatMap(b=>b.EnemyRoles.map(r=>r.Id)))];assert.deepEqual(ids.slice().sort(),valid.sort());if(ids.length){await page.locator('#enemyRole').selectOption(ids[0]);await expected(page,mode);}await page.locator('#enemyRole').selectOption('');await expected(page,mode);}
 await page.locator('#modeButtons [data-mode="22"]').click();await page.locator('#enemyRole').selectOption('900');await page.locator('#season').selectOption(C.key(second));assert.equal(await page.locator('#enemyRole').inputValue(),'','unavailable character clears on account change');await expected(page,22);
 await page.locator('#season').selectOption('@aggregate');
 assert.equal(await page.locator('#aggregateItems input:checked').count(),1,'only the active account is selected by default');
 await page.locator('#aggregateAll').click();await page.locator('#enemyRole').selectOption('989');const aggregated=await expected(page,22);assert(aggregated.some(r=>r.Games===2),'aggregate preserves both account perspectives');
 assert.deepEqual(errors,[]);await page.close();console.log('PASS Android '+initial+': opponent character selector, combined own/minimum filters, counts/rates, pagination reset, all four modes, account/aggregate scope, Japanese switching and unchanged player menu.');
}}finally{await browser.close();}})().catch(e=>{console.error(e);process.exitCode=1;});
