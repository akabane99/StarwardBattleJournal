using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using System.Threading;
namespace XzyBattleStats {
 static class JournalUpdateChecks {
  static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
  static string Asset(string name){
   return "{\"name\":\""+name+"\",\"state\":\"uploaded\",\"size\":5000000,\"browser_download_url\":\""+JournalRelease.Page+"/download/v2/"+name+"\"}";
  }
  static string Release(string version){
   return "{\"tag_name\":\"v2\",\"assets\":["+Asset("StarwardBattleJournal-Windows-v"+version+".zip")+"]}";
  }
  [STAThread]static void Main(string[] args){
   Console.OutputEncoding=System.Text.Encoding.UTF8;
   Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
   try{Run(args);}catch(Exception ex){Console.Error.WriteLine(ex);Environment.ExitCode=1;}
  }
  static void Capture(Form f,string path){
   Application.DoEvents();
   using(var img=new Bitmap(f.Width,f.Height)){
    f.DrawToBitmap(img,new Rectangle(0,0,f.Width,f.Height));img.Save(path);
   }
  }
  // Run in a fresh test output directory, with no existing settings or real account data.
  static void TestStartup(string demo,string output){
   var settings=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ui-settings.json");
   Check(!File.Exists(settings),"Use a fresh test directory");
   var flags=BindingFlags.Instance|BindingFlags.NonPublic;
   int ui=Thread.CurrentThread.ManagedThreadId;
   foreach(string scenario in new[]{"newer","same","offline","later","disabled"}){
    using(var f=new NativeForm(false,null,null)){
     int calls=0,worker=0;
     f.StartupUpdateSource=delegate{
      Interlocked.Increment(ref calls);
      worker=Thread.CurrentThread.ManagedThreadId;
      if(scenario=="offline")throw new System.Net.WebException();
      return JournalRelease.Select("["+Release(scenario=="same"?JournalRelease.Current:new Version(JournalRelease.Installed.Major,JournalRelease.Installed.Minor+1,0).ToString())+"]");
     };
     typeof(NativeForm).GetField("data",flags).SetValue(f,Stats.Decode(demo));
     typeof(NativeForm).GetMethod("Render",flags).Invoke(f,null);
     f.ShowInTaskbar=false;f.StartPosition=FormStartPosition.Manual;f.Location=new Point(-32000,-32000);
     f.Show();Application.DoEvents();
     Func<string,Control> find=name=>f.Controls.Find(name,true).Single();
     var button=find("checkUpdate");
     var end=DateTime.UtcNow.AddSeconds(5);
     while(!button.Enabled&&DateTime.UtcNow<end){Application.DoEvents();Thread.Sleep(10);}
     Application.DoEvents();
     Check(button.Enabled&&worker!=ui&&calls==(scenario=="disabled"?0:1),"background check "+scenario);
     Check(find("updateNotice").Visible==(scenario=="newer"||scenario=="later"),"notice "+scenario);
     var option=(CheckBox)find("startupUpdate");
     Check(option.Checked==(scenario!="disabled"),"persisted setting");
     if(scenario=="newer"){
      Capture(f,Path.Combine(output,"Windows-startup.png"));
      ((Button)find("viewUpdate")).PerformClick();Application.DoEvents();
      Check(!find("updateNotice").Visible&&find("updateDownload").Visible&&calls==1,"view without second check");
      Capture(f,Path.Combine(output,"Windows-settings.png"));
     }
     if(scenario=="later"){
      ((Button)find("laterUpdate")).PerformClick();
      Check(!find("updateNotice").Visible&&!button.Visible,"later");
      option.Checked=false;
     }
     f.Close();
    }
   }
   Console.WriteLine("PASS Windows background check, review, dismissal, offline, same and opt-out");
  }
  static void Run(string[] args){
   string newer=Release("1.100.0-20261214");
   var v=JournalRelease.Select("["+Release("1.9")+","+newer+","+Release("1.99")+"]");
   Check(v.Available&&v.Number=="1.100.0"&&v.Url.EndsWith(".zip"),"numeric sort");
   foreach(var x in new[]{newer.Replace("Windows","Source"),newer.Replace("Windows","Android"),newer.Replace("github.com","evil.example"),newer.Replace("v2","../tag"),newer.Replace("uploaded","new"),newer.Replace("1.100.0-20261214","1.100.0-beta"),newer.Insert(1,"\"draft\":true,"),newer.Insert(1,"\"prerelease\":true,")})
    Check(JournalRelease.Select("["+x+"]")==null,"reject unsafe or invalid releases");
   Check(!JournalRelease.Select("["+Release(JournalRelease.Current)+"]").Available,"same version");
   Check(!JournalRelease.Select("["+Release("1.38")+"]").Available,"no downgrade");
   Console.WriteLine("PASS Windows update selection");
   if(args.Length<2)return;
   Application.EnableVisualStyles();
   if(args.Length==3&&args[0]=="--startup"){TestStartup(args[1],args[2]);return;}
   var flags=BindingFlags.Instance|BindingFlags.NonPublic;
   using(var f=new NativeForm(false,null,null)){
    typeof(NativeForm).GetField("data",flags).SetValue(f,Stats.Decode(args[0]));
    typeof(NativeForm).GetMethod("Render",flags).Invoke(f,null);
    f.ShowInTaskbar=false;f.StartPosition=FormStartPosition.Manual;f.Location=new Point(-32000,-32000);f.Show();
    ((TabControl)typeof(NativeForm).GetField("modernTabs",flags).GetValue(f)).SelectedIndex=7;
    Application.DoEvents();
    var b=(Button)f.Controls.Find("checkUpdate",true).Single();
    b.PerformClick();
    var end=DateTime.UtcNow.AddSeconds(35);
    var label=f.Controls.Find("updateResult",true).Single();
    while((!b.Enabled||label.Text.Contains("正在"))&&DateTime.UtcNow<end){Application.DoEvents();Thread.Sleep(35);}
    Application.DoEvents();
    string text=f.Controls.Find("updateResult",true).Single().Text;
    Console.WriteLine(text+" button="+b.Enabled+" disposed="+f.IsDisposed);

    using(var img=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(img,new Rectangle(0,0,f.Width,f.Height));img.Save(args[1]);}
    Check(b.Enabled&&text.Contains("GitHub v"),"live check");
   }
  }
 }
}
