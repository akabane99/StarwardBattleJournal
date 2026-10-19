const fs=require('fs'),path=require('path'),assert=require('assert/strict'),C=require('../android/assets/core.js'),M=require('../android/assets/overview-metrics.js');
const data=C.decode(fs.readFileSync(path.join(__dirname,'../android/assets/demo.json'),'utf8'));
data.OfficialSummary={T1:{ArenaScore:1234},T2:{ArenaScore:9876}};data.OfficialSummaryAsOf=data.DataAsOf+100;
assert.equal(M.current(data,22),'9876');assert.equal(M.current(data,21),'9876');assert.equal(M.current(data,11),'1234');assert.equal(M.current(data,0),'1v1 1234 / 2v2 9876');
const missing=C.copy(data);missing.OfficialSummary=null;const latest=C.rows(missing,22).filter(b=>b.ScoreAfter!=null).sort((a,b)=>b.Start-a.Start)[0];assert.equal(M.current(missing,22),String(latest.ScoreAfter));missing.OfficialSummary={T2:{ArenaScore:1}};missing.OfficialSummaryAsOf=latest.Start-1;assert.equal(M.current(missing,22),String(latest.ScoreAfter));
const other=C.copy(data);other.OfficialSummary.T2.ArenaScore=10000;const unknown=C.copy(data);unknown.OfficialSummary=null;unknown.Battles=[];
assert.equal(M.current({IsAggregate:true,ViewSources:[data,other,unknown]},22),'9876–10000 + 未记录');assert.equal(M.current(null,22),'—');
console.log('PASS overview: summary/latest score, mode families, all-mode separation and aggregate ranges with missing sources.');
