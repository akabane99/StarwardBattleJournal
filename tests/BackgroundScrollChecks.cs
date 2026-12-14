using System;using System.Drawing;using System.IO;using System.Linq;using System.Reflection;using System.Runtime.InteropServices;using System.Windows.Forms;
namespace XzyBattleStats {static class BackgroundScrollChecks {
 static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
 [DllImport("user32.dll")]static extern bool GetUpdateRect(IntPtr h,IntPtr rect,bool erase);
 [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int message,IntPtr w,IntPtr l);
 static object Field(NativeForm f,string name){return typeof(NativeForm).GetField(name,Flags).GetValue(f);}
 static void Set(NativeForm f,string name,object value){typeof(NativeForm).GetField(name,Flags).SetValue(f,value);}
 static void Call(NativeForm f,string name){typeof(NativeForm).GetMethod(name,Flags).Invoke(f,null);}
 static void Check(bool value,string why){if(!value)throw new Exception(why);}
 static void Pump(){Application.DoEvents();Application.DoEvents();}
 static void Raise(Control c,string name,EventArgs args){for(Type t=c.GetType();t!=null;t=t.BaseType){var m=t.GetMethod(name,Flags|BindingFlags.DeclaredOnly,null,new[]{args.GetType()},null);if(m!=null){m.Invoke(c,new object[]{args});return;}}throw new Exception("missing event "+name);}
 static Bitmap Pattern(){var image=new Bitmap(300,200);for(int y=0;y<image.Height;y++)for(int x=0;x<image.Width;x++)image.SetPixel(x,y,Color.FromArgb((x*7+y*3)%256,(x*3+y*5)%256,(x*11+y*7)%256));return image;}
 // Compare the same physical window coordinates painted through moving child surfaces.
 static void Aligned(NativeForm f,Control child,Point local){const int size=30;Point origin=f.PointToClient(child.PointToScreen(local));using(var expected=new Bitmap(f.ClientSize.Width,f.ClientSize.Height))using(var actual=new Bitmap(size,size)){
  using(var g=Graphics.FromImage(expected))f.PaintBackdrop(f,g,f.ClientRectangle,Color.White);
  using(var g=Graphics.FromImage(actual)){g.TranslateTransform(-local.X,-local.Y);f.PaintBackdrop(child,g,new Rectangle(local,new Size(size,size)),Color.White);}
  for(int y=2;y<size-2;y+=3)for(int x=2;x<size-2;x+=3){var a=actual.GetPixel(x,y);var b=expected.GetPixel(origin.X+x,origin.Y+y);Check(Math.Abs(a.R-b.R)<=2&&Math.Abs(a.G-b.G)<=2&&Math.Abs(a.B-b.B)<=2,"child background must match stationary window pixels");}
 }}
 static void Repaints(NativeForm f,Control viewport,Action scroll){int full=0,child=0;var leaf=viewport==Field(f,"recordScroll")?(Control)Field(f,"recordsCanvas"):null;InvalidateEventHandler on=delegate(object sender,InvalidateEventArgs e){if(e.InvalidRect.Contains(viewport.ClientRectangle))full++;if(leaf!=null&&GetUpdateRect(leaf.Handle,IntPtr.Zero,false))child++;};viewport.Invalidated+=on;try{Pump();full=child=0;scroll();Pump();Check(full>0,"scroll must repaint entire viewport, not only copied/exposed strips: "+viewport.GetType().Name);if(leaf!=null)Check(child>0,"scroll must also invalidate moving child surfaces");}finally{viewport.Invalidated-=on;}}
 // Check the frame before BeginInvoke or any later WM_PAINT can mask a copied strip.
 static void Frame(Panel panel,RecordCanvas canvas,int message,int w){
  Pump();var start=panel.AutoScrollPosition;var paint=canvas.Surface;bool covered=false,prepared=false;
  InvalidateEventHandler invalidate=delegate(object sender,InvalidateEventArgs e){
   if(panel.AutoScrollPosition==start&&e.InvalidRect.Contains(panel.ClientRectangle)&&GetUpdateRect(canvas.Handle,IntPtr.Zero,false))prepared=true;
  };
  panel.Invalidated+=invalidate;
  canvas.Surface=(g,c)=>{paint(g,c);var view=canvas.RectangleToClient(panel.RectangleToScreen(panel.ClientRectangle));view.Intersect(canvas.ClientRectangle);view.Inflate(-2,-2);covered|=g.ClipBounds.Contains(view);};
  try{SendMessage(panel.Handle,message,new IntPtr(w),IntPtr.Zero);
   Check(panel.AutoScrollPosition!=start,"expected the list to move");
   Check(prepared,"old background must be invalid before native scroll copies pixels");
   Check(covered,"visible record background not repainted before scroll returned: "+message);
  }finally{panel.Invalidated-=invalidate;canvas.Surface=paint;}
 }
 [STAThread]static void Main(string[] args){try{Application.EnableVisualStyles();File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ui-settings.json"),"{\"BackgroundImage\":\"none\",\"FontScale\":\"1\"}");var fixture=Stats.Decode(args[0]);var source=fixture.Battles.First(b=>b.Mode==22);for(int i=0;i<60;i++){var b=J.Json.Deserialize<Battle>(J.Json.Serialize(source));b.Id="demo-scroll-"+i;b.Start-=i;fixture.Battles.Add(b);}
  using(var f=new NativeForm(false,null,null)){Set(f,"data",fixture);Call(f,"Render");f.StartPosition=FormStartPosition.Manual;/* Keep a real paint region without showing the test window. */f.Opacity=0;f.Location=new Point(0,0);f.ShowInTaskbar=false;f.Show();f.ClientSize=new Size(1280,900);var tabs=(TabControl)Field(f,"modernTabs");var records=(Panel)Field(f,"recordScroll");var canvas=(Control)Field(f,"recordsCanvas");var overview=(Panel)Field(f,"overviewScroll");var right=(Panel)Field(f,"modernRight");var chart=(Panel)Field(f,"chartScroll");var grid=(DataGridView)Field(f,"roles");
   foreach(bool dark in new[]{false,true})foreach(string id in new[]{"babel","custom"}){
    var prior=Field(f,"backdrop") as Image;if(prior!=null)prior.Dispose();using(var pattern=Pattern())Set(f,"backdrop",new Bitmap(pattern,id=="custom"?pattern.Size:new Size(841,1870)));Set(f,"backgroundId",id);Set(f,"dark",dark);Set(f,"lightTransparencyValue",100);Set(f,"darkTransparencyValue",100);Call(f,"ApplyBackgroundSurfaces");tabs.SelectedIndex=1;Pump();records.AutoScrollPosition=Point.Empty;Pump();
    Frame(records,(RecordCanvas)canvas,0x115,3);
    Frame(records,(RecordCanvas)canvas,0x20a,-120<<16);
    Frame(records,(RecordCanvas)canvas,0x20a,120<<16);
    // Raise a scroll notification without native invalidation: proves our full repaint guard.
    Repaints(f,records,()=>Raise(records,"OnScroll",new ScrollEventArgs(ScrollEventType.ThumbPosition,0,120,ScrollOrientation.VerticalScroll)));
    Point old=records.AutoScrollPosition;Repaints(f,records,()=>SendMessage(records.Handle,0x115,new IntPtr(3),IntPtr.Zero));Check(records.AutoScrollPosition!=old,"real native page-down moves the records");
    foreach(int offset in new[]{60,240,480,90,0}){records.AutoScrollPosition=new Point(0,offset);Raise(records,"OnMouseWheel",new MouseEventArgs(MouseButtons.None,0,20,20,-120));Pump();Point local=canvas.PointToClient(records.PointToScreen(new Point(20,40)));Aligned(f,canvas,local);}
    Repaints(f,records,()=>Raise(records,"OnMouseWheel",new MouseEventArgs(MouseButtons.None,0,20,20,-120)));
    tabs.SelectedIndex=0;Pump();foreach(var panel in new[]{overview,right,chart})Repaints(f,panel,()=>Raise(panel,"OnScroll",new ScrollEventArgs(ScrollEventType.SmallIncrement,0,30,ScrollOrientation.VerticalScroll)));
    Repaints(f,grid,()=>Raise(grid,"OnScroll",new ScrollEventArgs(ScrollEventType.SmallIncrement,0,30,ScrollOrientation.VerticalScroll)));
    tabs.SelectedIndex=7;Pump();var settings=tabs.TabPages[7].Controls.OfType<FlowLayoutPanel>().Single();Repaints(f,settings,()=>Raise(settings,"OnScroll",new ScrollEventArgs(ScrollEventType.ThumbTrack,0,200,ScrollOrientation.VerticalScroll)));
    Console.WriteLine("PASS Windows fixed background "+(dark?"dark":"light")+"/"+id+": synchronous page-down and both wheel directions, full viewport/child repaint, overview/sidebar/chart/grid/settings hooks, wheel events and stationary pixel alignment.");
   }
   tabs.SelectedIndex=1;Pump();int count=0;records.Invalidated+=delegate{count++;};for(int i=0;i<20;i++)Raise(records,"OnScroll",new ScrollEventArgs(ScrollEventType.ThumbTrack,i,i+1,ScrollOrientation.VerticalScroll));Check(count==0,"coalesce programmatic notifications");Pump();Check(count==1,"rapid scroll notifications coalesce into one viewport repaint");Pump();int idle=count;Pump();Check(count==idle,"no idle repaint loop");
   f.ClientSize=new Size(1100,720);Pump();canvas=(Control)Field(f,"recordsCanvas");Aligned(f,canvas,canvas.PointToClient(records.PointToScreen(new Point(20,40))));
   Console.WriteLine("PASS repaint scheduling: deferred/coalesced, idle-free, no layout or scroll reset, resize keeps image proportions and window anchoring.");
  }
 }catch(Exception e){Console.Error.WriteLine(e);Environment.ExitCode=1;}}
}}
