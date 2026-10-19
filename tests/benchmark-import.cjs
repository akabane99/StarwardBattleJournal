const fs=require('fs'),path=require('path'),{performance}=require('perf_hooks');
const core=process.argv[2]||path.join(__dirname,'../android/assets/core.js'),C=require(path.resolve(core));
const demo=JSON.parse(fs.readFileSync(path.join(__dirname,'../android/assets/demo.json'),'utf8'));
function snapshot(n,uid='DEMO-PERF',offset=0){const s=C.copy(demo);s.Uid=uid;s.Name='性能测试账号';s.Battles=Array.from({length:n},(_,i)=>{const b=C.copy(demo.Battles[(i+offset)%32]),j=i+offset;b.Id=String(1790000000000000000n+BigInt(j));b.Start=s.SeasonStart+100+j;for(const p of b.MyTeamPlayers)if(!p.IsSelf){p.Uid='DEMO-MATE-'+(j%600);p.Name='测试队友'+(j%600);}for(const p of b.EnemyTeamPlayers){p.Uid='DEMO-ENEMY-'+(j%1200)+'-'+p.Uid;p.Name='测试对手'+(j%1200);}if(b.Mode>20){b.AllyUid='DEMO-MATE-'+(j%600);b.AllyName='测试队友'+(j%600);}return b;});return C.validate(s);}
function measure(fn){const t=performance.now(),value=fn();return {ms:Math.round((performance.now()-t)*10)/10,value};}
const report=[];for(const n of [2000,6000]){const input=snapshot(n),text=JSON.stringify(input),db={...C.empty(),Snapshots:[snapshot(n,'DEMO-OTHER')]};let parsed=measure(()=>C.lossless(text)),first=measure(()=>C.importText(db,text,'one')),repeat=measure(()=>C.importText(first.value.Data,text,'repeat')),mates=measure(()=>C.mates(first.value.Results[0].Data,22));report.push({records:n,MB:Math.round(Buffer.byteLength(text)/1048576*100)/100,parse:parsed.ms,first:first.ms,repeat:repeat.ms,mates:mates.ms});}
console.log(JSON.stringify({core,report},null,2));
if(process.argv[3])fs.writeFileSync(process.argv[3],JSON.stringify({core,report},null,2));

