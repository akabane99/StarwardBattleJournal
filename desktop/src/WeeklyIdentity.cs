using System;using System.Collections.Generic;using System.Drawing;using System.IO;using System.Linq;using System.Text;using System.Text.RegularExpressions;
namespace XzyBattleStats {
 // Public weekly rankings and personal battle records use different character ID catalogs.
 // Resolve presentation by canonical name; retain the original weekly ID for analysis and storage.
 static class WeeklyIdentity {
  static Dictionary<string,string> names;static Image mithril;
  static string Key(string value){return Regex.Replace((value??"").Normalize(NormalizationForm.FormKC),@"[\s・·.（）()]","").ToUpperInvariant();}
  public static Role Role(string name){try{if(names==null)names=J.Json.Deserialize<Dictionary<string,string>>(File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"avatars","catalog.json")));var found=names.FirstOrDefault(p=>Key(p.Value)==Key(name));if(found.Key!=null)return new Role{Id=found.Key,Name=found.Value};}catch{}return new Role{Id="",Name=name};}
  public static Image Portrait(string name){var r=Role(name);var image=AvatarImages.Get(r);if(image!=null)return image;if(name=="米丝瑞尔"){try{if(mithril==null)using(var source=Image.FromFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"weekly","mithril.png")))mithril=new Bitmap(source);return mithril;}catch{}}return null;}
 }
}
