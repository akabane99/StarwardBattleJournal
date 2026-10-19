const assert=require('assert/strict'),fs=require('fs'),path=require('path'),C=require('../android/assets/core.js'),R=require('../android/assets/score-range.js');
const s=C.decode(fs.readFileSync(path.join(__dirname,'../android/assets/demo.json'),'utf8'));
const sample=s.Battles.find(b=>b.Mode===22),start=Date.parse('2026-10-01T00:00:00+08:00')/1000;
function row(id,mode,before,after,result,time=start){return {...C.copy(sample),Id:'demo-range-'+id,Mode:mode,ScoreBefore:before,ScoreAfter:after,Result:result,Start:time,DetailStatus:before==null?'missing':'ok'};}
s.Battles=[row(1,22,6000,9000,'win'),row(2,22,8000,2000,'loss'),row(3,22,8001,9000,'win'),row(4,22,null,null,'win'),row(5,12,7000,7020,'win'),row(6,21,7000,7020,'win'),row(7,22,7000,7020,'loss',start+86400)];
let r=R.calculate(s,[22],'2026-10-01','2026-10-01','6000','8000');assert.equal(r.Games,2);assert.equal(r.Wins,1);assert.equal(r.Rate,'50.00%');assert.equal(r.Excluded,1); // Inclusive BEFORE score, not AFTER.
r=R.calculate(s,[12,22],'2026-10-01','2026-10-01','','8000');assert.equal(r.Games,3);assert.equal(r.Wins,2);assert.equal(r.ByMode[0].Games,1);
assert.equal(R.calculate(s,[22],'','','','').Games,4);assert.equal(R.calculate(s,[22],'','','99999','').Rate,'—');
assert.throws(()=>R.calculate(s,[22],'','','8000','6000'));assert.throws(()=>R.calculate(s,[22],'2026-10-02','2026-10-01','',''));assert.throws(()=>R.bound('2.5'));assert.equal(R.bound('0'),0);
const daily=R.daily(s,22);assert.equal(daily[0].Total,4);assert.equal(daily[0].Wins,3);assert.equal(daily[0].Rate,'75.00%');assert.equal(daily[0].After,9000);assert.equal(daily[1].Rate,'0.00%');
s.Battles=[row(8,22,null,null,'win')];const empty=R.daily(s,22)[0];assert.equal(empty.After,null);assert.equal(empty.Total,1);assert.equal(empty.Rate,'100.00%');
console.log('PASS score range: inclusive pre-match scores, modes, dates, missing scores, open bounds, invalid bounds, zero games and daily all-record win rate.');
