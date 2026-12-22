'use strict';const $=id=>document.getElementById(id),C=Battle,esc=s=>String(s??'').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));let db,mode=22,pairLimit=80,teamLimit=80,recordLimit=40,loading=false,activeTab='overview';const status=s=>{$('status').textContent=s;$('importNoticeText').textContent=s;},snapshot=()=>selectedSnapshot(),dt=n=>n?new Date(n*1000+8*3600000).toISOString().slice(0,16).replace('T',' ')+' 北京时间':'未记录';window.nativeStatus=status;
function avatar(role){const known=(window.BattleAvatars||{})[role.Id],url=known&&known.Name===role.Name?known.Asset:/^https:\/\/sres\.shengtiangames\.com\/uploads\//.test(role.Avatar||'')?role.Avatar:'';return '<span class="avatarWrap">'+(url?'<img class="avatar" src="'+esc(url)+'" alt="'+esc(role.Name)+'头像" loading="eager" onerror="this.style.display=\'none\';this.nextElementSibling.style.display=\'grid\'">':'')+'<span class="avatarFallback" style="display:'+(url?'none':'grid')+'">'+esc(role.Name.slice(0,1))+'</span></span>';}
function roleLine(rs,team=false){return '<span class="roleLine">'+(team?rs.slice().sort((a,b)=>a.Id.localeCompare(b.Id)):rs).map(r=>'<span class="rolePill">'+avatar(r)+'<b data-i18n-skip>'+esc(I18n.role(r))+'</b></span>').join('<span class="plus">'+(team?' + ':' / ')+'</span>')+'</span>';}
function sorted(rs){return C.sortStats(rs,$('sortBy').value,$('sortDir').value);}
function renderRoles(){const s=snapshot();if(s)$('roleList').innerHTML='<div class="rolePerformanceHeader"><b>角色</b><b>场次 / 胜率</b><b>天梯分净增减</b></div>'+cards(sorted(C.roles(s,mode)),r=>'<div class="card roleCard rolePerformanceRow">'+roleLine([r.Role])+'<div class="roleCount">'+badge(r)+'</div><div class="roleNetScore"><strong class="'+(r.ScoreDelta>0?'scoreGain':r.ScoreDelta<0?'scoreLoss':'')+'">'+(r.ScoreGames===0?'—':r.ScoreDelta==null?'未记录':(r.ScoreDelta>0?'+':'')+r.ScoreDelta)+'</strong>'+(r.ScoreGames?'':'<div class="small">匹配不计积分</div>')+'</div></div>');}
let chartPoints=[];
function renderScoresFor(s){if(!s){$('scoreChart').innerHTML='<div class="empty">请先导入战绩。</div>';$('scoreTable').innerHTML='';return;}const selected=$('scoreMode').value,ms=selected==='both'?[12,22]:[Number(selected)],from=$('scoreFrom').value,to=$('scoreTo').value;if(from&&to&&from>to){$('scoreChart').innerHTML='<div class="warning">开始日期不能晚于结束日期。</div>';$('scoreTable').innerHTML='';$('scoreSummary').textContent='';return;}chartPoints=[];let charts=[],allDays=[],notes=[];for(const m of ms){const all=C.rows(s,m),days=C.scoreSeries(s,m).filter(d=>(!from||d.Date>=from)&&(!to||d.Date<=to));allDays.push(...ScoreRange.daily(s,m).filter(d=>(!from||d.Date>=from)&&(!to||d.Date<=to)));let points=$('scoreGranularity').value==='battle'?all.filter(b=>b.DetailStatus==='ok'&&b.ScoreAfter!=null&&(!from||C.beijingDate(b.Start)>=from)&&(!to||C.beijingDate(b.Start)<=to)).map(b=>({Date:C.beijingDate(b.Start),Time:b.Start,After:b.ScoreAfter,Before:b.ScoreBefore,Mode:m,Id:b.Id})).sort((a,b)=>a.Time-b.Time||a.Id.localeCompare(b.Id)):days.map(d=>({...d,Time:d.End}));notes.push(C.label(m)+' · '+I18n.t('本日期范围')+' '+days.length+I18n.t(' 天'));if(!points.length){charts.push('<div class="empty">'+C.label(m)+'：没有可绘制的分数记录。旧缓存请重新导入原始官网 JSON 或增量查询补齐。</div>');continue;}const total=points.length;if(total>2000){const step=Math.ceil(total/1998);points=points.filter((p,i)=>i===0||i===total-1||i%step===0);notes.push(C.label(m)+'逐场点较多，显示 '+points.length+' 个实际采样点，共 '+total+' 点');}const W=640,H=215,L=48,R=16,T=18,B=30,min=Math.min(...points.map(p=>p.After)),max=Math.max(...points.map(p=>p.After)),padding=Math.max(25,Math.ceil((max-min)*.1)),lo=Math.max(0,min-padding),hi=max+padding,t0=points[0].Time,t1=points[points.length-1].Time,xy=p=>[L+(W-L-R)*(t1===t0?.5:(p.Time-t0)/(t1-t0)),H-B-(H-B-T)*(p.After-lo)/(hi-lo)],color=m===12?'#286eac':'#167465';let svg='<svg viewBox="0 0 '+W+' '+H+'" role="img" aria-label="'+C.label(m)+'实际分数日期走势"><rect width="640" height="215" rx="8" fill="#f4f8f7"/>';for(let i=0;i<5;i++){const v=lo+(hi-lo)*i/4,y=H-B-(H-B-T)*i/4;svg+='<path d="M'+L+' '+y+' H'+(W-R)+'" stroke="#dbe6e4"/><text x="3" y="'+(y+4)+'">'+Math.round(v)+'</text>';}for(let i=1;i<points.length;i++){const a=points[i-1],b=points[i],p=xy(a),q=xy(b),gap=$('scoreGranularity').value==='daily'?Date.parse(b.Date)-Date.parse(a.Date)>86400000:b.Before!=null&&a.After!==b.Before;svg+='<path d="M'+p.join(' ')+' L'+q.join(' ')+'" fill="none" stroke="'+color+'" stroke-width="2"'+(gap?' stroke-dasharray="5 5"':'')+'/>';}for(const p of points){const at=chartPoints.push(p)-1,q=xy(p);svg+='<circle data-point="'+at+'" cx="'+q[0]+'" cy="'+q[1]+'" r="3" fill="'+color+'"><title>'+esc(p.Date+' / '+p.After)+'</title></circle>';}svg+='<text x="'+L+'" y="208">'+points[0].Date+'</text><text x="'+(W-R)+'" y="208" text-anchor="end">'+points[points.length-1].Date+'</text></svg>';charts.push('<div class="chartTitle">'+C.label(m)+' · '+points[points.length-1].After+' 分</div>'+svg);} $('scoreChart').innerHTML=charts.join('');$('scoreSummary').textContent=notes.join('；')+'。日期缺口或逐场分数不连续用虚线连接，未补造中间分数。';$('scoreTable').innerHTML='<table><tr><th>日期</th><th>模式</th><th>末记录后</th><th>变化</th><th>当日场数 / 胜率</th></tr>'+allDays.sort((a,b)=>b.Date.localeCompare(a.Date)||a.Mode-b.Mode).map(d=>'<tr><td>'+d.Date+'</td><td>'+C.label(d.Mode)+'</td><td>'+(d.After??'—')+'</td><td>'+(d.Delta==null?'—':(d.Delta>0?'+':'')+d.Delta)+'</td><td>'+d.Total+' / '+d.Rate+'</td></tr>').join('')+'</table>';}
function setColorTheme(value){const theme=value==='dark'?'dark':'light';const changed=document.documentElement.dataset.theme!==theme;document.documentElement.dataset.theme=theme;$('colorTheme').value=theme;if(changed&&window.Backgrounds)Backgrounds.refresh();if(typeof Android.setColorTheme==='function')Android.setColorTheme(theme);}
function setFontScale(value){requestAnimationFrame(OverviewMetrics.fit);requestAnimationFrame(()=>window.WeeklyUi?.fit());const scale=["0.5","0.6","0.75","0.9","1","1.25","1.5"].includes(String(value))?String(value):'1';document.documentElement.style.setProperty('--font-scale',scale);$('fontScale').value=scale;if(typeof Android.setFontScale==='function')Android.setFontScale(scale);}

function options(box,roles){const keep=box.value,byId=new Map();for(const r of roles)byId.set(r.Id,r);box.innerHTML='<option value="">全部角色</option>'+[...byId.values()].sort((a,b)=>a.Name.localeCompare(b.Name)).map(r=>'<option data-i18n-skip value="'+esc(r.Id)+'">'+esc(I18n.role(r))+'</option>').join('');if([...box.options].some(o=>o.value===keep))box.value=keep;}
let lastSingleSourceKey="";
let aggregateSelection=new Set(),aggregateCached=null,aggregateDb=null,aggregateSignature='';
function eligibleSources(){const ss=db?.Snapshots||[];return ss.some(s=>!s.Demo)?ss.filter(s=>!s.Demo):ss;}
function enterAggregate(){
 const current=db.Snapshots.find(source=>C.key(source)===lastSingleSourceKey);
 const matches=eligibleSources().filter(source=>current&&source.GameCode===current.GameCode&&source.Uid===current.Uid&&Boolean(source.Demo)===Boolean(current.Demo));
 aggregateSelection=new Set(matches.map(C.key));
 $('aggregateScope').open=true;
}
function selectedSources(){return eligibleSources().filter(s=>aggregateSelection==null||aggregateSelection.has(C.key(s)));}
function selectedSnapshot(){
 const selected=$('season').value;
 if(selected!=='@aggregate'){
  aggregateCached=aggregateDb=null;
  return db?.Snapshots.find(s=>C.key(s)===selected);
 }
 const ss=selectedSources(),sig=ss.map(C.key).sort().join('\n');
 if(aggregateDb!==db||aggregateSignature!==sig){
  aggregateCached=C.aggregate(ss);
  aggregateDb=db;
  aggregateSignature=sig;
 }
 return aggregateCached;
}
function accountSeasonLabel(s){
 const area=Ladder.nameArea(s.GameCode);
 const region=area?I18n.t(Ladder.region(area).Name):(s.GameCode||I18n.t('未记录'));
 return [s.SeasonName,region,s.Name].join(' · ');
}
function renderAggregateControls(){const box=$('aggregateScope');box.hidden=$('season').value!=='@aggregate';if(box.hidden)return;const sources=eligibleSources();$('aggregateItems').innerHTML=sources.map(s=>'<label class="aggregateChoice"><input type="checkbox" data-source="'+esc(C.key(s))+'" '+(aggregateSelection==null||aggregateSelection.has(C.key(s))?'checked':'')+'> '+esc(accountSeasonLabel(s))+' · '+s.Battles.length+I18n.t(' 场')+'</label>').join('');}
function updateMateOptions(){const s=snapshot(),box=$('teamMate'),keep=box.value;box.innerHTML='<option value="">全部队友</option>'+(s?C.mateChoices(s,mode).map(r=>'<option data-i18n-skip value="'+esc(r.Value)+'">'+esc(r.Name)+' · '+r.Games+I18n.t(' 场')+'</option>').join(''):'');if([...box.options].some(o=>o.value===keep))box.value=keep;}
function renderScores(){$('scorePoint').textContent='';const s=snapshot();ScoreRange.render(s);if(!s?.IsAggregate){renderScoresFor(s);return;}let charts=[],tables=[],notes=[],points=[];for(const source of s.ViewSources){renderScoresFor(source);const label='<h3 data-i18n-skip>'+esc(source.Name+' / '+source.SeasonName+' / '+source.GameCode)+'</h3>',offset=points.length;charts.push(label+$('scoreChart').innerHTML.replace(/data-point="(\d+)"/g,(_,n)=>'data-point="'+(Number(n)+offset)+'"'));tables.push(label+$('scoreTable').innerHTML);notes.push($('scoreSummary').textContent);points.push(...chartPoints.map(p=>({...p,Source:source.Name+' / '+source.SeasonName})));}chartPoints=points;$('scoreChart').innerHTML=charts.join('');$('scoreTable').innerHTML=tables.join('');$('scoreSummary').textContent='不同账号、不同赛季的分数分别绘制；'+notes.join(' ');}
function exportSelected(){const s=snapshot();if(!s)return;const obj=s.IsAggregate?{Format:"XZY-BattleArchive",Version:1,Snapshots:s.ViewSources}:s;ExportFiles.start(s.IsAggregate?"星之翼-选中账号赛季.json":"星之翼-"+s.SeasonName+"-"+s.Uid+"-战绩.json","application/json",{Kind:"json",Data:obj});}
function exportScoreView(){const s=snapshot();if(s)ExportFiles.start("星之翼-"+s.SeasonName+"-分数走势.csv","text/csv",{Kind:"scores",Data:s});}

function fillSeason(key){$('season').innerHTML=db.Snapshots.length?db.Snapshots.map(s=>'<option value="'+esc(C.key(s))+'">'+esc(accountSeasonLabel(s)+' · '+s.Uid+(s.Demo?I18n.t('（演示）'):''))+'</option>').join('')+'<option value="@aggregate">'+I18n.t('跨账号 / 赛季汇总（可多选）')+'</option>':'<option value="">'+I18n.t('请先导入或从官网获取')+'</option>';if(key&&(key==='@aggregate'||db.Snapshots.some(s=>C.key(s)===key)))$('season').value=key;render();}
function badge(r){return '<div class="stats"><span>'+r.Games+' 场 · '+r.Wins+' 胜 / '+r.Losses+' 负</span><b>'+r.Rate+'</b></div>';}
function cards(rows,fn,limit=Infinity){return rows.slice(0,limit).map(fn).join('')||'<div class="empty">暂无符合条件的记录。</div>';}
function render(){if($('season').value!=='@aggregate')lastSingleSourceKey=$('season').value;refreshHelpContext();renderDeletionControls();if(window.LadderUi)window.LadderUi.render();renderAggregateControls();const s=snapshot();
 const modeCounts=new Map();
 if(s)for(const b of s.Battles)modeCounts.set(b.Mode,(modeCounts.get(b.Mode)||0)+1);
 for(const button of $('modeButtons').querySelectorAll('[data-mode]')){
  const m=Number(button.dataset.mode);
  button.textContent=I18n.t(C.label(m))+(s?' · '+(m===0?s.Battles.length:modeCounts.get(m)||0):'');
  button.classList.toggle('active',mode===m);
  button.setAttribute('aria-pressed',String(mode===m));
 }
 for(const id of ['exportSeason','exportAll','csv'])$(id).disabled=!s;if(!s){$('summary').innerHTML='';for(const id of ['roleList','pairList','teamList','mateList','opponentList','recordList'])$(id).innerHTML='<div class="empty">请在“设置”中导入官网战绩 JSON，或使用“官网获取战绩”开始分析。</div>';$('coverage').textContent='还没有导入战绩';$('scope').textContent='';$('warnings').textContent='';$('cache').textContent='本机暂无赛季记录。';$('mateScope').textContent='';$('morePairs').hidden=$('moreTeams').hidden=$('moreRecords').hidden=true;renderScores();return;}const bs=C.rows(s,mode),n=C.counts(bs),ok=bs.filter(b=>b.DetailStatus==='ok').length,cv=C.coverage(s,mode);$('summary').innerHTML=[['已取得场次',n.Games],['当前天梯分',OverviewMetrics.current(s,mode)],['胜 / 负 / 胜率',n.Wins+' / '+n.Losses+' / '+n.Rate],['MVP',bs.filter(b=>b.Mvp).length]].map(x=>'<div class="kpi"><div class="small">'+x[0]+'</div><strong>'+x[1]+'</strong></div>').join('');requestAnimationFrame(OverviewMetrics.fit);$('coverage').innerHTML='<div class="'+(cv.Mismatch?'warning':'muted')+'">'+esc(cv.Text)+'</div>';$('scope').innerHTML='个人详情 '+ok+' / '+bs.length+' 场 · 选中范围累计 '+s.Battles.length+' 场 · 来源 '+s.ImportSources.length+' 份<br>截至 '+esc(dt(s.DataAsOf))+'<br>最近查询分页：'+(s.ListComplete?'已读完（不等于整季齐全）':(s.IsAggregate?s.ViewSources.every(x=>x.ListComplete||x.ListAudit?.LatestScanComplete):s.ListAudit?.LatestScanComplete)?'快速刷新已完成（未回查旧记录）':'尚未读完')+(bs.length?'<br>记录范围 '+esc(dt(bs.reduce((n,b)=>Math.min(n,b.Start),Infinity)))+' 至 '+esc(dt(bs.reduce((n,b)=>Math.max(n,b.Start),0))):'');$('warnings').innerHTML=[...s.Warnings.filter(w=>!w.startsWith('[场数核对]')),s.MergeNote||'',s.Demo?'演示数据不是你的战绩':''].filter(Boolean).map(w=>'<p>'+esc(w)+'</p>').join('');renderActive();$('cache').innerHTML='<p class="muted">本机保存 '+db.Snapshots.length+' 个账号 / 赛季 · '+db.Snapshots.reduce((n,s)=>n+s.Battles.length,0)+' 场</p>'+db.Snapshots.map(s=>'<div class="card"><b>'+esc(s.SeasonName+' · '+s.Name)+(s.Demo?I18n.t('（演示）'):'')+'</b><div class="small">'+esc(s.GameCode+' / UID '+s.Uid)+' · '+s.Battles.length+' 场</div></div>').join('');}
function refreshHelpContext(){
 $('pairNote').textContent=mode===0?'合计四模式：1v1 用本人阵容，2v2 用本人角色；同一对局同一对位只计一次。':mode<20?'双方阵容角色共同出现时的整场结果，每个角色每场计一次。':'只统计本人角色与敌方角色共同出现的整场结果，相同敌方角色每场计一次。';
 $('teamScope').textContent='队伍组合包含双方各两人，A+B 与 B+A 合并，A+A 保留。无法识别本人时，完整双方队伍仍可用于不带个人筛选的组合统计。';
 $('mateScope').textContent='队友战绩适用于 2v2 匹配和 2v2 天梯。';
}
function renderPairs(){const s=snapshot();if(!s)return;const mine=$('myRole').value,enemy=$('enemyRole').value,min=Math.max(1,Number($('pairMin').value)||1),rs=sorted(C.pairs(s,mode)).filter(r=>(!mine||r.Mine.Id===mine)&&(!enemy||r.Enemy.Id===enemy)&&r.Games>=min);$('pairNote').textContent=mode===0?'合计四模式：1v1 用本人阵容，2v2 用本人角色；同一对局同一对位只计一次。':mode<20?'双方阵容角色共同出现时的整场结果，每个角色每场计一次。':'只统计本人角色与敌方角色共同出现的整场结果，相同敌方角色每场计一次。';$('pairList').innerHTML='<div class="small">'+rs.length+' 个对位 · 显示前 '+Math.min(pairLimit,rs.length)+' 个</div>'+cards(rs,r=>'<div class="card">'+roleLine([r.Mine])+'<div class="versus"><span class="vs">VS</span>'+roleLine([r.Enemy])+'</div>'+badge(r)+'</div>',pairLimit);$('morePairs').hidden=rs.length<=pairLimit;}
function renderTeams(){const s=snapshot();if(!s)return;const active=mode===0||mode>20;for(const id of ['teamMine','teamAlly','teamMate','teamMin','teamKind'])$(id).disabled=!active;if(!active){$('teamScope').textContent='队伍组合统计适用于 2v2 匹配和 2v2 天梯。';$('teamList').innerHTML='';$('moreTeams').hidden=true;return;}const filter={mine:$('teamMine').value,ally:$('teamAlly').value,mate:$('teamMate').value.trim()},versus=$('teamKind').value==='versus',rs=sorted(C.teams(s,mode,versus,filter)).filter(r=>r.Games>=Math.max(1,Number($('teamMin').value)||1)),valid=C.rows(s,mode).filter(C.hasTeam).length;$('teamScope').textContent=(mode===0?'合计 2v2 匹配 + 天梯；':'')+'完整双方组合 '+valid+' / '+C.rows(s,mode).length+' 场 · '+rs.length+' 个组合 · 两人顺序合并，双同角色保留';$('teamList').innerHTML=cards(rs,r=>'<div class="card">'+roleLine(r.Mine,true)+(versus?'<div class="versus">面对 '+roleLine(r.Enemy,true)+'</div>':'')+badge(r)+'</div>',teamLimit);$('moreTeams').hidden=rs.length<=teamLimit;}
function formerNames(r){
 return r.FormerNames.length?'<div class="formerNames">'+I18n.t('曾用名')+'：<span data-i18n-skip>'+esc(r.FormerNames.join('、'))+'</span></div>':'';
}
function renderOpponents(fill=true) {
 const s = snapshot(), box = $('opponentSelect');
 const stats = s ? C.opponents(s,mode) : [];
 if (fill) {
  const selected = box.value;
  const options = C.opponentChoices(s,mode,stats);
  box.innerHTML = '<option value="">全部对手</option>' + options.map(r =>
   '<option data-i18n-skip value="' + esc(r.Value) + '">' + esc(r.Name) + ' · ' + r.Games + I18n.t(' 场') + '</option>'
  ).join('');
  if (options.some(r => r.Value === selected)) box.value = selected;
 }
 const selected = box.value;
 const search = $('opponentSearch').value.trim();
 const rows = sorted(stats.filter(r =>
  (!selected || selected === '@opponent:' + r.Identity) && C.playerNameMatches(r,search)
 ));
 $('opponentList').innerHTML=cards(rows,r=>'<article class="card"><b data-i18n-skip>'+esc(r.Name)+'</b>'+
  formerNames(r)+
  '<div class="small">交手 '+r.Games+' 场 · 你 '+r.Wins+' 胜 / '+r.Losses+' 负 · 你的胜率 '+r.Rate+'</div><div>'+r.Roles.map(x=>roleLine([x.Role])+' · '+x.Games+' 场 / 你的胜率 '+x.Rate).join('<br>')+'</div></article>');
}
function exportOpponentCsv(){const s=snapshot();if(s)ExportFiles.start("星之翼-对手统计.csv","text/csv",{Kind:"opponents",Data:s,Mode:mode});}
function renderMates(){
 const s=snapshot();if(!s)return;
 const input=$('mateFilter');
 input.disabled=mode!==0&&mode<20;
 if(input.disabled){
  $('mateScope').textContent='队友战绩适用于 2v2 匹配和 2v2 天梯。';
  $('mateList').innerHTML='';
  return;
 }
 const {Total,Recorded,Players}=C.mateSummary(s,mode);
 const search=input.value.trim();
 $('mateScope').textContent=(mode===0?'合计 2v2 匹配 + 天梯；':'')+'队友记录 '+Recorded+' / '+Total+' 场。';
 $('mateList').innerHTML=cards(sorted(Players.filter(r=>C.playerNameMatches(r,search))),r=>'<div class="card"><b class="name" data-i18n-skip>'+esc(r.Name)+'</b>'+formerNames(r)+badge(r)+'<div class="muted">'+r.Roles.map(x=>roleLine([x.Role])+' · '+x.Games+' 场 / '+x.Rate).join('<br>')+'</div></div>');
}
function playerScore(p,mode){if(![12,22].includes(mode))return '';const before=Number.isSafeInteger(p?.ScoreBefore)?p.ScoreBefore:null,after=Number.isSafeInteger(p?.ScoreAfter)?p.ScoreAfter:null;return '<div class="recordPlayerScore">'+(before==null&&after==null?'分数未记录':(before??'—')+' → '+(after??'—'))+'</div>';}
function recordPerson(p,mode,fallbackName,self=false){
 const name=p.Name||fallbackName||I18n.t('玩家昵称未记录');
 const marker=self?'<span class="recordSelfArrow" role="img" aria-label="'+esc(I18n.t('本人'))+'"></span>':'';
 const roles=p.Roles.length?p.Roles.map(I18n.role).join(' / '):I18n.t('角色未取得');
 return '<div class="recordPerson"><div class="recordPortraits">'+(p.Roles.length?p.Roles.map(avatar).join(''):'<span class="recordUnknown">—</span>')+'</div><div class="recordPersonText"><div class="recordPlayerName" data-i18n-skip title="'+esc(name)+'">'+marker+esc(name)+'</div><div class="recordPlayerLabel" data-i18n-skip>'+esc(roles)+'</div>'+playerScore(p,mode)+'</div></div>';
}
function recordPlayer(roles,label){return '<div class="recordPlayer"><div class="recordPlayerLabel">'+esc(label)+'</div>'+(roles.length?roleLine(roles):'<span class="recordUnknown">角色未取得</span>')+'</div>';}
const recordFilterIds=['recordMine','recordAlly','recordEnemy'];
function recordRoles(b,side){if(side==='recordMine')return b.MyRoles.length?b.MyRoles:(b.MyTeamPlayers||[]).filter(p=>p.IsSelf).flatMap(p=>p.Roles);if(side==='recordAlly')return b.Mode<20?[]:b.AllyRoles.length?b.AllyRoles:(b.MyTeamPlayers||[]).some(p=>p.IsSelf)?b.MyTeamPlayers.filter(p=>!p.IsSelf).flatMap(p=>p.Roles):[];return [...b.EnemyRoles,...b.EnemyTeamRoles,...(b.EnemyTeamPlayers||[]).flatMap(p=>p.Roles)];}
function* roleOptions(bs,id){
 for(const b of bs)yield* recordRoles(b,id);
}
function updateRecordFilters(bs){
 for(const id of recordFilterIds)options($(id),roleOptions(bs,id));
 $('recordAlly').disabled=mode===11||mode===12;
}
function filterRecordRoles(bs){
 const filters=recordFilterIds.map(id=>[id,$(id).value]).filter(([,value])=>value);
 if(!filters.length)return bs;
 return bs.filter(b=>filters.every(([id,value])=>recordRoles(b,id).some(r=>r.Id===value)));
}
const nameInput=$('recordName'),nameChoices=$('recordNameChoices');
let pickedRecordName=null,showRecordNames=false;
function recordNames(b,owner){
 const mine=b.MyTeamPlayers||[],enemy=b.EnemyTeamPlayers||[];
 const names=[...mine,...enemy].map(p=>p.Name);
 names.push(b.AllyName);
 if(!mine.some(p=>p.IsSelf&&p.Name))names.push(owner);
 return new Set(names.filter(name=>name&&name.trim()));
}
function closeRecordNames(){showRecordNames=false;nameChoices.hidden=true;}
function filterRecordsByName(records,ownerOf){
 const query=nameInput.value.trim().toLowerCase();
 if(!query){nameChoices.hidden=true;return records;}

 const counts=new Map();
 const filtered=records.filter(b=>{
  const names=recordNames(b,ownerOf(b));
  let found=false;
  for(const name of names){
   if(!name.toLowerCase().includes(query))continue;
   if(showRecordNames)counts.set(name,(counts.get(name)||0)+1);
   if(pickedRecordName===null||name===pickedRecordName)found=true;
  }
  return found;
 });
 nameChoices.hidden=!showRecordNames||counts.size===0;
 if(!nameChoices.hidden){
  const sorted=[...counts].sort(([a,n],[b,m])=>m-n||(a<b?-1:a>b?1:0));
  nameChoices.innerHTML=sorted.map(([name,n])=>'<button type="button" data-name="'+esc(name)+'"><span data-i18n-skip>'+esc(name)+'</span><small>'+n+esc(I18n.t(' 场'))+'</small></button>').join('');
 }
 return filtered;
}
nameInput.oninput=()=>{pickedRecordName=null;showRecordNames=true;recordLimit=40;renderRecords(false);};
nameInput.onfocus=()=>{showRecordNames=true;if(nameInput.value.trim())renderRecords(false);};
nameInput.onkeydown=e=>{
 if(e.isComposing)return;
 if(e.key==='ArrowDown'&&!nameChoices.hidden){e.preventDefault();nameChoices.firstElementChild?.focus();}
 if(e.key==='Escape')closeRecordNames();
};
nameInput.parentElement.onfocusout=e=>{if(!nameInput.parentElement.contains(e.relatedTarget))closeRecordNames();};
document.addEventListener('pointerdown',e=>{if(!nameInput.parentElement.contains(e.target))closeRecordNames();});
nameChoices.onclick=e=>{
 const choice=e.target.closest('button[data-name]');if(!choice)return;
 pickedRecordName=choice.dataset.name;nameInput.value=pickedRecordName;
 closeRecordNames();recordLimit=40;renderRecords(false);
};
for(const id of recordFilterIds)$(id).onchange=()=>{recordLimit=40;renderRecords(false);};
$('clearRecordFilters').onclick=()=>{pickedRecordName=null;closeRecordNames();$('recordName').value='';for(const id of recordFilterIds)$(id).value='';recordLimit=40;renderRecords(false);};
function recordTeam(b,mine,owner){
 const players=mine?b.MyTeamPlayers:b.EnemyTeamPlayers;
 if(players?.length){
  const sorted=mine?players.slice().sort((a,b)=>Number(b.IsSelf)-Number(a.IsSelf)):players;
  const knownSelf=mine&&sorted.some(p=>p.IsSelf);
  return sorted.map(p=>recordPerson(p,b.Mode,knownSelf?(p.IsSelf?owner:b.AllyName):'',mine&&(p.IsSelf||b.Mode<20))).join('');
 }
 const own={Name:owner,Roles:b.MyRoles,ScoreBefore:b.ScoreBefore,ScoreAfter:b.ScoreAfter};
 if(b.Mode<20)return recordPerson(mine?own:{Roles:b.EnemyRoles},b.Mode,null,mine);
 if(mine&&(b.MyRoles.length&&b.AllyRoles.length||!b.MyTeamRoles.length))
  return recordPerson(own,b.Mode,null,true)+recordPerson({Name:b.AllyName,Roles:b.AllyRoles},b.Mode);
 const roles=mine?b.MyTeamRoles:b.EnemyTeamRoles.length?b.EnemyTeamRoles:b.EnemyRoles;
 return (roles.length?roles.map(r=>[r]):[[]]).map(rs=>recordPerson({Roles:rs},b.Mode)).join('');
}
function recordScore(b){if(![12,22].includes(b.Mode))return '<div class="recordDelta scoreUnknown">匹配 · 无积分</div>';const before=Number.isSafeInteger(b.ScoreBefore)?b.ScoreBefore:null,after=Number.isSafeInteger(b.ScoreAfter)?b.ScoreAfter:null;let delta=null;if(before!=null&&after!=null)delta=after-before;const label=delta==null?(before==null&&after==null?'分数未记录':'增减未知'):(delta>0?'+':'')+delta+' 分',cls=delta==null?'scoreUnknown':delta>0?'scoreGain':delta<0?'scoreLoss':'scoreSame';return '<div class="recordDelta '+cls+'">'+label+'</div>'+((before!=null||after!=null)?'<div class="recordScoreRange">'+(before??'—')+' → '+(after??'—')+'</div>':'');}
// Associate only the displayed rows with their own match, even after a filter changes.
const pendingDetails=new WeakMap();
function battleDetails(b){
 const board=BattleSettlement.render(b,{t:I18n.t,role:I18n.role,avatar,label:C.label});
 return board+'<div class="battlePictureActions"><button type="button" data-picture-action="share">'+I18n.t('分享图片')+'</button><button type="button" data-picture-action="save">'+I18n.t('保存到相册')+'</button><output aria-live="polite"></output></div>';
}
function renderRecords(refreshRoles=true){const s=snapshot();if(!s)return;const expanded=new Map([...$('recordList').querySelectorAll('.battleRecord')].filter(a=>a.querySelector('details')?.open).map(a=>[a.dataset.battle,a.querySelector('.settlementScroll')?.scrollLeft||0]));const all=C.rows(s,mode);if(refreshRoles)updateRecordFilters(all);
 const owners=s.IsAggregate?new Map(s.ViewSources.map(source=>[C.key(source),source.Name])):null;
 const ownerOf=b=>owners?owners.get(b.ViewSourceKey):s.Name;
 const bs=filterRecordsByName(filterRecordRoles(all),ownerOf).sort((a,b)=>b.Start-a.Start||a.Id.localeCompare(b.Id));$('recordFilterCount').textContent=bs.length+' / '+all.length+I18n.t(' 场');$('recordList').innerHTML=cards(bs,(b,index)=>'<article class="card battleRecord" data-battle="'+esc(b.Id)+'"><div class="recordHeader"><b>'+esc(C.label(b.Mode))+(b.ViewSourceLabel?' · <span data-i18n-skip>'+esc(b.ViewSourceLabel)+'</span>':'')+'</b><time>'+esc(dt(b.Start))+'</time></div><div class="recordMatch"><div class="recordTeam recordMine"><div class="recordSideLabel">我方队伍</div>'+recordTeam(b,true,ownerOf(b))+'</div><div class="recordOutcome"><strong class="recordResult '+(b.Result==='win'?'win':'loss')+'">'+(b.Result==='win'?'胜利':'失败')+'</strong>'+recordScore(b)+'<button type="button" class="recordDetailToggle" data-record-detail aria-expanded="false" aria-controls="record-detail-'+index+'"><span class="recordDetailLabel">对局详情</span><span class="recordDetailChevron" aria-hidden="true">⌄</span></button>'+(b.Mvp?'<span class="recordMvp">MVP</span>':'')+'</div><div class="recordTeam recordEnemy"><div class="recordSideLabel">敌方队伍</div>'+recordTeam(b,false,ownerOf(b))+'</div></div><details class="recordDetails" id="record-detail-'+index+'"><summary hidden aria-hidden="true">对局详情</summary>'+(expanded.has(b.Id)?battleDetails(b):'')+'</details>'+(b.DetailStatus!=='ok'?'<div class="warning">'+esc(b.DetailError||'详情未取得')+'</div>':'')+'</article>',recordLimit);
 $('recordList').querySelectorAll('.battleRecord').forEach((a,index)=>{
  const detail=a.querySelector('details');
  if(!expanded.has(a.dataset.battle)){
   pendingDetails.set(detail,bs[index]);
   return;
  }
  detail.open=true;
  updateRecordDetailToggle(a.querySelector('[data-record-detail]'),true);
  const scroller=a.querySelector('.settlementScroll');
  if(scroller)scroller.scrollLeft=expanded.get(a.dataset.battle);
 });
 $('moreRecords').hidden=bs.length<=recordLimit;
}
function renderActive(){
 const s=snapshot();if(!s)return;
 switch(activeTab){
  case 'overview':renderRoles();renderScores();break;
  case 'pairs':{
   const bs=C.rows(s,mode).filter(b=>b.DetailStatus==='ok');
   options($('myRole'),bs.flatMap(b=>b.MyRoles));
   options($('enemyRole'),bs.flatMap(b=>b.EnemyRoles));
   renderPairs();break;
  }
  case 'teams':{
   const bs=C.rows(s,mode);
   options($('teamMine'),bs.flatMap(b=>b.MyRoles));
   options($('teamAlly'),bs.flatMap(b=>b.AllyRoles));
   updateMateOptions();renderTeams();break;
  }
  case 'mates':renderMates();break;
  case 'opponents':renderOpponents();break;
  case 'records':renderRecords();break;
  case 'leaderboard':window.LadderUi?.render();break;
 }
}
function tab(name){activeTab=name;for(const e of document.querySelectorAll('.tab'))e.hidden=e.id!==name;for(const b of document.querySelectorAll('nav button')){const selected=b.dataset.tab===name;b.classList.toggle('active',selected);b.setAttribute('aria-pressed',String(selected));}if(db)renderActive();}
// Rebuild translated account/character labels without resetting the current view or filters.
document.addEventListener('languagechange',()=>{if(db)fillSeason($('season').value);});
const bottomNav=document.querySelector('nav'),topControls=$('topControls');function updateFixedControlSpace(){const style=document.documentElement.style;style.setProperty('--bottom-nav-height',bottomNav.getBoundingClientRect().height+'px');style.setProperty('--top-controls-height',topControls.getBoundingClientRect().height+'px');}if(typeof ResizeObserver==='function'){const fixedControlObserver=new ResizeObserver(updateFixedControlSpace);fixedControlObserver.observe(bottomNav);fixedControlObserver.observe(topControls);}window.addEventListener('resize',updateFixedControlSpace);updateFixedControlSpace();tab('overview');bottomNav.onclick=e=>{const button=e.target.closest('button[data-tab]');if(button){tab(button.dataset.tab);$(button.dataset.tab).scrollIntoView({block:'start'});if(button.dataset.tab==='leaderboard'){if($('rankKind').value==='roles')WeeklyUi.open();else LadderUi.open();}}};$('modeButtons').onclick=e=>{if(e.target.dataset.mode){mode=Number(e.target.dataset.mode);$('scoreMode').value=mode===0?'both':mode===11||mode===12?'12':'22';pairLimit=teamLimit=80;recordLimit=40;render();LadderUi.modeChanged(mode);}};$('season').onchange=()=>{if($('season').value==='@aggregate')enterAggregate();pairLimit=teamLimit=80;recordLimit=40;render();};for(const id of ['myRole','enemyRole','pairMin'])$(id).onchange=()=>{pairLimit=80;renderPairs();};for(const id of ['teamMine','teamAlly','teamMin','teamKind'])$(id).onchange=()=>{teamLimit=80;renderTeams();};$('teamMate').onchange=()=>{teamLimit=80;renderTeams();};$('mateFilter').oninput=renderMates;$('opponentSelect').onchange=()=>renderOpponents(false);$('opponentSearch').oninput=()=>renderOpponents(false);$('opponentCsv').onclick=exportOpponentCsv;$('morePairs').onclick=()=>{pairLimit+=80;renderPairs();};$('moreTeams').onclick=()=>{teamLimit+=80;renderTeams();};$('moreRecords').onclick=()=>{recordLimit+=40;renderRecords(false);};
let importQueue=Promise.resolve(),readingFiles=false,importing=false,accountOperation=false;
function importBusy(value){importing=value;loading=value||accountOperation;$('importNotice').hidden=!value&&!readingFiles;for(const id of ['import','fetch','demo','restore','restoreDeleted','exportSeason','exportAll','csv','language'])$(id).disabled=loading||readingFiles;if(!loading&&!readingFiles){const empty=!snapshot();for(const id of ['exportSeason','exportAll','csv'])$(id).disabled=empty;}renderDeletionCount();}
function progress(p){const stage=p.Stage==='parse'?'正在解析文件':p.Stage==='merge'?'正在合并战绩':'已处理文件';status(stage+' '+Math.min(p.Done+(p.Stage==='done'?0:1),p.Total)+' / '+p.Total);$('status').parentElement.open=true;}
function enqueueImport(job){const result=importQueue.then(async()=>{while(accountOperation)await new Promise(resolve=>setTimeout(resolve,25));importBusy(true);try{return await job();}catch(e){status('导入失败：'+e.message+'；本批次未保存。');$('status').parentElement.open=true;return false;}finally{importBusy(false);}});importQueue=result.catch(()=>{});return result;}
async function processImport(files,keepSelection,continueOnError=false){
 if(!files.length)return {Accepted:[],Errors:[]};status('正在准备导入，请稍候…');$('status').parentElement.open=true;await FastImport.yieldUi();
 const ready=files.map(f=>typeof f==='string'?{Text:f,Fingerprint:Android.fingerprint(f)}:{...f,Fingerprint:f.Fingerprint||Android.fingerprint(f.Text)});
 const result=await FastImport.run(db,ready,{continueOnError,progress});if(!result.Accepted.length)return result;
 status('正在校验合并结果…');await FastImport.yieldUi();const next=C.archiveValidate(C.lossless(result.Database));
 status('正在保存战绩与备份…');await FastImport.save(result.Database);
 status('正在更新统计…');await FastImport.yieldUi();db=next;pairLimit=teamLimit=80;recordLimit=40;
 fillSeason(keepSelection||result.Results[result.Results.length-1]?.Key);status('已合并保存。'+result.Results.map(r=>r.SeasonName+'：'+(r.MergeNote||'导入 '+r.Added+' 场。')).join(' '));return result;
}
window.importBatch=texts=>enqueueImport(async()=>{await processImport(texts);return true;});window.importDatabase=text=>window.importBatch([text]);
window.importReadStatus=(done,total)=>{readingFiles=true;importBusy(importing);status('正在读取文件 '+done+' / '+total+'…');$('status').parentElement.open=true;};
window.importReadFailed=message=>{readingFiles=false;importBusy(importing);status(message);};
window.importFilesReady=(token,count)=>{readingFiles=false;return enqueueImport(async()=>{try{const files=[];for(let i=0;i<count;i++){files.push({Text:Android.readImportFile(token,i),Fingerprint:Android.readImportFingerprint(token,i)});}await processImport(files);return true;}finally{Android.releaseImportFiles(token);}});};
window.collectOfficialInbox=()=>enqueueImport(async()=>{
 if(!db)return true;const selected=$('season').value,batch=await FastImport.inbox();try{const files=batch.Files;if(!files.length)return true;
 const result=await processImport(files,selected,true),failed=result.Errors.map(e=>e.Message);for(const i of result.Accepted){const error=Android.ackOfficialInbox(files[i].Id);if(error)failed.push(error);}
 status('已自动合并 '+result.Accepted.length+' 份官网结果。'+(failed.length?'待处理：'+failed.join('；'):''));if(result.Accepted.length&&!failed.length)setTimeout(window.collectOfficialInbox,0);return failed.length===0;
 }finally{batch.Release();}
});

$('aggregateItems').onchange=e=>{if(!e.target.dataset.source)return;if(aggregateSelection==null)aggregateSelection=new Set(eligibleSources().map(C.key));if(e.target.checked)aggregateSelection.add(e.target.dataset.source);else aggregateSelection.delete(e.target.dataset.source);render();};$('aggregateAll').onclick=()=>{aggregateSelection=null;render();};$('aggregateNone').onclick=()=>{aggregateSelection=new Set();render();};$('import').onclick=()=>{$('status').parentElement.open=true;Android.importFile();};$('fetch').onclick=()=>{$('status').parentElement.open=true;Android.openOfficial();};$('exportSeason').onclick=exportSelected;$('exportAll').onclick=()=>ExportFiles.start('星之翼-全部赛季备份.json','application/json',{Kind:'json',Data:db});$('csv').onclick=()=>{const s=snapshot();if(s)ExportFiles.start('星之翼-'+s.SeasonName+'-'+$('csvKind').value+'.csv','text/csv',{Kind:'stats',Data:s,CsvKind:$('csvKind').value,All:mode===0});};$('restore').onclick=()=>{if(loading||readingFiles)return;accountOperation=true;importBusy(importing);try{Android.restoreBackup();}catch(e){window.backupRestoreFinished(null,e.message);}};$('demo').onclick=()=>{try{window.importDatabase(Android.readDemo());status('已加载演示账号；不是你的战绩。');tab('overview');}catch(e){status(e.message);}};$('sortBy').onchange=renderActive;$('sortDir').onchange=$('sortBy').onchange;for(const id of ['scoreMode','scoreGranularity','scoreFrom','scoreTo','scoreMin','scoreMax'])$(id).onchange=renderScores;$('scoreRangeApply').onclick=renderScores;$('scoreRangeClear').onclick=()=>{$('scoreMin').value=$('scoreMax').value='';renderScores();};$('scoreCsv').onclick=exportScoreView;$('scoreChart').onclick=e=>{const el=e.target.closest('[data-point]');if(el){const p=chartPoints[Number(el.dataset.point)];$('scorePoint').innerHTML=(p.Source?'<span data-i18n-skip>'+esc(p.Source)+'</span> / ':'')+esc(C.label(p.Mode)+' / '+dt(p.Time)+' / 战后 '+p.After+' 分'+(p.Before!=null?'（战前 '+p.Before+'）':''));}};$('colorTheme').onchange=()=>setColorTheme($('colorTheme').value);setColorTheme(typeof Android.getColorTheme==='function'?Android.getColorTheme():'light');$('fontScale').onchange=()=>setFontScale($('fontScale').value);setFontScale(typeof Android.getFontScale==='function'?Android.getFontScale():'1');
window.backupRestoreFinished=(text,message)=>{accountOperation=false;importBusy(importing);if(text)window.databaseRestored(text);status(message);};
window.databaseRestored=text=>{
accountOperation=false;importBusy(importing);try{db=C.archiveValidate(C.lossless(text));fillSeason();status('已恢复上次导入前的本机备份。');}catch(e){status('恢复失败：'+e.message);}};

function deletionGroups(){const groups=new Map();for(const s of db?.Snapshots||[]){const k=JSON.stringify([s.GameCode,s.Uid,s.Demo?'demo':'real']);if(!groups.has(k))groups.set(k,[]);groups.get(k).push(s);}return [...groups.values()];}
function deletionSources(){const g=deletionGroups()[Number($('deleteAccount').value)]||[];return $('deleteSeason').value==='@all'?g:g.filter(s=>C.key(s)===$('deleteSeason').value);}
function renderDeletionSeasons(keep){const g=deletionGroups()[Number($('deleteAccount').value)]||[];$('deleteSeason').innerHTML=g.length?'<option value="@all">全部赛季</option>'+g.map(s=>'<option value="'+esc(C.key(s))+'">'+esc(s.SeasonName)+' · '+s.Battles.length+' 场</option>').join(''):'<option value="">暂无资料</option>';if(keep&&g.some(s=>C.key(s)===keep))$('deleteSeason').value=keep;renderDeletionCount();}
function renderDeletionCount(){const ss=deletionSources();$('deleteCount').textContent=ss.length?ss.length+' 个赛季 · '+ss.reduce((n,s)=>n+s.Battles.length,0)+' 场':'';$('deleteRecords').disabled=loading||readingFiles||!ss.length;}
function renderDeletionControls(){const groups=deletionGroups(),old=Number($('deleteAccount').value),selected=$('deleteAccount').dataset.identity,keep=$('deleteSeason').value;const identity=g=>JSON.stringify([g[0].GameCode,g[0].Uid,g[0].Demo?'demo':'real']);$('deleteAccount').innerHTML=groups.length?groups.map((g,i)=>'<option value="'+i+'">'+esc(g[0].Name+' · '+g[0].GameCode+(g[0].Demo?I18n.t('（演示）'):'')+' · '+g.length+I18n.t(' 个赛季')+(groups.filter(x=>x[0].Name===g[0].Name&&x[0].GameCode===g[0].GameCode).length>1?I18n.t('（账号 ')+(i+1)+'）':''))+'</option>').join(''):'<option value="">'+I18n.t('暂无账号资料')+'</option>';const index=groups.findIndex(g=>identity(g)===selected);if(index>=0)$('deleteAccount').value=String(index);$('deleteAccount').dataset.identity=groups.length?identity(groups[Number($('deleteAccount').value)]):'';renderDeletionSeasons(keep);}
$('deleteAccount').onchange=()=>{const g=deletionGroups()[Number($('deleteAccount').value)];$('deleteAccount').dataset.identity=g?JSON.stringify([g[0].GameCode,g[0].Uid,g[0].Demo?'demo':'real']):'';renderDeletionSeasons();};$('deleteSeason').onchange=renderDeletionCount;
$('deleteRecords').onclick=()=>{if(loading||readingFiles)return;if(typeof Android.backgroundRunning==='function'&&Android.backgroundRunning()){status('请先停止后台获取，再删除账号资料。');return;}if($('battleRefresh').disabled){status('请先完成刷新，再删除账号资料。');$('status').parentElement.open=true;return;}const ss=deletionSources();if(!ss.length)return;accountOperation=true;importBusy(importing);try{Android.deleteAccountData(JSON.stringify(ss.map(C.key)));}catch(e){accountOperation=false;importBusy(importing);status('无法删除：'+e.message);}};
$('restoreDeleted').onclick=()=>{if(loading||readingFiles||$('battleRefresh').disabled){status('请先完成当前操作。');return;}accountOperation=true;importBusy(importing);try{Android.restoreDeletedData();}catch(e){accountOperation=false;importBusy(importing);status(e.message);}};
window.restoreDeletedArchive=text=>{accountOperation=false;importBusy(importing);return window.importBatch([text]);};
window.accountDeletionFinished=(text,message)=>{const selected=$('season').value;accountOperation=false;importBusy(importing);try{if(text){db=C.archiveValidate(C.lossless(text));if(aggregateSelection)aggregateSelection=new Set([...aggregateSelection].filter(k=>db.Snapshots.some(s=>C.key(s)===k)));pairLimit=teamLimit=80;recordLimit=40;fillSeason(selected);}else renderDeletionCount();status(message);$('status').parentElement.open=true;}catch(e){status('资料更新失败：'+e.message);}};

try{db=C.archiveValidate(C.lossless(Android.readDatabase()));fillSeason();status(db.Snapshots.length?'已加载本机缓存。可继续导入合并或获取官网战绩。':'请导入已有 JSON，或进入官网获取战绩。');}catch(e){status('本机数据读取失败：'+e.message+'；请先恢复备份。');}

window.isImportBusy=()=>loading||readingFiles;
BattleRefresh.init({snapshot,collect:window.collectOfficialInbox});
window.collectOfficialInbox();

WeeklyUi.init();
LadderUi.init({snapshot,mode:()=>mode,date:dt,selectMode:m=>{mode=m;$('scoreMode').value=m===12?'12':'22';pairLimit=teamLimit=80;recordLimit=40;render();}});

BackgroundSync.init({collect:window.collectOfficialInbox,status});

if(typeof ResizeObserver==='function'){const metricsObserver=new ResizeObserver(OverviewMetrics.fit);metricsObserver.observe($('summary'));}window.addEventListener('resize',OverviewMetrics.fit);

// Keep the expand/collapse control beside the score; never scroll the board over it.
function updateRecordDetailToggle(button,open){if(!button)return;button.setAttribute('aria-expanded',String(open));button.dataset.originalAriaLabel=open?'收起详情':'对局详情';button.setAttribute('aria-label',I18n.t(button.dataset.originalAriaLabel));button.querySelector('.recordDetailLabel').textContent=I18n.t('对局详情');}
function keepRecordDetailToggleVisible(button){if(!button.isConnected)return;const rect=button.getBoundingClientRect(),top=getComputedStyle(topControls).position==='fixed'?topControls.getBoundingClientRect().bottom+6:6,bottom=getComputedStyle(bottomNav).position==='fixed'?bottomNav.getBoundingClientRect().top-6:innerHeight-6;let shift=0;if(rect.top<top)shift=rect.top-top;else if(rect.bottom>bottom)shift=rect.bottom-bottom;if(Math.abs(shift)>1)window.scrollBy({top:shift,behavior:'instant'});}
$('recordList').addEventListener('click',event=>{const button=event.target.closest('[data-record-detail]');if(!button)return;const detail=document.getElementById(button.getAttribute('aria-controls'));if(!detail||!button.closest('.battleRecord')?.contains(detail))return;
 const battle=pendingDetails.get(detail);
 if(battle){
  detail.insertAdjacentHTML('beforeend',battleDetails(battle));
  pendingDetails.delete(detail);
 }
 detail.open=!detail.open;
 updateRecordDetailToggle(button,detail.open);
 requestAnimationFrame(()=>keepRecordDetailToggleVisible(button));
});
