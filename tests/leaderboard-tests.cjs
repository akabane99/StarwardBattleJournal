const assert=require('assert/strict'),L=require('../android/assets/leaderboard-core.js');
const player=(Uid,Name='榜单玩家')=>({Uid,Name});
const battle=(Id,Result='win',Mode=22,players=[player('1001')])=>({Id,Result,Mode,EnemyTeamPlayers:players,MyTeamPlayers:[player('1002')]});
const sample={GameCode:'XZY',Uid:'777',Demo:false,Battles:[battle('1','win',22,[player('1001','旧昵称'),player('1001','旧昵称')]),battle('2','loss'),battle('3','win',12),battle('4','win',21),battle('5','win',22,[player('9000')])]};
const board=area=>L.board({List:[{Id:'1001',Name:'榜单玩家',Order:1,LadderScore:8000},{Id:'1002',Name:'仅我方队友',Order:2,LadderScore:7900}]},area,22,{Code:15,Name:'S15'});
const before=JSON.stringify(sample);
for(const game of ['XZY','XZYSteam','XZYJP','unknown'])for(const area of [101,102,103]){
 const selected={...sample,GameCode:game},rows=L.annotate(board(area),selected,22);
 assert.deepEqual([rows[0].Games,rows[0].Wins,rows[0].Losses,rows[0].Rate],[2,1,1,'50.00%'],game+' → '+area);
 assert.equal(rows[1].Games,0,'allies are excluded');assert.equal(rows[1].Rate,'—');
 assert.equal(L.annotate(board(area),selected,0)[0].Games,4,'all-mode scope retained');
 assert.equal(L.annotate(board(area),selected,12)[0].Games,1,'1v1 separately filtered');
 assert.equal(L.annotate(board(area),{...selected,Battles:[]},22)[0].Games,0,'only the selected account data is counted');
}
assert.equal(JSON.stringify(sample),before,'annotation cannot change imported records');
const aggregate={GameCode:'多区服',Battles:[{...battle('account-A:1'),ViewGameCode:'XZY'},{...battle('account-B:1','loss'),ViewGameCode:'XZYJP'}]};
assert.deepEqual(L.annotate(board(103),aggregate,22).map(r=>[r.Games,r.Wins]),[[2,1],[0,0]],'aggregate keeps each account perspective');
const legacy={GameCode:'XZY',Battles:[battle('legacy','loss',22,[player('')]),battle('different-id','win',22,[player('9000')])]};
assert.equal(L.annotate(board(101),legacy,22)[0].Games,1,'existing missing-ID same-area fallback retained');
assert.equal(L.annotate(board(103),legacy,22)[0].Games,0,'unknown enemy server is not inferred from a nickname');
const duplicate=board(101);duplicate.Players[1].Name=duplicate.Players[0].Name;
assert.equal(L.annotate(duplicate,legacy,22)[0].Games,0,'ambiguous names do not match');
assert.equal(L.isSelf(sample,101,'777'),true);assert.equal(L.isSelf(sample,103,'777'),false);assert.equal(L.isSelf(sample,101,'1001'),false,'other player UID remains hidden');
assert.equal(L.annotate(board(101),{GameCode:'XZY',Battles:[battle('different-id','win',22,[player('9000')])]},22)[0].Games,0,'known different UID never falls back to nickname');
console.log('PASS cross-region UID encounters, win rates, nickname changes, same-match deduplication, ally exclusion, account/mode/aggregate scope, conservative legacy fallback and own-UID privacy.');
