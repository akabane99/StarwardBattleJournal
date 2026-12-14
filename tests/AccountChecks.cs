using System;using System.Collections.Generic;using System.Drawing;using System.IO;using System.Linq;using System.Reflection;using System.Windows.Forms;
namespace XzyBattleStats {static class AccountChecks {
 static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
 static Snapshot Copy(Snapshot s,string uid,string game,int season){var c=J.Json.Deserialize<Snapshot>(J.Json.Serialize(s));c.Uid=uid;c.Name="同名账号";c.GameCode=game;c.SeasonCode=season;c.SeasonName="S"+season;return c;}
 static FieldInfo Field(string name){return typeof(NativeForm).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic);}
 static void CheckPageLoading(Snapshot demo){
  var a=Copy(demo,"TEST-A","XZY",14);var b=Copy(demo,"TEST-B","XZYJP",15);
  b.Battles=b.Battles.Where(x=>x.Mode==22).Take(2).ToList();
  foreach(var row in b.Battles){row.AllyName="新队友";row.AllyUid="new";foreach(var p in row.EnemyTeamPlayers)p.Name="新对手";}
  using(var f=new NativeForm(false,null,null)){
   var tabs=(TabControl)Field("modernTabs").GetValue(f);
   Func<string,DataGridView> grid=name=>(DataGridView)Field(name).GetValue(f);
   var records=(RecordCanvas)Field("recordsCanvas").GetValue(f);
   Action<Snapshot> refresh=s=>{Field("data").SetValue(f,s);typeof(NativeForm).GetMethod("Render",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(f,null);};
   refresh(a);f.StartPosition=FormStartPosition.Manual;f.Location=new Point(-32000,-32000);f.ShowInTaskbar=false;f.Show();Application.DoEvents();
   Check(grid("roles").Rows.Count>0&&records.Rows.Count==0,"start on overview only");
   foreach(var name in new[]{"teamOverall","teammates","opponents","pairs","rankGrid"})Check(grid(name).DataSource==null,"unopened "+name);
   tabs.SelectedIndex=4;var first=grid("opponents").DataSource;
   Check(first!=null&&grid("opponents").Rows.Count>0,"first opponent visit");
   tabs.SelectedIndex=1;Check(records.Rows.Count==8,"first records visit");
   tabs.SelectedIndex=4;Check(grid("opponents").DataSource==first,"reuse when scope unchanged");
   tabs.SelectedIndex=7;refresh(b);
   Check(grid("opponents").DataSource==first&&records.Rows.Count==0,"defer inactive grids, release old battles");
   ((ComboBox)Field("sortChoice").GetValue(f)).SelectedIndex=1;
   tabs.SelectedIndex=4;
   Check(grid("opponents").DataSource!=first&&grid("opponents").Rows.Count>0&&grid("opponents").Rows.Cast<DataGridViewRow>().All(r=>Convert.ToString(r.Cells[1].Value)=="新对手"),"new account visible on first visit");
   tabs.SelectedIndex=3;Check(grid("teammates").Rows.Count==1&&Convert.ToString(grid("teammates").Rows[0].Cells[0].Value)=="新队友","new teammate");
   tabs.SelectedIndex=2;Check(grid("teamOverall").Rows.Count>0,"team combinations");
   tabs.SelectedIndex=1;Check(records.Rows.Count==2,"new records");
   tabs.SelectedIndex=7;b.Battles.RemoveAt(0);refresh(b);
   tabs.SelectedIndex=1;Check(records.Rows.Count==1,"same snapshot refreshed");
   tabs.SelectedIndex=7;refresh(Aggregation.Create(new[]{a,b}));
   tabs.SelectedIndex=1;Check(records.Rows.Count==9,"aggregate view");
   tabs.SelectedIndex=7;refresh(null);
   foreach(int page in new[]{0,1,2,3,4,5})tabs.SelectedIndex=page;
   Check(records.Rows.Count==0,"no records after last account removed");
   foreach(var name in new[]{"roles","scoreTable","teamOverall","teamPairs","teammates","mateRoles","opponents","opponentRoles","pairs"})Check(grid(name).Rows.Count==0,"no stale rows in "+name);
   f.Close();
  }
 }
 static void CheckIndexedImport(string folder,Snapshot demo){
  var a=Copy(demo,"DEMO-A","XZY",15);var b=Copy(demo,"DEMO-B","XZY",15);
  var region=Copy(demo,"DEMO-A","XZYJP",15);var older=Copy(demo,"DEMO-A","XZY",14);
  a.Demo=b.Demo=region.Demo=older.Demo=false;
  a.Name="A";b.Name="B";region.Name="C";older.Name="D";
  a.Battles=a.Battles.Take(10).ToList();b.Battles=b.Battles.Skip(10).Take(6).ToList();
  var next=Copy(demo,a.Uid,a.GameCode,a.SeasonCode);next.Demo=false;next.Name=a.Name;
  next.Battles=next.Battles.Skip(16).Take(2).ToList();
  string input=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"incoming.json");
  Storage.Save(input,a);Archive.Import(folder,new[]{input});Storage.Save(input,next);
  string target=Directory.GetFiles(folder,"*.json").Single();
  string side=Path.Combine(folder,"unrelated.json"),jp=Path.Combine(folder,"region.json"),previous=Path.Combine(folder,"older.json");
  Storage.Save(side,b);Storage.Save(jp,region);Storage.Save(previous,older);
  string saved=File.ReadAllText(target),raw=File.ReadAllText(side),foreign=File.ReadAllText(jp),history=File.ReadAllText(previous);
  var stamp=File.GetLastWriteTimeUtc(side);long length=new FileInfo(side).Length;
  Action<string> replace=text=>{File.WriteAllText(side,text);File.SetLastWriteTimeUtc(side,stamp);Check(new FileInfo(side).Length==length&&File.GetLastWriteTimeUtc(side)==stamp,"test requires identical metadata");};
  using(var form=new NativeForm(false,null,null)){
   var options=(Dictionary<string,Snapshot>)Field("sourceOptions").GetValue(form);
   Action redraw=()=>typeof(NativeForm).GetMethod("Render",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(form,null);
   Check(options.Count==4&&((Snapshot)Field("data").GetValue(form)).Uid==a.Uid,"startup fixture");
   replace(raw.Substring(0,raw.Length-1)+"!");
   bool stopped=false;
   try{form.ImportLocal(new[]{input});}catch(Exception ex){stopped=ex.Message.Contains("unrelated.json");}
   Check(stopped&&File.ReadAllText(target)==saved,"corrupt same-size unrelated file blocks all writes");
   replace(raw.Replace("DEMO-B","DEMO-A"));
   var r=form.ImportLocal(new[]{input}).Single();
   Check(r.Retained==16&&r.Added==2&&r.Data.Battles.Count==18,"replacement now contributes to target despite name and stamp");
   Check(File.ReadAllText(jp)==foreign&&File.ReadAllText(previous)==history,"same UID in another region or season untouched");
   Field("data").SetValue(form,r.Data);redraw();
   Check(options.Count==3&&options[Merge.Key(a)].Battles.Count==18,"duplicate sources folded after import");
   replace(raw);redraw();
   Check(options.Count==4&&options[Merge.Key(b)].Battles.Count==6,"source identity restored after replacement");
   var temp=Copy(older,older.Uid,older.GameCode,older.SeasonCode);
   temp.Battles[0].Id="temporary";Field("data").SetValue(form,Aggregation.Create(new[]{temp}));redraw();
   Check(options[Merge.Key(older)].Battles.Count==33,"temporary overlay present");
   Field("data").SetValue(form,r.Data);redraw();
   Check(options[Merge.Key(older)].Battles.Count==32,"temporary overlay cannot become disk state");
   var multi=new SnapshotArchive{Snapshots=new List<Snapshot>{b,older}};
   File.WriteAllText(side,J.Json.Serialize(multi));redraw();
   var both=form.ImportLocal(new[]{side});
   Check(both.Count==2&&both.Sum(x=>x.Added)==0&&both.Sum(x=>x.Duplicates)==38,"multi-season source matched by actual contents");
  }
  AccountRecords.Delete(folder,new[]{Merge.Key(a),Merge.Key(b),Merge.Key(region),Merge.Key(older)});
  Console.WriteLine("PASS indexed imports: identical metadata, corruption, duplicate sources, region, season, aggregate overlays, multi-source restore.");
 }
 static void CheckSourceList(string folder,Snapshot demo){
  var first=Copy(demo,"A","XZY",14);var other=Copy(demo,"A","XZYJP",14);
  first.Demo=other.Demo=false;
  string path=Path.Combine(folder,"first.json");Storage.Save(path,first);
  using(var form=new NativeForm(false,null,null)){
   var choices=(ComboBox)Field("sourceChoice").GetValue(form);
   var options=(Dictionary<string,Snapshot>)Field("sourceOptions").GetValue(form);
   var sort=(ComboBox)Field("sortChoice").GetValue(form);
   Action redraw=()=>typeof(NativeForm).GetMethod("Render",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(form,null);
   Action toggle=()=>sort.SelectedIndex=1-sort.SelectedIndex;
   Func<Snapshot> current=()=>(Snapshot)Field("data").GetValue(form);
   Check(current()==options[Merge.Key(first)]&&choices.Items.Count==2,"startup reuses first validated source");
   var original=choices.Items[0];toggle();
   Check(choices.Items[0]==original,"sort preserves source list");
   Storage.Save(Path.Combine(folder,"second.json"),other);toggle();
   Check(options.Count==2,"new region discovered");
   int jp=choices.Items.Cast<object>().ToList().FindIndex(x=>x.ToString().EndsWith("XZYJP"));
   choices.SelectedIndex=jp;
   Check(current().GameCode=="XZYJP","same UID in a different region");
   original=choices.Items[0];choices.SelectedIndex=1-jp;
   Check(choices.Items[0]==original&&current().GameCode=="XZY","stable account switch");
   var temporary=Copy(first,"TEMP","XZY",15);
   Field("data").SetValue(form,Aggregation.Create(new[]{temporary,first}));redraw();
   choices.SelectedIndex=choices.Items.Cast<object>().ToList().FindIndex(x=>x.ToString().StartsWith("S15"));
   Check(current().Uid=="TEMP"&&choices.SelectedIndex>=0,"temporary aggregate selection retained");
   choices.SelectedIndex=1-jp;
   Check(!options.ContainsKey(Merge.Key(temporary)),"temporary selection dropped on switch");
   var backup=AccountRecords.Delete(folder,new[]{Merge.Key(other)});redraw();
   Check(options.Count==1,"deleted source cannot reappear");
   Archive.Import(folder,new[]{backup});redraw();
   Check(options.Count==2,"restored source available immediately");
   var stamp=File.GetLastWriteTimeUtc(path);
   var raw=File.ReadAllText(path);File.WriteAllText(path,raw.Replace("同名账号","新名账号"));File.SetLastWriteTimeUtc(path,stamp);
   Field("data").SetValue(form,Storage.Load(path));redraw();
   Check(choices.Items[choices.SelectedIndex].ToString().Contains("新名账号"),"explicit reload ignores identical file metadata");
   File.WriteAllText(path,"{");toggle();
   Check(((Label)Field("status").GetValue(form)).Text.Contains("账号列表读取失败"),"invalid file reported");
   File.WriteAllText(path,raw);File.SetLastWriteTimeUtc(path,stamp);toggle();
   Check(options.Count==2&&Field("sourceStamp").GetValue(form)!=null,"retry after failed read");
   Check(!((Label)Field("status").GetValue(form)).Text.Contains("账号列表读取失败"),"clear stale read error after retry");
  }
  AccountRecords.Delete(folder,new[]{Merge.Key(first),Merge.Key(other)});
 }
 [STAThread]static void Main(string[] args){try{
  string folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"data");Directory.CreateDirectory(folder);var demo=Stats.Decode(args[0]);var a=Copy(demo,"DEMO-A","XZY",14);var a2=Copy(demo,"DEMO-A","XZY",15);var b=Copy(demo,"DEMO-B","XZY",14);var region=Copy(demo,"DEMO-A","XZYJP",14);
  var combined=Aggregation.Create(new[]{a,a2,b,region});
  Check(combined.Battles.Count==4*demo.Battles.Count&&combined.Battles.Select(x=>x.Id).Distinct().Count()==combined.Battles.Count,"aggregate IDs scoped by account, region and season");
  var display=combined.Battles.First(x=>x.Mode==22);
  var source=combined.ViewSources.Single(s=>Merge.Key(s)==display.ViewSourceKey).Battles.Single(x=>x.Id==display.OriginalId);
  Check(display.ViewGameCode==combined.ViewSources.Single(s=>Merge.Key(s)==display.ViewSourceKey).GameCode,"aggregate region");
  var originalRoles=source.MyRoles.Count;var originalName=source.MyTeamPlayers[0].Roles[0].Name;var enemyName=source.EnemyTeamPlayers[0].Name;
  display.MyTeamPlayers[0].Roles[0].Name="edited";display.EnemyTeamPlayers[0].Name="edited";
  foreach(var roles in new[]{display.MyRoles,display.EnemyRoles,display.AllyRoles,display.MyTeamRoles,display.EnemyTeamRoles}){
   foreach(var role in roles)role.Name="edited";
   roles.Clear();
  }
  Check(source.MyRoles.Count==originalRoles&&source.MyTeamPlayers[0].Roles[0].Name==originalName&&source.EnemyTeamPlayers[0].Name==enemyName,"aggregate display cannot modify exported players or roles");
  Check(!source.MyRoles.Concat(source.EnemyRoles).Concat(source.AllyRoles).Concat(source.MyTeamRoles).Concat(source.EnemyTeamRoles).Any(r=>r.Name=="edited"),"source role objects independent");
  string file=Path.Combine(folder,"multiple.json");File.WriteAllText(file,J.Json.Serialize(new SnapshotArchive{Snapshots=new List<Snapshot>{a,a2,b,region}}));
  string backup=AccountRecords.Delete(folder,new[]{Merge.Key(a)});var keep=Stats.DecodeMany(file);Check(keep.Count==3&&!keep.Any(s=>Merge.Key(s)==Merge.Key(a)),"specific season only");Check(keep.Any(s=>s.Uid=="DEMO-B")&&keep.Any(s=>s.GameCode=="XZYJP"),"same name and same UID in another region retained");Check(Stats.DecodeMany(backup).Single().SeasonCode==14,"restorable deleted season");
  Archive.Import(folder,new[]{backup});Check(Directory.GetFiles(folder,"*.json").SelectMany(Stats.DecodeMany).Select(Merge.Key).Distinct().Count()==4,"restore merges with retained account records");
  AccountRecords.Delete(folder,new[]{Merge.Key(a),Merge.Key(a2)});Check(Directory.GetFiles(folder,"*.json").SelectMany(Stats.DecodeMany).All(s=>s.GameCode!="XZY"||s.Uid!="DEMO-A"),"all seasons removed, including duplicate cache files");
  AccountRecords.Delete(folder,new[]{Merge.Key(b),Merge.Key(region)});Check(!Directory.GetFiles(folder,"*.json").Any(),"last account deletion creates empty live cache");Check(Directory.GetFiles(Path.Combine(folder,"deleted-accounts"),"*",SearchOption.AllDirectories).Any(),"deletion backups remain outside live cache");
  bool rejected=false;try{AccountRecords.Delete(folder,new[]{Merge.Key(a)});}catch{rejected=true;}Check(rejected,"stale selection rejected");
  Application.EnableVisualStyles();CheckSourceList(folder,demo);CheckIndexedImport(folder,demo);CheckPageLoading(demo);L10n.Language="ja";Check(new Role{Id="1",Name="小玲"}.DisplayName=="シャオリン","official Japanese role name");Check(new Role{Id="54",Name="蓓尔塔（朗基努斯）"}.DisplayName=="「ロンギヌス」ベータ","variant Japanese role name");Check(new Role{Id="unknown",Name="新角色"}.DisplayName=="新角色","unknown name not invented");Check(!J.Json.Serialize(new Role{Id="1",Name="小玲"}).Contains("シャオリン"),"original export unchanged");
  using(var f=new NativeForm(false,null,null)){Field("data").SetValue(f,a);typeof(NativeForm).GetMethod("Render",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(f,null);var nav=(TableLayoutPanel)Field("modernNav").GetValue(f);Check(nav.Controls.OfType<Button>().Any(x=>x.Text=="設定"),"Japanese navigation");var roleGrid=(DataGridView)Field("roles").GetValue(f);Check(roleGrid.Columns.Contains("対戦数")&&roleGrid.Columns.Contains("勝率"),"Japanese grid columns consistent with sort bindings");Check(roleGrid.Rows.Cast<DataGridViewRow>().Any(r=>r.Cells.Cast<DataGridViewCell>().Any(c=>Convert.ToString(c.Value)==L10n.Role(a.Battles.First(battle=>battle.Mode==22).MyRoles[0].Id,a.Battles.First(battle=>battle.Mode==22).MyRoles[0].Name))),"Japanese names in role grid");Check(AvatarImages.Get(new Role{Id="1",Name="小玲"})!=null,"avatar retained across languages");f.ClientSize=new Size(1280,900);f.StartPosition=FormStartPosition.Manual;f.Location=new Point(-32000,-32000);f.ShowInTaskbar=false;f.Show();Application.DoEvents();f.PerformLayout();f.Update();using(var bmp=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(bmp,new Rectangle(0,0,f.Width,f.Height));bmp.Save(args[1]);}var tabs=(TabControl)Field("modernTabs").GetValue(f);tabs.SelectedIndex=7;Application.DoEvents();f.PerformLayout();f.Update();using(var bmp=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(bmp,new Rectangle(0,0,f.Width,f.Height));bmp.Save(args[2]);}}
  L10n.Language="zh";Check(Stats.Label(22)=="2v2 天梯","Chinese preserved");Console.WriteLine("PASS account deletion: season/account/region isolation, duplicates, recovery, empty cache, stale selection, Japanese navigation/grids/names, serialization and avatars.");
 }catch(Exception e){Console.Error.WriteLine(e);Environment.ExitCode=1;}}
}}
