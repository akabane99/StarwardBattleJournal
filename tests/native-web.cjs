const fs=require('fs'),path=require('path'),cp=require('child_process'),assert=require('assert/strict');
const repo=path.resolve(__dirname,'..'),jdk=process.argv[2]||process.env.JAVA_HOME;assert(jdk,'Set JAVA_HOME or pass a JDK path.');const bin=name=>path.join(jdk,'bin',name+(process.platform==='win32'?'.exe':'')),files=[];
function walk(dir){for(const f of fs.readdirSync(dir,{withFileTypes:true})){const p=path.join(dir,f.name);if(f.isDirectory())walk(p);else if(p.endsWith('.java'))files.push(p);}}
walk(path.join(__dirname,'native-web'));walk(path.join(__dirname,'native-fetch/org/json'));
const out=path.join(repo,'.build','web-transport-'+Date.now());fs.mkdirSync(out,{recursive:true});
for(const name of ['OfficialFetchEngine','OfficialFetchHttp','OfficialResponse','OfficialWebService','OfficialWebGateway'])files.push(path.join(repo,'android/src/cn/local/starward',name+'.java'));
let r=cp.spawnSync(bin('javac'),['-encoding','UTF-8','-d',out,...files],{encoding:'utf8'});assert.equal(r.status,0,r.stderr);
r=cp.spawnSync(bin('java'),['-cp',out,'cn.local.starward.WebChecks',path.join(repo,'android/assets')],{encoding:'utf8',timeout:30000});assert.equal(r.status,0,r.stderr);console.log(r.stdout.trim());
