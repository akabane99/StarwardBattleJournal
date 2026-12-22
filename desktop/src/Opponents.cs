using System;using System.Collections.Generic;using System.Data;using System.Drawing;using System.Globalization;using System.Linq;using System.Windows.Forms;
namespace XzyBattleStats {
sealed class OpponentRole {public Role Role;public int Games,Wins;}
sealed class Opponent {public string Identity,Uid,Name,Basis;public int Games,Wins;
 public string[] FormerNames;
 public string DisplayName{get{return FormerNames.Length==0?Name:Name+Environment.NewLine+L10n.T("曾用名")+"："+string.Join("、",FormerNames);}}
 public bool MatchesName(string query){
  return string.IsNullOrEmpty(query)||Name.IndexOf(query,StringComparison.CurrentCultureIgnoreCase)>=0
   ||FormerNames.Any(n=>n.IndexOf(query,StringComparison.CurrentCultureIgnoreCase)>=0);
 }
 public string Roles{get{return string.Join("；",RoleRows.Select(r=>r.Role.DisplayName+" "+r.Games+L10n.T(" 场 / 你的胜率 ")+(100.0*r.Wins/r.Games).ToString("0.0")+"%"));}}
 public List<OpponentRole> RoleRows=new List<OpponentRole>();}
static class OpponentStats {
 public static string Key(Battle b,Player p,string region){return J.Json.Serialize(new[]{string.IsNullOrEmpty(b.ViewGameCode)?region:b.ViewGameCode,string.IsNullOrWhiteSpace(p.Uid)?"name":"uid",string.IsNullOrWhiteSpace(p.Uid)?p.Name:p.Uid.Trim()});}
 public static List<Opponent> Rows(Snapshot s,int mode,string filter=""){
  var encounters=s.Battles.SelectMany(b=>b.EnemyTeamPlayers
   .Where(p=>!string.IsNullOrWhiteSpace(p.Uid)||!string.IsNullOrWhiteSpace(p.Name))
   .GroupBy(p=>Key(b,p,s.GameCode))
   .Select(g=>new{Battle=b,Player=g.First(),Identity=g.Key}));
  var result=new List<Opponent>();
  foreach(var history in encounters.GroupBy(x=>x.Identity)){
   var games=history.Where(x=>mode==0||x.Battle.Mode==mode).ToList();
   if(games.Count==0)continue;
   var uid=(games[0].Player.Uid??"").Trim();
   // Keep the latest known name across modes, without adding games from other modes.
   var names=history.OrderByDescending(x=>x.Battle.Start).ThenBy(x=>x.Battle.Id,StringComparer.Ordinal)
    .Select(x=>(x.Player.Name??"").Trim()).Where(n=>n.Length>0&&n!=uid).Distinct(StringComparer.Ordinal).ToList();
   var opponent=new Opponent{
    Identity=history.Key,Uid=uid,Name=names.FirstOrDefault()??L10n.T("未知昵称"),FormerNames=names.Skip(1).ToArray(),
    Basis=string.IsNullOrWhiteSpace(uid)?L10n.T("昵称识别"):L10n.T("账号识别"),
    Games=games.Count,Wins=games.Count(x=>x.Battle.Result=="win")
   };
   if(!string.IsNullOrEmpty(filter)&&!(filter.StartsWith("@opponent:")?opponent.Identity==filter.Substring(10):opponent.MatchesName(filter)))continue;
   opponent.RoleRows=games.SelectMany(x=>x.Player.Roles.GroupBy(r=>r.Id).Select(z=>new{Role=z.First(),Win=x.Battle.Result=="win"}))
    .GroupBy(x=>x.Role.Id).OrderByDescending(x=>x.Count())
    .Select(x=>new OpponentRole{Role=x.First().Role,Games=x.Count(),Wins=x.Count(y=>y.Win)}).ToList();
   result.Add(opponent);
  }
  return result.OrderByDescending(p=>p.Games).ThenBy(p=>p.Name).ThenBy(p=>p.Identity,StringComparer.Ordinal).ToList();
 }
 static string Quote(string value){value=value??"";if(value.Length>0&&"=+-@\t\r".Contains(value[0]))value="'"+value;return "\""+value.Replace("\"","\"\"")+"\"";}
 public static string Csv(Snapshot s,bool all){var lines=new List<string>{L10n.T("模式,对手昵称,交手场数,你的胜场,你的负场,你的胜率,对手角色场数与你的胜率")};foreach(int mode in all?new[]{0}:Stats.Modes)foreach(var p in Rows(s,mode))lines.Add(string.Join(",",new[]{Quote(Stats.Label(mode)),Quote(p.Name),p.Games.ToString(),p.Wins.ToString(),(p.Games-p.Wins).ToString(),(100.0*p.Wins/p.Games).ToString("0.00",CultureInfo.InvariantCulture)+"%",Quote(p.Roles)}));return string.Join("\r\n",lines);}
}
sealed partial class NativeForm {
 readonly DataGridView opponents=Grid(),opponentRoles=Grid();readonly ComboBox opponentChoice=new OutlineComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=260};readonly TextBox opponentSearch=new TextBox{Width=200};readonly Label opponentScope=new OutlineLabel(),opponentRoleName=new OutlineLabel{Dock=DockStyle.Top,Height=34,Padding=new Padding(6),AutoEllipsis=true,UseMnemonic=false};bool updatingOpponents,bindingOpponentRows;FoldPanel opponentRoleFold;DataTable opponentSourceTable;List<Opponent> opponentDisplayRows=new List<Opponent>();
 TabPage OpponentPage(){var page=new TabPage(L10n.T("对手战绩"));page.Controls.Add(opponents);var roleContent=new Panel();roleContent.Controls.Add(opponentRoles);roleContent.Controls.Add(opponentRoleName);opponentRoleFold=(FoldPanel)Fold(L10n.T("对手角色与胜率（选中对手后展开）"),roleContent,250,DockStyle.Bottom);page.Controls.Add(opponentRoleFold);page.Layout+=delegate{if(opponentRoleFold.Open){int available=page.ClientSize.Height-page.Controls.Cast<Control>().Where(c=>c!=opponentRoleFold&&(c.Dock==DockStyle.Top||c.Dock==DockStyle.Bottom)).Sum(c=>c.Height);int height=Math.Min(Math.Max(30,available-60),30+Math.Max(70,Math.Min(250,(available-30)/2)));if(opponentRoleFold.Height!=height)opponentRoleFold.Height=height;}};var bar=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,Padding=new Padding(6)};bar.Controls.Add(FilterLabel(L10n.T("对手昵称")));bar.Controls.Add(opponentChoice);bar.Controls.Add(FilterLabel(L10n.T("搜索昵称")));bar.Controls.Add(opponentSearch);bar.Controls.Add(Action(L10n.T("清除筛选"),()=>{opponentSearch.Clear();opponentChoice.SelectedIndex=0;}));page.Controls.Add(bar);opponentScope.Dock=DockStyle.Bottom;opponentScope.Height=50;opponentScope.Padding=new Padding(6);page.Controls.Add(opponentScope);opponentChoice.SelectedIndexChanged+=delegate{if(!updatingOpponents)RenderOpponents(false);};opponentSearch.TextChanged+=delegate{RenderOpponents(false);};opponents.CurrentCellChanged+=delegate{if(!bindingOpponentRows)RenderOpponentRoles();};opponents.Sorted+=delegate{if(!bindingOpponentRows)RenderOpponentRoles();};return page;}
 Opponent SelectedOpponent(){var row=opponents.CurrentRow;if(row==null||opponentSourceTable==null)return null;var view=row.DataBoundItem as DataRowView;if(view==null||view.Row.Table!=opponentSourceTable)return null;int index=opponentSourceTable.Rows.IndexOf(view.Row);return index>=0&&index<opponentDisplayRows.Count?opponentDisplayRows[index]:null;}
 void RenderOpponentRoles(){var selected=SelectedOpponent();var table=new DataTable();table.Columns.Add(L10n.T("头像"),typeof(Image));table.Columns.Add(L10n.T("对手角色"));foreach(string column in new[]{L10n.T("交手场数"),L10n.T("你的胜场"),L10n.T("你的负场")})table.Columns.Add(column,typeof(int));table.Columns.Add(L10n.T("胜率"),typeof(double));if(selected!=null)foreach(var row in selected.RoleRows)table.Rows.Add(AvatarImages.Get(row.Role),row.Role.DisplayName,row.Games,row.Wins,row.Games-row.Wins,100.0*row.Wins/row.Games);opponentRoleName.Text=selected==null?L10n.T("请先在上方选择一个对手。"):selected.Name+" · "+selected.RoleRows.Count+L10n.T(" 个角色");opponentRoleName.Height=Math.Max(34,opponentRoleName.Font.Height+opponentRoleName.Padding.Vertical+4);BindSorted(opponentRoles,table,L10n.T("交手场数"));opponentRoles.Columns[L10n.T("头像")].AutoSizeMode=DataGridViewAutoSizeColumnMode.None;opponentRoles.Columns[L10n.T("头像")].Width=AvatarRowHeight()+8;}
 void RenderOpponents(bool fill=true){var previous=SelectedOpponent();string previousIdentity=previous==null?"":previous.Identity;var table=new DataTable();table.Columns.Add(L10n.T("头像"),typeof(Image));table.Columns.Add(L10n.T("对手昵称"));foreach(string column in new[]{L10n.T("交手场数"),L10n.T("你的胜场"),L10n.T("你的负场")})table.Columns.Add(column,typeof(int));table.Columns.Add(L10n.T("胜率"),typeof(double));var displayed=new List<Opponent>();if(data!=null){var all=OpponentStats.Rows(data,mode);if(fill){updatingOpponents=true;string selected=Chosen(opponentChoice);opponentChoice.Items.Clear();opponentChoice.Items.Add(new Choice{Id="",Name=L10n.T("全部对手")});var duplicates=new HashSet<string>(all.GroupBy(p=>p.Name).Where(g=>g.Count()>1).Select(g=>g.Key));var numbers=new Dictionary<string,int>();foreach(var p in all){int n;numbers.TryGetValue(p.Name,out n);numbers[p.Name]=n+1;opponentChoice.Items.Add(new Choice{Id="@opponent:"+p.Identity,Name=p.Name+(duplicates.Contains(p.Name)?L10n.T("（同名 ")+(n+1)+"）":"")+" · "+p.Games+L10n.T(" 场")});}opponentChoice.SelectedIndex=0;for(int i=0;i<opponentChoice.Items.Count;i++)if(((Choice)opponentChoice.Items[i]).Id==selected)opponentChoice.SelectedIndex=i;updatingOpponents=false;}string choice=Chosen(opponentChoice),query=opponentSearch.Text.Trim();
 displayed=all.Where(p=>(choice==""||choice=="@opponent:"+p.Identity)&&p.MatchesName(query)).ToList();foreach(var p in displayed)table.Rows.Add(p.RoleRows.Count>0?AvatarImages.Get(p.RoleRows[0].Role):null,p.DisplayName,p.Games,p.Wins,p.Games-p.Wins,100.0*p.Wins/p.Games);opponentScope.Text=L10n.T("胜率为你对该玩家的胜率；同局同一对手计一次。跨账号汇总按账号视角计数。");}else opponentScope.Text=L10n.T("请先导入带有敌方玩家信息的战绩。旧缓存可重新导入原始官网 JSON 或增量补查。");bindingOpponentRows=true;try{opponentSourceTable=table;opponentDisplayRows=displayed;BindSorted(opponents,table,L10n.T("交手场数"));
 if(displayed.Any(p=>p.FormerNames.Length>0)){
  opponents.Columns[L10n.T("对手昵称")].FillWeight=190;
  opponents.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.DisplayedCellsExceptHeaders;
 }
 foreach(DataGridViewRow row in opponents.Rows){var view=row.DataBoundItem as DataRowView;if(view!=null&&displayed[table.Rows.IndexOf(view.Row)].Identity==previousIdentity){opponents.CurrentCell=row.Cells[L10n.T("对手昵称")];break;}}}finally{bindingOpponentRows=false;}RenderOpponentRoles();}
}
}
