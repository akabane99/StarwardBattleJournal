using System;using System.Collections.Generic;using System.Drawing;using System.IO;using System.Linq;using System.Text;using System.Windows.Forms;
namespace XzyBattleStats {
static class Aggregation {
public static Snapshot Create(IEnumerable<Snapshot> sources){var ss=sources.GroupBy(Merge.Key).Select(g=>{Snapshot combined=null;foreach(var s in g)combined=Merge.Combine(combined,s).Data;return combined;}).OrderBy(Merge.Key,StringComparer.Ordinal).ToList();if(ss.Count==0)throw new Exception(L10n.T("至少选择一个账号赛季。"));if(ss.Any(s=>s.Demo)&&ss.Any(s=>!s.Demo))throw new Exception(L10n.T("演示数据与真实数据不能一起汇总。"));var result=new Snapshot{Format="XZY-BattleView",Name=ss.Select(s=>s.GameCode+"|"+s.Uid).Distinct().Count()+L10n.T(" 个账号"),Uid="",GameCode=L10n.T("多区服"),SeasonName=L10n.T("跨账号 / 赛季汇总"),SeasonStart=ss.Min(s=>s.SeasonStart),SeasonEnd=ss.Max(s=>s.SeasonEnd),DataAsOf=ss.Max(s=>s.DataAsOf),ListComplete=ss.All(s=>s.ListComplete),Demo=ss[0].Demo,ViewSources=ss};
for(int i=0;i<ss.Count;i++){
 var s=ss[i];var key=Merge.Key(s);string label=s.Name+" / "+s.SeasonName+" / "+s.GameCode;
 result.ImportSources.AddRange(s.ImportSources);result.Warnings.AddRange(s.Warnings.Select(w=>s.Name+" / "+s.SeasonName+"："+w));
 foreach(var b in s.Battles){
  var copy=b.Copy();
  copy.ViewSourceKey=key;copy.ViewSourceLabel=label;copy.ViewGameCode=s.GameCode;
  copy.OriginalId=b.Id;copy.Id=i+"|"+b.Id;
  result.Battles.Add(copy);
 }
}
result.Warnings.Insert(0,L10n.T("按账号记录累计；同一对局若被多个账号导入，各账号分别计一次。"));return result;}
}
sealed partial class NativeForm {
static FileInfo[] SourceFiles(){
 var dir=new DirectoryInfo(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"data"));
 return dir.Exists?dir.GetFiles("*.json"):new FileInfo[0];
}
// Backups, refresh and account management always read the current files.
List<Snapshot> ReadSources(){return LoadSources(SourceFiles().SelectMany(file=>Stats.DecodeMany(file.FullName)),data);}
static List<Snapshot> LoadSources(IEnumerable<Snapshot> inputs,Snapshot active){
 var map=new Dictionary<string,Snapshot>();
 if(active!=null)inputs=inputs.Concat(active.IsAggregate?active.ViewSources:new List<Snapshot>{active});
 foreach(var s in inputs){
  string key=Merge.Key(s);Snapshot old;
  map[key]=Merge.Combine(map.TryGetValue(key,out old)?old:null,s).Data;
 }
 return map.Values.OrderByDescending(s=>s.SeasonStart).ThenBy(s=>s.Name).ToList();
}
void SelectAggregate(){var available=ReadSources();if(available.Count==0)throw new Exception(L10n.T("请先导入需要汇总的账号和赛季战绩。"));if(available.Any(s=>!s.Demo))available=available.Where(s=>!s.Demo).ToList();var previous=data!=null&&data.IsAggregate?new HashSet<string>(data.ViewSources.Select(Merge.Key),StringComparer.Ordinal):null;
 string currentAccount=data!=null&&!data.IsAggregate?AccountRecords.AccountKey(data):null;
 using(var dialog=new Form{Text=L10n.T("选择汇总的账号和赛季"),Width=850,Height=610,MinimumSize=new Size(650,420),StartPosition=FormStartPosition.CenterParent,Font=new Font("Microsoft YaHei UI",10),BackColor=BackColor,ForeColor=ForeColor}){var list=new OutlineCheckedListBox{Dock=DockStyle.Fill,CheckOnClick=true,BackColor=BackColor,ForeColor=ForeColor};foreach(var s in available){
  bool selected=previous!=null?previous.Contains(Merge.Key(s)):currentAccount==AccountRecords.AccountKey(s);
  list.Items.Add(s.Name+" / "+s.SeasonName+" / "+s.GameCode+" · "+s.Battles.Count+L10n.T(" 场 · 账号 ")+s.Uid,selected);
 }dialog.Controls.Add(list);var note=new OutlineLabel{Text=L10n.T("按账号记录累计；同一局在多个账号中分别计数。分数图按账号、赛季分别显示。"),Dock=DockStyle.Top,Height=55,Padding=new Padding(12)};dialog.Controls.Add(note);var tools=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=60,Padding=new Padding(8)};tools.Controls.Add(Action(L10n.T("全选"),()=>{for(int i=0;i<list.Items.Count;i++)list.SetItemChecked(i,true);}));tools.Controls.Add(Action(L10n.T("全部清除"),()=>{for(int i=0;i<list.Items.Count;i++)list.SetItemChecked(i,false);}));var confirm=new OutlineButton{Text=L10n.T("开始汇总"),AutoSize=true,Padding=new Padding(12,6,12,6)};confirm.Click+=delegate{if(list.CheckedIndices.Count==0){MessageBox.Show(dialog,L10n.T("至少选择一个账号赛季。"));return;}dialog.DialogResult=DialogResult.OK;};tools.Controls.Add(confirm);dialog.Controls.Add(tools);if(dialog.ShowDialog(this)!=DialogResult.OK)return;data=Aggregation.Create(list.CheckedIndices.Cast<int>().Select(i=>available[i]));Render();}}
void FillMateChoices(List<Teammate> mates){var selected=Chosen(teamUid);teamUid.Items.Clear();teamUid.Items.Add(new Choice{Id="",Name=L10n.T("全部队友")});if(data!=null){var choices=mates.OrderByDescending(t=>t.Games).ThenBy(t=>t.Name).ThenBy(t=>t.Identity,StringComparer.Ordinal).ToList();var duplicates=new HashSet<string>(choices.GroupBy(t=>t.Name).Where(g=>g.Count()>1).Select(g=>g.Key));var numbers=new Dictionary<string,int>();foreach(var t in choices){int n;numbers.TryGetValue(t.Name,out n);numbers[t.Name]=n+1;teamUid.Items.Add(new Choice{Id="@mate:"+t.Identity,Name=t.Name+(duplicates.Contains(t.Name)?L10n.T("（同名 ")+(n+1)+"）":"")+" · "+t.Games+L10n.T(" 场")});}}teamUid.SelectedIndex=0;for(int i=0;i<teamUid.Items.Count;i++)if(((Choice)teamUid.Items[i]).Id==selected)teamUid.SelectedIndex=i;}
void ExportAggregate(string path){if(!data.IsAggregate)throw new Exception(L10n.T("当前未选择汇总范围。"));File.WriteAllText(path,J.Json.Serialize(new SnapshotArchive{Snapshots=data.ViewSources}),new UTF8Encoding(false));}
}

static class AccountRecords {
 public static string AccountKey(Snapshot s){return J.Json.Serialize(new[]{s.GameCode,s.Uid,s.Demo?"demo":"real"});}
 public static string Delete(string folder,IEnumerable<string> selected){
  var keys=new HashSet<string>(selected,StringComparer.Ordinal);if(keys.Count==0)throw new Exception(L10n.T("请选择要删除的赛季。"));
  var originals=new Dictionary<string,string>();var replacements=new Dictionary<string,string>();var removed=new List<Snapshot>();
  if(Directory.Exists(folder))foreach(var file in Directory.GetFiles(folder,"*.json")){
   var snapshots=Stats.DecodeMany(file);var matches=snapshots.Where(s=>keys.Contains(Merge.Key(s))).ToList();if(matches.Count==0)continue;
   originals[file]=File.ReadAllText(file);removed.AddRange(matches);var keep=snapshots.Where(s=>!keys.Contains(Merge.Key(s))).ToList();
   replacements[file]=keep.Count==0?null:J.Json.Serialize(new SnapshotArchive{Snapshots=keep});
  }
  if(keys.Except(removed.Select(Merge.Key),StringComparer.Ordinal).Any())throw new Exception(L10n.T("所选资料已不在本机缓存中。请重新选择。"));
  var backup=Path.Combine(folder,"deleted-accounts",DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(backup);
  foreach(var pair in originals)File.WriteAllText(Path.Combine(backup,Path.GetFileName(pair.Key)),pair.Value,new UTF8Encoding(false));
  var byKey=new Dictionary<string,Snapshot>();foreach(var s in removed){Snapshot prior;byKey[Merge.Key(s)]=Merge.Combine(byKey.TryGetValue(Merge.Key(s),out prior)?prior:null,s).Data;}
  string archive=J.Json.Serialize(new SnapshotArchive{Snapshots=byKey.Values.ToList()}),restore=Path.Combine(backup,"removed.json");File.WriteAllText(restore,archive,new UTF8Encoding(false));
  string marker=Path.Combine(folder,"deleted-accounts","last.txt"),priorMarker=File.Exists(marker)?File.ReadAllText(marker):null;
  try{File.WriteAllText(marker,restore,new UTF8Encoding(false));foreach(var pair in replacements){if(pair.Value==null)File.Delete(pair.Key);else File.WriteAllText(pair.Key,pair.Value,new UTF8Encoding(false));}}
  catch{foreach(var pair in originals)File.WriteAllText(pair.Key,pair.Value,new UTF8Encoding(false));if(priorMarker==null)File.Delete(marker);else File.WriteAllText(marker,priorMarker,new UTF8Encoding(false));throw;}
  return restore;
 }
}
sealed partial class NativeForm {
 bool managingAccounts;
 void ManageAccounts(){
  if(refreshCancellation!=null)throw new Exception(L10n.T("请先停止刷新，再删除账号资料。"));var available=ReadSources();if(available.Count==0)throw new Exception(L10n.T("本机没有可删除的账号资料。"));
  var groups=available.GroupBy(AccountRecords.AccountKey).Select(g=>g.ToList()).ToList();managingAccounts=true;
  try{using(var dialog=new Form{Text=L10n.T("删除账号资料"),Width=660,Height=520,MinimumSize=new Size(480,360),StartPosition=FormStartPosition.CenterParent,Font=Font,BackColor=BackColor,ForeColor=ForeColor}){
   var accounts=new OutlineComboBox{Dock=DockStyle.Top,DropDownStyle=ComboBoxStyle.DropDownList,BackColor=BackColor,ForeColor=ForeColor};
   for(int i=0;i<groups.Count;i++){var g=groups[i];accounts.Items.Add(g[0].Name+" · "+g[0].GameCode+(g[0].Demo?L10n.T("（演示）"):"")+" · "+g.Count+L10n.T(" 个赛季")+(groups.Count(x=>x[0].Name==g[0].Name&&x[0].GameCode==g[0].GameCode)>1?L10n.T("（账号 ")+(i+1)+"）":""));}
   var seasons=new OutlineCheckedListBox{Dock=DockStyle.Fill,CheckOnClick=true,BackColor=BackColor,ForeColor=ForeColor};
   accounts.SelectedIndexChanged+=delegate{seasons.Items.Clear();foreach(var s in groups[accounts.SelectedIndex])seasons.Items.Add(s.SeasonName+" · "+s.Battles.Count+L10n.T(" 场"),true);};
   dialog.Controls.Add(seasons);dialog.Controls.Add(accounts);dialog.Controls.Add(new OutlineLabel{Dock=DockStyle.Top,Height=48,Padding=new Padding(8),Text=L10n.T("选择账号，然后勾选要删除的赛季。默认删除该账号全部赛季。")});
   var tools=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=100,Padding=new Padding(8),WrapContents=true};
   tools.Controls.Add(Action(L10n.T("全选赛季"),()=>{for(int i=0;i<seasons.Items.Count;i++)seasons.SetItemChecked(i,true);}));tools.Controls.Add(Action(L10n.T("清除选择"),()=>{for(int i=0;i<seasons.Items.Count;i++)seasons.SetItemChecked(i,false);}));
   tools.Controls.Add(Action(L10n.T("删除所选资料"),()=>{
    var selected=seasons.CheckedIndices.Cast<int>().Select(i=>groups[accounts.SelectedIndex][i]).ToList();if(selected.Count==0)throw new Exception(L10n.T("请至少选择一个赛季。"));
    if(MessageBox.Show(dialog,L10n.T("删除 ")+selected[0].Name+"（"+selected[0].GameCode+L10n.T("）的 ")+selected.Count+L10n.T(" 个赛季，共 ")+selected.Sum(s=>s.Battles.Count)+L10n.T(" 场本机战绩？\n删除前会自动备份。官网账号、登录网页和其他账号战绩保留。"),L10n.T("确认删除"),MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
    var keys=new HashSet<string>(selected.Select(Merge.Key));string restore=AccountRecords.Delete(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"data"),keys);
    bool aggregate=data!=null&&data.IsAggregate;var previous=data==null?new HashSet<string>():new HashSet<string>((aggregate?data.ViewSources:new List<Snapshot>{data}).Select(Merge.Key).Where(k=>!keys.Contains(k)));data=null;
    var remaining=ReadSources();var keep=remaining.Where(s=>previous.Contains(Merge.Key(s))).ToList();data=keep.Count>0?(aggregate?Aggregation.Create(keep):keep[0]):remaining.FirstOrDefault();Render();status.Text=L10n.T("已删除 ")+selected.Count+L10n.T(" 个赛季；可在设置恢复上次删除。");dialog.DialogResult=DialogResult.OK;
   }));var cancel=new OutlineButton{Text=L10n.T("取消"),AutoSize=true,DialogResult=DialogResult.Cancel};tools.Controls.Add(cancel);dialog.CancelButton=cancel;dialog.Controls.Add(tools);accounts.SelectedIndex=0;dialog.ShowDialog(this);
  }}finally{managingAccounts=false;}
 }
 void RestoreDeletedAccounts(){
  if(refreshCancellation!=null)throw new Exception(L10n.T("请先停止刷新，再恢复资料。"));string folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"data"),marker=Path.Combine(folder,"deleted-accounts","last.txt");if(!File.Exists(marker))throw new Exception(L10n.T("没有删除备份。"));
  string path=Path.GetFullPath(File.ReadAllText(marker));string root=Path.GetFullPath(Path.Combine(folder,"deleted-accounts"))+Path.DirectorySeparatorChar;if(!path.StartsWith(root,StringComparison.OrdinalIgnoreCase)||!File.Exists(path))throw new Exception(L10n.T("删除备份无法读取。"));
  var results=Archive.Import(folder,new[]{path});data=results.Last().Data;Render();status.Text=L10n.T("已恢复上次删除的账号赛季；现有记录已合并保留。");
 }
}

}
