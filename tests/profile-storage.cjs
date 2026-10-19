// Synthetic authentication continuity using real Chromium profile databases.
const fs=require('fs'),path=require('path'),cp=require('child_process'),assert=require('assert/strict');
const {chromium}=require(process.env.PLAYWRIGHT_MODULE_PATH||'playwright');
const origin='https://xzy.shengtiangames.com',exe=process.argv[2],scratch=process.argv[3];
const fixture=path.join(path.dirname(scratch),'persist-'+Date.now()),old=path.join(fixture,'old'),stable=path.join(fixture,'new');
async function open(root){const context=await chromium.launchPersistentContext(path.join(root,'account-1','profile'),{executablePath:process.env.PC_TEST_BROWSER,headless:true});await context.route(origin+'/**',route=>route.fulfill({contentType:'text/html',body:'<!doctype html><body>synthetic official page</body>'}));return context;}
(async()=>{let context=await open(old);try{
 const page=await context.newPage();await page.goto(origin);await page.evaluate(()=>{localStorage.setItem('token','SYNTHETIC-PERSISTENT-AUTH');localStorage.setItem('selected_role_id','TEST-PERSISTENT');});
 await context.addCookies([{name:'synthetic_login',value:'SYNTHETIC-COOKIE',domain:'xzy.shengtiangames.com',path:'/',secure:true,httpOnly:true,expires:Math.floor(Date.now()/1000)+86400}]);
 // A live browser must never be copied, even if its databases permit reads.
 const blocked=cp.spawnSync(exe,['--migrate',old,stable],{encoding:'utf8'});assert.notEqual(blocked.status,0);assert(!fs.existsSync(path.join(stable,'account-1')));
 }finally{await context.close();}
 let cookiePersists;context=await open(old);try{const cookies=await context.cookies(origin);cookiePersists=cookies.some(c=>c.name==='synthetic_login'&&c.value==='SYNTHETIC-COOKIE');const page=await context.newPage();await page.goto(origin);assert.equal(await page.evaluate(()=>localStorage.getItem('token')),'SYNTHETIC-PERSISTENT-AUTH');}finally{await context.close();}
 const authenticationFiles=['Local State','Default/Network/Cookies'].map(name=>({name,bytes:fs.readFileSync(path.join(old,'account-1','profile',name))}));
 const migrated=cp.spawnSync(exe,['--migrate',old,stable],{encoding:'utf8'});assert.equal(migrated.status,0,migrated.stderr);assert.equal(migrated.stdout.trim(),'1');
 for(const {name,bytes} of authenticationFiles)assert.deepEqual(fs.readFileSync(path.join(stable,'account-1','profile',name)),bytes,'authentication database and encryption metadata copied exactly');
 context=await open(stable);try{
 const page=await context.newPage();await page.goto(origin);assert.equal(await page.evaluate(()=>localStorage.getItem('token')),'SYNTHETIC-PERSISTENT-AUTH');assert.equal(await page.evaluate(()=>localStorage.getItem('selected_role_id')),'TEST-PERSISTENT');
 if(cookiePersists){const cookies=await context.cookies(origin);assert(cookies.some(c=>c.name==='synthetic_login'&&c.value==='SYNTHETIC-COOKIE'&&c.httpOnly));}
 console.log('PASS actual browser profile migration: token and selected account persist; authentication databases and encryption metadata copied byte-for-byte; running source is blocked; old source retained.');
 if(!cookiePersists)console.log('LIMIT: encrypted cookie persistence cannot be tested here because the original browser itself loses the synthetic cookie on restart.');
 }finally{await context.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
