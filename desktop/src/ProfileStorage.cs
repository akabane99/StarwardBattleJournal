using System;using System.Diagnostics;using System.IO;using System.Linq;using System.Management;using System.Text;
namespace XzyBattleStats {
static class ProfileStorage {
 public static string Root{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"StarwardBattleJournal","official-web");}}
 public static string Text(string zh,string ja){return L10n.Language=="ja"?ja:zh;}
 static bool Same(string a,string b){return Path.GetFullPath(a).TrimEnd(Path.DirectorySeparatorChar).Equals(Path.GetFullPath(b).TrimEnd(Path.DirectorySeparatorChar),StringComparison.OrdinalIgnoreCase);}
 public static void ImportAdjacent(string target){string source=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"official-web");if(Directory.Exists(source)&&!Same(source,target))Import(source,target);}
 public static void RequireStopped(string source){
  string full=Path.GetFullPath(source);bool running=false;
  // WMI may be unavailable on restricted Windows installations. The database
  // locks below still protect against copying a running Chromium profile.
  try{using(var search=new ManagementObjectSearcher("SELECT CommandLine FROM Win32_Process WHERE Name='msedge.exe' OR Name='chrome.exe'"))using(var processes=search.Get())foreach(ManagementObject process in processes)using(process){string args=Convert.ToString(process["CommandLine"]);if(args.IndexOf("--user-data-dir=",StringComparison.OrdinalIgnoreCase)>=0&&args.IndexOf(full,StringComparison.OrdinalIgnoreCase)>=0)running=true;}}catch(ManagementException){}catch(UnauthorizedAccessException){}
  if(running)throw Busy();ProbeLocks(full);
 }
 static Exception Busy(){return new IOException(Text("请先关闭旧版独立账号浏览器的所有窗口（必要时在浏览器菜单选择退出），再迁移登录资料。","旧版の独立アカウントブラウザーをすべて終了してから、ログイン情報を移行してください。"));}
 static void ProbeLocks(string folder){
  if((File.GetAttributes(folder)&FileAttributes.ReparsePoint)!=0)throw new IOException("Linked profile folder");
  foreach(string file in Directory.GetFiles(folder)){string name=Path.GetFileName(file);if(name.Equals("LOCK",StringComparison.OrdinalIgnoreCase)||name.Equals("lockfile",StringComparison.OrdinalIgnoreCase)||name.StartsWith("Singleton",StringComparison.OrdinalIgnoreCase))try{using(var check=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.None)){} }catch(IOException){throw Busy();}}
  foreach(string child in Directory.GetDirectories(folder))ProbeLocks(child);
 }
 static void CopyFolder(string source,string target){
  if((File.GetAttributes(source)&FileAttributes.ReparsePoint)!=0)throw new IOException(Text("账号资料包含链接目录，未进行迁移。","アカウント情報にリンクフォルダーが含まれるため移行できません。"));
  Directory.CreateDirectory(target);foreach(string file in Directory.GetFiles(source)){string name=Path.GetFileName(file);if((File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)throw new IOException("Linked profile file");if(name=="automation.json"||name=="DevToolsActivePort"||name.StartsWith("Singleton",StringComparison.OrdinalIgnoreCase)||name.Equals("lockfile",StringComparison.OrdinalIgnoreCase))continue;File.Copy(file,Path.Combine(target,name),false);}
  foreach(string dir in Directory.GetDirectories(source)){string name=Path.GetFileName(dir);if(new[]{"Cache","Code Cache","GPUCache","GPUPersistentCache","ShaderCache","GrShaderCache","Crashpad","BrowserMetrics"}.Contains(name,StringComparer.OrdinalIgnoreCase))continue;CopyFolder(dir,Path.Combine(target,name));}
 }
 public static int Import(string source,string target){
  source=Path.GetFullPath(source);target=Path.GetFullPath(target);if(Same(source,target))return 0;
  if(!Directory.Exists(source))throw new DirectoryNotFoundException(Text("所选文件夹中没有旧版账号网页资料。","選択したフォルダーに旧版のアカウント情報がありません。"));
  if(target.StartsWith(source.TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)||source.StartsWith(target.TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new IOException("Profile folders must be separate");
  var pending=Enumerable.Range(1,8).Where(i=>Directory.Exists(Path.Combine(source,"account-"+i,"profile"))&&!Directory.Exists(Path.Combine(target,"account-"+i))).ToArray();if(pending.Length==0)return 0;RequireStopped(source);Directory.CreateDirectory(target);int copied=0;
  foreach(int slot in pending){string account=Path.Combine(target,"account-"+slot),stage;do{stage=Path.Combine(target,"m-"+Guid.NewGuid().ToString("N").Substring(0,8));}while(Directory.Exists(stage));
   // The source remains intact. Only publish a complete profile, including Local State
   // encryption keys, cookies, local/session storage and account identity.
   CopyFolder(Path.Combine(source,"account-"+slot),stage);
   string prefs=Path.Combine(stage,"profile","Default","Preferences");if(File.Exists(prefs)){var saved=J.Obj(J.Json.DeserializeObject(File.ReadAllText(prefs)));var download=J.Get(saved,"download")==null?new System.Collections.Generic.Dictionary<string,object>():J.Obj(J.Get(saved,"download"));download["default_directory"]=Path.Combine(account,"downloads");saved["download"]=download;File.WriteAllText(prefs,J.Json.Serialize(saved),new UTF8Encoding(false));}
   Directory.Move(stage,account);copied++;
  }return copied;
 }
}
sealed partial class NativeForm {
 void MigrateOfficialProfiles(){using(var chooser=new System.Windows.Forms.FolderBrowserDialog{Description=ProfileStorage.Text("选择旧版程序所在文件夹（或其中的 official-web 文件夹）","旧版プログラムのフォルダー（または official-web）を選択"),ShowNewFolderButton=false}){if(chooser.ShowDialog(this)!=System.Windows.Forms.DialogResult.OK)return;string source=chooser.SelectedPath;if(Directory.Exists(Path.Combine(source,"official-web")))source=Path.Combine(source,"official-web");int count=ProfileStorage.Import(source,OfficialProfiles.Root);officialHint.Text=count>0?ProfileStorage.Text("已迁移 "+count+" 个账号网页。点击打开即可继续使用；原资料保留。","アカウントブラウザー "+count+" 件を移行しました。元の情報は保持されています。"):ProfileStorage.Text("没有可迁移的空账号位置。已保存的账号网页不会被覆盖。","移行可能な空きアカウント枠がありません。保存済み情報は上書きされません。");}}
}
}
