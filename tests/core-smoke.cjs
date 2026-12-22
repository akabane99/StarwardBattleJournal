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
assert.deepStrictEqual(filtered.Players.map(p=>[p.Name,p.FormerNames,p.Games]),[['新名',['旧名'],2],['旧名',[],1]]);
assert.deepEqual(C.mates(history,22,'新名'),filtered.Players.slice(0,1));
const ally=(Start,AllyName,Mode=22,ViewGameCode='XZY',AllyUid='88001')=>({
 ...match,Start,AllyName,Mode,ViewGameCode,AllyUid,Result:Start===1?'win':'loss'
});
const allies={Battles:[
 ally(1,'BlueSTAR'),ally(6,'最新昵称',21),ally(3,'BlueSTAR'),ally(2,'早期昵称'),
 ally(4,'最新昵称'),ally(5,'最近旧名'),ally(7,'88001'),ally(8,'  '),
 ally(9,'另一区服',22,'JP'),ally(10,'其他队友',22,'XZY','88002'),
 ally(11,'独立甲',22,'XZY',''),ally(12,'独立乙',22,'XZY','')
]};
const renamedMate=C.mates(allies,22,'star');
assert.equal(renamedMate.length,1);
const mate=renamedMate[0];
assert.equal(mate.Name,'最新昵称');
assert.deepEqual(mate.FormerNames,['最近旧名','BlueSTAR','早期昵称']);
assert.equal(mate.Games,7);
assert.equal(mate.Wins,1);
assert.equal(mate.Roles[0].Games,7);
assert.deepEqual(C.mates(allies,22,'最新'),renamedMate);
assert.equal(C.mates(allies,0,'star')[0].Games,8);
assert.equal(C.mates(allies,21,'star')[0].Games,1);
assert.equal(C.mates(allies,22).length,5);
assert.deepEqual(C.mates(allies,22,'@mate:'+mate.Identity),renamedMate);
assert.equal(C.mateChoices(allies,22)[0].Name,'最新昵称');
assert.equal(C.mates(allies,11).length,0);
assert.deepStrictEqual(C.mates(history,22,'a').map(p=>[p.Name,p.Games]),[['新名',2]]);
assert.deepStrictEqual(C.mateSummary(history,22,'无匹配'),{Total:5,Recorded:3,Players:[]});
const stats=C.opponents(scope,22);
const originalOrder=stats.map(r=>r.Identity);
const choices=C.opponentChoices(scope,22,stats);
assert.deepStrictEqual(stats.map(r=>r.Identity),originalOrder);
assert.deepStrictEqual(choices,C.opponentChoices(scope,22));
assert.deepStrictEqual(choices.map(c=>c.Name),['同名玩家（同名 1）','同名玩家（同名 2）']);
assert.deepStrictEqual(choices.map(c=>C.opponents(scope,22,c.Value).map(r=>r.Uid)),[['1'],['2']]);
// Alias history crosses modes, never identities, and does not change the game count.
const encounter=(start,name,mode=22,uid='88001',region='XZY')=>{
 const p={Uid:uid,Name:name,Roles:[]};
 return {Id:String(start),Start:start,Mode:mode,ViewGameCode:region,Result:'win',EnemyTeamPlayers:[p,p]};
};
const renamed={GameCode:'XZY',Battles:[
 encounter(1,'First'),encounter(5,'现在',11),encounter(4,'First'),encounter(2,'现在'),
 encounter(3,'旧名'),encounter(6,'  '),encounter(7,'88001'),encounter(8,'其他区',22,'88001','JP'),
 encounter(9,'First',22,'88002'),encounter(10,'First',22,'  '),encounter(11,'其他人',22,'  ')
]};
const hits=C.opponents(renamed,22,'旧名');
assert.equal(hits.length,1);
assert.equal(hits[0].Name,'现在');
assert.deepEqual(hits[0].FormerNames,['First','旧名']);
assert.equal(hits[0].Games,6);
assert.equal(hits[0].Wins,6);
assert.equal(C.opponents(renamed,0,'旧名')[0].Games,7);
assert.equal(C.opponents(renamed,11,'first')[0].Games,1);
assert.equal(C.opponents(renamed,22,'first').length,3);
assert.equal(C.opponents(renamed,22,'88001').length,0);
assert(C.opponents(renamed,22).filter(r=>r.Name!=='现在').every(r=>!r.FormerNames.length));
assert(C.rows(demo,21).every(b=>b.ScoreAfter==null));
assert(!C.csv(demo,'mates',true).includes('UID'));
assert(C.scoreSeries(demo,22).length>0);
console.log('PASS synthetic JavaScript fixture, four modes, teammate/opponent counts, matching scores, CSV privacy and score series.');
