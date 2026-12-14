const fs=require('fs'),path=require('path'),assert=require('assert');
const C=require('../android/assets/core.js');
const demo=C.decode(fs.readFileSync(path.join(__dirname,'../android/assets/demo.json'),'utf8'));
assert(demo.Demo&&demo.Uid.startsWith('DEMO'));
assert.equal(demo.Battles.length,32);
const other={...demo,GameCode:'XZYJP'};
const view=C.aggregate([demo,other]);
assert.equal(view.Battles.length,64);
assert.equal(new Set(view.Battles.map(b=>b.Id)).size,64);
const originals=JSON.stringify([demo,other]),exportRows=JSON.stringify(view.ViewSources);
const display=view.Battles.find(b=>b.MyTeamPlayers.length);
display.MyTeamPlayers[0].Roles[0].Name='edited';
display.EnemyTeamRoles.length=0;
assert.equal(JSON.stringify(view.ViewSources),exportRows);
view.ViewSources[0].Battles.length=0;
assert.equal(JSON.stringify([demo,other]),originals);
assert.equal(C.aggregate([demo,demo]).Battles.length,32);
assert.throws(()=>C.aggregate([demo,{...other,Demo:false}]),/演示数据/);
assert.throws(()=>C.aggregate([{...demo,Battles:[demo.Battles[0],demo.Battles[0]]}]),/重复/);
for(const mode of C.modes)assert.equal(C.rows(demo,mode).length,8);
assert.equal(C.mates(demo,0).reduce((n,t)=>n+t.Games,0),16);
assert.equal(C.opponents(demo,0).reduce((n,t)=>n+t.Games,0),48);
// Sorting same-name choices must not reorder the shared stats or merge different players.
const match=C.copy(C.rows(demo,22)[0]);
match.EnemyTeamPlayers.forEach((player,i)=>{
  player.Uid=String(2-i);
  player.Name='同名玩家';
});
const scope={GameCode:demo.GameCode,Battles:[match]};
const history={Battles:[
 {...match,AllyUid:'a',AllyName:'旧名',Start:1},
 {...match,AllyUid:'a',AllyName:'新名',Start:2},
 {...match,AllyUid:'',AllyName:'旧名'},
 {...match,AllyName:'旧名',DetailStatus:'missing'},
 {...match,AllyUid:'',AllyName:''},
 {...match,Mode:21}
]};
const filtered=C.mateSummary(history,22,'旧名');
assert.equal(filtered.Total,5);
assert.equal(filtered.Recorded,3);
assert.deepStrictEqual(filtered.Players.map(p=>p.Games),[1,1]);
assert.deepStrictEqual(C.mates(history,22,'a').map(p=>[p.Name,p.Games]),[['新名',2]]);
assert.deepStrictEqual(C.mateSummary(history,22,'无匹配'),{Total:5,Recorded:3,Players:[]});
const stats=C.opponents(scope,22);
const originalOrder=stats.map(r=>r.Identity);
const choices=C.opponentChoices(scope,22,stats);
assert.deepStrictEqual(stats.map(r=>r.Identity),originalOrder);
assert.deepStrictEqual(choices,C.opponentChoices(scope,22));
assert.deepStrictEqual(choices.map(c=>c.Name),['同名玩家（同名 1）','同名玩家（同名 2）']);
assert.deepStrictEqual(choices.map(c=>C.opponents(scope,22,c.Value).map(r=>r.Uid)),[['1'],['2']]);
assert(C.rows(demo,21).every(b=>b.ScoreAfter==null));
assert(!C.csv(demo,'mates',true).includes('UID'));
assert(C.scoreSeries(demo,22).length>0);
console.log('PASS synthetic JavaScript fixture, four modes, teammate/opponent counts, matching scores, CSV privacy and score series.');
