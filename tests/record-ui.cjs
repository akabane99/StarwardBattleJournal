// Optional actual-browser integration test with synthetic match data.
const fs=require('fs'),path=require('path'),assert=require('assert/strict');
const {chromium}=require(process.env.PLAYWRIGHT_MODULE_PATH||'playwright'),root=path.resolve(__dirname,'../android/assets'),C=require(path.join(root,'core.js'));
const original=C.decode(fs.readFileSync(path.join(root,'demo.json'),'utf8')),scratch=path.resolve(__dirname,'../.build/records-'+Date.now());fs.mkdirSync(scratch,{recursive:true});
const fixture=C.copy(original),ranked=original.Battles.filter(b=>b.Mode===22);
fixture.Battles.push(...Array.from({length:95},(_,i)=>({...C.copy(ranked[i%ranked.length]),Id:'demo-filter-'+i,OriginalId:'demo-filter-'+i,Start:ranked[0].Start-i})));const named=fixture.Battles.find(b=>b.Id==='demo-filter-91');
named.EnemyTeamPlayers[1].Name='Blueテスト';
C.validate(fixture);
async function open(browser,assets,lang='zh',width=393){const page=await browser.newPage({viewport:{width,height:852},isMobile:true});await page.addInitScript(({fixture,lang})=>{
 window.Android={readDatabase:()=>JSON.stringify({Format:'XZY-BattleArchive',Version:1,Snapshots:[fixture]}),getLanguage:()=>lang,getFontScale:()=> '1',getColorTheme:()=> 'light',getBackgroundImage:()=> 'babel',getThemeTransparency:()=>30,getExportProgress:()=>'',readRankCache:()=> '{"Version":1,"Seasons":[],"Boards":[]}',backgroundStatus:()=> '[]',backgroundResults:()=> '[]',backgroundRunning:()=>false,readOfficialInbox:()=> '[]'};
},{fixture,lang});await page.goto('file:///'+path.join(assets,'index.html').replaceAll('\\','/'));await page.locator('nav [data-tab=records]').click();await page.waitForFunction(()=>document.querySelectorAll('.battleRecord').length===40);return page;}
function expected(filters,mode=22){return C.rows(fixture,mode).filter(b=>(!filters.mine||b.MyRoles.some(r=>r.Id===filters.mine))&&(!filters.ally||b.AllyRoles.some(r=>r.Id===filters.ally))&&(!filters.enemy||[...b.EnemyRoles,...b.EnemyTeamRoles].some(r=>r.Id===filters.enemy))).sort((a,b)=>b.Start-a.Start||a.Id.localeCompare(b.Id));}
(async()=>{const browser=await chromium.launch({executablePath:process.env.PC_TEST_BROWSER,headless:true});try{
 let baseline;if(process.env.RECORD_BASELINE_ASSETS){const page=await open(browser,process.env.RECORD_BASELINE_ASSETS);baseline=await page.locator('.battleRecord').first().evaluate(e=>e.getBoundingClientRect().height);await page.close();}
 for(const lang of ['zh','ja']){const page=await open(browser,root,lang),errors=[];page.on('pageerror',e=>errors.push(e.message));
 assert.equal(await page.locator('.recordEncounter').count(),0);assert(!/交手|你的胜率|対戦数|あなたの勝率/.test(await page.locator('#recordList').innerText()));
 assert.equal(await page.locator('.battleRecord').first().locator('.recordMatch .recordPlayerScore').count(),4);
 const height=await page.locator('.battleRecord').first().evaluate(e=>e.getBoundingClientRect().height);if(baseline)assert(height/baseline<=.6&&height/baseline>=.35,'compact card near half height: '+height+'/'+baseline);
 if(lang==='ja')assert.equal(await page.locator('#recordEnemy').evaluate(e=>e.parentElement.firstChild.textContent),'敵キャラクター');
 const b=ranked.find(b=>new Set(b.EnemyTeamRoles.map(r=>r.Id)).size>1)||ranked[0],mine=b.MyRoles[0].Id,ally=b.AllyRoles[0].Id,enemy=b.EnemyTeamRoles.at(-1).Id;
 for(const [filters,ids] of [[{mine},[['recordMine',mine]]],[{ally},[['recordAlly',ally]]],[{enemy},[['recordEnemy',enemy]]],[{mine,ally,enemy},[['recordMine',mine],['recordAlly',ally],['recordEnemy',enemy]]]]){
  await page.locator('#clearRecordFilters').click();for(const [id,value] of ids)await page.locator('#'+id).selectOption(value);
  const wanted=expected(filters);assert.deepEqual(await page.locator('.battleRecord').evaluateAll(es=>es.map(e=>e.dataset.battle)),wanted.slice(0,40).map(b=>b.Id));assert((await page.locator('#recordFilterCount').innerText()).startsWith(wanted.length+' / '));
  if(wanted.length>40){await page.locator('#moreRecords').click();assert.equal(await page.locator('.battleRecord').count(),Math.min(80,wanted.length));}
 }
 await page.locator('#clearRecordFilters').click();
 const search=page.locator('#recordName');
 for(const [name,ids] of [['  bLuEテ  ',[named.Id]],['本人',expected({},22).slice(0,40).map(b=>b.Id)],['DEMO-ACCOUNT',[]]]){
  await search.fill(name);
  assert.deepEqual(await page.locator('.battleRecord').evaluateAll(es=>es.map(e=>e.dataset.battle)),ids);
 }
 await search.fill('Blue');
 const option=page.locator('#recordNameChoices button').filter({hasText:'Blueテスト'});
 assert.equal(await option.count(),1);
 await option.click();
 assert.equal(await search.inputValue(),'Blueテスト');
 assert.equal(await page.locator('.recordMine .recordSelfArrow').count(),1);
 assert.equal(await page.locator('.recordEnemy .recordSelfArrow').count(),0);
 assert(await page.locator('.recordPersonText').first().evaluate(el=>el.children[0].classList.contains('recordPlayerName')&&el.children[1].classList.contains('recordPlayerLabel')));
 await page.locator('#recordMine').selectOption(named.MyRoles[0].Id);
 assert.equal(await page.locator('.battleRecord').count(),1);
 await page.locator('[data-mode="12"]').click();assert.equal(await page.locator('.battleRecord').count(),0);
 await page.locator('[data-mode="22"]').click();await page.locator('#clearRecordFilters').click();
 assert.equal(await search.inputValue(),'');assert.equal(await page.locator('.battleRecord').count(),40);
 const mines=[...new Set(ranked.flatMap(b=>b.MyRoles.map(r=>r.Id)))],allies=[...new Set(ranked.flatMap(b=>b.AllyRoles.map(r=>r.Id)))];let empty;
 for(const m of mines)for(const a of allies)if(!expected({mine:m,ally:a}).length)empty={mine:m,ally:a};
 if(empty){await page.locator('#clearRecordFilters').click();await page.locator('#recordMine').selectOption(empty.mine);await page.locator('#recordAlly').selectOption(empty.ally);assert.equal(await page.locator('.battleRecord').count(),0);assert(await page.locator('#moreRecords').isHidden());}
 await page.locator('#clearRecordFilters').click();assert.equal(await page.locator('.battleRecord').count(),40);
 await page.locator('#recordAlly').selectOption(ally);await page.locator('[data-mode="12"]').click();assert.equal(await page.locator('#recordAlly').inputValue(),'');assert(await page.locator('#recordAlly').isDisabled());
 await page.locator('[data-mode="0"]').click();await page.locator('#recordMine').selectOption(mine);assert.deepEqual(await page.locator('.battleRecord').evaluateAll(es=>es.map(e=>e.dataset.battle)),expected({mine},0).slice(0,40).map(b=>b.Id));
 await page.locator('[data-mode="22"]').click();await page.locator('#clearRecordFilters').click();await page.locator('.battleRecord').first().locator('[data-record-detail]').click();assert(await page.locator('.battleRecord').first().locator('.detailTeams').isVisible());assert((await page.locator('.battleRecord').first().innerText()).includes('演示队友'));assert(!(await page.locator('#recordList').innerText()).includes('DEMO-0'));
 await page.locator('.battleRecord').first().locator('[data-record-detail]').click();
 for(const width of [320,393])for(const scale of ['0.5','1','1.5']){await page.setViewportSize({width,height:852});await page.evaluate(scale=>setFontScale(scale),scale);assert(await page.locator('.recordMatch').first().evaluate(e=>e.scrollWidth<=e.clientWidth+1));assert(await page.locator('.recordPerson').first().evaluate(e=>e.scrollWidth<=e.clientWidth+1));}
 await page.setViewportSize({width:393,height:852});await page.evaluate(()=>setFontScale('1'));await page.screenshot({path:path.join(scratch,'records-'+lang+'.png')});assert.deepEqual(errors,[]);await page.close();console.log('PASS '+lang+': compact cards '+height+'px'+(baseline?' vs '+baseline+'px baseline':'')+', four scores, details/privacy, all three role filters, combined filtering, pagination and all-mode/1v1 scope.');
 }
 }finally{await browser.close();}})().catch(e=>{console.error(e);process.exitCode=1;});
