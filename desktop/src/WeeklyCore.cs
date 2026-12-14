using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
namespace WeeklyRank {
    public sealed class RoleRow {public string Id,Name,Cost;public double Win,On,Ban;}
    public sealed class Table {public string Mode,Band,FetchedAt;public List<RoleRow> Rows=new List<RoleRow>();}
    public sealed class Week {public int Id;public string Name;public List<string> Bands1=new List<string>(),Bands2=new List<string>();public Dictionary<string,string> Shares=new Dictionary<string,string>();public string SharesAt="";public List<Table> Tables=new List<Table>();public override string ToString(){return Name+(Tables.Count>0?"  ✓":"");}public List<string> Bands(string mode){return mode=="1v1"?Bands1:Bands2;}public DateTime Start(){DateTime d;var m=Regex.Match(Name,@"\d{4}/\d{2}/\d{2}");return DateTime.TryParseExact(m.Value,"yyyy/MM/dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out d)?d:DateTime.MinValue;}}
    public sealed class Database {public string Format="XZY-WeeklyRank";public int Version=1;public string GameCode="XZY";public List<Week> Weeks=new List<Week>();}
    static class Json {
        public static readonly JavaScriptSerializer Serializer=new JavaScriptSerializer{MaxJsonLength=64*1024*1024,RecursionLimit=100};
        public static T Copy<T>(T x){return Serializer.Deserialize<T>(Serializer.Serialize(x));}
        public static object Get(object obj,string key){var d=obj as Dictionary<string,object>;object value;return d!=null&&d.TryGetValue(key,out value)?value:null;}
        public static string Str(object obj,string key){return Convert.ToString(Get(obj,key),CultureInfo.InvariantCulture)??"";}
        public static List<object> List(object x){var a=x as object[];if(a==null)throw new Exception("官网列表格式发生变化。");return a.ToList();}
        public static double Num(object x){double n;if(!double.TryParse(Convert.ToString(x,CultureInfo.InvariantCulture),NumberStyles.Float,CultureInfo.InvariantCulture,out n)||double.IsNaN(n)||double.IsInfinity(n))throw new Exception("百分比字段无法识别。");return n;}
    }
    sealed class Range {
        public double Low,High;
        public static Range Parse(string text){var nums=Regex.Matches(text,@"\d+").Cast<Match>().Select(m=>double.Parse(m.Value,CultureInfo.InvariantCulture)).ToArray();if(nums.Length==2)return new Range{Low=nums[0],High=nums[1]};if(nums.Length==1){if(text.Contains("＜")||text.Contains("<"))return new Range{Low=0,High=nums[0]};if(text.Contains("≥")||text.Contains(">="))return new Range{Low=nums[0],High=double.PositiveInfinity};}throw new Exception("无法识别分段边界："+text);}
        public string Key(){return Low.ToString(CultureInfo.InvariantCulture)+":"+High.ToString(CultureInfo.InvariantCulture);}
        public static List<Range> Union(IEnumerable<string> bands){var rows=bands.Select(Parse).OrderBy(r=>r.Low).ToList();var result=new List<Range>();foreach(var r in rows){if(r.High<=r.Low)throw new Exception("分段范围无效。");if(result.Count>0){var last=result.Last();if(r.Low<last.High)throw new Exception("所选分段范围重叠，请取消重叠的分段，避免重复计算。");if(r.Low==last.High){last.High=r.High;continue;}}result.Add(new Range{Low=r.Low,High=r.High});}return result;}
    }
    static class Store {
        public static Database Load(string path){if(new FileInfo(path).Length>64*1024*1024)throw new Exception("文件超过 64 MB。");var d=Json.Serializer.Deserialize<Database>(File.ReadAllText(path));Validate(d);return d;}
        public static void Validate(Database d){
            if(d==null||d.Format!="XZY-WeeklyRank"||d.Version!=1||d.GameCode!="XZY"||d.Weeks==null||d.Weeks.Count>1000)throw new Exception("周榜缓存格式无效");
            var ids=new HashSet<int>();foreach(var w in d.Weeks){if(w==null||w.Id<=0||!ids.Add(w.Id)||string.IsNullOrWhiteSpace(w.Name)||w.Bands1==null||w.Bands2==null||w.Tables==null||w.Shares==null)throw new Exception("周榜数据或统计期缺失 / 重复。");foreach(var bands in new[]{w.Bands1,w.Bands2})if(bands.Distinct().Count()!=bands.Count)throw new Exception("分段重复。");var tables=new HashSet<string>();foreach(var t in w.Tables){if(t==null||(t.Mode!="1v1"&&t.Mode!="2v2")||!w.Bands(t.Mode).Contains(t.Band)||!tables.Add(t.Mode+"|"+t.Band)||t.Rows==null||t.Rows.Count>500)throw new Exception("分段榜单缺失或重复。");DateTime date;if(!DateTime.TryParse(t.FetchedAt,CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out date))throw new Exception("榜单采集时间无效。");var roles=new HashSet<string>();foreach(var r in t.Rows)if(r==null||string.IsNullOrWhiteSpace(r.Id)||!roles.Add(r.Id)||string.IsNullOrWhiteSpace(r.Name)||new[]{r.Win,r.On,r.Ban}.Any(n=>double.IsNaN(n)||double.IsInfinity(n)||n<0||n>100))throw new Exception("角色百分比数据无效或重复。");}}
        }
        static DateTime At(string s){DateTime t;return DateTime.TryParse(s,CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out t)?t.ToUniversalTime():DateTime.MinValue;}
        public static void Merge(Database target,Database source){Validate(target);Validate(source);if(target.GameCode!=source.GameCode)throw new Exception("不同区服不能合并。");foreach(var w in source.Weeks){var old=target.Weeks.FirstOrDefault(x=>x.Id==w.Id);if(old==null){target.Weeks.Add(Json.Copy(w));continue;}if(!old.Bands1.SequenceEqual(w.Bands1)||!old.Bands2.SequenceEqual(w.Bands2))throw new Exception("同一统计期的分段配置冲突，请保留原文件核对。");foreach(var t in w.Tables){var prior=old.Tables.FirstOrDefault(x=>x.Mode==t.Mode&&x.Band==t.Band);if(prior==null)old.Tables.Add(Json.Copy(t));else if(At(t.FetchedAt)>=At(prior.FetchedAt)){old.Tables.Remove(prior);old.Tables.Add(Json.Copy(t));}}if(w.Shares.Count>0&&(old.Shares.Count==0||At(w.SharesAt)>=At(old.SharesAt))){old.Shares=Json.Copy(w.Shares);old.SharesAt=w.SharesAt;}old.Name=w.Name;}target.Weeks=target.Weeks.OrderByDescending(w=>w.Start()).ThenByDescending(w=>w.Id).ToList();Validate(target);}
        public static void Save(string path,Database d){Validate(d);Directory.CreateDirectory(Path.GetDirectoryName(path));string temp=path+".tmp-"+Guid.NewGuid().ToString("N");try{File.WriteAllText(temp,Json.Serializer.Serialize(d),new UTF8Encoding(false));Load(temp);if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);}finally{if(File.Exists(temp))File.Delete(temp);}}
    }
    sealed class Metric {public string Id,Name;public double? Win,On;public double BanMin,BanMax;public override string ToString(){return Name;}}
    static class Analysis {
        public static Dictionary<string,double> Weights(Week week,string mode,IEnumerable<string> bands){
            if(mode!="2v2")throw new Exception("官网未提供 1v1 分段对局占比，请使用“等分段均值比较”。");
            var atoms=new[]{new Range{Low=0,High=3500},new Range{Low=3500,High=6000},new Range{Low=6000,High=8000},new Range{Low=8000,High=double.PositiveInfinity}};
            var values=new double[4];for(int i=0;i<4;i++){string value;if(!week.Shares.TryGetValue("rank"+(i+1),out value))throw new Exception("本周未取得完整的分段对局占比，请先下载或使用等分段比较。");values[i]=Json.Num(value);if(values[i]<0||values[i]>100)throw new Exception("分段对局占比无效。");}
            if(Math.Abs(values.Sum()-100)>1)throw new Exception("分段占比之和不接近 100%，不能用于加权合并。");
            var result=new Dictionary<string,double>();foreach(string band in bands){var r=Range.Parse(band);var inside=atoms.Select((a,i)=>new{a,i}).Where(x=>x.a.Low>=r.Low&&x.a.High<=r.High).ToList();if(inside.Count==0||inside.First().a.Low!=r.Low||inside.Last().a.High!=r.High)throw new Exception("官方占比边界无法匹配分段 "+band+"，请使用等分段比较。");result[band]=inside.Sum(x=>values[x.i]);}return result;
        }
        public static List<Metric> Calculate(Week week,string mode,List<string> selected,bool population){
            if(selected.Count==0)throw new Exception("请至少选择一个分数段。");Range.Union(selected);
            var tables=selected.Select(b=>week.Tables.FirstOrDefault(t=>t.Mode==mode&&t.Band==b)??throwMissing(b)).ToList();
            var weights=population&&selected.Count>1?Weights(week,mode,selected):selected.ToDictionary(x=>x,x=>1.0);
            return tables.SelectMany(t=>t.Rows.Select(r=>new{t,r})).GroupBy(x=>x.r.Id).Select(g=>{
                var rows=g.ToList();var first=rows.First().r;double total=rows.Sum(x=>weights[x.t.Band]);double appearance=rows.Sum(x=>weights[x.t.Band]*x.r.On);double? win=null,on=null;
                if(rows.Count==selected.Count&&total>0){on=appearance/total;if(population&&selected.Count>1){if(appearance>0)win=rows.Sum(x=>weights[x.t.Band]*x.r.On*x.r.Win)/appearance;}else win=rows.Average(x=>x.r.Win);}
                return new Metric{Id=first.Id,Name=first.Name,Win=win,On=on,BanMin=rows.Min(x=>x.r.Ban),BanMax=rows.Max(x=>x.r.Ban)};
            }).OrderByDescending(r=>r.Win??-1).ThenByDescending(r=>r.On??-1).ToList();
        }
        static Table throwMissing(string band){throw new Exception("未下载分段 "+band+"。请重新选择统计期或获取最新一周。");}
        public static List<string> MatchScope(Week historic,string mode,List<string> current){
            var wanted=Range.Union(current);var chosen=historic.Bands(mode).Where(b=>{var r=Range.Parse(b);return wanted.Any(w=>r.Low>=w.Low&&r.High<=w.High);}).ToList();var got=Range.Union(chosen);if(!wanted.Select(r=>r.Key()).SequenceEqual(got.Select(r=>r.Key())))throw new Exception("历史分段边界不同，无法还原所选范围。");return chosen;
        }

    }
}
