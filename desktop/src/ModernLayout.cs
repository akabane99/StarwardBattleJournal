using System;using System.Collections.Generic;using System.Drawing;using System.IO;using System.Linq;using System.Windows.Forms;
namespace XzyBattleStats {
sealed class FoldPanel:Panel {
 readonly Button toggle;readonly Control content;int expanded;readonly string title;public bool Open;public bool IsHelp;bool fittingHelp;public string Title{get{return title;}}public Control Content{get{return content;}}
 public FoldPanel(string title,Control child,int height,DockStyle dock){this.title=title;content=child;expanded=height;Dock=dock;Height=30;toggle=new OutlineButton{Text="⌄ "+title,Dock=DockStyle.Top,Height=30,TextAlign=ContentAlignment.MiddleLeft,FlatStyle=FlatStyle.Flat,Padding=new Padding(8,0,0,0)};content.Dock=DockStyle.Fill;content.Visible=false;Controls.Add(content);Controls.Add(toggle);toggle.Click+=delegate{SetOpen(!Open);};}
 public void SetOpen(bool value){Open=value;content.Visible=value;Height=toggle.Height+(value?expanded:0);toggle.Text=(value?"⌃ ":"⌄ ")+title;PerformLayout();}
 public void MakeHelp(){IsHelp=true;Dock=DockStyle.None;Tag="help-center";foreach(var c in Descendants(content)){var label=c as Label;if(label!=null)label.AutoSize=false;c.TextChanged+=delegate{PerformLayout();};c.FontChanged+=delegate{PerformLayout();};}PerformLayout();}
 static IEnumerable<Control> Descendants(Control root){yield return root;foreach(Control child in root.Controls)foreach(var c in Descendants(child))yield return c;}
 static int FitContent(Control c,int width){if(c is Label||c is TextBoxBase){int h=string.IsNullOrEmpty(c.Text)?0:TextRenderer.MeasureText(c.Text,c.Font,new Size(Math.Max(80,width-c.Padding.Horizontal-12),int.MaxValue),TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix).Height+c.Padding.Vertical+12;c.Width=width;c.Height=Math.Max(1,h);return h;}int top=0;foreach(Control child in c.Controls.Cast<Control>().Reverse().ToList()){child.Dock=DockStyle.None;child.Left=0;child.Top=top;top+=FitContent(child,width);}c.Width=width;c.Height=Math.Max(1,top);return top;}
 protected override void OnLayout(LayoutEventArgs e){base.OnLayout(e);if(!IsHelp||fittingHelp)return;fittingHelp=true;try{int width=Math.Max(150,ClientSize.Width);toggle.Height=Math.Max(30,TextRenderer.MeasureText(toggle.Text,toggle.Font,new Size(Math.Max(80,width-22),int.MaxValue),TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix).Height+10);expanded=Math.Max(30,FitContent(content,width));Height=toggle.Height+(Open?expanded:0);}finally{fittingHelp=false;}}
}
sealed class ResponsiveFilterBar:FlowLayoutPanel {
 bool resizing;
 public ResponsiveFilterBar(){Dock=DockStyle.Top;WrapContents=true;Padding=new Padding(6);Margin=new Padding(0);}
 protected override void OnLayout(LayoutEventArgs e){if(resizing){base.OnLayout(e);return;}resizing=true;try{foreach(var group in Controls.OfType<FlowLayoutPanel>().Where(g=>g.AutoSize&&!g.WrapContents)){group.PerformLayout();int minimum=group.Controls.Cast<Control>().Select(c=>c.Bottom+c.Margin.Bottom).DefaultIfEmpty(0).Max()+group.Padding.Bottom;group.MinimumSize=new Size(group.MinimumSize.Width,minimum);}base.OnLayout(e);if(Width<50)return;int height=Controls.Cast<Control>().Where(c=>c.Visible).Select(c=>c.Bottom+c.Margin.Bottom).DefaultIfEmpty(28).Max()+Padding.Bottom;if(Height!=height)Height=height;}finally{resizing=false;}}
}
sealed partial class NativeForm {
 readonly ComboBox sourceChoice=new OutlineComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=470};readonly Dictionary<string,Snapshot> sourceOptions=new Dictionary<string,Snapshot>();bool fillingSources;TabControl modernTabs;Panel modernTop,overviewScroll,rolePanel,overviewScores,modernSidebar,modernContent,modernRight,rightOverview;TableLayoutPanel topLayout,modeLayout,refreshLayout;FoldPanel overviewRefreshFold;readonly Label[] overviewKpis=new OutlineLabel[4];bool arrangingPortrait;TableLayoutPanel modernNav;readonly Button battleRefreshButton=new OutlineButton{Text=L10n.T("刷新战绩"),AutoSize=true,Padding=new Padding(12,4,12,4)},battleStopButton=new OutlineButton{Text=L10n.T("停止刷新"),AutoSize=true,Enabled=false,Padding=new Padding(12,4,12,4)};readonly Label battleRefreshStatus=new OutlineLabel{AutoSize=false,Text="",Padding=new Padding(8)};
 void ShowOperationStatus(Control c){for(var parent=c.Parent;parent!=null;parent=parent.Parent){var f=parent as FoldPanel;if(f!=null){f.SetOpen(true);break;}}}
 Control Fold(string title,Control child,int height,DockStyle dock=DockStyle.Top){return new FoldPanel(title,child,height,dock);}
 TabControl BuildModernUi(){
  modernTabs=new TabControl{Dock=DockStyle.Fill,Appearance=TabAppearance.FlatButtons,SizeMode=TabSizeMode.Fixed,ItemSize=new Size(1,1),Padding=new Point(0,0)};
  var settingsPage=new TabPage(L10n.T("设置"));var settings=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(14)};AddUpdateSettings(settings);AddSettings(settings);foreach(var b in new[]{Action(L10n.T("获取官网战绩"),()=>OpenOfficialProfiles()),Action(L10n.T("导入 / 合并 JSON"),()=>Import()),Action(L10n.T("打开本机缓存"),()=>Import(true)),Action(L10n.T("导出当前数据"),()=>Export()),Action(L10n.T("备份全部赛季"),()=>BackupAll()),Action(L10n.T("删除账号资料"),()=>ManageAccounts()),Action(L10n.T("恢复上次删除"),()=>RestoreDeletedAccounts()),Action(L10n.T("跨账号 / 赛季汇总"),()=>SelectAggregate()),Action(L10n.T("导出角色对位 CSV"),()=>ExportCsv(0)),Action(L10n.T("导出队伍组合 CSV"),()=>ExportCsv(1)),Action(L10n.T("导出队友 CSV"),()=>ExportCsv(2)),Action(L10n.T("导出对手 CSV"),()=>ExportCsv(3))})settings.Controls.Add(b);foreach(var label in settings.Controls.OfType<Label>().Where(l=>l.Text==L10n.T("统计排序")||l.Text==L10n.T("方向")).ToList())settings.Controls.Remove(label);var help=Fold(L10n.T("使用方法与统计口径"),new OutlineLabel{Text=L10n.T("导入 JSON 与获取官网战绩在设置中。多次查询按完整对局 ID 合并，保留此前独有记录并补齐详情。不同账号、区服、赛季分别保存，也可选择汇总范围。\n数据导出兼容安卓；全部模式按总胜场 / 总场次统计。\n刷新战绩使用独立账号网页保存的登录，首次指定对应网页并登录；以后会记住对应关系。登录失效时在打开的官网网页完成验证。程序自动合并成功后才标记文件已导入。\n字体有七档，支持深浅主题。分数走势位于赛季概览底部，按账号、赛季分别绘制；匹配不计算天梯分。排行榜为官网公开前 100 名，胜率来自已导入历史。"),Padding=new Padding(10)},180);help.Width=600;settings.Controls.Add(help);settingsPage.Controls.Add(settings);
  overviewScroll=new Panel{Dock=DockStyle.Fill,AutoScroll=true,Padding=new Padding(8)};var overview=new TabPage(L10n.T("赛季概览"));overview.Controls.Add(overviewScroll);
  var score=ScorePage();overviewScores=new Panel{Dock=DockStyle.Top,Height=510};foreach(Control c in score.Controls.Cast<Control>().ToList())overviewScores.Controls.Add(c);score.Dispose();var scoreHeading=new OutlineLabel{Text=L10n.T("天梯分数 · 日期走势"),Dock=DockStyle.Top,Height=30,Padding=new Padding(8),Font=new Font(Font,FontStyle.Bold)};overviewScores.Controls.Add(scoreHeading);overviewScroll.Controls.Add(overviewScores);
  rolePanel=new Panel{Dock=DockStyle.Top,Height=370};rolePanel.Controls.Add(roles);rolePanel.Controls.Add(new OutlineLabel{Text=L10n.T("我的角色表现"),Dock=DockStyle.Top,Height=30,Padding=new Padding(8),Font=new Font(Font,FontStyle.Bold)});rolePanel.Controls.Add(Fold(L10n.T("角色积分统计说明"),new OutlineLabel{Text=L10n.T("天梯分为本人实际分差之和；匹配不计。1v1 阵容内各角色共享该局分差，不可将各角色积分相加作为账号总增减。"),Padding=new Padding(8)},50,DockStyle.Bottom));overviewScroll.Controls.Add(rolePanel);
  var range=new Panel();scope.Dock=DockStyle.Top;scope.Height=60;definition.Dock=DockStyle.Top;definition.Height=45;warnings.Dock=DockStyle.Fill;range.Controls.Add(warnings);range.Controls.Add(definition);range.Controls.Add(scope);overviewScroll.Controls.Add(Fold(L10n.T("数据范围与说明"),range,190));rightOverview=new Panel{Dock=DockStyle.Top};var kpis=new TableLayoutPanel{Dock=DockStyle.Top,Height=176,ColumnCount=1,RowCount=4,Padding=new Padding(3)};kpis.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));for(int i=0;i<4;i++){kpis.RowStyles.Add(new RowStyle(SizeType.Percent,25));overviewKpis[i]=new OutlineLabel{Dock=DockStyle.Fill,Padding=new Padding(4),Margin=new Padding(3),Font=new Font(Font.FontFamily,10,FontStyle.Bold),TextAlign=ContentAlignment.MiddleLeft};kpis.Controls.Add(overviewKpis[i],0,i);var metric=overviewKpis[i];metric.SizeChanged+=delegate{FitOverviewKpi(metric);};}rightOverview.Controls.Add(kpis);
  refreshLayout=new TableLayoutPanel{Dock=DockStyle.Top,Height=46,ColumnCount=2,RowCount=1,Padding=new Padding(3)};for(int i=0;i<2;i++)refreshLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));foreach(var b in new[]{battleRefreshButton,battleStopButton}){b.AutoSize=false;b.Dock=DockStyle.Fill;b.Padding=new Padding(2);b.Margin=new Padding(3);}refreshLayout.Controls.Add(battleRefreshButton,0,0);refreshLayout.Controls.Add(battleStopButton,1,0);battleRefreshButton.Click+=delegate{StartBattleRefresh();};battleStopButton.Click+=delegate{if(refreshCancellation!=null)refreshCancellation.Cancel();};overviewRefreshFold=(FoldPanel)Fold(L10n.T("刷新状态"),battleRefreshStatus,140);rightOverview.Controls.Add(overviewRefreshFold);rightOverview.Controls.Add(refreshLayout);var methodBar=new Panel{Dock=DockStyle.Top,Height=68,Padding=new Padding(5)};fetchMethod.Items.AddRange(new object[]{L10n.T("快速刷新战绩"),L10n.T("全量刷新战绩")});fetchMethod.SelectedIndex=0;fetchMethod.Dock=DockStyle.Fill;methodBar.Controls.Add(fetchMethod);methodBar.Controls.Add(new OutlineLabel{Dock=DockStyle.Top,Height=24,Text=L10n.T("刷新方式")});rightOverview.Controls.Add(methodBar);fetchMethod.SelectedIndexChanged+=delegate{if(settingsReady)SaveSettings();};overviewRefreshFold.SizeChanged+=delegate{PaintModernNav();};
  var pairsPage=new TabPage(L10n.T("对手角色"));pairsPage.Controls.Add(pairs);var filters=new FlowLayoutPanel{Dock=DockStyle.Top,Height=44,Padding=new Padding(6)};filters.Controls.AddRange(new Control[]{FilterLabel(L10n.T("我的角色")),mine,FilterLabel(L10n.T("对手角色")),pairEnemy,FilterLabel(L10n.T("最少场数")),minimum});pairsPage.Controls.Add(filters);var records=new TabPage(L10n.T("逐场记录"));records.Controls.Add(RecordsPage());modernTabs.TabPages.AddRange(new[]{overview,records,TeamPage(),MatePage(),OpponentPage(),pairsPage,LeaderboardPage(),settingsPage});
  // The first render runs before WinForms creates the tab handle.
  modernTabs.SelectedIndex=0;
  modernTop=new Panel{Dock=DockStyle.Top,Height=450,Padding=new Padding(6,8,6,6)};
  topLayout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4};topLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));foreach(int h in new[]{70,175,130,60})topLayout.RowStyles.Add(new RowStyle(SizeType.Absolute,h));
  var selected=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2};selected.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));for(int i=0;i<2;i++)selected.RowStyles.Add(new RowStyle(SizeType.Percent,50));selected.Controls.Add(FilterLabel(L10n.T("账号 / 赛季")),0,0);sourceChoice.Dock=DockStyle.Fill;selected.Controls.Add(sourceChoice,0,1);topLayout.Controls.Add(selected,0,0);
  modeLayout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=5};modeLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));for(int i=0;i<5;i++)modeLayout.RowStyles.Add(new RowStyle(SizeType.Percent,20));int modeAt=0;foreach(int m in new[]{0,11,12,21,22}){int value=m;var button=new OutlineButton{Text=Stats.Label(m),Dock=DockStyle.Fill,FlatStyle=FlatStyle.Flat,Margin=new Padding(3),UseCompatibleTextRendering=true};button.Click+=delegate{mode=value;RenderWithSources(SourceUpdate.View);if(modernTabs.SelectedIndex==6)RefreshRank(false);};buttons[m]=button;modeLayout.Controls.Add(button,0,modeAt++);}topLayout.Controls.Add(modeLayout,0,1);
  var sorting=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4};sorting.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));for(int i=0;i<4;i++)sorting.RowStyles.Add(new RowStyle(SizeType.Percent,25));sorting.Controls.Add(FilterLabel(L10n.T("统计排序")),0,0);sortChoice.Dock=DockStyle.Fill;sorting.Controls.Add(sortChoice,0,1);sorting.Controls.Add(FilterLabel(L10n.T("方向")),0,2);sortDirection.Dock=DockStyle.Fill;sorting.Controls.Add(sortDirection,0,3);topLayout.Controls.Add(sorting,0,2);account.Dock=DockStyle.Fill;account.AutoEllipsis=false;account.Padding=new Padding(3);topLayout.Controls.Add(account,0,3);modernTop.Controls.Add(topLayout);
  sourceChoice.SelectedIndexChanged+=delegate{
   if(fillingSources)return;
   string key=Chosen(sourceChoice);
   if(key=="@aggregate"){
    try{SelectAggregate();}catch(Exception e){status.Text=e.Message;}
    SelectCurrentSource();
    return;
   }
   Snapshot chosenSource;
   if(!sourceOptions.TryGetValue(key,out chosenSource))return;
   // The selected row of an aggregate may itself contain unsaved matches.
   bool leavingAggregate=data!=null&&data.IsAggregate;
   verifiedHashes.Remove(key); // Once active, the view may acquire unsaved data.
   data=chosenSource;
   RenderWithSources(leavingAggregate?SourceUpdate.Reload:SourceUpdate.Switch);
  };
  modernSidebar=new Panel{Dock=DockStyle.Left,Width=154,Padding=new Padding(8,14,8,8)};modernNav=new TableLayoutPanel{Dock=DockStyle.Top,Height=400,ColumnCount=1,RowCount=8,Padding=new Padding(0)};modernNav.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));for(int i=0;i<8;i++)modernNav.RowStyles.Add(new RowStyle(SizeType.Absolute,50));
  string[] labels={L10n.T("赛季概览"),L10n.T("逐场记录"),L10n.T("队伍组合"),L10n.T("队友战绩"),L10n.T("对手战绩"),L10n.T("对手角色"),L10n.T("排行榜"),L10n.T("设置")};for(int i=0;i<8;i++){int at=i;var button=new OutlineButton{Text=labels[i],Dock=DockStyle.Fill,FlatStyle=FlatStyle.Flat,Margin=new Padding(0,3,0,3),TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(12,0,0,0),Tag=i};button.Click+=delegate{modernTabs.SelectedIndex=at;if(at==6)RefreshRank(false);};modernNav.Controls.Add(button,0,i);}modernSidebar.Controls.Add(modernNav);modernSidebar.Controls.Add(new OutlineLabel{Text=L10n.T("星之翼\n战绩分析"),Dock=DockStyle.Top,Height=68,Padding=new Padding(10),Font=new Font(Font.FontFamily,13,FontStyle.Bold)});
  modernContent=new Panel{Dock=DockStyle.Fill};status.Dock=DockStyle.Bottom;status.Height=25;status.Padding=new Padding(8,3,0,0);modernContent.Controls.Add(modernTabs);modernContent.Controls.Add(updateNotice);var operation=new Panel();operation.Controls.Add(status);status.Dock=DockStyle.Fill;operation.Controls.Add(operationBar);modernContent.Controls.Add(Fold(L10n.T("操作状态"),operation,45,DockStyle.Bottom));modernRight=new Panel{Dock=DockStyle.Right,Width=280,Padding=new Padding(8),AutoScroll=true};modernRight.Controls.Add(rightOverview);modernRight.Controls.Add(modernTop);Controls.Add(modernContent);Controls.Add(modernRight);Controls.Add(modernSidebar);FoldLegacyNotes(modernTabs);ConsolidateHelp(settings);EnableResponsiveFilters(modernTabs);modernContent.Resize+=delegate{PaintModernNav();};modernTabs.SelectedIndexChanged+=delegate{RenderCurrentPage();PaintModernNav();};return modernTabs;
 }
 void FoldLegacyNotes(Control root){foreach(var label in new[]{teamScope,mateScope,opponentScope})if(label.Parent!=null){var p=label.Parent;int height=label.Height;p.Controls.Remove(label);var fold=Fold(L10n.T("数据范围与说明"),label,height,DockStyle.Bottom);p.Controls.Add(fold);p.Height+=30-height;}var bars=Tree(root).OfType<FlowLayoutPanel>().Where(p=>p.Controls.OfType<Label>().Any(l=>l.Text.StartsWith(L10n.T("左侧我方")))).ToList();foreach(var bar in bars){var labels=bar.Controls.OfType<Label>().Where(l=>l.Text.StartsWith(L10n.T("左侧我方"))).ToList();foreach(var l in labels){bar.Controls.Remove(l);var parent=bar.Parent;parent.Controls.Add(Fold(L10n.T("逐场记录说明"),l,40,DockStyle.Bottom));}}}
 enum SourceUpdate { Startup, Reload, View, Switch }
 string[] sourceStamp;
 bool diskOnly;
 // Hashes describe only one-to-one disk sources. Never index a temporary or merged selection.
 Dictionary<string,string> verifiedHashes=new Dictionary<string,string>();
 internal List<MergeResult> ImportLocal(IEnumerable<string> paths){
  return Archive.Import(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"data"),paths,verifiedHashes);
 }
 IEnumerable<Snapshot> SelectorInputs(FileInfo[] files,Dictionary<string,string> hashes){
  var priorKeys=verifiedHashes.ToDictionary(p=>p.Value,p=>p.Key);
  foreach(var file in files){
   string hash,key;
   List<Snapshot> rows;
   using(var stream=file.OpenRead()){
    hash=Archive.Fingerprint(stream);
    Snapshot prior;
    rows=priorKeys.TryGetValue(hash,out key)&&sourceOptions.TryGetValue(key,out prior)
     ?new List<Snapshot>{prior}:Stats.DecodeMany(file.FullName);
   }
   foreach(var row in rows){
    key=Merge.Key(row);
    hashes[key]=rows.Count==1&&!hashes.ContainsKey(key)?hash:null;
    yield return row;
   }
  }
 }
 void FillModernSources(SourceUpdate update){
  if(modernTabs==null)return;
  try{
   var files=SourceFiles();
   var stamp=files.Select(f=>f.Name+"|"+f.Length+"|"+f.LastWriteTimeUtc.Ticks).ToArray();
   // Reuse only the selector's validated snapshots for UI-only changes.
   // Imports and other writes request Reload even on coarse-timestamp drives.
   bool unchanged=sourceStamp!=null&&stamp.SequenceEqual(sourceStamp);
   if(unchanged&&(update==SourceUpdate.View||(update==SourceUpdate.Switch&&diskOnly)))return;
   // On a stable switch the previous single account's temporary data no longer applies.
   var active=update==SourceUpdate.Switch&&unchanged?null:data;
   var hashes=new Dictionary<string,string>();
   var sources=LoadSources(SelectorInputs(files,hashes),active);
   if(update==SourceUpdate.Startup)data=sources.FirstOrDefault(s=>!s.Demo);
   // Exclude an in-memory overlay, and any row exposed as the editable current view.
   if(active!=null&&active.IsAggregate)foreach(var s in active.ViewSources)hashes.Remove(Merge.Key(s));
   if(data!=null&&!data.IsAggregate)hashes.Remove(Merge.Key(data));
   verifiedHashes=hashes.Where(p=>p.Value!=null).ToDictionary(p=>p.Key,p=>p.Value);
   fillingSources=true;
   sourceOptions.Clear();sourceChoice.Items.Clear();
   foreach(var s in sources){
    string key=Merge.Key(s);sourceOptions[key]=s;
    sourceChoice.Items.Add(new Choice{Id=key,Name=s.SeasonName+" · "+s.Name+" · "+s.GameCode});
   }
   sourceChoice.Items.Add(new Choice{Id="@aggregate",Name=data!=null&&data.IsAggregate?L10n.T("当前汇总 · ")+data.ViewSources.Count+L10n.T(" 个账号赛季"):L10n.T("选择跨账号 / 跨赛季汇总…")});
   SelectCurrentSource();
   diskOnly=active==null;
   sourceStamp=stamp;
  }catch(Exception e){
   verifiedHashes.Clear();
   sourceStamp=null;
   status.Text=L10n.T("账号列表读取失败：")+e.Message;
  }finally{fillingSources=false;}
 }
 void SelectCurrentSource(){
  string selected=data==null?"":data.IsAggregate?"@aggregate":Merge.Key(data);
  bool previous=fillingSources;
  fillingSources=true;
  try{
   for(int i=0;i<sourceChoice.Items.Count;i++)
    if(((Choice)sourceChoice.Items[i]).Id==selected){sourceChoice.SelectedIndex=i;return;}
   sourceChoice.SelectedIndex=-1;
  }finally{fillingSources=previous;}
 }
 void EnableResponsiveFilters(Control root){foreach(var old in Tree(root).OfType<FlowLayoutPanel>().Where(p=>p.Dock==DockStyle.Top&&p.GetType()==typeof(FlowLayoutPanel)).ToList()){var parent=old.Parent;int index=parent.Controls.GetChildIndex(old);var bar=new ResponsiveFilterBar();var children=old.Controls.Cast<Control>().ToList();for(int i=0;i<children.Count;i++){var child=children[i];if(child is Label&&i+1<children.Count){var group=new FlowLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,WrapContents=false,Margin=new Padding(3)};group.Controls.Add(child);group.Controls.Add(children[++i]);bar.Controls.Add(group);}else bar.Controls.Add(child);}parent.Controls.Remove(old);parent.Controls.Add(bar);parent.Controls.SetChildIndex(bar,index);old.Dispose();if(parent is Panel&&parent!=overviewScores&&parent.Dock==DockStyle.Top&&!(parent is FoldPanel)){Action fit=()=>{int height=bar.Height+parent.Controls.Cast<Control>().Where(x=>x!=bar&&x.Dock==DockStyle.Bottom).Sum(x=>x.Height)+parent.Padding.Vertical;if(parent.Height!=height)parent.Height=height;};bar.SizeChanged+=delegate{fit();};foreach(Control bottom in parent.Controls.Cast<Control>().Where(x=>x.Dock==DockStyle.Bottom))bottom.SizeChanged+=delegate{fit();};fit();}}}
 void UpdateOverviewLayout(){
  string[] kpis=metrics.Text.Split(new[]{"    "},StringSplitOptions.RemoveEmptyEntries);for(int i=0;i<4;i++){overviewKpis[i].Text=i<kpis.Length?kpis[i]:"";overviewKpis[i].BackColor=dark?Color.FromArgb(27,52,70):Color.FromArgb(230,240,248);overviewKpis[i].ForeColor=dark?Color.LightSkyBlue:Color.FromArgb(26,102,187);FitOverviewKpi(overviewKpis[i]);}
  rolePanel.Height=Math.Max(280,Math.Min(650,roles.Rows.Count*Math.Max(29,(int)(54*uiScale))+70));
 }
 void PaintModernNav(){if(modernTabs==null||modernSidebar==null||arrangingPortrait)return;arrangingPortrait=true;try{
  int row=(int)(46*Math.Max(1,uiScale));modernSidebar.Width=(int)(148*Math.Max(1,uiScale));modernNav.Height=row*8;for(int i=0;i<8;i++)modernNav.RowStyles[i].Height=row;
  foreach(Button button in modernNav.Controls){bool selected=(int)button.Tag==modernTabs.SelectedIndex;button.BackColor=selected?Color.FromArgb(48,118,165):dark?Color.FromArgb(32,52,67):Color.White;button.ForeColor=selected?Color.White:ForeColor;}
  modernRight.Visible=modernTabs.SelectedIndex!=6||rankKinds.SelectedIndex==0;modernRight.Width=(int)(280*Math.Max(1,Math.Min(1.25,uiScale)));int[] heights={Math.Max(64,(int)(70*uiScale)),Math.Max(150,(int)(175*uiScale)),Math.Max(112,(int)(130*uiScale)),Math.Max(54,(int)(60*uiScale))};for(int i=0;i<4;i++)topLayout.RowStyles[i].Height=heights[i];modernTop.Height=heights.Sum()+modernTop.Padding.Vertical;
  if(modernTabs.SelectedIndex==0)UpdateOverviewLayout();
  overviewKpis[0].Parent.Height=4*Math.Max(38,(int)(44*uiScale));refreshLayout.Height=Math.Max(46,(int)(46*uiScale));rightOverview.Visible=modernTabs.SelectedIndex==0;rightOverview.Height=rightOverview.Controls.Cast<Control>().Sum(x=>x.Height);
  mateRoleName.Height=Math.Max(34,mateRoleName.Font.Height+mateRoleName.Padding.Vertical+4);
  opponentRoleName.Height=Math.Max(34,opponentRoleName.Font.Height+opponentRoleName.Padding.Vertical+4);
  overviewScores.Height=Math.Max(620,(int)(700*Math.Max(.8,uiScale)));
  foreach(var flow in Tree(modernTabs).OfType<FlowLayoutPanel>().Where(x=>x.Dock==DockStyle.Fill&&x.FlowDirection==FlowDirection.TopDown)){int width=Math.Max(200,flow.ClientSize.Width-45);foreach(Control child in flow.Controls)if(child is FoldPanel||child is Label||child is Button)child.Width=width;}
  foreach(var bar in Tree(modernTabs).OfType<ResponsiveFilterBar>())bar.PerformLayout();modernSidebar.PerformLayout();modernRight.PerformLayout();modernContent.PerformLayout();PerformLayout();SizeRecordCanvas();SizeChart();
 }finally{arrangingPortrait=false;}}

}
}
