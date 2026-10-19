const fs=require('fs'),path=require('path'),assert=require('assert');
const C=require('../android/assets/core.js');
const demo=C.decode(fs.readFileSync(path.join(__dirname,'../android/assets/demo.json'),'utf8'));
function sample(uid,season=15,offset=0){const s=C.copy(demo);s.Uid=uid;s.SeasonCode=season;s.SeasonName='S'+season;s.Battles=Array.from({length:32},(_,i)=>({...C.copy(demo.Battles[(i+offset)%32]),Id:String(1790000000000000000n+BigInt(i+offset)),Start:s.SeasonStart+100+i+offset}));return C.validate(s);}
const files=[sample('DEMO-A'),sample('DEMO-B',14),sample('DEMO-A',15,16),sample('DEMO-A')];
const imported=C.importFiles(C.empty(),files.map((s,i)=>({Text:JSON.stringify(s),Fingerprint:'test-'+i})));
assert.deepEqual(imported.Accepted,[0,1,2,3]);assert.equal(imported.Errors.length,0);
assert.equal(imported.Data.Snapshots.length,2);assert.equal(imported.Data.Snapshots[0].Battles.length,48);assert.equal(imported.Data.Snapshots[1].Battles.length,32);
assert.deepEqual(imported.Results.map(r=>r.Added),[32,32,16,0]);assert.equal(imported.Results[3].Duplicates,32);
assert.equal(new Set(imported.Data.Snapshots[0].Battles.map(b=>b.Id)).size,48);
const db=imported.Data,before=JSON.stringify(db),conflict=C.copy(files[0]);conflict.Battles[0].Damage++;
assert.throws(()=>C.importFiles(db,[{Text:JSON.stringify(sample('DEMO-C'))},{Text:JSON.stringify(conflict)}]));
assert.equal(JSON.stringify(db),before,'failed batch must preserve existing database');
const partial=C.importFiles(db,[{Text:JSON.stringify(conflict)},{Text:JSON.stringify(sample('DEMO-C'))}],{continueOnError:true});
assert.deepEqual(partial.Accepted,[1]);assert.equal(partial.Errors.length,1);assert.equal(partial.Data.Snapshots.length,3);assert.equal(JSON.stringify(db),before);
const incomplete=C.copy(files[0]);for(const b of incomplete.Battles){b.DetailStatus='pending';b.TeamDetailStatus='pending';for(const k of ['MyRoles','EnemyRoles','AllyRoles','MyTeamRoles','EnemyTeamRoles','MyTeamPlayers','EnemyTeamPlayers'])b[k]=[];b.ScoreBefore=b.ScoreAfter=null;}
const repaired=C.importFiles(C.empty(),[incomplete,files[0]].map(s=>({Text:JSON.stringify(s)})));
assert.equal(repaired.Data.Snapshots[0].Battles.length,32);assert.equal(repaired.Results[1].Improved,32);assert(repaired.Data.Snapshots[0].Battles.every(b=>b.DetailStatus==='ok'));
for(const mode of C.modes)assert.equal(C.rows(repaired.Data.Snapshots[0],mode).length,8);
assert.equal(C.mates(repaired.Data.Snapshots[0],0).reduce((n,r)=>n+r.Games,0),16);
assert.equal(C.opponents(repaired.Data.Snapshots[0],0).reduce((n,r)=>n+r.Games,0),48);
assert.deepEqual(C.lossless('\ufeff{"id":1791612737000000122,"negative":-1791612737000000122,"n":3.5,"e":1e6,"text":"quote\\\"12345678901234567\\\\"}'),{id:'1791612737000000122',negative:'-1791612737000000122',n:3.5,e:1e6,text:'quote"12345678901234567\\'});
assert.throws(()=>C.lossless('{"broken":'));assert.deepEqual(C.importFiles(C.empty(),[]).Accepted,[]);
console.log('PASS batch deduplication, account/season isolation, failed-batch rollback, partial official acceptance, detail repair, four-mode counts and lossless long IDs.');
