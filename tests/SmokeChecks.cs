using System;using System.IO;using System.Collections.Generic;using System.Linq;
namespace XzyBattleStats {static class SmokeChecks {
 static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
 static void RejectDocument(string path,string json,string label){
  File.WriteAllText(path,json);
  try{Stats.DecodeMany(path);}catch(Exception){return;}
  throw new Exception("accepted invalid document: "+label);
 }
 static void CheckDecode(Snapshot demo){
  string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"compatibility.json");
  var old=Merge.Combine(null,demo).Data;
  old.Name="星の翼 · \"测试\"";old.Uid="000123456789";
  old.OfficialSummary=new {name="天梯",scores=new object[]{0,12.5,null,true}};
  old.ListAudit=new {pages=new[]{new {last="1790000000000000001"}}};
  var row=old.Battles.First(b=>b.Mode==22&&b.DetailStatus=="ok");
  row.Id="1790000000000000001";
  row.MyTeamRoles.Clear();row.EnemyTeamRoles.Clear();row.TeamDetailStatus="pending";
  row.MyTeamPlayers=null;old.Warnings=null;
  string payload=J.Json.Serialize(old);
  File.WriteAllText(path,payload,new System.Text.UTF8Encoding(true));
  var reference=Storage.Load(path);
  var single=Stats.Decode(path);
  var many=Stats.DecodeMany(path).Single();
  var archive=new SnapshotArchive{Snapshots=new List<Snapshot>{old}};
  File.WriteAllText(path,J.Json.Serialize(archive));
  var restored=Stats.DecodeMany(path).Single();
  foreach(var s in new[]{single,many,restored}){
   Check(s.Name==old.Name&&s.Uid==old.Uid&&s.Warnings.Count==0,"preserve strings and normalize legacy fields");
   var b=s.Battles.Single(x=>x.Id==row.Id);
   Check(b.TeamDetailStatus=="ok"&&b.MyTeamRoles.Count==2&&b.EnemyTeamRoles.Count==2&&b.MyTeamPlayers.Count==0,"upgrade old teams");
   Check(J.Json.Serialize(s.OfficialSummary)==J.Json.Serialize(reference.OfficialSummary)&&J.Json.Serialize(s.ListAudit)==J.Json.Serialize(reference.ListAudit),"nested metadata preserved");
  }
  RejectDocument(path,payload.Substring(0,payload.Length-1),"truncated");
  RejectDocument(path,payload.Replace("XZY-BattleStats","Other"),"wrong format");
  RejectDocument(path,J.Json.Serialize(new SnapshotArchive{Version=2}),"future archive");
  var empty=new Snapshot{Uid=old.Uid,GameCode=old.GameCode,SeasonCode=1,SeasonStart=1,SeasonEnd=2};
  var limit=new SnapshotArchive{Snapshots=Enumerable.Repeat(empty,500).ToList()};
  File.WriteAllText(path,J.Json.Serialize(limit));
  Check(Stats.DecodeMany(path).Count==500,"archive at limit");
  limit.Snapshots.Add(empty);
  RejectDocument(path,J.Json.Serialize(limit),"archive over limit");
  old.Uid="";RejectDocument(path,J.Json.Serialize(archive),"missing archive identity");
  old.Uid=demo.Uid;row.Result="invalid";
  RejectDocument(path,J.Json.Serialize(old),"single result");
  RejectDocument(path,J.Json.Serialize(archive),"archive result");
  Console.WriteLine("PASS JSON compatibility, old teams, long IDs, nested metadata and rejection checks.");
 }
 static void CheckMerge(Snapshot demo){
  var a=Merge.Combine(null,demo).Data;
  a.ListAudit=J.Json.DeserializeObject("{\"key\":1}");
  a.OfficialSummary=J.Json.DeserializeObject("{\"score\":7}");
  a.ImportSources.Add(new ImportSource{Fingerprint="sample"});
  var row=a.Battles.First(x=>x.Mode==22&&x.MyTeamPlayers.Count==2);
  row.ViewSourceKey="temporary";
  var b=Merge.Combine(null,a).Data;
  var same=b.Battles.Single(x=>x.Id==row.Id);
  Check(same.ViewSourceKey==""&&b.ViewSources==null,"do not persist view labels");
  row.ScoreAfter=null;row.MyTeamPlayers[0].ExportDamage=500;row.AllyUid="";
  same.ScoreAfter=8888;same.MyTeamPlayers[0].ExportDamage=null;same.AllyUid="ally";
  string left=J.Json.Serialize(a),right=J.Json.Serialize(b);
  var merged=Merge.Combine(a,b);
  var output=merged.Data.Battles.Single(x=>x.Id==row.Id);
  Check(merged.Improved==1&&output.ScoreAfter==8888&&output.MyTeamPlayers[0].ExportDamage==500&&output.AllyUid=="ally","duplicate detail completion");
  output.MyRoles[0].Name="changed";output.MyTeamPlayers[0].Roles[0].Id="changed";
  output.EnemyTeamPlayers[0].Name="changed";output.MyTeamRoles.Clear();
  merged.Data.Warnings.Add("changed");merged.Data.ImportSources.Last().Fingerprint="changed";
  ((Dictionary<string,object>)merged.Data.OfficialSummary)["score"]=0;
  ((Dictionary<string,object>)merged.Data.ListAudit)["key"]=0;
  foreach(var input in new[]{a,b}){
   var originalRow=input.Battles.Single(x=>x.Id==row.Id);
   Check(originalRow.MyRoles[0].Name!="changed"&&originalRow.MyTeamPlayers[0].Roles[0].Id!="changed"&&originalRow.EnemyTeamPlayers[0].Name!="changed"&&originalRow.MyTeamRoles.Count==2,"merged rows must not alias input data");
   Check(!input.Warnings.Contains("changed")&&input.ImportSources.Last().Fingerprint=="sample"&&J.Str(input.OfficialSummary,"score")=="7"&&J.Str(input.ListAudit,"key")=="1","merged metadata must not alias input data");
  }
  string root=AppDomain.CurrentDomain.BaseDirectory,cache=Path.Combine(root,"cache");
  string first=Path.Combine(root,"first.json"),second=Path.Combine(root,"second.json");
  File.WriteAllText(first,left);File.WriteAllText(second,right);
  var batch=Archive.Import(cache,new[]{first,second}).Single();
  Check(batch.Added==32&&batch.Duplicates==32&&batch.Improved==1,"multi-file counters");
  var saved=Directory.GetFiles(cache,"*.json").Single();string original=File.ReadAllText(saved);
  var other=Merge.Combine(null,b).Data;other.Uid="DEMO-OTHER";
  same.Damage++;
  File.WriteAllText(second,J.Json.Serialize(new SnapshotArchive{Snapshots=new List<Snapshot>{other,b}}));
  bool conflict=false;
  try{Archive.Import(cache,new[]{second});}catch(Exception e){conflict=e.Message.Contains(row.Id);}
  Check(conflict&&Directory.GetFiles(cache,"*.json").Length==1&&File.ReadAllText(saved)==original,"cross-account conflict must stop before writes");
  Console.WriteLine("PASS merge isolation, detail completion, batch counters, conflict before writes.");
 }
 static void CheckMateNames(){
  var data=new Snapshot{GameCode="XZY"};
  Action<int,string,int,string,string> add=(start,name,mode,uid,region)=>{
   data.Battles.Add(new Battle{Id=start.ToString(),Start=start,Mode=mode,Result=start==1?"win":"loss",DetailStatus="ok",
    AllyName=name,AllyUid=uid,ViewGameCode=region,AllyRoles=new List<Role>{new Role{Id="1",Name="小玲"}}});
  };
  add(1,"BlueSTAR",22,"88001","XZY");add(6,"最新昵称",21,"88001","XZY");add(3,"BlueSTAR",22,"88001","XZY");
  add(2,"早期昵称",22,"88001","XZY");add(4,"最新昵称",22,"88001","XZY");add(5,"最近旧名",22,"88001","XZY");
  add(7,"88001",22,"88001","XZY");add(8,"  ",22,"88001","XZY");add(9,"另一区服",22,"88001","JP");
  add(10,"其他队友",22,"88002","XZY");add(11,"独立甲",22,"","XZY");add(12,"独立乙",22,"","XZY");
  var row=Stats.Teammates(data,22,"star").Single();
  Check(row.Name=="最新昵称"&&row.FormerNames.SequenceEqual(new[]{"最近旧名","BlueSTAR","早期昵称"}),"mate alias order");
  Check(row.Games==7&&row.Wins==1&&row.RoleRows.Single().Games==7,"mate alias counts");
  Check(Stats.Teammates(data,22,"最新").Single().Games==7&&Stats.Teammates(data,21,"star").Single().Games==1,"mate alias search");
  Check(Stats.Teammates(data,0,"star").Single().Games==8&&Stats.Teammates(data,22).Count==5,"mate mode and identity isolation");
  Check(!row.DisplayName.Contains("88001")&&Stats.Teammates(data,22,"@mate:"+row.Identity).Single().Games==7,"private mate identity");
 }
 static void CheckOpponentNames(){
  var data=new Snapshot{GameCode="XZY"};
  Action<int,string,int,string,string> add=(start,name,mode,uid,region)=>{
   var player=new Player{Uid=uid,Name=name};
   data.Battles.Add(new Battle{Start=start,Id=start.ToString(),Mode=mode,ViewGameCode=region,
    Result="win",EnemyTeamPlayers=new List<Player>{player,player}});
  };
  add(1,"First",22,"88001","XZY");add(5,"现在",11,"88001","XZY");add(4,"First",22,"88001","XZY");
  add(2,"现在",22,"88001","XZY");add(3,"旧名",22,"88001","XZY");add(6,"  ",22,"88001","XZY");
  add(7,"88001",22,"88001","XZY");add(8,"其他区",22,"88001","JP");add(9,"First",22,"88002","XZY");
  add(10,"First",22,"","XZY");add(11,"其他人",22,"","XZY");
  var row=OpponentStats.Rows(data,22,"旧名").Single();
  Check(row.Name=="现在"&&row.FormerNames.SequenceEqual(new[]{"First","旧名"}),"ordered unique opponent names");
  Check(row.Games==6&&row.Wins==6&&OpponentStats.Rows(data,0,"旧名").Single().Games==7,"mode-specific opponent counts");
  Check(OpponentStats.Rows(data,11,"first").Single().Games==1&&OpponentStats.Rows(data,22,"first").Count==3,"name search and separate identities");
  Check(!row.DisplayName.Contains("88001")&&OpponentStats.Rows(data,22,"88001").Count==0,"opponent UID hidden");
 }
 static void Main(string[] args){try{CheckMateNames();CheckOpponentNames();var s=Stats.Decode(args[0]);Check(s.Demo&&s.Uid.StartsWith("DEMO")&&s.Battles.Count==32,"synthetic fixture only");foreach(int mode in Stats.Modes)Check(s.Battles.Count(b=>b.Mode==mode)==8,"four independent modes");CheckDecode(s);CheckMerge(s);var merged=Merge.Combine(s,s);Check(merged.Data.Battles.Count==32,"repeat import does not duplicate records");Check(Stats.Teammates(s,0).Sum(x=>x.Games)==16,"teammate total excludes 1v1");Check(OpponentStats.Rows(s,0).Sum(x=>x.Games)==48,"each opponent counted per battle");Check(Stats.Teammates(s,0).All(t=>t.RoleRows.Sum(r=>r.Games)==t.Games),"teammate role totals");Check(s.Battles.Where(b=>b.Mode==11||b.Mode==21).All(b=>!b.ScoreAfter.HasValue),"matching is not a ranked score");Check(!Stats.TeammateCsv(s,true).Contains("UID"),"teammate CSV hides IDs");Console.WriteLine("PASS synthetic desktop fixture, four modes, repeat merge, teammate/character/opponent counts, ranked score semantics and CSV privacy.");}catch(Exception e){Console.Error.WriteLine(e.Message);Environment.ExitCode=1;}}
}}
