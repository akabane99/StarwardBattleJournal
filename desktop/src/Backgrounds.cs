using System;using System.Collections.Generic;using System.Drawing;using System.Drawing.Drawing2D;using System.IO;using System.Linq;using System.Runtime.InteropServices;using System.Windows.Forms;
namespace XzyBattleStats {
 static class BackgroundCatalog {
  public static readonly string[] Ids={"none","babel","nova","aods","united-cities","caesari","eden","dongzhou","izumo","war-machine","custom"};
  public static readonly string[] Names={"无背景","BABLE","NOVA","AODS","THE UNITED CITIES","CAESARI","EDEN","DONGZHOU","IZUMO","WAR MACHINE","自定义背景"};
  public static string Normalize(string value){return Ids.Contains(value)?value:"none";}
  public static string FilePath(string folder,string id,bool dark){id=Normalize(id);return id=="none"||id=="custom"?null:Path.Combine(dark?folder:Path.Combine(folder,"light"),id+".jpg");}
 }
 static class OutlineText {
  public static Color Edge(Color ink){return ink.GetBrightness()>.55f?Color.FromArgb(230,7,15,21):Color.FromArgb(230,255,255,255);}
  public static void Draw(Graphics g,string text,Font font,Color ink,RectangleF bounds,StringFormat format){if(string.IsNullOrEmpty(text)||bounds.Width<=0||bounds.Height<=0)return;var state=g.Save();try{g.SetClip(bounds,CombineMode.Intersect);g.SmoothingMode=SmoothingMode.AntiAlias;using(var shape=new GraphicsPath())using(var edge=new Pen(Edge(ink),Math.Min(.85f,Math.Max(.35f,font.SizeInPoints*.065f))){LineJoin=LineJoin.Round})using(var fill=new SolidBrush(ink)){shape.AddString(text,font.FontFamily,(int)font.Style,font.SizeInPoints*g.DpiY/72,bounds,format);g.DrawPath(edge,shape);g.FillPath(fill,shape);}}finally{g.Restore(state);}}
  public static void At(Graphics g,string text,Font font,Color ink,float x,float y){using(var format=new StringFormat{FormatFlags=StringFormatFlags.NoWrap})Draw(g,text,font,ink,new RectangleF(x,y,Math.Max(0,g.VisibleClipBounds.Right-x),font.GetHeight(g)*1.6f),format);}
  public static StringFormat Format(ContentAlignment align,bool wrap){return new StringFormat{Alignment=align==ContentAlignment.TopCenter||align==ContentAlignment.MiddleCenter||align==ContentAlignment.BottomCenter?StringAlignment.Center:align==ContentAlignment.TopRight||align==ContentAlignment.MiddleRight||align==ContentAlignment.BottomRight?StringAlignment.Far:StringAlignment.Near,LineAlignment=align==ContentAlignment.MiddleLeft||align==ContentAlignment.MiddleCenter||align==ContentAlignment.MiddleRight?StringAlignment.Center:align==ContentAlignment.BottomLeft||align==ContentAlignment.BottomCenter||align==ContentAlignment.BottomRight?StringAlignment.Far:StringAlignment.Near,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=wrap?0:StringFormatFlags.NoWrap};}
  public static void Surface(Control control,Graphics g,Rectangle rect,Color tint){var form=control.FindForm() as NativeForm;if(form!=null)form.PaintBackdrop(control,g,rect,tint);else using(var brush=new SolidBrush(tint))g.FillRectangle(brush,rect);}
 }
 sealed class OutlineLabel:Label {
  protected override void OnPaintBackground(PaintEventArgs e){OutlineText.Surface(this,e.Graphics,ClientRectangle,BackColor);}
  protected override void OnPaint(PaintEventArgs e){using(var format=OutlineText.Format(TextAlign,true))OutlineText.Draw(e.Graphics,Text,Font,Enabled?ForeColor:SystemColors.GrayText,new RectangleF(Padding.Left,Padding.Top,Math.Max(0,Width-Padding.Horizontal),Math.Max(0,Height-Padding.Vertical)),format);}
 }
 sealed class OutlineButton:Button {
  protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);var rect=Rectangle.Inflate(ClientRectangle,-2,-2);OutlineText.Surface(this,e.Graphics,rect,BackColor);using(var format=OutlineText.Format(TextAlign,true))OutlineText.Draw(e.Graphics,Text,Font,Enabled?ForeColor:SystemColors.GrayText,new RectangleF(Padding.Left+3,Padding.Top+2,Math.Max(0,Width-Padding.Horizontal-6),Math.Max(0,Height-Padding.Vertical-4)),format);if(Focused)ControlPaint.DrawFocusRectangle(e.Graphics,Rectangle.Inflate(ClientRectangle,-4,-4));}
 }
 sealed class OutlineComboBox:ComboBox {
  public OutlineComboBox(){DrawMode=DrawMode.OwnerDrawFixed;ItemHeight=Font.Height+5;}
  protected override void OnFontChanged(EventArgs e){base.OnFontChanged(e);ItemHeight=Font.Height+5;}
  protected override void OnDrawItem(DrawItemEventArgs e){bool selected=(e.State&DrawItemState.Selected)!=0;using(var brush=new SolidBrush(selected?SystemColors.Highlight:BackColor))e.Graphics.FillRectangle(brush,e.Bounds);using(var format=OutlineText.Format(ContentAlignment.MiddleLeft,false))OutlineText.Draw(e.Graphics,e.Index>=0?GetItemText(Items[e.Index]):Text,Font,selected?SystemColors.HighlightText:ForeColor,new RectangleF(e.Bounds.X+3,e.Bounds.Y,e.Bounds.Width-6,e.Bounds.Height),format);e.DrawFocusRectangle();}
 }
 sealed class OutlineCheckedListBox:CheckedListBox {
  protected override void OnDrawItem(DrawItemEventArgs e){base.OnDrawItem(e);if(e.Index<0)return;bool selected=(e.State&DrawItemState.Selected)!=0;var rect=new Rectangle(e.Bounds.X+22,e.Bounds.Y,Math.Max(0,e.Bounds.Width-25),e.Bounds.Height);using(var brush=new SolidBrush(selected?SystemColors.Highlight:BackColor))e.Graphics.FillRectangle(brush,rect);using(var format=OutlineText.Format(ContentAlignment.MiddleLeft,false))OutlineText.Draw(e.Graphics,GetItemText(Items[e.Index]),Font,selected?SystemColors.HighlightText:ForeColor,rect,format);}
 }
 sealed class OutlineGrid:DataGridView {
  public OutlineGrid(){DoubleBuffered=true;}
  protected override void OnCellPainting(DataGridViewCellPaintingEventArgs e){base.OnCellPainting(e);if(e.Handled||e.ColumnIndex<0||e.CellStyle==null)return;
   var state=e.Graphics.Save();try{e.Graphics.SetClip(Rectangle.Intersect(e.ClipBounds,e.CellBounds));bool selected=(e.State&DataGridViewElementStates.Selected)!=0;Color bg=selected?e.CellStyle.SelectionBackColor:e.CellStyle.BackColor,ink=selected?e.CellStyle.SelectionForeColor:e.CellStyle.ForeColor;
    OutlineText.Surface(this,e.Graphics,e.CellBounds,bg);
    var image=e.FormattedValue as Image;if(image!=null){float scale=Math.Min((e.CellBounds.Width-8)/(float)image.Width,(e.CellBounds.Height-8)/(float)image.Height);if(scale>0)e.Graphics.DrawImage(image,e.CellBounds.X+(e.CellBounds.Width-image.Width*scale)/2,e.CellBounds.Y+(e.CellBounds.Height-image.Height*scale)/2,image.Width*scale,image.Height*scale);e.Paint(e.ClipBounds,DataGridViewPaintParts.Border|DataGridViewPaintParts.ErrorIcon|DataGridViewPaintParts.Focus);e.Handled=true;return;}
    e.Paint(e.ClipBounds,DataGridViewPaintParts.Border|DataGridViewPaintParts.ErrorIcon|DataGridViewPaintParts.Focus);
    ContentAlignment align=(ContentAlignment)e.CellStyle.Alignment;if(align==0)align=ContentAlignment.MiddleLeft;var pad=e.CellStyle.Padding;using(var format=OutlineText.Format(align,e.CellStyle.WrapMode==DataGridViewTriState.True))OutlineText.Draw(e.Graphics,Convert.ToString(e.FormattedValue),e.CellStyle.Font??Font,ink,new RectangleF(e.CellBounds.X+pad.Left+3,e.CellBounds.Y+pad.Top+1,Math.Max(0,e.CellBounds.Width-pad.Horizontal-6),Math.Max(0,e.CellBounds.Height-pad.Vertical-2)),format);
    if(e.RowIndex<0&&Columns[e.ColumnIndex].HeaderCell.SortGlyphDirection!=SortOrder.None){int x=e.CellBounds.Right-10,y=e.CellBounds.Y+e.CellBounds.Height/2;bool up=Columns[e.ColumnIndex].HeaderCell.SortGlyphDirection==SortOrder.Ascending;using(var b=new SolidBrush(ink))e.Graphics.FillPolygon(b,new[]{new Point(x-3,y+(up?2:-2)),new Point(x+3,y+(up?2:-2)),new Point(x,y+(up?-2:2))});}
    e.Handled=true;
   }finally{e.Graphics.Restore(state);}
  }
  protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);int bottom=ColumnHeadersVisible?ColumnHeadersHeight:0;foreach(DataGridViewRow row in Rows)if(row.Displayed)bottom=Math.Max(bottom,GetRowDisplayRectangle(row.Index,false).Bottom);if(bottom<ClientSize.Height)OutlineText.Surface(this,e.Graphics,new Rectangle(0,bottom,ClientSize.Width,ClientSize.Height-bottom),BackgroundColor);}
 }
 // Keep Windows' caret, selection, scrolling and accessibility behavior. Decorate
 // native editors after painting only while they are not being edited.
 sealed class EditorOutline:NativeWindow {
  readonly Control control;
  [DllImport("user32.dll",CharSet=CharSet.Auto)]static extern IntPtr SendMessage(IntPtr hwnd,int message,IntPtr w,IntPtr l);
  public EditorOutline(Control value){control=value;if(control.IsHandleCreated)AssignHandle(control.Handle);control.HandleCreated+=delegate{AssignHandle(control.Handle);};control.HandleDestroyed+=delegate{ReleaseHandle();};control.Leave+=delegate{control.Invalidate();};}
  protected override void WndProc(ref Message message){base.WndProc(ref message);if((message.Msg!=0xF&&message.Msg!=0x318)||control.ContainsFocus||string.IsNullOrEmpty(control.Text))return;var input=control as TextBoxBase;var password=control as TextBox;if(password!=null&&(password.UseSystemPasswordChar||password.PasswordChar!='\0'))return;
   using(var g=message.Msg==0x318&&message.WParam!=IntPtr.Zero?Graphics.FromHdc(message.WParam):control.CreateGraphics()){
    if(input!=null){int count=SendMessage(control.Handle,0xBA,IntPtr.Zero,IntPtr.Zero).ToInt32();using(var format=OutlineText.Format(ContentAlignment.TopLeft,false))for(int line=0;line<count;line++){int start=SendMessage(control.Handle,0xBB,new IntPtr(line),IntPtr.Zero).ToInt32();if(start<0||start>=input.TextLength)continue;int length=SendMessage(control.Handle,0xC1,new IntPtr(start),IntPtr.Zero).ToInt32();Point at=input.GetPositionFromCharIndex(start);if(at.Y+control.Font.Height<0||at.Y>=control.ClientSize.Height)continue;var rect=new Rectangle(at.X,at.Y,Math.Max(0,control.ClientSize.Width-at.X-2),control.Font.Height+2);using(var fill=new SolidBrush(control.BackColor))g.FillRectangle(fill,rect);OutlineText.Draw(g,input.Text.Substring(start,Math.Min(length,input.TextLength-start)),control.Font,control.ForeColor,rect,format);}}
    else {var date=control as DateTimePicker;if(date!=null){var rect=new Rectangle(date.ShowCheckBox?22:3,3,Math.Max(0,control.Width-(date.ShowCheckBox?44:25)),Math.Max(0,control.Height-6));using(var fill=new SolidBrush(control.BackColor))g.FillRectangle(fill,rect);using(var format=OutlineText.Format(ContentAlignment.MiddleLeft,false))OutlineText.Draw(g,date.Text,date.Font,date.ForeColor,rect,format);}}
   }
  }
 }
 sealed partial class NativeForm {
  readonly ComboBox backgroundChoice=new OutlineComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=250};
  readonly ComboBox lightTransparency=new OutlineComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=130},darkTransparency=new OutlineComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=130};
  int lightTransparencyValue=30,darkTransparencyValue=30;
  static int Transparency(object value,int fallback){int n;return int.TryParse(Convert.ToString(value),out n)?Math.Max(0,Math.Min(100,n)):fallback;}
  static void SelectTransparency(ComboBox box,int value){string id=value.ToString(System.Globalization.CultureInfo.InvariantCulture);var item=box.Items.Cast<Choice>().FirstOrDefault(c=>c.Id==id);if(item==null){item=new Choice{Id=id,Name=id+"%"};box.Items.Add(item);}box.SelectedItem=item;}
  void AddTransparencySetting(FlowLayoutPanel tools){foreach(var item in new[]{new KeyValuePair<string,ComboBox>("浅色主题透明度（%）",lightTransparency),new KeyValuePair<string,ComboBox>("深色主题透明度（%）",darkTransparency)}){for(int n=0;n<=100;n+=5)item.Value.Items.Add(new Choice{Id=n.ToString(),Name=n+"%"});SelectTransparency(item.Value,30);tools.Controls.Add(FilterLabel(L10n.T(item.Key)));tools.Controls.Add(item.Value);}tools.Controls.Add(Fold(L10n.T("透明度说明"),new OutlineLabel{Text=L10n.T("透明度越高，背景越清楚；0% 为不透明，100% 为完全透明。仅调整界面底色，文字和头像保持清晰。"),Padding=new Padding(8)},90));EventHandler changed=delegate{if(!settingsReady)return;lightTransparencyValue=Transparency(Chosen(lightTransparency),30);darkTransparencyValue=Transparency(Chosen(darkTransparency),30);SaveSettings();foreach(Control c in Tree(this))c.Invalidate();};lightTransparency.SelectedIndexChanged+=changed;darkTransparency.SelectedIndexChanged+=changed;}
  string backgroundId="babel";string loadedBackgroundKey="";Image backdrop;readonly HashSet<Control> backgroundHooks=new HashSet<Control>();readonly Dictionary<Control,EditorOutline> editorOutlines=new Dictionary<Control,EditorOutline>();
  protected override void OnPaintBackground(PaintEventArgs e){base.OnPaintBackground(e);if(backdrop!=null)PaintBackdrop(this,e.Graphics,ClientRectangle,BackColor);}
  void AddBackgroundSetting(FlowLayoutPanel tools){tools.Controls.Add(FilterLabel(L10n.T("背景图片")));backgroundChoice.Items.AddRange(BackgroundCatalog.Names.Select(s=>(object)L10n.T(s)).ToArray());backgroundChoice.SelectedIndex=0;tools.Controls.Add(backgroundChoice);tools.Controls.Add(customBackgroundButton);tools.Controls.Add(cropBackgroundButton);cropBackgroundButton.Click+=delegate{EditCustomBackground();};customBackgroundButton.Click+=delegate{ChooseCustomBackground();};tools.Controls.Add(Fold(L10n.T("自定义背景说明"),new OutlineLabel{Text=L10n.T("图片仅保存在本机，不会上传。导入后自动启用，深浅主题使用同一张自定义图片；可随时切回内置背景。重新选择图片会替换上次自定义背景。")+"\n"+L10n.T("支持 JPG、PNG、BMP、GIF 图片，最大 32 MB；会自动缩小至最长边 2048 像素并压缩保存，透明区域使用白底。"),Padding=new Padding(8)},170));backgroundChoice.SelectedIndexChanged+=delegate{if(!settingsReady)return;if(backgroundChoice.SelectedIndex<0)return;string selected=BackgroundCatalog.Ids[backgroundChoice.SelectedIndex];if(selected=="custom"&&!File.Exists(customBackgroundPath)){bool ready=settingsReady;settingsReady=false;backgroundChoice.SelectedIndex=Array.IndexOf(BackgroundCatalog.Ids,backgroundId);settingsReady=ready;ChooseCustomBackground();return;}backgroundId=selected;LoadBackground();SaveSettings();ApplyBackgroundSurfaces();};Resize+=delegate{if(settingsReady)foreach(Control c in Tree(this))c.Invalidate();};FormClosed+=delegate{if(backdrop!=null)backdrop.Dispose();ClearFactionLayout();};}
  void LoadBackground(){cropBackgroundButton.Enabled=!customBackgroundBusy&&File.Exists(customBackgroundPath);string key=backgroundId+"|"+(dark?"dark":"light")+(backgroundId=="custom"&&File.Exists(customBackgroundPath)?"|"+File.GetLastWriteTimeUtc(customBackgroundPath).Ticks:"");if(loadedBackgroundKey==key&&(backgroundId=="none"||backdrop!=null))return;Image next=null;if(backgroundId!="none")try{string folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"backgrounds"),file=backgroundId=="custom"?customBackgroundPath:BackgroundCatalog.FilePath(folder,backgroundId,dark);if(backgroundId!="custom"&&!dark&&!File.Exists(file)){file=BackgroundCatalog.FilePath(folder,backgroundId,true);status.Text=L10n.T("浅色背景暂不可用，已使用同名深色背景。");}using(var source=Image.FromFile(file))next=new Bitmap(source);}catch{backgroundId="none";bool ready=settingsReady;settingsReady=false;backgroundChoice.SelectedIndex=0;settingsReady=ready;status.Text=L10n.T("背景图片无法读取，已使用默认背景。");}ClearFactionLayout();var old=backdrop;backdrop=next;loadedBackgroundKey=backgroundId=="none"?"none|"+(dark?"dark":"light"):key;if(old!=null)old.Dispose();}
  internal void PaintBackdrop(Control control,Graphics g,Rectangle rect,Color tint){if(rect.Width<=0||rect.Height<=0)return;var state=g.Save();try{g.SetClip(rect,CombineMode.Intersect);if(backdrop==null){using(var plain=new SolidBrush(tint))g.FillRectangle(plain,rect);return;}
    Point origin=PointToClient(control.PointToScreen(Point.Empty));using(var baseColor=new SolidBrush(dark?Color.FromArgb(33,29,22):Color.FromArgb(248,249,250)))g.FillRectangle(baseColor,rect);
    if(backgroundId=="custom"||backdrop.Width!=841||backdrop.Height!=1870){
     float scale=Math.Max(ClientSize.Width/(float)backdrop.Width,ClientSize.Height/(float)backdrop.Height);
     float w=backdrop.Width*scale,h=backdrop.Height*scale;
     g.DrawImage(backdrop,new RectangleF((ClientSize.Width-w)/2-origin.X,(ClientSize.Height-h)/2-origin.Y,w,h));
    }else{
     var layout=FactionLayout();
     if(layout!=null)g.DrawImageUnscaled(layout,-origin.X,-origin.Y);
    }
    int transparency=dark?darkTransparencyValue:lightTransparencyValue;using(var veil=new SolidBrush(Color.FromArgb((int)Math.Round(255*(100-transparency)/100d),tint.R,tint.G,tint.B)))g.FillRectangle(veil,rect);
   }finally{g.Restore(state);}}
  Bitmap factionLayout;
  Rectangle factionBounds;
  void ClearFactionLayout(){if(factionLayout!=null)factionLayout.Dispose();factionLayout=null;}
  // The bundled portraits share a frame. Keep the emblem proportional and
  // extend only the non-illustrated side texture by reflection.
  Bitmap FactionLayout(){
   int width=ClientSize.Width,height=ClientSize.Height;
   if(width<=0||height<=0)return null;
   int contentWidth=modernContent==null?width:modernContent.Width;
   int center=modernContent==null?width/2:modernContent.Left+contentWidth/2;
   const int left=36,right=805,top=360,bottom=1420;
   double scale=Math.Min(height*.76/(bottom-top),contentWidth*.95/(right-left));
   int w=(int)Math.Round((right-left)*scale),h=(int)Math.Round((bottom-top)*scale);
   if(w<=0||h<=0)return null;
   int x=center-w/2,y=(height-h)/2;
   var bounds=new Rectangle(x,y,w,h);
   if(factionLayout!=null&&factionBounds==bounds&&factionLayout.Size==ClientSize)return factionLayout;
   ClearFactionLayout();
   factionBounds=bounds;
   factionLayout=new Bitmap(width,height);
   int[] srcY={0,180,top,bottom,1700,1870},dstY={0,height/12,y,y+h,height-height/12,height};
   using(var g=Graphics.FromImage(factionLayout)){
    g.PixelOffsetMode=PixelOffsetMode.Half;
    for(int row=0;row<5;row++){
     int sy=srcY[row],sh=srcY[row+1]-sy,dy=dstY[row],dh=dstY[row+1]-dy;
     if(dh<=0)continue;
     bool frame=row==0||row==4;
     int inset=frame?150:left;
     int outer=(int)Math.Round((inset-left)*scale);
     int x1=x+outer,x2=x+w-outer;
     g.DrawImage(backdrop,new Rectangle(x1,dy,x2-x1,dh),inset,sy,841-2*inset,sh,GraphicsUnit.Pixel);
     int tile=frame?72:left;
     for(int side=0;side<2;side++){
      int edge=side==0?x1:x2;
      var strip=new Rectangle(side==0?inset-tile:841-inset,sy,tile,sh);
      using(var brush=new TextureBrush(backdrop,WrapMode.TileFlipX,strip)){
       brush.TranslateTransform(edge-(side==0?tile*(float)scale:0),dy);
       brush.ScaleTransform((float)scale,dh/(float)sh);
       g.FillRectangle(brush,side==0?0:edge,dy,side==0?edge:width-edge,dh);
      }
     }
    }
   }
   return factionLayout;
  }
  readonly HashSet<Control> backdropScrollHooks=new HashSet<Control>();
  [DllImport("user32.dll")]static extern bool RedrawWindow(IntPtr hwnd,IntPtr rect,IntPtr region,uint flags);
  const uint RDW_UPDATENOW=0x100,RDW_ALLCHILDREN=0x80;
  // Invalidate BEFORE native scrolling so Windows cannot shift old background
  // pixels into the next frame. Finish painting the visible children together.
  sealed class BackdropScrollWindow:NativeWindow {
   readonly NativeForm form;readonly Control viewport;
   bool nativeScroll,pending;
   public BackdropScrollWindow(NativeForm owner,Control control){
    form=owner;viewport=control;
    if(control.IsHandleCreated)AssignHandle(control.Handle);
    control.HandleCreated+=delegate{AssignHandle(control.Handle);};
    control.HandleDestroyed+=delegate{pending=false;ReleaseHandle();};
    control.Disposed+=delegate{form.backdropScrollHooks.Remove(control);};
    var scroll=control as ScrollableControl;
    if(scroll!=null){
     scroll.Scroll+=delegate{QueueRepaint();};
     Point display=scroll.DisplayRectangle.Location;
     scroll.Layout+=delegate{Point next=scroll.DisplayRectangle.Location;if(next==display)return;display=next;QueueRepaint();};
    }
    var grid=control as DataGridView;
    if(grid!=null)grid.Scroll+=delegate{QueueRepaint();};
    control.MouseWheel+=delegate{QueueRepaint();};
   }
   // Layout and programmatic scrolling can occur without a native message.
   void QueueRepaint(){
    if(nativeScroll||pending||form.backdrop==null||!viewport.IsHandleCreated||viewport.IsDisposed)return;
    pending=true;
    try{viewport.BeginInvoke(new MethodInvoker(delegate{
     if(!pending)return;
     pending=false;
     if(viewport.IsHandleCreated&&!viewport.IsDisposed&&form.backdrop!=null)viewport.Invalidate(true);
    }));}catch(InvalidOperationException){pending=false;}
   }
   protected override void WndProc(ref Message m){
    const int WM_HSCROLL=0x114,WM_VSCROLL=0x115,WM_MOUSEWHEEL=0x20A,WM_MOUSEHWHEEL=0x20E;
    if((m.Msg!=WM_HSCROLL&&m.Msg!=WM_VSCROLL&&m.Msg!=WM_MOUSEWHEEL&&m.Msg!=WM_MOUSEHWHEEL)||form.backdrop==null||nativeScroll){
     base.WndProc(ref m);return;
    }
    nativeScroll=true;pending=false;
    try{viewport.Invalidate(true);base.WndProc(ref m);}
    finally{nativeScroll=false;}
    if(viewport.IsHandleCreated&&!viewport.IsDisposed)
     RedrawWindow(viewport.Handle,IntPtr.Zero,IntPtr.Zero,RDW_UPDATENOW|RDW_ALLCHILDREN);
   }
  }
  void HookBackdropScroll(Control control){
   var scroll=control as ScrollableControl;
   if((scroll==null||!scroll.AutoScroll)&&!(control is DataGridView))return;
   if(backdropScrollHooks.Add(control))new BackdropScrollWindow(this,control);
  }
  void ApplyBackgroundSurfaces(){foreach(Control control in Tree(this)){if((control is Panel||control is TabPage)&&backgroundHooks.Add(control)){var surface=control;surface.Paint+=delegate(object sender,PaintEventArgs e){PaintBackdrop(surface,e.Graphics,surface.ClientRectangle,surface.BackColor);};}HookBackdropScroll(control);if((control is TextBoxBase||control is DateTimePicker)&&!editorOutlines.ContainsKey(control))editorOutlines[control]=new EditorOutline(control);control.Invalidate();}recordsCanvas.Surface=(g,c)=>PaintBackdrop(c,g,c.ClientRectangle,c.BackColor);scoreCanvas.Surface=recordsCanvas.Surface;}
 }
}
