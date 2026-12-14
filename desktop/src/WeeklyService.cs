using System;using System.Collections.Generic;using System.IO;using System.Linq;using System.Net;using System.Text;
namespace WeeklyRank {
 static class WeeklyOfficial {
  public static object Fetch(string endpoint,Dictionary<string,string> query){
   if(!new[]{"hot-rank-list","hot-rank","rand_percent"}.Contains(endpoint))throw new Exception("周榜参数无效");
   var expected=endpoint=="hot-rank-list"?new string[0]:endpoint=="rand_percent"?new[]{"list_id"}:new[]{"list_id","tt_type","tt_score","order_field","order_method"};
   if(query.Count!=expected.Length||query.Keys.Except(expected).Any()||query.Values.Any(v=>v==null||v.Length>100))throw new Exception("周榜参数无效");
   if(query.ContainsKey("list_id")&&!System.Text.RegularExpressions.Regex.IsMatch(query["list_id"],@"^[1-9][0-9]{0,8}$"))throw new Exception("周榜参数无效");
   if(endpoint=="hot-rank"&&(!new[]{"1v1","2v2"}.Contains(query["tt_type"])||query["order_field"]!="win_rate"||query["order_method"]!="DESC"||!System.Text.RegularExpressions.Regex.IsMatch(query["tt_score"],@"^[0-9<>≥＜，, -]{1,60}$")))throw new Exception("周榜参数无效");
   string url="https://xzy.shengtiangames.com/mini-game/xzy/battle-record/"+endpoint+(query.Count==0?"":"?"+string.Join("&",query.Select(p=>p.Key+"="+Uri.EscapeDataString(p.Value))));
   ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;var r=(HttpWebRequest)WebRequest.Create(url);r.AllowAutoRedirect=false;r.Timeout=r.ReadWriteTimeout=25000;r.Headers["lang"]="zh-cn";r.Headers["game-code"]="XZY";
   using(var response=(HttpWebResponse)r.GetResponse())using(var input=response.GetResponseStream())using(var output=new MemoryStream()){if(response.StatusCode!=HttpStatusCode.OK)throw new Exception("HTTP "+(int)response.StatusCode);byte[] b=new byte[8192];int n;while((n=input.Read(b,0,b.Length))>0){if(output.Length+n>8*1024*1024)throw new Exception("榜单数据过大");output.Write(b,0,n);}var raw=Json.Serializer.DeserializeObject(Encoding.UTF8.GetString(output.ToArray()));if(Json.Str(raw,"code")!="0")throw new Exception(Json.Str(raw,"msg"));return Json.Get(raw,"data");}
  }
  public static Database Catalog(object raw){var d=new Database();foreach(var x in Json.List(raw)){var bs=Json.Get(x,"tt_scores");d.Weeks.Add(new Week{Id=int.Parse(Json.Str(x,"id")),Name=Json.Str(x,"name"),Bands1=Json.List(Json.Get(bs,"1V1")).Select(Convert.ToString).ToList(),Bands2=Json.List(Json.Get(bs,"2V2")).Select(Convert.ToString).ToList()});}if(d.Weeks.Count==0)throw new Exception("官网未返回统计期");Store.Validate(d);return d;}
  public static Table Table(object raw,Week week,string mode,string band){var t=new Table{Mode=mode,Band=band,FetchedAt=DateTime.UtcNow.ToString("o")};foreach(var x in Json.List(raw)){if(Json.Str(x,"tt_type").ToLowerInvariant()!=mode||Json.Str(x,"tt_score")!=band)throw new Exception("官网返回的分段不匹配");var r=Json.Get(x,"role");t.Rows.Add(new RoleRow{Id=Json.Str(x,"role_code"),Name=Json.Str(r,"name"),Cost=Json.Str(r,"cost"),Win=Json.Num(Json.Get(x,"win_rate")),On=Json.Num(Json.Get(x,"on_rate")),Ban=Json.Num(Json.Get(x,"ban_rate"))});}if(t.Rows.Count==0)throw new Exception("官网未返回榜单，保留已有缓存");var w=Json.Copy(week);w.Tables.Clear();w.Tables.Add(t);Store.Validate(new Database{Weeks=new List<Week>{w}});return t;}
 }
}
