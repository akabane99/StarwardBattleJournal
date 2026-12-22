using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
namespace XzyBattleStats {
    sealed class Pair {public Role Mine,Enemy;public int Games,Wins;}
    sealed class TeamPair {public List<Role> Mine,Enemy;public int Games,Wins;}
    sealed class TeammateRole {public Role Role;public int Games,Wins;}
    abstract class NamedPlayer {
        public string Uid,Name;
        public void SetNames(IEnumerable<string> newestFirst){
            var seen=new HashSet<string>(StringComparer.Ordinal);
            var names=newestFirst.Select(n=>(n??"").Trim()).Where(n=>n.Length>0&&n!=Uid&&seen.Add(n)).ToList();
            Name=names.FirstOrDefault()??L10n.T("未知昵称");
            FormerNames=names.Skip(1).ToArray();
        }
        public string[] FormerNames;
        public string DisplayName{get{return FormerNames.Length==0?Name:Name+Environment.NewLine+L10n.T("曾用名")+"："+string.Join("、",FormerNames);}}
        public bool MatchesName(string query){
         return string.IsNullOrEmpty(query)||Name.IndexOf(query,StringComparison.CurrentCultureIgnoreCase)>=0
          ||FormerNames.Any(n=>n.IndexOf(query,StringComparison.CurrentCultureIgnoreCase)>=0);
        }
    }
    sealed class Teammate : NamedPlayer {public string Basis,Identity,GameCode;public int Games,Wins;public string Roles{get{return string.Join("；",RoleRows.Select(r=>r.Role.DisplayName+" "+r.Games+L10n.T(" 场 / ")+(100.0*r.Wins/r.Games).ToString("0.0")+"%"));}}
        public List<TeammateRole> RoleRows=new List<TeammateRole>();}
    sealed class Choice {public string Id,Name;public override string ToString(){return Name;}}
    static class Stats {
        public static readonly int[] Modes={11,12,21,22};
        public static string Label(int mode){return mode==0?L10n.T("全部模式"):mode==11?L10n.T("1v1 匹配"):mode==12?L10n.T("1v1 天梯"):mode==21?L10n.T("2v2 匹配"):L10n.T("2v2 天梯");}
        static object Official(Snapshot s,int mode){return mode==12||mode==22?J.Get(s.OfficialSummary,mode==12?"T1":"T2"):null;}
        public static int? OfficialCount(Snapshot s,int mode){try{object value=J.Get(Official(s,mode),"TotalCnt");if(value==null)return null;long n=J.Num(value);return n>=0&&n<=int.MaxValue?(int?)n:null;}catch{return null;}}
        public static string Coverage(Snapshot s,int mode){
            if(s.IsAggregate)return L10n.T("按账号记录累计，共 ")+s.Battles.Count(b=>mode==0||b.Mode==mode)+L10n.T(" 场；同一局在不同账号中分别计数。")+string.Join(" ",s.ViewSources.Select(x=>x.Name+" / "+x.SeasonName+" / "+x.GameCode+"："+Coverage(x,mode)));if(mode==0)return L10n.T("四模式实际记录合计 ")+s.Battles.Count+L10n.T(" 场。")+string.Join(" ",Modes.Select(m=>Coverage(s,m)));int? official=OfficialCount(s,mode);int count=s.Battles.Count(b=>(mode==0||b.Mode==mode));if(!official.HasValue)return L10n.T("仅统计已取得的逐场记录；未取得此模式的可核对汇总。");
            string gap=count<official.Value?L10n.T("，缺少 ")+(official.Value-count)+L10n.T(" 场"):count>official.Value?L10n.T("，比汇总多 ")+(count-official.Value)+L10n.T(" 场"):L10n.T("，场数一致");
            double rate;string win=double.TryParse(J.Str(Official(s,mode),"WinRate"),NumberStyles.Float,CultureInfo.InvariantCulture,out rate)&&rate>=0&&rate<=1?L10n.T(" / 胜率 ")+(rate*100).ToString("0.00")+"%":"";
            return Label(mode)+L10n.T("：官网 ")+official.Value+L10n.T(" 场")+win+L10n.T("；已取得 ")+count+L10n.T(" 场")+gap+"。";
        }
        public static bool CoverageMismatch(Snapshot s,int mode){
            if(s.IsAggregate)return s.ViewSources.Any(x=>CoverageMismatch(x,mode));if(mode==0)return Modes.Any(m=>CoverageMismatch(s,m));int? official=OfficialCount(s,mode);if(!official.HasValue)return false;var rows=s.Battles.Where(b=>(mode==0||b.Mode==mode)).ToList();if(rows.Count!=official.Value)return true;
            double rate;return rows.Count>0&&double.TryParse(J.Str(Official(s,mode),"WinRate"),NumberStyles.Float,CultureInfo.InvariantCulture,out rate)&&rate>=0&&rate<=1&&Math.Abs((double)rows.Count(b=>b.Result=="win")/rows.Count-rate)>0.000051;
        }
        public static List<Pair> Pairs(Snapshot s,int mode){var map=new Dictionary<string,Pair>();foreach(var b in s.Battles.Where(b=>(mode==0||b.Mode==mode)&&b.DetailStatus=="ok"))foreach(var mine in b.MyRoles.GroupBy(r=>r.Id).Select(g=>g.First()))foreach(var enemy in b.EnemyRoles.GroupBy(r=>r.Id).Select(g=>g.First())){string key=J.Json.Serialize(new[]{mine.Id,enemy.Id});Pair p;if(!map.TryGetValue(key,out p)){p=new Pair{Mine=mine,Enemy=enemy};map[key]=p;}p.Games++;if(b.Result=="win")p.Wins++;}return map.Values.OrderByDescending(p=>p.Games).ThenBy(p=>p.Mine.DisplayName).ToList();}
        public static bool HasTeam(Battle b){return b.Mode>20&&b.TeamDetailStatus=="ok"&&b.MyTeamRoles.Count==2&&b.EnemyTeamRoles.Count==2;}
        public static string TeamName(IEnumerable<Role> roles){return string.Join(" + ",roles.OrderBy(r=>r.Id,StringComparer.Ordinal).Select(r=>r.DisplayName));}
        public static string MateKey(Battle b){return J.Json.Serialize(new[]{b.ViewGameCode??"",string.IsNullOrWhiteSpace(b.AllyUid)?"name":"uid",string.IsNullOrWhiteSpace(b.AllyUid)?b.AllyName:b.AllyUid.Trim()});}public static bool MatchesMate(Battle b,string filter){return string.IsNullOrEmpty(filter)||(filter.StartsWith("@mate:")?MateKey(b)==filter.Substring(6):b.AllyUid==filter||b.AllyName==filter);}public static List<Battle> TeamBattles(Snapshot s,int mode,string mine="",string ally="",string uid=""){
            return s.Battles.Where(b=>(mode==0||b.Mode==mode)&&HasTeam(b)&&(mine==""||b.MyRoles.Any(r=>r.Id==mine))&&(ally==""||b.AllyRoles.Any(r=>r.Id==ally))&&MatchesMate(b,uid)).ToList();
        }
        public static List<TeamPair> Teams(Snapshot s,int mode,bool versus,string mine="",string ally="",string uid=""){
            var map=new Dictionary<string,TeamPair>();foreach(var b in TeamBattles(s,mode,mine,ally,uid)){
                var own=b.MyTeamRoles.OrderBy(r=>r.Id,StringComparer.Ordinal).ToList();var enemy=versus?b.EnemyTeamRoles.OrderBy(r=>r.Id,StringComparer.Ordinal).ToList():new List<Role>();
                string key=J.Json.Serialize(new[]{own.Select(r=>r.Id).ToArray(),enemy.Select(r=>r.Id).ToArray()});TeamPair p;
                if(!map.TryGetValue(key,out p)){p=new TeamPair{Mine=own,Enemy=enemy};map[key]=p;}p.Games++;if(b.Result=="win")p.Wins++;
            }return map.Values.OrderByDescending(p=>p.Games).ThenBy(p=>TeamName(p.Mine)).ThenBy(p=>TeamName(p.Enemy)).ToList();
        }
        public static List<Teammate> Teammates(Snapshot s,int mode,string uid=""){
            var result=new List<Teammate>();
            var battles=s.Battles.Where(b=>b.Mode>20&&b.DetailStatus=="ok"&&
                (!string.IsNullOrWhiteSpace(b.AllyUid)||!string.IsNullOrWhiteSpace(b.AllyName)));
            foreach(var history in battles.GroupBy(MateKey)){
                var games=history.Where(b=>mode==0||b.Mode==mode).ToList();
                if(games.Count==0)continue;
                var first=games[0];
                var mate=new Teammate{Identity=history.Key,GameCode=first.ViewGameCode,Uid=(first.AllyUid??"").Trim(),
                    Basis=!string.IsNullOrWhiteSpace(first.AllyUid)?"UID":L10n.T("昵称"),
                    Games=games.Count,Wins=games.Count(b=>b.Result=="win")};
                mate.SetNames(history.OrderByDescending(b=>b.Start).ThenBy(b=>b.Id,StringComparer.Ordinal).Select(b=>b.AllyName));
                if(!string.IsNullOrEmpty(uid)&&!(uid.StartsWith("@mate:")?mate.Identity==uid.Substring(6):mate.Uid==uid||mate.MatchesName(uid)))continue;
                mate.RoleRows=games.SelectMany(b=>b.AllyRoles.Select(r=>new{Role=r,Win=b.Result=="win"}))
                    .GroupBy(x=>x.Role.Id).OrderByDescending(x=>x.Count())
                    .Select(x=>new TeammateRole{Role=x.First().Role,Games=x.Count(),Wins=x.Count(y=>y.Win)}).ToList();
                result.Add(mate);
            }
            return result.OrderByDescending(t=>t.Games).ThenBy(t=>t.Uid).ToList();
        }
        static object ReadDocument(string path,string oversized){
            if(new FileInfo(path).Length>64*1024*1024)throw new Exception(L10n.T(oversized));
            return J.Json.DeserializeObject(File.ReadAllText(path));
        }
        public static List<Snapshot> DecodeMany(string path){
            var obj=ReadDocument(path,"数据文件超过 64 MB");
            if(J.Str(obj,"Format")!="XZY-BattleArchive")return new List<Snapshot>{DecodeSnapshot(obj)};
            var archive=J.Json.ConvertToType<SnapshotArchive>(obj);
            if(archive.Version!=1||archive.Snapshots==null||archive.Snapshots.Count>500)throw new Exception(L10n.T("备份格式无效"));
            foreach(var s in archive.Snapshots){
                Storage.PrepareSnapshot(s);
                Merge.Key(s);
            }
            return archive.Snapshots;
        }
        public static Snapshot Decode(string path){
            return DecodeSnapshot(ReadDocument(path,"数据文件超过 64 MB。"));
        }
        static Snapshot DecodeSnapshot(object obj){
            // Convert the parsed document directly. Raw exports use their own mapping below.
            if(J.Str(obj,"Format")=="XZY-BattleStats")return Storage.PrepareSnapshot(J.Json.ConvertToType<Snapshot>(obj));
            if(J.Str(obj,"Format")!="XZY-RawBattleStats"||(int)J.Number(obj,"Version",0)!=1)throw new Exception(L10n.T("请选择官网导出助手或本程序导出的战绩 JSON。"));
            var s=new Snapshot{Uid=J.Str(obj,"Uid"),Name=J.Str(obj,"Name"),GameCode=J.Str(obj,"GameCode"),SeasonCode=(int)J.Number(obj,"SeasonCode",0),SeasonName=J.Str(obj,"SeasonName"),SeasonStart=J.Number(obj,"SeasonStart",0),SeasonEnd=J.Number(obj,"SeasonEnd",0),DataAsOf=J.Number(obj,"DataAsOf",0),ListComplete=J.Bool(J.Get(obj,"ListComplete")),OfficialSummary=J.Get(obj,"OfficialSummary"),ListAudit=J.Get(obj,"ListAudit")};
            if(J.Get(obj,"Warnings")!=null)s.Warnings=J.List(J.Get(obj,"Warnings")).Select(J.Text).ToList();var catalog=new Dictionary<string,Role>();Parse.Catalog(J.Get(obj,"Roles"),catalog,0);
            foreach(var match in J.List(J.Get(obj,"Matches"))){var b=Parse.Row(J.Get(match,"Row"));try{if(J.Get(match,"Detail")==null)throw new Exception(J.Str(match,"Error")==""?L10n.T("官网未返回详情。"):J.Str(match,"Error"));Parse.Detail(b,J.Get(match,"Detail"),s.Uid,s.Name,catalog);}catch(Exception ex){b.DetailStatus="error";b.DetailError=ex.Message;}s.Battles.Add(b);}
            int missing=s.Battles.Count(b=>b.DetailStatus!="ok");if(missing>0)s.Warnings.Add(missing+L10n.T(" 场详情未取得或无法识别本人；总战绩包含这些场次，个人对位表不包含。完整双方阵容仍可纳入队伍组合表。重新导出可重试。"));Storage.Validate(s);return s;
        }
        static string Quote(string s){if(s==null)s="";if(s.Length>0&&"=+-@\t\r".Contains(s[0]))s="'"+s;return "\""+s.Replace("\"","\"\"")+"\"";}
        public static string Csv(Snapshot s,bool aggregate=false){var lines=new List<string>{L10n.T("模式,我方角色,敌方阵容角色,样本场数,胜场,负场,胜率,口径,赛季,数据范围核对")};foreach(int mode in aggregate?new[]{0}:Modes)foreach(var p in Pairs(s,mode))lines.Add(string.Join(",",new[]{Quote(Label(mode)),Quote(p.Mine.DisplayName),Quote(p.Enemy.DisplayName),p.Games.ToString(),p.Wins.ToString(),(p.Games-p.Wins).ToString(),(100.0*p.Wins/p.Games).ToString("0.00",CultureInfo.InvariantCulture)+"%",Quote(mode<20?L10n.T("双方出战阵容角色共同出现的整场结果"):L10n.T("本人角色与敌方阵容角色共同出现的整场结果")),Quote(s.SeasonName),Quote(Coverage(s,mode))}));return string.Join("\r\n",lines);}
        public static string TeamCsv(Snapshot s,bool aggregate=false){var lines=new List<string>{L10n.T("模式,统计类型,我方组合,敌方组合,样本场数,胜场,负场,胜率,赛季,数据范围核对")};foreach(int m in aggregate?new[]{0}:new[]{21,22})foreach(bool versus in new[]{false,true})foreach(var p in Teams(s,m,versus))lines.Add(string.Join(",",new[]{Quote(Label(m)),Quote(versus?L10n.T("组合对位"):L10n.T("组合表现")),Quote(TeamName(p.Mine)),Quote(TeamName(p.Enemy)),p.Games.ToString(),p.Wins.ToString(),(p.Games-p.Wins).ToString(),(100.0*p.Wins/p.Games).ToString("0.00",CultureInfo.InvariantCulture)+"%",Quote(s.SeasonName),Quote(Coverage(s,m))}));return string.Join("\r\n",lines);}
        public static string TeammateCsv(Snapshot s,bool aggregate=false){var lines=new List<string>{L10n.T("模式,队友昵称,共同场数,胜场,负场,胜率,队友角色场数与胜率,赛季,数据范围核对")};foreach(int m in aggregate?new[]{0}:new[]{21,22})foreach(var t in Teammates(s,m))lines.Add(string.Join(",",new[]{Quote(Label(m)),Quote(t.Name),t.Games.ToString(),t.Wins.ToString(),(t.Games-t.Wins).ToString(),(100.0*t.Wins/t.Games).ToString("0.00",CultureInfo.InvariantCulture)+"%",Quote(t.Roles),Quote(s.SeasonName),Quote(Coverage(s,m))}));return string.Join("\r\n",lines);}
    }
    sealed partial class NativeForm:Form {
        Snapshot data;int mode=22;readonly Dictionary<int,Button> buttons=new Dictionary<int,Button>();
        readonly Label heading=new OutlineLabel(),account=new OutlineLabel(),scope=new OutlineLabel(),metrics=new OutlineLabel(),definition=new OutlineLabel(),status=new OutlineLabel();
        readonly TextBox warnings=new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,BackColor=Color.FromArgb(255,248,229),BorderStyle=BorderStyle.FixedSingle,Dock=DockStyle.Fill};
        readonly DataGridView roles=Grid(),pairs=Grid();readonly ComboBox mine=new OutlineComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=220},pairEnemy=new OutlineComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=220};readonly NumericUpDown minimum=new NumericUpDown{Minimum=1,Maximum=10000,Value=1,Width=70};
        readonly DataGridView teamOverall=Grid(),teamPairs=Grid(),teammates=Grid(),mateRoles=Grid();
        readonly Label mateRoleName=new OutlineLabel{Dock=DockStyle.Top,Height=34,Padding=new Padding(6),AutoEllipsis=true,UseMnemonic=false};FoldPanel mateRoleFold;bool bindingMateRows;DataTable mateSourceTable;List<Teammate> mateDisplayRows=new List<Teammate>();
        readonly ComboBox teamMine=new OutlineComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=130},teamAlly=new OutlineComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=130};
        readonly ComboBox teamUid=new OutlineComboBox{Width=200,DropDownStyle=ComboBoxStyle.DropDownList};readonly TextBox mateUid=new TextBox{Width=200};
        readonly NumericUpDown teamMinimum=new NumericUpDown{Minimum=1,Maximum=10000,Value=1,Width=65};
        readonly Label teamScope=new OutlineLabel(),mateScope=new OutlineLabel(); bool updatingFilters;
        readonly bool preview;readonly string previewPath;
        static DataGridView Grid(){return new OutlineGrid{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,RowHeadersVisible=false,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.AllCells,DefaultCellStyle=new DataGridViewCellStyle{WrapMode=DataGridViewTriState.True,Padding=new Padding(4)},ColumnHeadersDefaultCellStyle=new DataGridViewCellStyle{BackColor=Color.FromArgb(239,244,250),ForeColor=Color.FromArgb(31,48,70),Padding=new Padding(4)},EnableHeadersVisualStyles=false,ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.AutoSize};}
        Button Action(string label,Action action){var b=new OutlineButton{Text=label,AutoSize=true,Height=36,Padding=new Padding(10,4,10,4),FlatStyle=FlatStyle.Flat,BackColor=Color.White};b.Click+=delegate{try{action();}catch(Exception ex){MessageBox.Show(this,L10n.T(ex.Message),L10n.T("操作未完成"),MessageBoxButtons.OK,MessageBoxIcon.Information);}};return b;}
        public NativeForm(bool p,string png,string fixture){
            preview=p;previewPath=png;AutoScaleMode=AutoScaleMode.None;Text=L10n.T("星之翼")+" · "+L10n.T("赛季战绩分析")+" v"+JournalRelease.Current;ClientSize=new Size(1280,900);MinimumSize=new Size(1080,680);Font=new Font("Microsoft YaHei UI",10);BackColor=Color.FromArgb(243,246,250);StartPosition=FormStartPosition.CenterScreen;var area=Screen.PrimaryScreen.WorkingArea;ClientSize=new Size(Math.Min(area.Width-48,1280),Math.Max(641,Math.Min(900,area.Height-80)));
            try{Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);}catch{}
            var tabs=BuildModernUi();
            mine.SelectedIndexChanged+=delegate{if(!updatingFilters)RenderPairs();};pairEnemy.SelectedIndexChanged+=delegate{if(!updatingFilters)RenderPairs();};minimum.ValueChanged+=delegate{RenderPairs();};
            teamMine.SelectedIndexChanged+=delegate{if(!updatingFilters)RenderTeams();};teamAlly.SelectedIndexChanged+=delegate{if(!updatingFilters)RenderTeams();};teamUid.SelectedIndexChanged+=delegate{if(!updatingFilters)RenderTeams();};teamMinimum.ValueChanged+=delegate{RenderTeams();};mateUid.TextChanged+=delegate{RenderMates();};
            if(preview&&File.Exists(fixture)){data=Stats.Decode(fixture);if(previewPath.Contains("跨赛季")){var other=J.Json.Deserialize<Snapshot>(J.Json.Serialize(data));other.Uid="DEMO-ACCOUNT-2";other.Name=L10n.T("演示账号二");data=Aggregation.Create(new[]{data,other});}}LoadSettings();
            RenderWithSources(preview?SourceUpdate.Reload:SourceUpdate.Startup);
            StartOfficialPolling();FormClosed+=delegate{if(refreshCancellation!=null)refreshCancellation.Cancel();};Shown+=delegate{if(preview){Application.DoEvents();tabs.SelectedIndex=previewPath.Contains("排行榜")?6:previewPath.Contains("对手")?4:previewPath.Contains("角色")||previewPath.Contains("概览")||previewPath.Contains("分数")?0:previewPath.Contains("逐场")?1:previewPath.Contains("队友")?3:2;ApplyAppearance();if(previewPath.Contains("分数"))overviewScroll.AutoScrollPosition=new Point(0,overviewScores.Top);if(previewPath.Contains("详情")){using(var d=BattleDetailForm(data.Battles.First(b=>b.Mode==22))){d.StartPosition=FormStartPosition.Manual;d.Location=new Point(-32000,-32000);d.ShowInTaskbar=false;d.Show();d.PerformLayout();Application.DoEvents();using(var image=new Bitmap(d.Width,d.Height)){d.DrawToBitmap(image,new Rectangle(0,0,d.Width,d.Height));image.Save(previewPath);}d.Close();}Close();return;}using(var bmp=new Bitmap(Width,Height)){DrawToBitmap(bmp,new Rectangle(0,0,Width,Height));bmp.Save(previewPath);}Close();}};
        }
        static Label FilterLabel(string text){return new OutlineLabel{Text=text,AutoSize=true,Padding=new Padding(0,5,0,0)};}
        TabPage TeamPage(){
            var page=new TabPage(L10n.T("队伍组合胜率"));var split=new SplitContainer{Size=new Size(960,330),Dock=DockStyle.Fill,Orientation=Orientation.Horizontal,SplitterDistance=120,Panel1MinSize=80,Panel2MinSize=80};
            split.Panel1.Controls.Add(teamOverall);split.Panel1.Controls.Add(new OutlineLabel{Text=L10n.T("我方组合整体表现"),Dock=DockStyle.Top,Height=25,Padding=new Padding(5,3,0,0)});split.Panel2.Controls.Add(teamPairs);split.Panel2.Controls.Add(new OutlineLabel{Text=L10n.T("我方组合 × 敌方组合"),Dock=DockStyle.Top,Height=25,Padding=new Padding(5,3,0,0)});page.Controls.Add(split);
            var header=new Panel{Dock=DockStyle.Top,Height=82};var filters=new FlowLayoutPanel{Dock=DockStyle.Top,Height=44,Padding=new Padding(5),WrapContents=false};filters.Controls.Add(FilterLabel(L10n.T("我的角色")));filters.Controls.Add(teamMine);filters.Controls.Add(FilterLabel(L10n.T("队友角色")));filters.Controls.Add(teamAlly);filters.Controls.Add(FilterLabel(L10n.T("队友昵称")));filters.Controls.Add(teamUid);filters.Controls.Add(FilterLabel(L10n.T("最少场数")));filters.Controls.Add(teamMinimum);header.Controls.Add(filters);teamScope.Dock=DockStyle.Bottom;teamScope.Height=38;teamScope.Padding=new Padding(5);teamScope.ForeColor=Color.SlateGray;header.Controls.Add(teamScope);page.Controls.Add(header);return page;
        }
        TabPage MatePage(){
            var page=new TabPage(L10n.T("队友战绩"));page.Controls.Add(teammates);
            var content=new Panel();content.Controls.Add(mateRoles);content.Controls.Add(mateRoleName);
            mateRoleFold=(FoldPanel)Fold(L10n.T("队友角色与胜率（选中队友后展开）"),content,250,DockStyle.Bottom);page.Controls.Add(mateRoleFold);
            page.Layout+=delegate{if(mateRoleFold.Open){int available=page.ClientSize.Height-page.Controls.Cast<Control>().Where(c=>c!=mateRoleFold&&(c.Dock==DockStyle.Top||c.Dock==DockStyle.Bottom)).Sum(c=>c.Height);int height=Math.Min(Math.Max(30,available-60),30+Math.Max(70,Math.Min(250,(available-30)/2)));if(mateRoleFold.Height!=height)mateRoleFold.Height=height;}};
            var header=new Panel{Dock=DockStyle.Top,Height=82};var filters=new FlowLayoutPanel{Dock=DockStyle.Top,Height=44,Padding=new Padding(5),WrapContents=false};filters.Controls.Add(FilterLabel(L10n.T("搜索昵称")));filters.Controls.Add(mateUid);filters.Controls.Add(Action(L10n.T("清除筛选"),()=>mateUid.Clear()));header.Controls.Add(filters);mateScope.Dock=DockStyle.Bottom;mateScope.Height=38;mateScope.Padding=new Padding(5);mateScope.ForeColor=Color.SlateGray;header.Controls.Add(mateScope);page.Controls.Add(header);
            teammates.CurrentCellChanged+=delegate{if(!bindingMateRows)RenderMateRoles();};teammates.Sorted+=delegate{if(!bindingMateRows)RenderMateRoles();};return page;
        }
        protected override bool ShowWithoutActivation{get{return preview;}}
        void OpenGuide(){string guide=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,L10n.Language=="ja"?"官网导出指南-ja.html":"官网导出指南.html");if(!File.Exists(guide))throw new Exception(L10n.T("缺少官网导出指南，请解压完整程序文件夹。"));Process.Start(new ProcessStartInfo(guide){UseShellExecute=true});}
        void Import(bool cache=false){using(var d=new OpenFileDialog{Filter="战绩 JSON|*.json",Title=cache?L10n.T("打开已保存的赛季（不修改文件）"):L10n.T("选择一次或多次导出的 JSON，同账号同赛季自动合并"),Multiselect=!cache,InitialDirectory=cache?Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"data"):null}){
            if(d.ShowDialog(this)!=DialogResult.OK)return;
            if(cache){data=Stats.Decode(d.FileName);Render();return;}
            var results=ImportLocal(d.FileNames);data=results.Last().Data;Render();status.Text=L10n.T("已合并并保存；下次导入将继续累积。");
            MessageBox.Show(this,string.Join(Environment.NewLine+Environment.NewLine,results.Select(r=>r.Description()))+(results.Count>1?Environment.NewLine+L10n.T("各账号、区服和赛季分别保存；当前显示最后一个。"):""),L10n.T("导入合并完成"),MessageBoxButtons.OK,MessageBoxIcon.Information);
        }}
        void RequireData(){if(data==null)throw new Exception(L10n.T("请先导入战绩。"));}
        void Export(){RequireData();var snapshot=data;object value=snapshot.IsAggregate?(object)new SnapshotArchive{Snapshots=snapshot.ViewSources}:snapshot;BeginExport(L10n.T("星之翼-")+J.SafeName(snapshot.SeasonName)+"-战绩.json",true,()=>ExportWriter.Json(value));}
        void ExportCsv(int kind){RequireData();var snapshot=data;bool all=mode==0;string label=kind==0?L10n.T("四模式角色对位"):kind==1?L10n.T("队伍组合"):kind==2?L10n.T("队友战绩"):L10n.T("对手战绩");BeginExport(L10n.T("星之翼-")+J.SafeName(snapshot.SeasonName)+"-"+label+".csv",false,()=>kind==0?Stats.Csv(snapshot,all):kind==1?Stats.TeamCsv(snapshot,all):kind==2?Stats.TeammateCsv(snapshot,all):OpponentStats.Csv(snapshot,all));}
        static string Rate(int wins,int games){return games==0?"—":(100.0*wins/games).ToString("0.0")+"%";}
        static string Beijing(long unix){return new DateTime(1970,1,1).AddSeconds(unix).AddHours(8).ToString("yyyy-MM-dd HH:mm");}
        void Render(){RenderWithSources(SourceUpdate.Reload);}
        void RenderWithSources(SourceUpdate update){
            status.Text=L10n.T("当前显示 ")+Stats.Label(mode);
            FillModernSources(update);SyncRankMode();
            heading.Text=(data==null?L10n.T("赛季战绩"):data.SeasonName)+" / "+Stats.Label(mode);account.Text=data==null?L10n.T("先在官网选择当前或历史赛季导出，再导入本机统计。"):(data.Demo?L10n.T("演示数据 · 不是你的战绩　"):"")+(data.IsAggregate?data.Name+" · "+data.ViewSources.Count+L10n.T(" 个账号赛季 · 按账号记录累计"):data.Name+"\nUID "+data.Uid);
            foreach(var kv in buttons){kv.Value.BackColor=kv.Key==mode?Color.FromArgb(40,106,195):Color.FromArgb(23,43,69);kv.Value.Text=Stats.Label(kv.Key)+(data==null?"":"  "+data.Battles.Count(b=>kv.Key==0||b.Mode==kv.Key)+L10n.T(" 场"));}
            // A data refresh can change a snapshot in place, so always invalidate all dependent views.
            renderedPages.Clear();
            gameColumns.Clear();
            modeRows=null;
            modeMates=null;
            recordOwners=null;
            recordsCanvas.Rows=new List<Battle>();
            RenderCurrentPage();
            if(modernTabs.SelectedIndex==0)UpdateOverviewLayout();
        }
        readonly HashSet<int> renderedPages=new HashSet<int>();
        List<Battle> modeRows;
        List<Teammate> modeMates;
        List<Battle> ModeRows(){
            if(modeRows==null)modeRows=data==null?new List<Battle>():data.Battles.Where(b=>mode==0||b.Mode==mode).OrderByDescending(b=>b.Start).ToList();
            return modeRows;
        }
        List<Teammate> ModeMates(){
            if(modeMates==null)modeMates=data==null||(mode>0&&mode<20)?new List<Teammate>():Stats.Teammates(data,mode);
            return modeMates;
        }
        void RenderCurrentPage(){
            int page=modernTabs.SelectedIndex;
            if(!settingsReady||page<0||renderedPages.Contains(page))return;
            switch(page){
                case 0: RenderOverview(ModeRows());break;
                case 1: UpdateRecords();break;
                case 2:
                    updatingFilters=true;
                    try{
                        var list=ModeRows();
                        FillChoices(teamMine,list.SelectMany(b=>b.MyRoles));
                        FillChoices(teamAlly,list.SelectMany(b=>b.AllyRoles));
                        FillMateChoices(ModeMates());
                    }finally{updatingFilters=false;}
                    RenderTeams();break;
                case 3: RenderMates();break;
                case 4: RenderOpponents();break;
                case 5: UpdatePairFilters(ModeRows());break;
                case 6: RenderRank();break;
                default: return;
            }
            renderedPages.Add(page);
        }
        void UpdatePairFilters(List<Battle> list){
            var choices=list.Where(b=>b.DetailStatus=="ok").SelectMany(b=>b.MyRoles.GroupBy(r=>r.Id).Select(g=>g.First())).GroupBy(r=>r.Id).OrderByDescending(g=>g.Count());
            updatingFilters=true;
            try{
                string selected=Chosen(mine);mine.Items.Clear();mine.Items.Add(new Choice{Id="",Name=L10n.T("全部角色")});foreach(var g in choices)mine.Items.Add(new Choice{Id=g.Key,Name=g.First().DisplayName});mine.SelectedIndex=0;for(int i=0;i<mine.Items.Count;i++)if(((Choice)mine.Items[i]).Id==selected)mine.SelectedIndex=i;FillChoices(pairEnemy,list.Where(b=>b.DetailStatus=="ok").SelectMany(b=>b.EnemyRoles));
            }finally{updatingFilters=false;}
            RenderPairs();
        }
        void RenderOverview(List<Battle> list){
            int wins=list.Count(b=>b.Result=="win"),ok=list.Count(b=>b.DetailStatus=="ok");metrics.Text=L10n.T("已取得场次 ")+(data==null?"—":list.Count.ToString())+L10n.T("    胜 / 负 / 胜率 ")+wins+" / "+(list.Count-wins)+" / "+Rate(wins,list.Count)+L10n.T("    当前天梯分 ")+OverviewMetrics.Current(data,mode)+"    MVP "+list.Count(b=>b.Mvp);
            scope.Text=data==null?L10n.T("还没有战绩数据。"):L10n.T("截至 ")+Beijing(data.DataAsOf)+L10n.T("　最近查询分页：")+(data.ListComplete?L10n.T("已读完（不等于整季齐全）"):RefreshBrowser.LatestComplete(data)?L10n.T("快速刷新已完成（未回查旧记录）"):L10n.T("尚未读完"))+L10n.T("　本模式详情：")+ok+" / "+list.Count+L10n.T("　全部模式详情：")+data.Battles.Count(b=>b.DetailStatus=="ok")+" / "+data.Battles.Count+L10n.T("\n已累计保存 ")+data.Battles.Count+L10n.T(" 场；来源文件 ")+data.ImportSources.Count+L10n.T(" 份（同一文件重复导入不增加）。");
            definition.Text=mode==0?L10n.T("全部模式合计：总胜场 / 总场次；队伍组合与队友仅汇总两种 2v2 模式。"):mode<20?L10n.T("1v1：双方出战阵容角色共同出现时的整场胜率；每个角色每场计一次。队伍和队友统计适用于 2v2。"):L10n.T("2v2：个人对位仅用本人角色；队伍组合包括队友，A+B 与 B+A 合并，A+A 保留。各组合每场计一次。");
            var warn=data==null?new List<string>():data.Warnings.Where(w=>!w.StartsWith("[场数核对]")).ToList();if(data!=null){foreach(int m in new[]{12,22}.OrderBy(m=>m==mode?1:0))if(Stats.CoverageMismatch(data,m))warn.Insert(0,Stats.Coverage(data,m)+L10n.T("个人对位、队伍和队友统计只覆盖已取得记录。"));if(list.Count>0)warn.Add(L10n.T("本模式记录范围：")+Beijing(list.Min(b=>b.Start))+L10n.T(" 至 ")+Beijing(list.Max(b=>b.Start))+"。");}if(data!=null&&!data.ListComplete&&!RefreshBrowser.LatestComplete(data))warn.Insert(0,L10n.T("最近一次查询分页尚未读完；此前已保存记录仍保留在累计统计中。"));if(data!=null&&!string.IsNullOrWhiteSpace(data.MergeNote))warn.Add(L10n.T("最近合并：")+data.MergeNote);if(data!=null&&data.Demo)warn.Insert(0,L10n.T("界面演示数据，不是你的真实战绩。"));warnings.Text=warn.Count==0?L10n.T("缺少详情的对局仍计入总战绩，但不进入角色对位表。"):L10n.T("提示：")+string.Join(Environment.NewLine,warn.Select(w=>L10n.T(w)));warnings.ForeColor=warn.Count==0?Color.SlateGray:Color.DarkGoldenrod;
            SyncScoreMode();var rt=new DataTable();rt.Columns.Add(mode<20?L10n.T("我的阵容角色"):L10n.T("我的角色"));rt.Columns.Add(L10n.T("场次"),typeof(int));rt.Columns.Add(L10n.T("胜"),typeof(int));rt.Columns.Add(L10n.T("负"),typeof(int));rt.Columns.Add(L10n.T("胜率"),typeof(double));rt.Columns.Add(L10n.T("天梯分净增减"),typeof(long));rt.Columns.Add(L10n.T("分数覆盖（有分数 / 天梯场次）"));rt.Columns.Add(L10n.T("头像"),typeof(System.Drawing.Image));
            var roleList=list.Where(b=>b.DetailStatus=="ok").SelectMany(b=>b.MyRoles.GroupBy(r=>r.Id).Select(g=>g.First()).Select(r=>new{Role=r,Win=b.Result=="win",Battle=b})).GroupBy(x=>x.Role.Id).OrderByDescending(g=>g.Count()).ToList();foreach(var g in roleList){int n=g.Count(),w=g.Count(x=>x.Win);var score=RoleScoreStats.For(g.Select(x=>x.Battle));rt.Rows.Add(g.First().Role.DisplayName,n,w,n-w,100.0*w/n,score.Delta.HasValue?(object)score.Delta.Value:DBNull.Value,score.RankedGames==0?L10n.T("匹配不计"):score.Recorded+" / "+score.RankedGames,AvatarImages.Get(g.First().Role));}BindSorted(roles,rt,L10n.T("场次"));roles.Columns[mode<20?L10n.T("我的阵容角色"):L10n.T("我的角色")].HeaderText=L10n.T("角色");roles.Columns[L10n.T("分数覆盖（有分数 / 天梯场次）")].Visible=false;roles.Columns[L10n.T("分数覆盖（有分数 / 天梯场次）")].ToolTipText=L10n.T("有分数记录的场数 / 天梯场次");foreach(DataGridViewColumn col in roles.Columns)if(col.Name!=L10n.T("头像"))col.FillWeight=col.Name==L10n.T("胜")||col.Name==L10n.T("负")?35:col.Name==L10n.T("场次")?55:col.Name==L10n.T("胜率")?60:col.Name==L10n.T("我的角色")||col.Name==L10n.T("我的阵容角色")?100:80;roles.Columns[L10n.T("天梯分净增减")].DefaultCellStyle.Format="+0;-0;0";roles.Columns[L10n.T("天梯分净增减")].DefaultCellStyle.NullValue=L10n.T("未记录");FormatRoleScores();
        }
        void FormatRoleScores(){
            foreach(DataGridViewRow row in roles.Rows)row.Cells[L10n.T("天梯分净增减")].Style.NullValue=Convert.ToString(row.Cells[L10n.T("分数覆盖（有分数 / 天梯场次）")].Value)==L10n.T("匹配不计")?"—":L10n.T("未记录");
        }
        static string Chosen(ComboBox box){return box.SelectedItem is Choice?((Choice)box.SelectedItem).Id:"";}
        static void FillChoices(ComboBox box,IEnumerable<Role> source){string selected=Chosen(box);box.Items.Clear();box.Items.Add(new Choice{Id="",Name=L10n.T("全部角色")});foreach(var r in source.GroupBy(r=>r.Id).Select(g=>g.First()).OrderBy(r=>r.Name))box.Items.Add(new Choice{Id=r.Id,Name=r.DisplayName});box.SelectedIndex=0;for(int i=0;i<box.Items.Count;i++)if(((Choice)box.Items[i]).Id==selected)box.SelectedIndex=i;}
        static DataTable ResultsTable(string first,string second){var table=new DataTable();table.Columns.Add(first);if(second!="")table.Columns.Add(second);foreach(string c in new[]{L10n.T("场次"),L10n.T("胜"),L10n.T("负")})table.Columns.Add(c,typeof(int));table.Columns.Add(L10n.T("胜率"),typeof(double));return table;}
        void RenderTeams(){DataTable overall=ResultsTable(L10n.T("我方组合"),""),versus=ResultsTable(L10n.T("我方组合"),L10n.T("敌方组合"));bool active=data!=null&&(mode==0||mode>20);teamMine.Enabled=teamAlly.Enabled=teamUid.Enabled=teamMinimum.Enabled=active;
            if(active){string own=Chosen(teamMine),ally=Chosen(teamAlly),uid=Chosen(teamUid);foreach(bool v in new[]{false,true})foreach(var p in Stats.Teams(data,mode,v,own,ally,uid).Where(p=>p.Games>=teamMinimum.Value)){var values=new List<object>{Stats.TeamName(p.Mine)};if(v)values.Add(Stats.TeamName(p.Enemy));values.AddRange(new object[]{p.Games,p.Wins,p.Games-p.Wins,100.0*p.Wins/p.Games});(v?versus:overall).Rows.Add(values.ToArray());}int total=data.Battles.Count(b=>(mode==0||b.Mode==mode)),valid=data.Battles.Count(b=>(mode==0||b.Mode==mode)&&Stats.HasTeam(b)),filtered=Stats.TeamBattles(data,mode,own,ally,uid).Count;teamScope.Text=L10n.T("双方组合完整：")+valid+" / "+total+L10n.T(" 场；筛选命中 ")+filtered+L10n.T(" 场。两人顺序合并；相同角色双人组合保留。");}else teamScope.Text=L10n.T("请选择 2v2 匹配或 2v2 天梯并导入战绩；队伍组合统计不用于 1v1。");BindSorted(teamOverall,overall,L10n.T("场次"));BindSorted(teamPairs,versus,L10n.T("场次"));
        }
        Teammate SelectedMate(){var row=teammates.CurrentRow;if(row==null||mateSourceTable==null)return null;var view=row.DataBoundItem as DataRowView;if(view==null||view.Row.Table!=mateSourceTable)return null;int index=mateSourceTable.Rows.IndexOf(view.Row);return index>=0&&index<mateDisplayRows.Count?mateDisplayRows[index]:null;}
        void RenderMateRoles(){
            var selected=SelectedMate();var table=new DataTable();table.Columns.Add(L10n.T("头像"),typeof(Image));table.Columns.Add(L10n.T("队友角色"));foreach(string c in new[]{L10n.T("共同场数"),L10n.T("胜"),L10n.T("负")})table.Columns.Add(c,typeof(int));table.Columns.Add(L10n.T("胜率"),typeof(double));
            if(selected!=null)foreach(var row in selected.RoleRows)table.Rows.Add(AvatarImages.Get(row.Role),row.Role.DisplayName,row.Games,row.Wins,row.Games-row.Wins,100.0*row.Wins/row.Games);
            mateRoleName.Text=selected==null?L10n.T("请先在上方选择一个队友。"):selected.Name+" · "+selected.RoleRows.Count+L10n.T(" 个角色");mateRoleName.Height=Math.Max(34,mateRoleName.Font.Height+mateRoleName.Padding.Vertical+4);BindSorted(mateRoles,table,L10n.T("共同场数"));mateRoles.Columns[L10n.T("头像")].AutoSizeMode=DataGridViewAutoSizeColumnMode.None;mateRoles.Columns[L10n.T("头像")].Width=AvatarRowHeight()+8;
        }
        void RenderMates(){
            var previous=SelectedMate();string previousIdentity=previous==null?"":previous.Identity;var table=new DataTable();table.Columns.Add(L10n.T("队友昵称"));foreach(string c in new[]{L10n.T("共同场数"),L10n.T("胜"),L10n.T("负")})table.Columns.Add(c,typeof(int));table.Columns.Add(L10n.T("胜率"),typeof(double));bool active=data!=null&&(mode==0||mode>20);mateUid.Enabled=active;var displayed=new List<Teammate>();
            if(active){string filter=mateUid.Text.Trim();var all=ModeMates();displayed=filter.Length==0?all:all.Where(t=>t.MatchesName(filter)).ToList();foreach(var t in displayed)table.Rows.Add(t.DisplayName,t.Games,t.Wins,t.Games-t.Wins,100.0*t.Wins/t.Games);int known=all.Sum(t=>t.Games),total=data.Battles.Count(b=>(mode==0||b.Mode==mode));mateScope.Text=L10n.T("队友记录：")+known+" / "+total+L10n.T(" 场。");}else mateScope.Text=L10n.T("请选择 2v2 匹配或 2v2 天梯；这里统计你与各队友共同参加的对局。");
            bindingMateRows=true;try{mateSourceTable=table;mateDisplayRows=displayed;BindSorted(teammates,table,L10n.T("共同场数"));float[] weights={150,80,55,55,70};for(int i=0;i<weights.Length;i++)teammates.Columns[i].FillWeight=weights[i];foreach(DataGridViewRow row in teammates.Rows){var view=row.DataBoundItem as DataRowView;if(view==null||view.Row.Table!=table)continue;int index=table.Rows.IndexOf(view.Row);if(index>=0&&index<displayed.Count&&displayed[index].Identity==previousIdentity){teammates.CurrentCell=row.Cells[L10n.T("队友昵称")];break;}}}finally{bindingMateRows=false;}RenderMateRoles();
        }
        void RenderPairs(){var table=new DataTable();foreach(string c in new[]{L10n.T("我方角色"),L10n.T("敌方阵容角色")})table.Columns.Add(c);foreach(string c in new[]{L10n.T("样本场数"),L10n.T("胜"),L10n.T("负")})table.Columns.Add(c,typeof(int));table.Columns.Add(L10n.T("胜率"),typeof(double));string id=Chosen(mine),enemy=Chosen(pairEnemy);if(data!=null)foreach(var p in Stats.Pairs(data,mode).Where(p=>(id==""||p.Mine.Id==id)&&(enemy==""||p.Enemy.Id==enemy)&&p.Games>=minimum.Value))table.Rows.Add(p.Mine.DisplayName,p.Enemy.DisplayName,p.Games,p.Wins,p.Games-p.Wins,100.0*p.Wins/p.Games);BindSorted(pairs,table,L10n.T("样本场数"));}
    }
    static class NativeProgram {
        [STAThread]static void Main(string[] args){try{if(args.Length>2&&args[0]=="--verify"){var s=Stats.Decode(args[1]);if(s.Battles.Count!=16||s.Battles.Any(b=>b.DetailStatus!="ok"))throw new Exception("Fixture details incomplete");foreach(int m in Stats.Modes){if(s.Battles.Count(b=>b.Mode==m)!=4)throw new Exception("Mode isolation failed");var ps=Stats.Pairs(s,m);if(ps.Any(p=>p.Games!=4))throw new Exception("Pair deduplication failed");if(m>20&&(ps.Count!=1||ps[0].Mine.Id!="1"||ps[0].Enemy.Id!="4"))throw new Exception("Ally exclusion failed");}Storage.Save(args[2],s);File.WriteAllText(args[2]+".passed.txt","PASS: raw official-schema import, 16 battles, 4 independent modes, second-position self, ally exclusion, duplicate opponent counted once, all details recognized");return;}L10n.Load();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);bool isPreview=args.Length>2&&args[0]=="--preview";bool firstWindow=true;do{L10n.Reopen=false;using(var f=new NativeForm(isPreview,isPreview?args[1]:null,isPreview?args[2]:null)){if(isPreview){f.StartPosition=FormStartPosition.Manual;f.Location=new Point(-32000,-32000);f.ShowInTaskbar=false;}else if(firstWindow){f.StartupUpdateSource=JournalRelease.Fetch;firstWindow=false;}Application.Run(f);}}while(L10n.Reopen&&!isPreview);}catch(Exception ex){if(args.Length>1)File.WriteAllText(args[1]+".error.txt",ex.ToString());else MessageBox.Show(L10n.T(ex.Message),L10n.T("星之翼战绩统计"));}}
    }
}



