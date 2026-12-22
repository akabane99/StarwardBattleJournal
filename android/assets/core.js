(function(root){'use strict';
const copy=x=>JSON.parse(JSON.stringify(x)),label=m=>({0:'全部模式',11:'1v1 匹配',12:'1v1 天梯',21:'2v2 匹配',22:'2v2 天梯'}[m]),modes=[11,12,21,22],text=x=>x==null?'':String(x),any=(o,ks)=>{for(const k of ks)if(o?.[k]!=null&&text(o[k])!=='')return o[k];return null;},num=(x,f)=>{if(x==null&&f!==undefined)return f;const n=Number(x);if(text(x).trim()===''||!Number.isSafeInteger(n))throw Error('整数字段无法识别');return n;},bool=x=>{if([true,1,'1','true'].includes(x))return true;if([false,0,'0','false'].includes(x))return false;throw Error('胜负字段无法识别');},unique=rs=>[...new Map(rs.map(r=>[r.Id,r])).values()];
function lossless(s){return JSON.parse(s.replace(/^\ufeff/,'').replace(/"(?:[^"\\]|\\[\s\S])*"|-?\d+(?:\.\d+)?(?:[eE][+-]?\d+)?/g,token=>token[0]!=='"'&&/^-?\d{16,}$/.test(token)?'"'+token+'"':token));}
function character(source,catalog){if(!source)throw Error('角色字段缺失');const role=source.Role||source;let id=text(any(role,['Id','id','RoleId','role_id','RoleID','HeroId','hero_id','roleId'])??any(source,['RoleId','RoleID','HeroId','hero_id','role_id','roleId'])),name=text(any(role,['Name','name','RoleName','role_name','Title','title','roleName'])??any(source,['RoleName','role_name','roleName']));if(!id&&name)id=[...catalog.values()].find(r=>r.Name===name)?.Id||'name:'+name;if(id&&!name)name=catalog.get(id)?.Name||'角色 #'+id;if(!id)throw Error('无法识别角色');const candidate=text(any(role,['avatar_link_xcx','avatar_link','Avatar'])),Avatar=/^https:\/\/sres\.shengtiangames\.com\/uploads\//.test(candidate)?candidate:(catalog.get(id)?.Avatar||'');const r={Id:id,Name:name,Avatar};catalog.set(id,r);return r;}
function catalogWalk(obj,catalog,depth=0){if(!obj||depth>8||typeof obj!=='object')return;if(!Array.isArray(obj)){const id=text(any(obj,['Id','id','RoleId','role_id'])),name=text(any(obj,['Name','name','role_name','RoleName']));if(/^\d+$/.test(id)&&Number(id)>0&&Number(id)<10000&&name)catalog.set(id,{Id:id,Name:name});}for(const value of Object.values(obj))catalogWalk(value,catalog,depth+1);}
const identityKeys=['Id','Uid','UID','UserId','UserID','RoleId','RoleID','role_id','uid','user_id','UserUid','RoleUid','roleId'];
function detail(b,d,s,catalog){if(d.BattleType!=null&&num(d.BattleType)!==b.Mode)throw Error('详情模式与列表不符');const win=b.Result==='win';let own=[],enemy=[],ally=[],method='';let scoreUser=null;if(b.Mode<20){const roster=x=>{if(!Array.isArray(x?.RoleDamageList))throw Error('1v1 阵容缺失');return unique(x.RoleDamageList.map(r=>character(r,catalog)));};own=roster(d[win?'WinnerDetail':'LoserDetail']);enemy=roster(d[win?'LoserDetail':'WinnerDetail']);if(!own.length||own.length>3||!enemy.length||enemy.length>3)throw Error('1v1 阵容人数异常');method='lineup';scoreUser=d[win?'WinnerDetail':'LoserDetail']?.UserInfo;b.MyTeamPlayers=[playerInfo(scoreUser,own,b.Mode,true,d[win?'WinnerDetail':'LoserDetail']?.ExportInfo)];b.EnemyTeamPlayers=[playerInfo(d[win?'LoserDetail':'WinnerDetail']?.UserInfo,enemy,b.Mode,false,d[win?'LoserDetail':'WinnerDetail']?.ExportInfo)];}else{const team=d[win?'WinnerDetails':'LoserDetails'],opponents=d[win?'LoserDetails':'WinnerDetails'];if(!Array.isArray(team)||!Array.isArray(opponents)||team.length!==2||opponents.length!==2)throw Error('2v2 队伍人数异常');b.MyTeamRoles=team.map(x=>character(x.BattleInfo,catalog));b.EnemyTeamRoles=opponents.map(x=>character(x.BattleInfo,catalog));b.TeamDetailStatus='ok';b.MyTeamPlayers=team.map((x,i)=>playerInfo(x.UserInfo,[b.MyTeamRoles[i]],b.Mode,false,x.BattleInfo));b.EnemyTeamPlayers=opponents.map((x,i)=>playerInfo(x.UserInfo,[b.EnemyTeamRoles[i]],b.Mode,false,x.BattleInfo));let matches=team.filter(x=>s.Uid&&identityKeys.some(k=>text(x.UserInfo?.[k])===s.Uid||text(x[k])===s.Uid));method='uid';if(!matches.length){matches=team.filter(x=>s.Name&&text(x.UserInfo?.Name)===s.Name);method='name';}if(!matches.length){matches=team.filter(x=>x.BattleInfo?.ExportDamage!=null&&x.BattleInfo?.BeatCnt!=null&&x.BattleInfo?.BeatedCnt!=null&&num(x.BattleInfo.ExportDamage)===b.Damage&&num(x.BattleInfo.BeatCnt)===b.Kills&&num(x.BattleInfo.BeatedCnt)===b.Deaths);method='personal-metrics';}if(matches.length!==1)throw Error('无法唯一识别本人，个人与队友统计不纳入此场');b.MyTeamPlayers[team.indexOf(matches[0])].IsSelf=true;own=[character(matches[0].BattleInfo,catalog)];scoreUser=matches[0].UserInfo;const mate=team.find(x=>x!==matches[0]);ally=[character(mate.BattleInfo,catalog)];const keys=['Uid','UID','RoleUid','UserUid','RoleId','RoleID','role_id','roleId','UserId','UserID','user_id','uid','Id'];outer:for(const obj of [mate.UserInfo,mate])for(const k of keys){const value=text(obj?.[k]);if(value&&value!=='0'){b.AllyUid=value;break outer;}}b.AllyName=text(mate.UserInfo?.Name);enemy=unique(b.EnemyTeamRoles);}if([12,22].includes(b.Mode)){b.ScoreBefore=scoreValue(scoreUser?.ScoreBefore);b.ScoreAfter=scoreValue(scoreUser?.ScoreAfter);}Object.assign(b,{MyRoles:own,EnemyRoles:enemy,AllyRoles:ally,IdentityMethod:method,DetailStatus:'ok',DetailError:''});}
function scoreValue(x){if(x==null||text(x).trim()==='')return null;const v=Number(x);return Number.isSafeInteger(v)&&v>=0&&v<=1000000?v:null;}
const metricFields=["ExportDamage","Debarrass","BeatCnt","BeatedCnt","BeatFreidnCnt","BeatAwakeCnt","AliveCnt"],detailFields=[...metricFields,'LockedDurationRatio'];
function metricValue(v){if(v==null||v==='')return null;const n=Number(v);return Number.isSafeInteger(n)&&n>=0?n:null;}
function lockValue(v){if(v==null||v==='')return null;const n=Number(v);return Number.isFinite(n)&&n>=0&&n<=10000?n:null;}
function playerInfo(user,roles,mode,isSelf,info){const metrics=Object.fromEntries(metricFields.map(k=>[k,metricValue(info?.[k])]));if(mode<20){metrics.ExportDamage=metricValue(info?.DamageCnt);metrics.BeatAwakeCnt=metricValue(info?.BeatAwakeAneryCnt);}return {...metrics,LockedDurationRatio:lockValue(user?.LockedDurationRatio),Uid:text(any(user,identityKeys)),Name:text(user?.Name),Roles:copy(roles),IsSelf:isSelf,ScoreBefore:[12,22].includes(mode)?scoreValue(user?.ScoreBefore):null,ScoreAfter:[12,22].includes(mode)?scoreValue(user?.ScoreAfter):null};}
function playerScoreCount(b){return [b.MyTeamPlayers,b.EnemyTeamPlayers].flat().reduce((n,p)=>n+(p.ScoreBefore!=null?1:0)+(p.ScoreAfter!=null?1:0)+detailFields.filter(k=>p[k]!=null).length,0);}
function mergePlayers(recent,prior){if(!recent.length)return copy(prior);const result=copy(recent);for(const p of result){const matches=prior.filter(q=>sameRoles(p.Roles,q.Roles)&&(p.Uid&&q.Uid?p.Uid===q.Uid:p.Name&&q.Name?p.Name===q.Name:false));if(matches.length!==1)continue;const q=matches[0];p.Uid=p.Uid||q.Uid;p.Name=p.Name||q.Name;p.IsSelf=p.IsSelf||q.IsSelf;for(const field of ['ScoreBefore','ScoreAfter',...detailFields])if(p[field]==null)p[field]=q[field];}return result;}
function validatePlayers(b){for(const key of ['MyTeamPlayers','EnemyTeamPlayers']){if(b[key]==null)b[key]=[];const ps=b[key],max=b.Mode<20?1:2;if(!Array.isArray(ps)||ps.length>max||(ps.length&&ps.length!==max))throw Error('队伍玩家人数无效');let self=0;for(const p of ps){if(!p||typeof p.Uid!=='string'||typeof p.Name!=='string'||typeof p.IsSelf!=='boolean'||!Array.isArray(p.Roles)||!p.Roles.length||p.Roles.length>(b.Mode<20?3:1)||p.Roles.some(r=>!r||typeof r.Id!=='string'||!r.Id||typeof r.Name!=='string'))throw Error('队伍玩家数据无效');if(p.IsSelf){self++;if(key==='EnemyTeamPlayers')throw Error('敌方玩家不能标记为本人');}for(const field of ['ScoreBefore','ScoreAfter']){if(p[field]==null)p[field]=null;else if(![12,22].includes(b.Mode)||scoreValue(p[field])!==p[field])throw Error('玩家分数字段无效');}for(const field of detailFields){if(p[field]==null)p[field]=null;else if((field==='LockedDurationRatio'?lockValue(p[field]):metricValue(p[field]))!==p[field])throw Error('玩家详细统计字段无效');}}if(self>1)throw Error('本人标记重复');}}
function validate(s){if(!s||s.Format!=='XZY-BattleStats'||s.Version!==1||!Array.isArray(s.Battles)||s.Battles.length>150000||!Number.isSafeInteger(s.SeasonStart)||!Number.isSafeInteger(s.SeasonEnd)||!Number.isSafeInteger(s.DataAsOf)||s.DataAsOf<0||s.SeasonStart<=0||s.SeasonEnd<=s.SeasonStart)throw Error('战绩文件格式不匹配');key(s);const ids=new Set();for(const b of s.Battles){if(!b||typeof b.Id!=='string'||!b.Id||b.Id.length>80||ids.has(b.Id)||!modes.includes(b.Mode)||!Number.isSafeInteger(b.Start)||b.Start<s.SeasonStart||b.Start>s.SeasonEnd||!['win','loss'].includes(b.Result))throw Error('战绩 ID、模式、时间或胜负无效 / 重复');ids.add(b.Id);for(const k of ['Damage','Kills','Deaths'])if(!Number.isSafeInteger(b[k])||b[k]<0)throw Error('伤害、击败或退场数无效');if(typeof b.Mvp!=='boolean')throw Error('MVP 字段无效');for(const k of ['ScoreBefore','ScoreAfter']){if(b[k]==null)b[k]=null;else if(![12,22].includes(b.Mode)||scoreValue(b[k])!==b[k])throw Error('天梯分数字段无效');}for(const k of ['MyRoles','EnemyRoles','AllyRoles','MyTeamRoles','EnemyTeamRoles']){if(!Array.isArray(b[k])||b[k].length>6||b[k].some(r=>!r||typeof r.Id!=='string'||!r.Id||typeof r.Name!=='string'))throw Error('角色字段缺失');}if(b.DetailStatus==='ok'&&(!b.MyRoles.length||!b.EnemyRoles.length))throw Error('个人角色数据缺失');if(b.TeamDetailStatus==='ok'&&(b.Mode<20||b.MyTeamRoles.length!==2||b.EnemyTeamRoles.length!==2))throw Error('队伍组合数据缺失');}for(const b of s.Battles)validatePlayers(b);s.Warnings=s.Warnings||[];s.ImportSources=s.ImportSources||[];if(!Array.isArray(s.Warnings)||s.Warnings.some(w=>typeof w!=='string')||!Array.isArray(s.ImportSources)||s.ImportSources.some(x=>!x||typeof x.Fingerprint!=='string'||!x.Fingerprint))throw Error('来源信息无效');return s;}
function key(s){if(!text(s.GameCode).trim()||!text(s.Uid).trim()||!Number.isSafeInteger(s.SeasonCode)||s.SeasonCode<=0)throw Error('缺少区服、账号 UID 或赛季编号，无法合并');return JSON.stringify([s.GameCode,s.Uid,String(s.SeasonCode),s.Demo?'demo':'real']);}
function decode(input,owned=false){const obj=typeof input==='string'?lossless(input):owned?input:copy(input);if(obj.Format==='XZY-BattleStats'){for(const b of obj.Battles||[]){Object.assign(b,{MyTeamRoles:b.MyTeamRoles||[],EnemyTeamRoles:b.EnemyTeamRoles||[],AllyRoles:b.AllyRoles||[],AllyUid:b.AllyUid||'',AllyName:b.AllyName||'',TeamDetailStatus:b.TeamDetailStatus||'pending'});if(b.Mode>20&&b.DetailStatus==='ok'&&!b.MyTeamRoles.length&&!b.EnemyTeamRoles.length&&b.MyRoles?.length===1&&b.AllyRoles.length===1&&[1,2].includes(b.EnemyRoles?.length)){b.MyTeamRoles=[...b.MyRoles,...b.AllyRoles];b.EnemyTeamRoles=b.EnemyRoles.length===1?[b.EnemyRoles[0],b.EnemyRoles[0]]:b.EnemyRoles.slice();b.TeamDetailStatus='ok';}}return validate(obj);}if(obj.Format!=='XZY-RawBattleStats'||obj.Version!==1||!Array.isArray(obj.Matches))throw Error('请选择官网导出助手或战绩分析软件的 JSON');const s={Format:'XZY-BattleStats',Version:1,Uid:text(obj.Uid),Name:text(obj.Name),GameCode:text(obj.GameCode),SeasonCode:num(obj.SeasonCode),SeasonName:text(obj.SeasonName),SeasonStart:num(obj.SeasonStart),SeasonEnd:num(obj.SeasonEnd),DataAsOf:num(obj.DataAsOf),SavedAt:'',ListComplete:bool(obj.ListComplete),Demo:!!obj.Demo,OfficialSummary:obj.OfficialSummary??null,OfficialSummaryAsOf:num(obj.OfficialSummaryAsOf,0),ListAudit:obj.ListAudit??null,ImportSources:[],Warnings:(obj.Warnings||[]).map(text),MergeNote:'',Battles:[]},catalog=new Map();catalogWalk(obj.Roles,catalog);for(const match of obj.Matches){const r=match.Row;if(!r)throw Error('逐场数据缺少 Row');const b={Id:text(r.BattleId),Mode:num(r.BattleType),Start:num(r.StartTime),Result:bool(r.BattleResult)?'win':'loss',Damage:num(r.TotalDamage,0),Kills:num(r.BeatHeroNum,0),Deaths:num(r.DeathHeroNum,0),Mvp:r.IsMvp==null?false:bool(r.IsMvp),MyRoles:[],EnemyRoles:[],AllyRoles:[],MyTeamRoles:[],EnemyTeamRoles:[],AllyUid:'',AllyName:'',DetailStatus:'pending',TeamDetailStatus:'pending',IdentityMethod:'',DetailError:''};try{if(!match.Detail)throw Error(match.Error||'官网未返回详情');detail(b,match.Detail,s,catalog);}catch(e){b.DetailStatus='error';b.DetailError=e.message;}s.Battles.push(b);}const missing=s.Battles.filter(b=>b.DetailStatus!=='ok').length;if(missing)s.Warnings.push(missing+' 场个人详情缺失或无法识别本人；仍计入总战绩，完整队伍可进入组合统计。');return validate(s);}
const quality=b=>(b.DetailStatus==='ok'?10000:0)+(b.TeamDetailStatus==='ok'?1:0)+(b.IdentityMethod==='uid'?1000:b.IdentityMethod==='name'?500:0)+(b.AllyUid?100:0)+(b.AllyName?10:0),sameRoles=(a,b)=>JSON.stringify(a.map(r=>r.Id).sort())===JSON.stringify(b.map(r=>r.Id).sort()),improved=(a,b)=>(a.DetailStatus!=='ok'&&b.DetailStatus==='ok')||(a.TeamDetailStatus!=='ok'&&b.TeamDetailStatus==='ok')||(!a.AllyUid&&b.AllyUid)||(!a.AllyName&&b.AllyName)||(a.ScoreAfter==null&&b.ScoreAfter!=null)||(playerScoreCount(b)>playerScoreCount(a));
function combine(old,incoming,shared=false){if(!shared)validate(incoming);if(!old)return {Data:shared?incoming:copy(incoming),Added:incoming.Battles.length,Duplicates:0,Improved:0,Retained:0};if(!shared)validate(old);if(key(old)!==key(incoming))throw Error('不同区服、账号或赛季不能合并');if(old.SeasonStart!==incoming.SeasonStart||old.SeasonEnd!==incoming.SeasonEnd)throw Error('同一赛季的起止时间冲突，本次未保存');const newer=incoming.DataAsOf>=old.DataAsOf,recent=newer?incoming:old,prior=newer?old:incoming,combined=shared?{...recent}:copy(recent);combined.Name=combined.Name||prior.Name;const at=s=>s.OfficialSummaryAsOf>0?s.OfficialSummaryAsOf:s.DataAsOf,summary=incoming.OfficialSummary&&(old.OfficialSummary==null||at(incoming)>=at(old))?incoming:old;combined.OfficialSummary=copy(summary.OfficialSummary??null);combined.OfficialSummaryAsOf=summary.OfficialSummary?at(summary):0;combined.ImportSources=[...new Map([...old.ImportSources,...incoming.ImportSources].map(x=>[x.Fingerprint,x])).values()].map(copy);combined.Warnings=[...new Set([...recent.Warnings,...prior.Warnings])];const rows=new Map(old.Battles.map(b=>[b.Id,shared?b:copy(b)])),inputIds=new Set(incoming.Battles.map(b=>b.Id)),result={Data:combined,Added:0,Duplicates:0,Improved:0,Retained:old.Battles.filter(b=>!inputIds.has(b.Id)).length};for(const b of incoming.Battles){const p=rows.get(b.Id);if(!p){rows.set(b.Id,shared?b:copy(b));result.Added++;continue;}result.Duplicates++;for(const k of ['Mode','Start','Result','Damage','Kills','Deaths','Mvp'])if(p[k]!==b[k])throw Error('对局 ID '+b.Id+' 的 '+k+' 冲突，本次未保存');if(shared&&JSON.stringify(p)===JSON.stringify(b))continue;const r=newer?b:p,e=newer?p:b,z=copy(quality(r)>=quality(e)?r:e);for(const source of [e,r])if(z.TeamDetailStatus!=='ok'&&source.TeamDetailStatus==='ok'){z.MyTeamRoles=copy(source.MyTeamRoles);z.EnemyTeamRoles=copy(source.EnemyTeamRoles);z.TeamDetailStatus='ok';}if(p.DetailStatus==='ok'&&b.DetailStatus==='ok'&&sameRoles(p.MyRoles,b.MyRoles)&&sameRoles(p.AllyRoles,b.AllyRoles)){z.AllyUid=r.AllyUid||e.AllyUid||'';z.AllyName=r.AllyName||e.AllyName||'';}for(const source of [r,e]){if(source.ScoreAfter!=null&&source.DetailStatus==='ok'&&sameRoles(source.MyRoles,z.MyRoles)){z.ScoreAfter=source.ScoreAfter;z.ScoreBefore=source.ScoreBefore??null;break;}}for(const field of ['MyRoles','EnemyRoles','AllyRoles','MyTeamRoles','EnemyTeamRoles'])for(const role of z[field])if(!role.Avatar){const match=[...r[field],...e[field]].find(x=>x.Id===role.Id&&x.Avatar);if(match)role.Avatar=match.Avatar;}z.MyTeamPlayers=mergePlayers(r.MyTeamPlayers,e.MyTeamPlayers);z.EnemyTeamPlayers=mergePlayers(r.EnemyTeamPlayers,e.EnemyTeamPlayers);const self=z.MyTeamPlayers.find(p=>p.IsSelf);if(self&&z.DetailStatus==='ok'&&sameRoles(self.Roles,z.MyRoles)){if(z.ScoreBefore==null)z.ScoreBefore=self.ScoreBefore;if(z.ScoreAfter==null)z.ScoreAfter=self.ScoreAfter;}if(improved(p,z))result.Improved++;rows.set(b.Id,z);}combined.Battles=[...rows.values()].sort((a,b)=>b.Start-a.Start||a.Id.localeCompare(b.Id));combined.MergeNote='新增 '+result.Added+' 场，重复 '+result.Duplicates+' 场，补全详情 '+result.Improved+' 场，保留此前独有 '+result.Retained+' 场；累计 '+combined.Battles.length+' 场。';combined.SavedAt=new Date().toISOString();validate(combined);return result;}
function empty(){return {Format:'XZY-BattleArchive',Version:1,Snapshots:[]};}
function archiveValidate(d){if(!d||d.Format!=='XZY-BattleArchive'||d.Version!==1||!Array.isArray(d.Snapshots)||d.Snapshots.length>500)throw Error('本机战绩库格式无效');const keys=new Set();for(const s of d.Snapshots){validate(s);const k=key(s);if(keys.has(k))throw Error('本机账号赛季重复');keys.add(k);}return d;}
function removeSources(db,keys){archiveValidate(db);if(!Array.isArray(keys)||!keys.length||keys.some(k=>typeof k!=='string'))throw Error('请选择要删除的赛季');const selected=new Set(keys),present=new Set(db.Snapshots.map(key));if([...selected].some(k=>!present.has(k)))throw Error('所选资料已变化，请重新选择');const next=copy(db);next.Snapshots=next.Snapshots.filter(s=>!selected.has(key(s)));return archiveValidate(next);}
function importFiles(db,files,options={}){
 archiveValidate(db);const d={...db,Snapshots:db.Snapshots.slice()},index=new Map(d.Snapshots.map((s,i)=>[key(s),i])),results=[],accepted=[],errors=[];
 for(let f=0;f<files.length;f++){try{
  options.progress?.(f,files.length,'parse');const file=typeof files[f]==='string'?{Text:files[f]}:files[f],obj=lossless(file.Text),incoming=obj.Format==='XZY-BattleArchive'?archiveValidate(obj).Snapshots:[decode(obj,true)],staged=new Map(),current=[];
  options.progress?.(f,files.length,'merge');for(const s of incoming){const fingerprint=file.Fingerprint||'';if(fingerprint&&!s.ImportSources.some(x=>x.Fingerprint===fingerprint))s.ImportSources.push({Fingerprint:fingerprint,DataAsOf:s.DataAsOf,ImportedAt:new Date().toISOString(),Records:s.Battles.length,ListComplete:s.ListComplete});const k=key(s),at=index.get(k),old=staged.has(k)?staged.get(k):at==null?null:d.Snapshots[at],r=combine(old,s,true);staged.set(k,r.Data);current.push(r);}
  const newKeys=[...staged.keys()].filter(k=>!index.has(k));if(d.Snapshots.length+newKeys.length>500)throw Error('本机战绩库格式无效');for(const [k,value] of staged){let at=index.get(k);if(at==null){at=d.Snapshots.length;index.set(k,at);d.Snapshots.push(value);}else d.Snapshots[at]=value;}
  results.push(...current);accepted.push(f);options.progress?.(f+1,files.length,'done');
 }catch(e){if(!options.continueOnError)throw e;errors.push({Index:f,Message:e.message});}}
 d.Snapshots.sort((a,b)=>b.SeasonStart-a.SeasonStart||b.DataAsOf-a.DataAsOf);return {Data:d,Results:results,Accepted:accepted,Errors:errors};
}
function importText(db,input,fingerprint){return importFiles(db,[{Text:input,Fingerprint:fingerprint}]);}

const rows=(s,m)=>s.Battles.filter(b=>m===0||b.Mode===m),rate=(w,n)=>n?(100*w/n).toFixed(2)+'%':'—',hasTeam=b=>b.Mode>20&&b.TeamDetailStatus==='ok'&&b.MyTeamRoles.length===2&&b.EnemyTeamRoles.length===2,teamName=rs=>rs.slice().sort((a,b)=>a.Id.localeCompare(b.Id)).map(r=>r.Name).join(' + ');
function counts(bs){const Wins=bs.filter(b=>b.Result==='win').length;return {Games:bs.length,Wins,Losses:bs.length-Wins,Rate:rate(Wins,bs.length)};}
function group(bs,keyFn,baseFn){const map=new Map();for(const b of bs){const k=keyFn(b);if(!map.has(k))map.set(k,{...baseFn(b),Games:0,Wins:0});const r=map.get(k);r.Games++;if(b.Result==='win')r.Wins++;}return [...map.values()].map(r=>({...r,Losses:r.Games-r.Wins,Rate:rate(r.Wins,r.Games)})).sort((a,b)=>b.Games-a.Games||b.Wins-a.Wins);}
function roles(s,m){const bs=rows(s,m).filter(b=>b.DetailStatus==='ok').flatMap(b=>unique(b.MyRoles).map(r=>({...b,role:r})));const scores=new Map();for(const b of bs){if(!scores.has(b.role.Id))scores.set(b.role.Id,{ScoreDelta:null,ScoreRecorded:0,ScoreGames:0});const score=scores.get(b.role.Id);if([12,22].includes(b.Mode)){score.ScoreGames++;if(Number.isSafeInteger(b.ScoreBefore)&&Number.isSafeInteger(b.ScoreAfter)){score.ScoreRecorded++;score.ScoreDelta=(score.ScoreDelta??0)+b.ScoreAfter-b.ScoreBefore;}}}return group(bs,b=>b.role.Id,b=>({Role:b.role})).map(r=>({...r,...scores.get(r.Role.Id)}));}
function pairs(s,m){const bs=rows(s,m).filter(b=>b.DetailStatus==='ok').flatMap(b=>unique(b.MyRoles).flatMap(mine=>unique(b.EnemyRoles).map(enemy=>({...b,mine,enemy}))));return group(bs,b=>JSON.stringify([b.mine.Id,b.enemy.Id]),b=>({Mine:b.mine,Enemy:b.enemy}));}
function mateKey(b){const uid=text(b.AllyUid).trim();return JSON.stringify([b.ViewGameCode||'',uid?'uid':'name',uid||b.AllyName||'']);}
function matchesMate(b,value){return !value||(value.startsWith('@mate:')?mateKey(b)===value.slice(6):b.AllyUid===value||b.AllyName===value);}
function playerChoices(stats, prefix) {
 const totals = new Map(), seen = new Map();
 for (const row of stats) totals.set(row.Name, (totals.get(row.Name) || 0) + 1);
 // Keep the original order for ties in the stats list.
 const choices = stats.slice().sort((a,b) => b.Games - a.Games || a.Name.localeCompare(b.Name) || a.Identity.localeCompare(b.Identity));
 return choices.map(row => {
  const index = (seen.get(row.Name) || 0) + 1;
  seen.set(row.Name, index);
  const suffix = totals.get(row.Name) > 1 ? '（同名 ' + index + '）' : '';
  return {Value: prefix + row.Identity, Name: row.Name + suffix, Games: row.Games};
 });
}
function mateChoices(s,m){return playerChoices(mates(s,m),'@mate:');}
function aggregate(sources){
 if(!sources.length)return null;
 const unique=new Map();
 for(const source of sources){
  // Validation normalizes missing fields. Only mutate our own copy.
  const s=validate(copy(source)),k=key(s),prior=unique.get(k);
  unique.set(k,prior?combine(prior,s).Data:s);
 }
 const ss=[...unique.values()].sort((a,b)=>key(a).localeCompare(key(b)));
 if(ss.some(s=>s.Demo)&&ss.some(s=>!s.Demo))throw Error('演示数据与真实数据不能一起汇总');
 const battles=[];
 for(const s of ss){
  const sourceKey=key(s),sourceLabel=s.Name+' / '+s.SeasonName+' / '+s.GameCode;
  for(const b of s.Battles){
   const row=copy(b);
   row.Id=JSON.stringify([sourceKey,b.Id]);
   row.OriginalId=b.Id;
   row.ViewSourceKey=sourceKey;
   row.ViewSourceLabel=sourceLabel;
   row.ViewGameCode=s.GameCode;
   battles.push(row);
  }
 }
 return {Format:'XZY-BattleView',IsAggregate:true,ViewSources:ss,Uid:'',Name:new Set(ss.map(s=>s.GameCode+'|'+s.Uid)).size+' 个账号',GameCode:'多区服',SeasonCode:0,SeasonName:'跨账号 / 赛季汇总',SeasonStart:Math.min(...ss.map(s=>s.SeasonStart)),SeasonEnd:Math.max(...ss.map(s=>s.SeasonEnd)),DataAsOf:Math.max(...ss.map(s=>s.DataAsOf)),ListComplete:ss.every(s=>s.ListComplete),Demo:ss[0].Demo,OfficialSummary:null,ImportSources:ss.flatMap(s=>s.ImportSources),Warnings:['按账号记录累计；同一对局若被多个账号导入，各账号分别计一次。',...ss.flatMap(s=>s.Warnings.map(w=>s.Name+' / '+s.SeasonName+'：'+w))],MergeNote:'',Battles:battles};}

function teams(s,m,versus,filter={}){const bs=rows(s,m).filter(b=>hasTeam(b)&&(!filter.mine||b.MyRoles.some(r=>r.Id===filter.mine))&&(!filter.ally||b.AllyRoles.some(r=>r.Id===filter.ally))&&matchesMate(b,filter.mate||''));return group(bs,b=>JSON.stringify([b.MyTeamRoles.map(r=>r.Id).sort(),versus?b.EnemyTeamRoles.map(r=>r.Id).sort():[]]),b=>({Mine:b.MyTeamRoles,Enemy:versus?b.EnemyTeamRoles:[]}));}
function mateSummary(s,m,filter=''){
 const groups=new Map(),players=[];
 let total=0,recorded=0;
 for(const b of s.Battles){
  if(m===0||b.Mode===m)total++;
  if(b.Mode<=20||b.DetailStatus!=='ok'||(!text(b.AllyUid).trim()&&!text(b.AllyName).trim()))continue;
  const k=mateKey(b);
  if(!groups.has(k))groups.set(k,[]);
  groups.get(k).push(b);
 }
 for(const [Identity,history] of groups){
  const bs=playerGames(history,m);
  if(!bs.length)continue;
  recorded+=bs.length;
  const b=bs[0],Uid=text(b.AllyUid).trim();
  const player={Identity,GameCode:b.ViewGameCode||'',Uid,Basis:Uid?'UID':'昵称',...playerNames(history,Uid,x=>x.AllyName)};
  if(filter&&!(filter.startsWith('@mate:')?Identity===filter.slice(6):Uid===filter||playerNameMatches(player,filter)))continue;
  const Roles=group(bs.flatMap(b=>unique(b.AllyRoles).map(role=>({...b,role}))),b=>b.role.Id,b=>({Role:b.role}));
  players.push({...counts(bs),...player,Roles});
 }
 players.sort((a,b)=>b.Games-a.Games||b.Wins-a.Wins);
 return {Total:total,Recorded:recorded,Players:players};
}
function mates(s,m,filter=''){return mateSummary(s,m,filter).Players;}

function coverage(s,m){if(s.IsAggregate){const parts=s.ViewSources.map(x=>({Source:x,Coverage:coverage(x,m)}));return {Total:rows(s,m).length,Official:null,OfficialRate:null,Mismatch:parts.some(x=>x.Coverage.Mismatch),Text:'按账号记录累计，共 '+rows(s,m).length+' 场；同一局在不同账号中分别计数。'+parts.map(x=>x.Source.Name+' / '+x.Source.SeasonName+'：'+x.Coverage.Text).join(' ')};}if(m===0){const parts=modes.map(x=>coverage(s,x));return {Total:s.Battles.length,Official:null,OfficialRate:null,Mismatch:parts.some(x=>x.Mismatch),Text:'四模式合计 '+s.Battles.length+' 场（实际已取得逐场记录）。'+parts.map((x,i)=>label(modes[i])+'：'+x.Text).join(' ')};}const total=rows(s,m).length,summary=m===12?s.OfficialSummary?.T1:m===22?s.OfficialSummary?.T2:null;let Official=null,OfficialRate=null;if(summary?.TotalCnt!=null&&/^\d+$/.test(text(summary.TotalCnt))&&Number(summary.TotalCnt)<=2147483647)Official=Number(summary.TotalCnt);if(summary?.WinRate!=null&&text(summary.WinRate).trim()!==''&&Number.isFinite(Number(summary.WinRate))&&Number(summary.WinRate)>=0&&Number(summary.WinRate)<=1)OfficialRate=Number(summary.WinRate)*100;const mismatch=Official!=null&&(Official!==total||(total>0&&OfficialRate!=null&&Math.abs(100*rows(s,m).filter(b=>b.Result==='win').length/total-OfficialRate)>.0051));return {Total:total,Official,OfficialRate,Mismatch:mismatch,Text:Official==null?'仅统计已取得逐场记录；未取得此模式的可核对汇总。':'官网 '+Official+' 场'+(OfficialRate==null?'':' / 胜率 '+OfficialRate.toFixed(2)+'%')+'；已取得 '+total+' 场'+(Official>total?'，缺少 '+(Official-total)+' 场':Official<total?'，比汇总多 '+(total-Official)+' 场':'，场数一致')+(mismatch&&Official===total?'；胜率与官网汇总不一致':'')+'。'};}
function csv(s,kind,aggregate=false){const quote=x=>{let v=text(x);if(/^[=+\-@\t\r]/.test(v))v="'"+v;return '"'+v.replace(/"/g,'""')+'"';};let header,data=[];if(kind==='pairs'){header=['模式','我方角色','敌方阵容角色','样本场数','胜场','负场','胜率','口径','赛季','数据范围核对'];for(const m of aggregate?[0]:modes)for(const r of pairs(s,m))data.push([label(m),r.Mine.Name,r.Enemy.Name,r.Games,r.Wins,r.Losses,r.Rate,m===0?'四模式角色共同出现的整场结果（1v1阵容 / 2v2本人）':m<20?'双方出战阵容角色共同出现的整场结果':'本人角色与敌方阵容角色共同出现的整场结果',s.SeasonName,coverage(s,m).Text]);}else if(kind==='teams'){header=['模式','统计类型','我方组合','敌方组合','样本场数','胜场','负场','胜率','赛季','数据范围核对'];for(const m of aggregate?[0]:[21,22])for(const v of [false,true])for(const r of teams(s,m,v))data.push([label(m),v?'组合对位':'组合表现',teamName(r.Mine),teamName(r.Enemy),r.Games,r.Wins,r.Losses,r.Rate,s.SeasonName,coverage(s,m).Text]);}else{header=['模式','队友昵称','共同场数','胜场','负场','胜率','队友角色场数与胜率','赛季','数据范围核对'];for(const m of aggregate?[0]:[21,22])for(const r of mates(s,m))data.push([label(m),r.Name,r.Games,r.Wins,r.Losses,r.Rate,r.Roles.map(x=>x.Role.Name+' '+x.Games+' 场 / '+x.Rate).join('；'),s.SeasonName,coverage(s,m).Text]);}return '\ufeff'+[header,...data].map(r=>r.map(quote).join(',')).join('\r\n');}

function sortStats(list,field='Games',direction='desc'){const sign=direction==='asc'?1:-1;return list.slice().sort((a,b)=>{const av=field==='WinRate'?(a.Games?a.Wins/a.Games:null):a.Games,bv=field==='WinRate'?(b.Games?b.Wins/b.Games:null):b.Games;if(av==null)return bv==null?0:1;if(bv==null)return -1;return sign*(av-bv)||b.Games-a.Games||b.Wins-a.Wins;});}
const beijingDate=n=>new Date(n*1000+8*3600000).toISOString().slice(0,10);
function scoreSeries(s,m){if(![12,22].includes(m))return [];const all=rows(s,m),totals=new Map();for(const b of all){const date=beijingDate(b.Start);totals.set(date,(totals.get(date)||0)+1);}const bs=all.filter(b=>b.DetailStatus==='ok'&&b.ScoreAfter!=null).slice().sort((a,b)=>a.Start-b.Start||a.Id.localeCompare(b.Id)),days=new Map();for(const b of bs){const date=beijingDate(b.Start);let day=days.get(date);if(!day){day={Date:date,Before:b.ScoreBefore,After:b.ScoreAfter,Start:b.Start,End:b.Start,Recorded:0,Wins:0};days.set(date,day);}day.After=b.ScoreAfter;day.End=b.Start;day.Recorded++;if(b.Result==='win')day.Wins++;}return [...days.values()].map(day=>({...day,Mode:m,Delta:day.Before==null?null:day.After-day.Before,Total:totals.get(day.Date)||0}));}
function scoreCsv(s){
 const lines=[['日期（北京时间）','模式','当日首个有分数记录的战前分数','当日最后有分数记录的战后分数','首个至最后分数记录变化','有分数记录数','已取得总场数','赛季','口径','当日胜场','当日胜率']];
 for(const m of [12,22]){const scored=new Map(scoreSeries(s,m).map(d=>[d.Date,d])),groups=new Map();for(const b of rows(s,m)){const date=beijingDate(b.Start);if(!groups.has(date))groups.set(date,[]);groups.get(date).push(b);}for(const [date,bs] of [...groups].sort((a,b)=>a[0].localeCompare(b[0]))){const d=scored.get(date),c=counts(bs);lines.push([date,label(m),d?.Before??'',d?.After??'',d?.Delta??'',d?.Recorded??0,c.Games,s.SeasonName,'仅来自本人已取得对局的实际分数，缺少日期不插值',c.Wins,c.Rate]);}}
 return '\ufeff'+lines.map(r=>r.map(v=>{let t=String(v);if(typeof v==='string'&&/^[=+\-@\t\r]/.test(t))t="'"+t;return '"'+t.replace(/"/g,'""')+'"';}).join(',')).join('\r\n');
}

function opponentKey(b,p,region){const uid=text(p.Uid).trim();return JSON.stringify([b.ViewGameCode||region||'',uid?'uid':'name',uid||p.Name||'']);}
// The selected seasons supply names across modes. Search only after grouping by identity.
function playerGames(history,mode){
 if(mode!==0&&!history.some(b=>b.Mode===mode))return [];
 history.sort((a,b)=>b.Start-a.Start||text(a.Id).localeCompare(text(b.Id)));
 return mode===0?history:history.filter(b=>b.Mode===mode);
}
function playerNames(history,uid,nameOf){
 const names=new Set();
 for(const item of history){
  const name=text(nameOf(item)).trim();
  if(name&&name!==uid)names.add(name);
 }
 const [Name='未知昵称',...FormerNames]=names;
 return {Name,FormerNames};
}
function playerNameMatches(row,query){
 const key=query.toLocaleLowerCase();
 return !key||row.Name.toLocaleLowerCase().includes(key)||row.FormerNames.some(n=>n.toLocaleLowerCase().includes(key));
}
function opponents(s,m,filter=''){
 const groups=new Map();
 // Names span the selected seasons. Only encounters in the chosen mode count toward the stats.
 for(const b of s.Battles){
  const uniquePlayers=new Map((b.EnemyTeamPlayers||[]).filter(p=>text(p.Uid).trim()||text(p.Name).trim()).map(p=>[opponentKey(b,p,s.GameCode),p]));
  for(const [identity,p] of uniquePlayers){
   if(!groups.has(identity))groups.set(identity,[]);
   groups.get(identity).push({Player:p,Result:b.Result,Start:b.Start,Id:b.Id,Mode:b.Mode});
  }
 }
 const result=[];
 for(const [Identity,history] of groups){
  const bs=playerGames(history,m);
  if(!bs.length)continue;
  const Uid=text(bs[0].Player.Uid).trim();
  const row={Identity,Uid,Basis:Uid?'UID':'昵称',...playerNames(history,Uid,x=>x.Player.Name)};
  if(filter&&!(filter.startsWith('@opponent:')?Identity===filter.slice(10):playerNameMatches(row,filter)))continue;
  const Roles=group(bs.flatMap(b=>unique(b.Player.Roles).map(role=>({...b,role}))),x=>x.role.Id,x=>({Role:x.role}));
  result.push({...counts(bs),...row,Roles});
 }
 return result.sort((a,b)=>b.Games-a.Games||a.Name.localeCompare(b.Name));
}
function opponentChoices(s,m,stats=opponents(s,m)){return playerChoices(stats,'@opponent:');}
root.Battle={removeSources,opponents,playerNameMatches,opponentKey,opponentChoices,aggregate,mateKey,matchesMate,mateChoices,copy,label,modes,lossless,decode,validate,key,combine,empty,archiveValidate,importFiles,importText,rows,rate,counts,roles,pairs,teams,mateSummary,mates,hasTeam,teamName,coverage,csv,sortStats,scoreSeries,scoreCsv,beijingDate};if(typeof module!=='undefined')module.exports=root.Battle;
})(typeof window==='undefined'?globalThis:window);
