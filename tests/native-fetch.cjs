const fs=require('fs'),path=require('path'),cp=require('child_process'),assert=require('assert');
const repo=path.resolve(__dirname,'..'),root=path.join(__dirname,'native-fetch'),files=[];
const jdk=process.argv[2]||process.env.JAVA_HOME;if(!jdk)throw Error('Set JAVA_HOME or pass the JDK path as the first argument.');
const tool=name=>path.join(jdk,'bin',name+(process.platform==='win32'?'.exe':''));
function walk(p){for(const f of fs.readdirSync(p,{withFileTypes:true})){const q=path.join(p,f.name);if(f.isDirectory())walk(q);else if(q.endsWith('.java'))files.push(q);}}
walk(root);const classes=path.join(repo,'.build','native-checks-'+Date.now());fs.mkdirSync(classes,{recursive:true});
let r=cp.spawnSync(tool('javac'),['-encoding','UTF-8','-d',classes,...files,path.join(repo,'android/src/cn/local/starward/OfficialFetchEngine.java'),path.join(repo,'android/src/cn/local/starward/OfficialFetchHttp.java'),path.join(repo,'android/src/cn/local/starward/OfficialKnownIndex.java'),path.join(repo,'android/src/cn/local/starward/OfficialResponse.java')],{encoding:'utf8'});assert.equal(r.status,0,r.stderr);
const fixture=path.join(classes,'native-fetch-output.json');r=cp.spawnSync(tool('java'),['-cp',classes,'cn.local.starward.FetchChecks',fixture],{encoding:'utf8'});assert.equal(r.status,0,r.stderr);console.log(r.stdout.trim());
const core=require('../android/assets/core.js'),decoded=core.decode(fs.readFileSync(fixture,'utf8'));assert.equal(decoded.Battles.length,80);assert(decoded.Battles.every(b=>b.DetailStatus==='ok'));assert(decoded.Battles.every(b=>b.Id.length===19));assert.equal(core.mates(decoded,0).reduce((n,r)=>n+r.Games,0),40);console.log('PASS native output decoded by production core: complete player details, modes, teammate counts and long IDs.');
const recovered=core.decode(fs.readFileSync(fixture+'.catalog-unavailable','utf8'));assert.equal(recovered.Battles.length,80);assert(recovered.Battles.every(b=>b.DetailStatus==='ok'));assert.equal(core.mates(recovered,0).reduce((n,r)=>n+r.Games,0),40);console.log('PASS catalog 401 recovery: all 80 complete details decoded, player/team statistics retained, account guard and detail auth failures still stop.');

const indexPath=path.join(classes,'battles.json');fs.writeFileSync(indexPath,JSON.stringify({Format:'XZY-BattleArchive',Version:1,Snapshots:[decoded]}));r=cp.spawnSync(tool('java'),['-cp',classes,'cn.local.starward.IndexChecks',indexPath],{encoding:'utf8'});assert.equal(r.status,0,r.stderr);console.log(r.stdout.trim());

r=cp.spawnSync(tool('java'),['-cp',classes,'cn.local.starward.LatestChecks'],{encoding:'utf8'});assert.equal(r.status,0,r.stderr);console.log(r.stdout.trim());

r=cp.spawnSync(tool('java'),['-cp',classes,'cn.local.starward.ResponseChecks'],{encoding:'utf8'});assert.equal(r.status,0,r.stderr);console.log(r.stdout.trim());
