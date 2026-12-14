using System;using System.Drawing;using System.IO;using System.Linq;using System.Reflection;using System.Windows.Forms;
namespace XzyBattleStats {static class BackgroundChecks {
 static FieldInfo Field(string name){return typeof(NativeForm).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic);}
 static void Check(bool ok,string reason){if(!ok)throw new Exception(reason);}
 static void CheckLayout(NativeForm f){
  var render=typeof(NativeForm).GetMethod("FactionLayout",BindingFlags.Instance|BindingFlags.NonPublic);
  var layout=(Bitmap)render.Invoke(f,null);
  Check(layout.Size==f.ClientSize,"wallpaper covers the full window");
  Check(layout==render.Invoke(f,null),"reuse current wallpaper while scrolling");
  var content=(Control)Field("modernContent").GetValue(f);
  var bounds=(Rectangle)Field("factionBounds").GetValue(f);
  Check(Math.Abs(bounds.Left+bounds.Width/2-content.Left-content.Width/2)<=1,"emblem centered on content");
  Check(Math.Abs(bounds.Width-bounds.Height*(769.0/1060))<1,"emblem retains its aspect ratio");
  Check(bounds.Width<=content.Width&&bounds.Height<=layout.Height,"full emblem visible");
  foreach(int x in new[]{2,layout.Width/2,layout.Width-3})
   foreach(int y in new[]{10,layout.Height/2,layout.Height-11})
    Check(layout.GetPixel(x,y).A>245,"frame and side texture reach both edges");
 }
 static void Capture(NativeForm f,string file){Application.DoEvents();f.Update();using(var bmp=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(bmp,new Rectangle(0,0,f.Width,f.Height));bmp.Save(file);}}
 [STAThread]static void Main(string[] args){try{Application.EnableVisualStyles();string home=AppDomain.CurrentDomain.BaseDirectory,settings=Path.Combine(home,"ui-settings.json");File.WriteAllText(settings,"{\"Theme\":\"dark\",\"FontScale\":\"1\",\"RefreshMethod\":\"full\"}");
  Check(BackgroundCatalog.Normalize("../private")=="none","unknown paths rejected");
  using(var f=new NativeForm(false,null,null)){Check((string)Field("backgroundId").GetValue(f)=="babel","missing old preference defaults to BABEL");Field("data").SetValue(f,Stats.Decode(args[0]));typeof(NativeForm).GetMethod("Render",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(f,null);f.StartPosition=FormStartPosition.Manual;f.Location=new Point(-32000,-32000);f.ShowInTaskbar=false;f.Show();f.ClientSize=new Size(1280,900);var choices=(ComboBox)Field("backgroundChoice").GetValue(f);Check(choices.Items.Count==11,"nine factions, none and custom");var themes=(ComboBox)Field("themeChoice").GetValue(f);var tabs=(TabControl)Field("modernTabs").GetValue(f);for(int i=1;i<10;i++){choices.SelectedIndex=i;Check(Field("backdrop").GetValue(f)!=null,"bundled background loaded "+i);foreach(int theme in new[]{0,1}){themes.SelectedIndex=theme;CheckLayout(f);var bitmap=(Bitmap)Field("backdrop").GetValue(f);using(var expected=new Bitmap(BackgroundCatalog.FilePath(Path.Combine(home,"backgrounds"),BackgroundCatalog.Ids[i],theme==1))){Check(bitmap.GetPixel(bitmap.Width/2,bitmap.Height/10).ToArgb()==expected.GetPixel(expected.Width/2,expected.Height/10).ToArgb(),"correct light/dark artwork "+i);}Check((string)Field("backgroundId").GetValue(f)==BackgroundCatalog.Ids[i],"theme preserves faction");}Capture(f,Path.Combine(home,"background-"+i+".png"));}foreach(var size in new[]{new Size(1100,720),new Size(1600,900),new Size(1280,900)}){
  f.ClientSize=size;Application.DoEvents();CheckLayout(f);
 }choices.SelectedIndex=6;themes.SelectedIndex=0;Capture(f,Path.Combine(home,"overview-light.png"));themes.SelectedIndex=1;Check((string)Field("backgroundId").GetValue(f)=="eden","theme retains selected image");tabs.SelectedIndex=1;Capture(f,Path.Combine(home,"records-dark.png"));tabs.SelectedIndex=7;Capture(f,Path.Combine(home,"settings-dark.png"));Check(J.Str(J.Obj(J.Json.DeserializeObject(File.ReadAllText(settings))),"RefreshMethod")=="full","existing refresh preference retained");}
  using(var f=new NativeForm(false,null,null)){Check((string)Field("backgroundId").GetValue(f)=="eden"&&Field("backdrop").GetValue(f)!=null,"selection persists on restart");}
  File.WriteAllText(settings,"{\"BackgroundImage\":\"../../bad\",\"FontScale\":\"1\"}");using(var f=new NativeForm(false,null,null)){Check((string)Field("backgroundId").GetValue(f)=="none","bad saved ID falls back safely");}
  string image=Path.Combine(home,"backgrounds","eden.jpg");File.Move(image,image+".test-missing");try{File.WriteAllText(settings,"{\"BackgroundImage\":\"eden\",\"Theme\":\"dark\"}");using(var f=new NativeForm(false,null,null)){Check((string)Field("backgroundId").GetValue(f)=="none"&&Field("backdrop").GetValue(f)==null,"missing asset does not break startup");}}finally{File.Move(image+".test-missing",image);}
  string light=Path.Combine(home,"backgrounds","light","eden.jpg");File.Move(light,light+".test-missing");try{File.WriteAllText(settings,"{\"BackgroundImage\":\"eden\",\"Theme\":\"light\",\"LightTransparency\":30}");using(var f=new NativeForm(false,null,null)){Check((string)Field("backgroundId").GetValue(f)=="eden"&&Field("backdrop").GetValue(f)!=null,"missing light edition retains selected faction and loads original");}}finally{File.Move(light+".test-missing",light);}
  L10n.Language="ja";using(var f=new NativeForm(false,null,null)){Check(((ComboBox)Field("backgroundChoice").GetValue(f)).GetItemText(((ComboBox)Field("backgroundChoice").GetValue(f)).Items[0])=="背景なし","Japanese default option");}
  Console.WriteLine("PASS desktop backgrounds: all nine load/render, persisted restart, old preferences, theme independence, invalid ID and missing image fallback, Japanese UI. Screenshots: "+home);
 }catch(Exception e){Console.Error.WriteLine(e);Environment.ExitCode=1;}}
}}
