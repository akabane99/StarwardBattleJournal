using System;using System.Collections.Generic;using System.IO;using System.Linq;using System.Text;
namespace XzyBattleStats {
static class BookmarkChecks {
 static void Check(bool ok,string label){if(!ok)throw new Exception(label);}
 static void Main(string[] args){try{
  if(args[0]=="--migrate"){Console.WriteLine(ProfileStorage.Import(args[1],args[2]));return;}
  string helper=File.ReadAllText(args[0]),scratch=Path.GetDirectoryName(args[1]);Directory.CreateDirectory(scratch);
  var urls=new Dictionary<string,string>();
  foreach(string language in new[]{"zh","ja"}){
   L10n.Language=language;string url=OfficialProfiles.BookmarkUrl(helper);urls[language]=url;
   Check(!url.Any(c=>c=='\r'||c=='\n'||c=='\t'||c==' '),"URL must have no literal whitespace");
   Check(Uri.UnescapeDataString(url.Substring(11))=="void(async()=>{window.__xzyUiLanguage="+J.Json.Serialize(language)+";"+helper.Replace("v1.7","v1.9")+"})();","Unicode, comments and percent signs round trip exactly");
   string root=Path.Combine(scratch,language);OfficialProfiles.Prepare(root,1,helper);
   string profile=Path.Combine(OfficialProfiles.Slot(root,1),"profile","Default"),file=Path.Combine(profile,"Bookmarks"),prefs=Path.Combine(profile,"Preferences");
   string preferences=File.ReadAllText(prefs);var saved=J.Obj(J.Json.DeserializeObject(File.ReadAllText(file)));var roots=J.Obj(J.Get(saved,"roots"));
   var bar=J.Obj(J.Get(roots,"bookmark_bar"));var children=J.List(J.Get(bar,"children")).ToArray();var export=J.Obj(children[1]);
   Check(J.Str(export,"url")==url&&J.Str(export,"name").EndsWith("v1.9"),"fresh bookmark format and version");
   string official=J.Json.Serialize(children[0]),guid=J.Str(export,"guid");
   export["url"]="javascript:void(async()=>{"+helper+"})();";export["id"]="99";export["name"]="custom export";
   bar["children"]=new[]{children[0]};var other=J.Obj(J.Get(roots,"other"));
   var unrelated=new{id="101",type="url",name="unrelated",url="javascript:alert('hello')"};
   other["children"]=new object[]{new{id="100",type="folder",name="moved",children=new object[]{export}},unrelated};
   File.WriteAllText(file,J.Json.Serialize(saved),new UTF8Encoding(false));OfficialProfiles.Prepare(root,1,helper);
   saved=J.Obj(J.Json.DeserializeObject(File.ReadAllText(file)));roots=J.Obj(J.Get(saved,"roots"));
   Check(J.Json.Serialize(J.List(J.Get(J.Get(roots,"bookmark_bar"),"children")).First())==official,"official bookmark preserved");
   var items=J.List(J.Get(J.Get(roots,"other"),"children")).ToArray();var updated=J.Obj(J.List(J.Get(items[0],"children")).First());
   Check(J.Str(updated,"url")==url&&J.Str(updated,"id")=="99"&&J.Str(updated,"guid")==guid,"moved legacy bookmark updated without losing identity");
   Check(J.Str(items[1],"url")=="javascript:alert('hello')"&&File.ReadAllText(prefs)==preferences,"unrelated bookmark and preferences preserved");
   string once=File.ReadAllText(file);OfficialProfiles.Prepare(root,1,helper);Check(File.ReadAllText(file)==once,"upgrade idempotent");
  }
  string legacy=Path.Combine(scratch,"legacy"),stable=Path.Combine(scratch,"stable"),account=Path.Combine(legacy,"account-1"),profileFolder=Path.Combine(account,"profile","Default");Directory.CreateDirectory(profileFolder);
  File.WriteAllText(Path.Combine(account,"profile","Local State"),"synthetic encryption metadata");File.WriteAllText(Path.Combine(profileFolder,"Cookies"),"synthetic cookie fixture");File.WriteAllText(Path.Combine(account,"identity.json"),"{}");File.WriteAllText(Path.Combine(account,"automation.json"),"{}");
  File.WriteAllText(Path.Combine(profileFolder,"Preferences"),"{\"download\":{\"default_directory\":\"old\"},\"unrelated\":true}");Directory.CreateDirectory(Path.Combine(profileFolder,"Cache"));File.WriteAllText(Path.Combine(profileFolder,"Cache","discardable"),"cache");
  Check(ProfileStorage.Import(legacy,stable)==1,"profile migration count");string migrated=Path.Combine(stable,"account-1");
  Check(File.ReadAllText(Path.Combine(migrated,"profile","Local State"))=="synthetic encryption metadata"&&File.ReadAllText(Path.Combine(migrated,"profile","Default","Cookies"))=="synthetic cookie fixture","whole authentication profile preserved");
  Check(File.Exists(Path.Combine(migrated,"identity.json"))&&!File.Exists(Path.Combine(migrated,"automation.json"))&&!Directory.Exists(Path.Combine(migrated,"profile","Default","Cache")),"identity preserved, stale process and cache excluded");
  Check(J.Str(J.Get(J.Json.DeserializeObject(File.ReadAllText(Path.Combine(migrated,"profile","Default","Preferences"))),"download"),"default_directory")==Path.Combine(migrated,"downloads"),"download directory retargeted");
  Check(ProfileStorage.Import(legacy,stable)==0&&File.Exists(Path.Combine(profileFolder,"Cookies")),"repeated migration does not overwrite or remove source");
  Check(ProfileStorage.Root.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData))&&!ProfileStorage.Root.Contains(AppDomain.CurrentDomain.BaseDirectory),"login storage independent of version folder");
  File.WriteAllText(args[1],J.Json.Serialize(urls),new UTF8Encoding(false));Console.WriteLine("PASS bookmark encoding, Chinese/Japanese, recursive upgrade, profile migration, stable storage and source preservation.");
 }catch(Exception e){Console.Error.WriteLine(e);Environment.ExitCode=1;}}
}}
