using System;using System.Collections.Generic;using System.Data;using System.Drawing;using System.Drawing.Drawing2D;using System.Globalization;using System.IO;using System.Linq;using System.Text;using System.Windows.Forms;
namespace XzyBattleStats {
 static class AvatarImages {
  static Dictionary<string,string> names;static Dictionary<string,Image> images=new Dictionary<string,Image>();
  public static Image Get(Role r){if(r==null)return null;try{if(names==null)names=J.Json.Deserialize<Dictionary<string,string>>(File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"avatars","catalog.json")));string name;if(!names.TryGetValue(r.Id,out name)||name!=r.Name)return null;Image image;if(!images.TryGetValue(r.Id,out image)){using(var source=Image.FromFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"avatars",r.Id+".png")))image=new Bitmap(source);images[r.Id]=image;}return image;}catch{return null;}}
  public static Image ByName(string name){if(names==null)Get(new Role{Id="1",Name=""});if(names==null)return null;var match=names.FirstOrDefault(x=>x.Value==name);return match.Key==null?null:Get(new Role{Id=match.Key,Name=name});}
 }
 sealed class RecordCanvas:Control {
  public List<Battle> Rows=new List<Battle>();public bool Dark;public new float Scale=1;public int Page;
  public Action<Graphics,Control> Surface;public Func<Battle,string> OwnerName;
  public int RowHeight{get{return Math.Max(100,(int)(250*Math.Max(.65f,Scale)));}}
  public event Action<Battle> DetailRequested;public RecordCanvas(){DoubleBuffered=true;Cursor=Cursors.Hand;}protected override void OnMouseClick(MouseEventArgs e){base.OnMouseClick(e);int index=Page*40+e.Y/RowHeight;if(e.Button==MouseButtons.Left&&index<Rows.Count&&DetailRequested!=null)DetailRequested(Rows[index]);}
  new void Text(Graphics g,string text,float x,float y,float w,float h,float size,Color color,bool bold=false,bool center=false){using(var font=new Font("Microsoft YaHei UI",Math.Max(4,size*Scale),bold?FontStyle.Bold:FontStyle.Regular))using(var brush=new SolidBrush(color))using(var format=new StringFormat{Trimming=StringTrimming.EllipsisCharacter,Alignment=center?StringAlignment.Center:StringAlignment.Near})OutlineText.Draw(g,text??"",font,color,new RectangleF(x,y,w,h),format);}
  public static string Score(long? n){return n.HasValue?n.Value.ToString():"—";}
  public static List<Player> Team(Battle b,bool mine){var ps=mine?b.MyTeamPlayers:b.EnemyTeamPlayers;if(ps.Count>0)return mine?ps.OrderByDescending(p=>p.IsSelf).ToList():ps;if(b.Mode<20)return new List<Player>{new Player{Roles=mine?b.MyRoles:b.EnemyRoles,IsSelf=mine,ScoreBefore=mine?b.ScoreBefore:null,ScoreAfter=mine?b.ScoreAfter:null}};if(mine&&b.MyRoles.Count>0&&b.AllyRoles.Count>0)return new List<Player>{new Player{Roles=b.MyRoles,IsSelf=true,ScoreBefore=b.ScoreBefore,ScoreAfter=b.ScoreAfter},new Player{Roles=b.AllyRoles,Uid=b.AllyUid,Name=b.AllyName}};var rs=mine?b.MyTeamRoles:b.EnemyTeamRoles;return Enumerable.Range(0,2).Select(i=>new Player{Roles=i<rs.Count?new List<Role>{rs[i]}:new List<Role>()}).ToList();}
  void Player(Graphics g,Player p,string fallbackName,bool self,float x,float y,float w,bool ranked){Color ink=Dark?Color.FromArgb(224,235,244):Color.FromArgb(30,50,65),muted=Dark?Color.FromArgb(168,188,204):Color.SlateGray;float unit=Math.Max(.65f,Scale),avatar=45*unit;int count=Math.Max(1,p.Roles.Count);float iconWidth=Math.Min(w-35,count*(avatar+3));for(int i=0;i<p.Roles.Count;i++){Image image=AvatarImages.Get(p.Roles[i]);if(image!=null)g.DrawImage(image,x+i*(avatar+3),y+4*unit,avatar,avatar);}string roles=p.Roles.Count==0?L10n.T("角色未取得"):string.Join(" / ",p.Roles.Select(r=>r.DisplayName));string name=string.IsNullOrWhiteSpace(p.Name)?fallbackName:p.Name;
   float textX=x+iconWidth+5,offset=self?10*unit:0;
   if(self){float ay=y+13*unit;using(var arrow=new SolidBrush(Dark?Color.LightSkyBlue:Color.SteelBlue))
    g.FillPolygon(arrow,new[]{new PointF(textX,ay-4*unit),new PointF(textX+6*unit,ay),new PointF(textX,ay+4*unit)});}
   Text(g,string.IsNullOrWhiteSpace(name)?L10n.T("玩家昵称未记录"):name,textX+offset,y+4*unit,w-iconWidth-5-offset,22*unit,10,ink,true);
   Text(g,roles,x+iconWidth+5,y+27*unit,w-iconWidth-5,21*unit,9,muted);if(ranked)Text(g,!p.ScoreBefore.HasValue&&!p.ScoreAfter.HasValue?L10n.T("分数未记录"):Score(p.ScoreBefore)+" → "+Score(p.ScoreAfter),x,y+66*unit,w,19*unit,10,ink,true);}
  protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;Color bg=Dark?Color.FromArgb(23,38,51):Color.White;if(Surface!=null)Surface(g,this);else g.Clear(bg);float unit=Math.Max(.65f,Scale);int first=Math.Max(0,e.ClipRectangle.Top/RowHeight),last=Math.Min(Math.Min(40,Rows.Count-Page*40),e.ClipRectangle.Bottom/RowHeight+1);for(int at=first;at<last;at++){Battle b=Rows[Page*40+at];float top=at*RowHeight,w=Width-20,side=w*.38f,mid=w-side*2;Color muted=Dark?Color.FromArgb(168,188,204):Color.SlateGray,win=Dark?Color.FromArgb(121,214,177):Color.SeaGreen,loss=Dark?Color.FromArgb(255,155,144):Color.IndianRed;Text(g,Stats.Label(b.Mode)+(b.ViewSourceLabel==""?"":" · "+b.ViewSourceLabel)+" · "+new DateTime(1970,1,1).AddSeconds(b.Start).AddHours(8).ToString("yyyy-MM-dd HH:mm"),10,top+3,w,19*unit,8,muted);float y=top+24*unit;OutlineText.Surface(this,g,Rectangle.Round(new RectangleF(10,y,side-8,RowHeight-48*unit)),Dark?Color.FromArgb(27,52,70):Color.FromArgb(240,246,250));OutlineText.Surface(this,g,Rectangle.Round(new RectangleF(10+side+mid+8,y,side-8,RowHeight-48*unit)),Dark?Color.FromArgb(60,43,50):Color.FromArgb(252,243,240));Text(g,L10n.T("我方队伍"),20,y+3,side-20,18*unit,10,Dark?Color.LightSkyBlue:Color.SteelBlue,true);Text(g,L10n.T("敌方队伍"),20+side+mid,y+3,side-20,18*unit,10,Dark?Color.LightSalmon:Color.IndianRed,true);foreach(bool mine in new[]{true,false}){var ps=Team(b,mine);for(int i=0;i<ps.Count;i++)Player(g,ps[i],mine&&ps.Any(p=>p.IsSelf)?(ps[i].IsSelf?(OwnerName==null?"":OwnerName(b)):b.AllyName):"",mine&&(ps[i].IsSelf||b.Mode<20),20+(mine?0:side+mid),y+23*unit+i*90*unit,side-30,b.Mode==12||b.Mode==22);}float center=10+side;Text(g,b.Result=="win"?L10n.T("胜利"):L10n.T("失败"),center,y+35*unit,mid,32*unit,18,b.Result=="win"?win:loss,true,true);long? delta=b.ScoreAfter.HasValue&&b.ScoreBefore.HasValue?b.ScoreAfter-b.ScoreBefore:null;string value=b.Mode!=12&&b.Mode!=22?L10n.T("匹配 · 无积分"):delta.HasValue?(delta>0?"+":"")+delta+L10n.T(" 分"):L10n.T("分数未记录");Text(g,value,center,y+70*unit,mid,33*unit,delta.HasValue?17:10,delta.HasValue?(delta>0?win:delta<0?loss:muted):muted,true,true);if(b.Mode==12||b.Mode==22)Text(g,Score(b.ScoreBefore)+" → "+Score(b.ScoreAfter),center,y+105*unit,mid,20*unit,9,muted,false,true);if(b.Mvp)Text(g,"MVP",center,y+130*unit,mid,18*unit,9,Dark?Color.Khaki:Color.DarkGoldenrod,true,true);Text(g,L10n.T("点击查看对局详情 · 伤害 ")+b.Damage+L10n.T(" · 击败 / 退场 ")+b.Kills+" / "+b.Deaths+(b.DetailStatus!="ok"?" · "+L10n.T(b.DetailError):""),10,top+RowHeight-22*unit,w,20*unit,8,muted);using(var pen=new Pen(Dark?Color.FromArgb(53,73,89):Color.FromArgb(219,231,225)))g.DrawLine(pen,10,top+RowHeight-1,Width-10,top+RowHeight-1);}}
 }
 sealed class ScorePoint {public int Mode;public string Source="";public DateTime Date;public long Time;public long? Before;public long After;public int Recorded,Total,Wins;}
 sealed class ScoreCanvas:Control {
  public Action<Graphics,Control> Surface;public List<ScorePoint> Points=new List<ScorePoint>();public Dictionary<string,string> Sources=new Dictionary<string,string>();public int SeriesCount{get{return Modes.Length*Math.Max(1,Sources.Count);}}public int[] Modes=new[]{22};public bool Dark;public new float Scale=1;public ScoreCanvas(){DoubleBuffered=true;}
  protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;if(Surface!=null)Surface(g,this);else g.Clear(Dark?Color.FromArgb(23,38,51):Color.White);using(var font=new Font("Microsoft YaHei UI",Math.Max(5,9*Scale)))using(var brush=new SolidBrush(Dark?Color.LightSteelBlue:Color.SlateGray)){var series=Modes.SelectMany(m=>(Sources.Count==0?new[]{new KeyValuePair<string,string>("","")}:Sources.ToArray()).Select(k=>new{Mode=m,Key=k.Key,Label=k.Value})).ToList();for(int index=0;index<series.Count;index++){var current=series[index];var pts=Points.Where(p=>p.Mode==current.Mode&&p.Source==current.Key).OrderBy(p=>p.Time).ToList();float top=index*240*Scale,left=75*Scale,right=Width-25*Scale,h=180*Scale;if(pts.Count==0){OutlineText.At(g,(current.Label==""?"":current.Label+" · ")+Stats.Label(current.Mode)+L10n.T("：暂无实际分数；请重新导入原始官网 JSON 补齐。"),font,Dark?Color.LightSteelBlue:Color.SlateGray,12,top+25);continue;}OutlineText.At(g,(current.Label==""?"":current.Label+" · ")+Stats.Label(current.Mode)+L10n.T(" · 最新记录 ")+pts.Last().After+L10n.T(" 分"),font,Dark?Color.LightSteelBlue:Color.SlateGray,12,top+5);long min=pts.Min(p=>p.After),max=pts.Max(p=>p.After),padding=Math.Max(25,(max-min)/10),lo=Math.Max(0,min-padding),hi=max+padding;for(int i=0;i<5;i++){float y=top+35*Scale+h-h*i/4;using(var pen=new Pen(Dark?Color.FromArgb(53,73,89):Color.FromArgb(220,230,235)))g.DrawLine(pen,left,y,right,y);OutlineText.At(g,(lo+(hi-lo)*i/4).ToString(),font,Dark?Color.LightSteelBlue:Color.SlateGray,6,y-8);}long t0=pts.First().Time,t1=pts.Last().Time;Func<ScorePoint,PointF> xy=p=>new PointF(left+(right-left)*(t1==t0?.5f:(float)(p.Time-t0)/(t1-t0)),top+35*Scale+h-h*(p.After-lo)/(hi-lo));Color color=current.Mode==12?(Dark?Color.LightSkyBlue:Color.SteelBlue):(Dark?Color.MediumAquamarine:Color.SeaGreen);for(int i=0;i<pts.Count;i++){PointF at=xy(pts[i]);if(i>0){using(var pen=new Pen(color,2)){if((pts[i].Date-pts[i-1].Date).TotalDays>1||(pts[i].Before.HasValue&&pts[i].Before!=pts[i-1].After))pen.DashStyle=DashStyle.Dash;g.DrawLine(pen,xy(pts[i-1]),at);}}using(var dot=new SolidBrush(color))g.FillEllipse(dot,at.X-2,at.Y-2,4,4);}OutlineText.At(g,pts.First().Date.ToString("yyyy-MM-dd"),font,Dark?Color.LightSteelBlue:Color.SlateGray,left,top+220*Scale);OutlineText.At(g,pts.Last().Date.ToString("yyyy-MM-dd"),font,Dark?Color.LightSteelBlue:Color.SlateGray,right-85*Scale,top+220*Scale);}}}
 }
 sealed partial class NativeForm {
  readonly ComboBox fetchMethod=new OutlineComboBox{DropDownStyle=ComboBoxStyle.DropDownList};
  readonly ComboBox fontChoice=new OutlineComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=85},themeChoice=new OutlineComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=140},sortChoice=new OutlineComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=85},sortDirection=new OutlineComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=110};
  readonly double[] fontValues={.5,.6,.75,.9,1,1.25,1.5};double uiScale=1;bool dark,settingsReady;readonly Dictionary<Control,float> sizes=new Dictionary<Control,float>();
  readonly TextBox recordNameSearch=new TextBox{Width=160};
  readonly ListBox recordChoices=new ListBox{Visible=false,IntegralHeight=false,TabStop=false,BorderStyle=BorderStyle.FixedSingle};
  sealed class RecordChoice {
   public string Name;public int Count;
   public override string ToString(){return Name+"    "+Count+L10n.T(" 场");}
  }
  string pickedRecordName;
  bool pickingRecord;
  Dictionary<string,string> recordOwners;
  readonly RecordCanvas recordsCanvas=new RecordCanvas();readonly Panel recordScroll=new Panel{Dock=DockStyle.Fill,AutoScroll=true};readonly Label recordPageLabel=new OutlineLabel{AutoSize=true};
  readonly ScoreCanvas scoreCanvas=new ScoreCanvas();readonly Panel chartScroll=new Panel{Dock=DockStyle.Fill,AutoScroll=true};readonly DataGridView scoreTable=Grid();readonly ComboBox scoreMode=new OutlineComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=170},scoreGranularity=new OutlineComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=120};readonly DateTimePicker dateFrom=new DateTimePicker{Format=DateTimePickerFormat.Short,ShowCheckBox=true,Checked=false,Width=145},dateTo=new DateTimePicker{Format=DateTimePickerFormat.Short,ShowCheckBox=true,Checked=false,Width=145};
  void AddSettings(FlowLayoutPanel tools){AddLanguageSetting(tools);themeChoice.Items.AddRange(new object[]{L10n.T("浅色主题"),L10n.T("深色主题")});fontChoice.Items.AddRange(fontValues.Select(v=>(object)(v*100+"%")).ToArray());sortChoice.Items.AddRange(new object[]{L10n.T("按场次"),L10n.T("按胜率")});sortDirection.Items.AddRange(new object[]{L10n.T("从高到低"),L10n.T("从低到高")});themeChoice.SelectedIndex=0;fontChoice.SelectedIndex=Array.IndexOf(fontValues,uiScale);sortChoice.SelectedIndex=sortDirection.SelectedIndex=0;tools.Controls.Add(FilterLabel(L10n.T("主题颜色")));tools.Controls.Add(themeChoice);AddBackgroundSetting(tools);AddTransparencySetting(tools);tools.SetFlowBreak(tools.Controls[tools.Controls.Count-1],true);foreach(var p in new[]{new KeyValuePair<string,Control>(L10n.T("字号"),fontChoice),new KeyValuePair<string,Control>(L10n.T("统计排序"),sortChoice),new KeyValuePair<string,Control>(L10n.T("方向"),sortDirection)}){tools.Controls.Add(FilterLabel(p.Key));tools.Controls.Add(p.Value);}themeChoice.SelectedIndexChanged+=delegate{if(!settingsReady)return;dark=themeChoice.SelectedIndex==1;SaveSettings();ApplyAppearance();};fontChoice.SelectedIndexChanged+=delegate{if(!settingsReady)return;uiScale=fontValues[fontChoice.SelectedIndex];SaveSettings();ApplyAppearance();};sortChoice.SelectedIndexChanged+=delegate{if(settingsReady)SortStatistics();};sortDirection.SelectedIndexChanged+=delegate{if(settingsReady)SortStatistics();};}
  void LoadSettings(){settingsReady=false;if(!preview){try{var p=J.Obj(J.Json.DeserializeObject(File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ui-settings.json"))));startupUpdate.Checked=!object.Equals(J.Get(p,"StartupUpdate"),false);dark=J.Str(p,"Theme")=="dark";backgroundId=J.Get(p,"BackgroundImage")==null?"babel":BackgroundCatalog.Normalize(J.Str(p,"BackgroundImage"));lightTransparencyValue=Transparency(J.Get(p,"LightTransparency"),30);darkTransparencyValue=Transparency(J.Get(p,"DarkTransparency"),30);fetchMethod.SelectedIndex=J.Str(p,"RefreshMethod")=="full"?1:0;double n;if(double.TryParse(J.Str(p,"FontScale"),NumberStyles.Float,CultureInfo.InvariantCulture,out n)&&fontValues.Contains(n))uiScale=n;}catch{}}else {dark=previewPath.Contains("深色");if(previewPath.Contains("150字号"))uiScale=1.5;else if(previewPath.Contains("100字号"))uiScale=1;}themeChoice.SelectedIndex=dark?1:0;fontChoice.SelectedIndex=Array.IndexOf(fontValues,uiScale);backgroundChoice.SelectedIndex=Array.IndexOf(BackgroundCatalog.Ids,backgroundId);SelectTransparency(lightTransparency,lightTransparencyValue);SelectTransparency(darkTransparency,darkTransparencyValue);settingsReady=true;LoadBackground();ApplyAppearance();}
  void SaveSettings(){if(preview)return;try{File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ui-settings.json"),J.Json.Serialize(new{StartupUpdate=startupUpdate.Checked,RefreshMethod=fetchMethod.SelectedIndex==1?"full":"latest",Language=L10n.Language,BackgroundImage=backgroundId,LightTransparency=lightTransparencyValue,DarkTransparency=darkTransparencyValue,Theme=dark?"dark":"light",FontScale=uiScale.ToString(CultureInfo.InvariantCulture)}));}catch(Exception e){status.Text=L10n.T("设置保存失败：")+L10n.T(e.Message);}}
  IEnumerable<Control> Tree(Control root){yield return root;foreach(Control child in root.Controls)foreach(var c in Tree(child))yield return c;}
  void ApplyAppearance(){if(!settingsReady)return;LoadBackground();var all=Tree(this).ToList();foreach(var c in all)if(!sizes.ContainsKey(c))sizes[c]=c.Font.Size;Color bg=dark?Color.FromArgb(15,27,36):Color.FromArgb(243,246,250),panel=dark?Color.FromArgb(23,38,51):Color.White,ink=dark?Color.FromArgb(224,235,244):Color.FromArgb(30,50,65);foreach(var c in all){float sz=(float)(sizes[c]*uiScale);if(Math.Abs(c.Font.Size-sz)>.02)c.Font=new Font(c.Font.FontFamily,sz,c.Font.Style);c.ForeColor=ink;c.BackColor=c is DataGridView||c is TabPage||c is TextBox||c is ComboBox||c is NumericUpDown||c is Button?panel:bg;var grid=c as DataGridView;if(grid!=null){grid.BackgroundColor=panel;grid.GridColor=dark?Color.FromArgb(53,73,89):Color.FromArgb(220,230,235);grid.RowsDefaultCellStyle.BackColor=panel;grid.RowsDefaultCellStyle.ForeColor=ink;grid.AlternatingRowsDefaultCellStyle.BackColor=panel;grid.AlternatingRowsDefaultCellStyle.ForeColor=ink;foreach(DataGridViewColumn column in grid.Columns){column.DefaultCellStyle.BackColor=panel;column.DefaultCellStyle.ForeColor=ink;}grid.DefaultCellStyle.BackColor=panel;grid.DefaultCellStyle.ForeColor=ink;grid.ColumnHeadersDefaultCellStyle.BackColor=dark?Color.FromArgb(35,55,72):Color.FromArgb(239,244,250);grid.ColumnHeadersDefaultCellStyle.ForeColor=ink;grid.DefaultCellStyle.SelectionBackColor=dark?Color.FromArgb(51,94,128):Color.FromArgb(215,235,248);grid.DefaultCellStyle.SelectionForeColor=ink;grid.DefaultCellStyle.Font=c.Font;grid.ColumnHeadersDefaultCellStyle.Font=c.Font;}var layout=c as TableLayoutPanel;if(layout!=null&&layout!=modernNav&&layout.RowCount==8){int[] heights={66,96,42,58,36,42};for(int i=0;i<heights.Length;i++)layout.RowStyles[i].Height=(float)(i==1?Math.Max(80,heights[i]*uiScale):heights[i]*Math.Max(.6,Math.Min(i==0||i==2?1.5:1.2,uiScale)));layout.RowStyles[7].Height=(float)(30*Math.Max(.75,uiScale));}}
   var sidebar=Controls.OfType<FlowLayoutPanel>().FirstOrDefault(p=>p.Dock==DockStyle.Left);if(sidebar!=null){sidebar.Width=(int)(185*Math.Max(.8,Math.Min(1.4,uiScale)));foreach(Control child in sidebar.Controls)child.Width=sidebar.Width-30;foreach(var button in buttons.Values)button.Height=(int)(48*Math.Max(.75,uiScale));}heading.Height=(int)(38*uiScale);account.Top=(int)(40*uiScale);account.Height=(int)(25*Math.Max(.75,uiScale));foreach(var kv in buttons){kv.Value.ForeColor=Color.White;kv.Value.BackColor=kv.Key==mode?Color.FromArgb(40,106,195):Color.FromArgb(23,43,69);}metrics.ForeColor=dark?Color.LightSkyBlue:Color.FromArgb(26,102,187);warnings.BackColor=dark?Color.FromArgb(61,52,35):Color.FromArgb(255,248,229);warnings.ForeColor=dark?Color.Khaki:Color.DarkGoldenrod;if(recordPageLabel.Parent!=null)recordPageLabel.Parent.Height=(int)(56*Math.Max(.75,uiScale));recordsCanvas.Dark=scoreCanvas.Dark=dark;recordsCanvas.Scale=scoreCanvas.Scale=(float)uiScale;SizeRecordCanvas();SizeChart();recordsCanvas.Invalidate();scoreCanvas.Invalidate();foreach(var g in all.OfType<DataGridView>().Where(g=>g.Columns.Contains(L10n.T("头像")))){g.RowTemplate.Height=AvatarRowHeight();g.Columns[L10n.T("头像")].AutoSizeMode=DataGridViewAutoSizeColumnMode.None;g.Columns[L10n.T("头像")].Width=g.RowTemplate.Height+8;foreach(DataGridViewRow r in g.Rows)r.Height=g.RowTemplate.Height;}PaintModernNav();ApplyBackgroundSurfaces();}
  int AvatarRowHeight(){return (int)Math.Round((Math.Max(22,(int)(36*uiScale))-9)*1.5)+9;}
  readonly Dictionary<DataGridView,string> gameColumns=new Dictionary<DataGridView,string>();
  string StatisticsOrder(string games){
   return "["+(sortChoice.SelectedIndex==1?L10n.T("胜率"):games)+"] "+(sortDirection.SelectedIndex==1?"ASC":"DESC");
  }
  void SortStatistics(){
   if(sourceStamp==null)status.Text=L10n.T("当前显示 ")+Stats.Label(mode);
   FillModernSources(SourceUpdate.View);
   // Keep the player row (also for duplicate nicknames) and its detail table together.
   bindingMateRows=bindingOpponentRows=true;
   try{
    foreach(var entry in gameColumns){
     var grid=entry.Key;
     var view=grid.DataSource as DataView;
     if(view==null)continue;
     var selected=grid.CurrentRow==null?null:grid.CurrentRow.DataBoundItem as DataRowView;
     view.Sort=StatisticsOrder(entry.Value);
     if(grid!=teammates&&grid!=opponents)continue;
     if(selected==null){grid.CurrentCell=null;continue;}
     for(int i=0;i<view.Count;i++)if(view[i].Row==selected.Row){
      grid.CurrentCell=grid.Rows[i].Cells[grid==teammates?L10n.T("队友昵称"):L10n.T("对手昵称")];
      break;
     }
    }
   }finally{bindingMateRows=bindingOpponentRows=false;}
   if(gameColumns.ContainsKey(roles))FormatRoleScores();
  }
  void BindSorted(DataGridView grid,DataTable table,string games){
   gameColumns[grid]=games;
   table.DefaultView.Sort=StatisticsOrder(games);
   grid.DataSource=table.DefaultView;if(grid.Columns.Contains(L10n.T("胜率")))grid.Columns[L10n.T("胜率")].DefaultCellStyle.Format="0.0'%'";if(grid.Columns.Contains(L10n.T("头像"))){((DataGridViewImageColumn)grid.Columns[L10n.T("头像")]).ImageLayout=DataGridViewImageCellLayout.Zoom;grid.Columns[L10n.T("头像")].AutoSizeMode=DataGridViewAutoSizeColumnMode.None;grid.Columns[L10n.T("头像")].Width=AvatarRowHeight()+8;grid.Columns[L10n.T("头像")].DisplayIndex=0;grid.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.None;grid.RowTemplate.Height=AvatarRowHeight();foreach(DataGridViewRow row in grid.Rows)row.Height=grid.RowTemplate.Height;}}
  Control RecordsPage(){recordsCanvas.DetailRequested+=ShowBattleDetails;var root=new Panel{Dock=DockStyle.Fill};recordScroll.Controls.Add(recordsCanvas);recordScroll.Resize+=delegate{SizeRecordCanvas();};root.Controls.Add(recordScroll);var bar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=40};
   bar.Controls.Add(FilterLabel(L10n.T("搜索昵称")));bar.Controls.Add(recordNameSearch);
   bar.Controls.Add(Action(L10n.T("清除筛选"),()=>recordNameSearch.Clear()));
   recordsCanvas.OwnerName=RecordOwner;
   root.Controls.Add(recordChoices);
   recordNameSearch.TextChanged+=delegate{if(pickingRecord)return;pickedRecordName=null;FilterRecordRows();};
   recordNameSearch.Enter+=delegate{if(!pickingRecord)FilterRecordRows();};
   recordNameSearch.Leave+=delegate{BeginInvoke((Action)(()=>{if(!recordChoices.ContainsFocus&&!recordNameSearch.ContainsFocus)recordChoices.Hide();}));};
   recordChoices.Leave+=delegate{recordChoices.Hide();};
   recordNameSearch.KeyDown+=delegate(object sender,KeyEventArgs e){
    if(e.KeyCode==Keys.Down&&recordChoices.Visible){recordChoices.Focus();recordChoices.SelectedIndex=0;e.SuppressKeyPress=true;}
    if(e.KeyCode==Keys.Escape&&recordChoices.Visible){recordChoices.Hide();e.SuppressKeyPress=true;}
   };
   recordChoices.MouseClick+=delegate(object sender,MouseEventArgs e){if(recordChoices.IndexFromPoint(e.Location)>=0)PickRecordChoice();};
   recordChoices.KeyDown+=delegate(object sender,KeyEventArgs e){
    if(e.KeyCode==Keys.Enter){PickRecordChoice();e.SuppressKeyPress=true;}
    if(e.KeyCode==Keys.Escape){recordNameSearch.Focus();recordChoices.Hide();e.SuppressKeyPress=true;}
   };
   root.Layout+=delegate{if(recordChoices.Visible)PlaceRecordChoices();};
   bar.Controls.Add(Action(L10n.T("上一页"),()=>{if(recordsCanvas.Page>0){recordsCanvas.Page--;SizeRecordCanvas();}}));bar.Controls.Add(Action(L10n.T("下一页"),()=>{if((recordsCanvas.Page+1)*40<recordsCanvas.Rows.Count){recordsCanvas.Page++;SizeRecordCanvas();}}));bar.Controls.Add(recordPageLabel);bar.Controls.Add(new OutlineLabel{AutoSize=true,Text=L10n.T("左侧我方 / 中间胜负与本人增减 / 右侧敌方；四人分数为战前 → 战后"),Padding=new Padding(8)});root.Controls.Add(bar);return root;}
  void SizeRecordCanvas(){recordScroll.AutoScrollPosition=new Point(0,0);recordsCanvas.Width=Math.Max((int)(620*Math.Max(.65,uiScale)),recordScroll.ClientSize.Width-22);int count=Math.Max(0,Math.Min(40,recordsCanvas.Rows.Count-recordsCanvas.Page*40));recordsCanvas.Height=Math.Max(1,count*recordsCanvas.RowHeight);recordPageLabel.Text=L10n.T("第 ")+(recordsCanvas.Page+1)+" / "+Math.Max(1,(recordsCanvas.Rows.Count+39)/40)+L10n.T(" 页 · ")+recordsCanvas.Rows.Count+L10n.T(" 场");recordsCanvas.Invalidate();}
  string RecordOwner(Battle battle){
   if(recordOwners==null)return data==null?null:data.Name;
   string owner;recordOwners.TryGetValue(battle.ViewSourceKey,out owner);return owner;
  }
  IEnumerable<string> RecordNames(Battle battle){
   var names=new HashSet<string>(StringComparer.Ordinal);
   if(battle.MyTeamPlayers!=null)foreach(var p in battle.MyTeamPlayers)names.Add(p.Name);
   if(battle.EnemyTeamPlayers!=null)foreach(var p in battle.EnemyTeamPlayers)names.Add(p.Name);
   names.Add(battle.AllyName);
   if(battle.MyTeamPlayers==null||!battle.MyTeamPlayers.Any(p=>p.IsSelf&&!string.IsNullOrEmpty(p.Name)))names.Add(RecordOwner(battle));
   return names.Where(n=>!string.IsNullOrWhiteSpace(n));
  }
  void PlaceRecordChoices(){
   var host=recordChoices.Parent;
   if(host==null)return;
   Point pos=host.PointToClient(recordNameSearch.PointToScreen(new Point(0,recordNameSearch.Height)));
   int height=Math.Max(0,Math.Min(host.Height-pos.Y,Math.Min(6,recordChoices.Items.Count)*recordChoices.ItemHeight+4));
   recordChoices.SetBounds(pos.X,pos.Y,Math.Max(1,Math.Min(host.Width-pos.X,Math.Max(recordNameSearch.Width,230))),height);
  }
  void PickRecordChoice(){
   var choice=recordChoices.SelectedItem as RecordChoice;if(choice==null)return;
   // TextChanged and Enter fire synchronously while applying a suggestion.
   pickingRecord=true;
   try{
    recordNameSearch.Text=choice.Name;recordNameSearch.Focus();recordNameSearch.SelectionStart=recordNameSearch.TextLength;
    pickedRecordName=choice.Name;FilterRecordRows();
   }finally{pickingRecord=false;}
  }
  void FilterRecordRows(){
   var recordScope=ModeRows();
   string query=recordNameSearch.Text.Trim();
   var counts=new Dictionary<string,int>(StringComparer.Ordinal);
   var results=new List<Battle>();
   bool offer=!pickingRecord&&query.Length>0&&recordNameSearch.Focused;
   if(query.Length>0)foreach(var battle in recordScope){
    bool matched=false;
    foreach(string name in RecordNames(battle)){
     if(name.IndexOf(query,StringComparison.OrdinalIgnoreCase)<0)continue;
     if(offer){int count;counts.TryGetValue(name,out count);counts[name]=count+1;}
     if(pickedRecordName==null||name==pickedRecordName)matched=true;
    }
    if(matched)results.Add(battle);
   }
   recordsCanvas.Rows=query.Length==0?recordScope:results;
   recordsCanvas.Page=0;SizeRecordCanvas();
   if(counts.Count==0){recordChoices.Hide();return;}
   recordChoices.BeginUpdate();
   try{
    recordChoices.Items.Clear();
    foreach(var kv in counts.OrderByDescending(k=>k.Value).ThenBy(k=>k.Key,StringComparer.Ordinal))
     recordChoices.Items.Add(new RecordChoice{Name=kv.Key,Count=kv.Value});
   }finally{recordChoices.EndUpdate();}
   PlaceRecordChoices();recordChoices.BringToFront();recordChoices.Show();
  }
  void UpdateRecords(){
   recordOwners=data!=null&&data.IsAggregate?data.ViewSources.ToDictionary(Merge.Key,s=>s.Name):null;
   FilterRecordRows();
  }
  void SyncScoreMode(){
   int target=mode==0?2:mode<20?1:0;
   // Changing the selector already invokes UpdateScores.
   if(scoreMode.SelectedIndex==target)UpdateScores();else scoreMode.SelectedIndex=target;
  }
  TabPage ScorePage(){var page=new TabPage(L10n.T("分数日期走势"));scoreMode.Items.AddRange(new object[]{L10n.T("2v2 天梯"),L10n.T("1v1 天梯"),L10n.T("两种天梯分别显示")});scoreGranularity.Items.AddRange(new object[]{L10n.T("每日最后记录"),L10n.T("逐场记录")});scoreMode.SelectedIndex=scoreGranularity.SelectedIndex=0;var split=new SplitContainer{Dock=DockStyle.Fill,Orientation=Orientation.Horizontal,Size=new Size(1100,440),SplitterDistance=235,Panel1MinSize=100,Panel2MinSize=80};chartScroll.Controls.Add(scoreCanvas);chartScroll.Resize+=delegate{SizeChart();};split.Panel1.Controls.Add(chartScroll);split.Panel2.Controls.Add(scoreTable);page.Controls.Add(split);page.Controls.Add(Fold(L10n.T("分数区间统计说明"),scoreRangeHelp,145));page.Controls.Add(scoreRangeResult);scoreRangeResult.SizeChanged+=delegate{FitScoreRange();};scoreRangeResult.FontChanged+=delegate{FitScoreRange();};var bar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=78,WrapContents=true,Padding=new Padding(5)};foreach(var c in new Control[]{scoreMode,scoreGranularity,FilterLabel(L10n.T("开始日期（勾选启用）")),dateFrom,FilterLabel(L10n.T("结束日期（勾选启用）")),dateTo,FilterLabel(L10n.T("最低分（含）")),scoreMin,FilterLabel(L10n.T("最高分（含）")),scoreMax,Action(L10n.T("统计分数区间"),()=>UpdateScoreRange()),Action(L10n.T("清除分数区间"),()=>{scoreMin.Text=scoreMax.Text="";UpdateScoreRange();}),Action(L10n.T("导出分数日报 CSV"),()=>ExportScores())})bar.Controls.Add(c);page.Controls.Add(bar);scoreMode.SelectedIndexChanged+=delegate{UpdateScores();};scoreGranularity.SelectedIndexChanged+=delegate{UpdateScores();};dateFrom.ValueChanged+=delegate{UpdateScores();};dateTo.ValueChanged+=delegate{UpdateScores();};scoreMin.TextChanged+=delegate{UpdateScoreRange();};scoreMax.TextChanged+=delegate{UpdateScoreRange();};return page;}
  int[] ScoreModes(){return scoreMode.SelectedIndex==2?new[]{12,22}:scoreMode.SelectedIndex==1?new[]{12}:new[]{22};}
  static DateTime Day(long time){return new DateTime(1970,1,1).AddSeconds(time).AddHours(8).Date;}
  List<ScorePoint> Daily(){var result=new List<ScorePoint>();if(data==null)return result;foreach(int m in ScoreModes())foreach(var group in data.Battles.Where(b=>b.Mode==m).GroupBy(b=>new{Source=b.ViewSourceKey,Date=Day(b.Start)}).OrderBy(g=>g.Key.Date)){if((dateFrom.Checked&&group.Key.Date<dateFrom.Value.Date)||(dateTo.Checked&&group.Key.Date>dateTo.Value.Date))continue;var valid=group.Where(b=>b.DetailStatus=="ok"&&b.ScoreAfter.HasValue).OrderBy(b=>b.Start).ThenBy(b=>b.Id).ToList();result.Add(new ScorePoint{Date=group.Key.Date,Source=group.Key.Source,Mode=m,Before=valid.Count==0?null:valid[0].ScoreBefore,After=valid.Count==0?0:valid.Last().ScoreAfter.Value,Time=valid.Count==0?group.Max(b=>b.Start):valid.Last().Start,Recorded=valid.Count,Total=group.Count(),Wins=group.Count(b=>b.Result=="win")});}return result;}
  void UpdateScores(){if(scoreMode.Items.Count==0)return;var days=Daily();scoreCanvas.Modes=ScoreModes();scoreCanvas.Sources=data!=null&&data.IsAggregate?data.ViewSources.ToDictionary(Merge.Key,x=>x.Name+" / "+x.SeasonName+" / "+x.GameCode):new Dictionary<string,string>();if(scoreGranularity.SelectedIndex==0)scoreCanvas.Points=days.Where(p=>p.Recorded>0).ToList();else scoreCanvas.Points=data==null?new List<ScorePoint>():data.Battles.Where(b=>ScoreModes().Contains(b.Mode)&&b.DetailStatus=="ok"&&b.ScoreAfter.HasValue&&(!dateFrom.Checked||Day(b.Start)>=dateFrom.Value.Date)&&(!dateTo.Checked||Day(b.Start)<=dateTo.Value.Date)).Select(b=>new ScorePoint{Source=b.ViewSourceKey,Mode=b.Mode,Time=b.Start,Date=Day(b.Start),Before=b.ScoreBefore,After=b.ScoreAfter.Value}).ToList();var table=new DataTable();foreach(string c in new[]{L10n.T("账号 / 赛季"),L10n.T("日期（北京时间）"),L10n.T("模式"),L10n.T("末记录后"),L10n.T("增减"),L10n.T("当日场数 / 胜率")})table.Columns.Add(c);foreach(var p in days.OrderByDescending(p=>p.Date))table.Rows.Add(scoreCanvas.Sources.ContainsKey(p.Source)?scoreCanvas.Sources[p.Source]:data.Name+" / "+data.SeasonName,p.Date.ToString("yyyy-MM-dd"),Stats.Label(p.Mode),p.Recorded>0?p.After.ToString():"—",p.Before.HasValue?(p.After-p.Before).ToString():L10n.T("未知"),p.Total+" / "+(100.0*p.Wins/p.Total).ToString("0.0")+"%");scoreTable.DataSource=table;UpdateScoreRange();SizeChart();scoreCanvas.Invalidate();}
  void SizeChart(){scoreCanvas.Width=Math.Max(250,chartScroll.ClientSize.Width-22);scoreCanvas.Height=Math.Max(200,(int)(240*uiScale)*scoreCanvas.SeriesCount);}
  void ExportScores(){RequireData();using(var d=new SaveFileDialog{Filter="CSV 表格|*.csv",FileName=L10n.T("星之翼-")+data.SeasonName+"-分数日期.csv"})if(d.ShowDialog(this)==DialogResult.OK){var rows=new List<string>{L10n.T("账号 / 赛季,日期（北京时间）,模式,首记录前,末记录后,实际记录分差,有分数场数,已取得总场数,当日胜场,当日胜率")};foreach(var p in Daily())rows.Add(string.Join(",",new[]{"\""+(scoreCanvas.Sources.ContainsKey(p.Source)?scoreCanvas.Sources[p.Source]:data.Name+" / "+data.SeasonName).Replace("\"","\"\"")+"\"",p.Date.ToString("yyyy-MM-dd"),Stats.Label(p.Mode),p.Before.HasValue?p.Before.ToString():"",p.Recorded>0?p.After.ToString():"",p.Before.HasValue?(p.After-p.Before).ToString():"",p.Recorded.ToString(),p.Total.ToString(),p.Wins.ToString(),(100.0*p.Wins/p.Total).ToString("0.0")+"%"}));RunExport(d.FileName,()=>string.Join("\r\n",rows),false);}}
  void BackupAll(){BeginExport("星之翼-全部赛季备份.json",true,()=>{var snaps=ReadSources();if(snaps.Count==0)throw new Exception(L10n.T("请先导入战绩。"));return ExportWriter.Json(new SnapshotArchive{Snapshots=snaps});});}
 }
}
