using System;
using System.Net;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Drawing;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyVersion("1.54.0.0")]
namespace XzyBattleStats {
 sealed class JournalRelease {
  public const string Page="https://github.com/akabane99/StarwardBattleJournal/releases";
  const string Api="https://api.github.com/repos/akabane99/StarwardBattleJournal/releases?per_page=30";
  public static readonly Version Installed=typeof(JournalRelease).Assembly.GetName().Version;
  public static string Current {get{return Installed.ToString(3);}}
  public string Number,Url,Date,Notes;
  public long Size;
  public Version Version;
  public bool Available {get{return Version>Installed;}}
  public sealed class Entry {
   public bool draft {get;set;}
   public bool prerelease {get;set;}
   public string tag_name {get;set;}
   public string published_at {get;set;}
   public string body {get;set;}
   public Asset[] assets {get;set;}
  }
  public sealed class Asset {
   public string name {get;set;}
   public string state {get;set;}
   public string browser_download_url {get;set;}
   public long size {get;set;}
  }
  internal static JournalRelease Select(string json){
   var rows=new JavaScriptSerializer{MaxJsonLength=4194304}.Deserialize<Entry[]>(json);
   if(rows==null)throw new InvalidDataException();
   JournalRelease best=null;
   foreach(var r in rows){
    if(r==null||r.draft||r.prerelease||r.assets==null||
       !Regex.IsMatch(r.tag_name??"",@"\A[A-Za-z0-9][A-Za-z0-9._-]{0,99}\z"))continue;
    foreach(var a in r.assets){
     if(a==null||a.state!="uploaded"||a.size<=0)continue;
     var m=Regex.Match(a.name??"",@"\AStarwardBattleJournal-Windows-v([0-9]{1,5}\.[0-9]{1,5}(?:\.[0-9]{1,5})?)(?:-[0-9]{8})?\.zip\z");
     if(!m.Success)continue;
     string link=Page+"/download/"+r.tag_name+"/"+a.name;
     if(a.browser_download_url!=link)continue;
     string number=m.Groups[1].Value;
     var v=new Version(number+(number.Split('.').Length==2?".0.0":".0"));
     if(best!=null&&best.Version>=v)continue;
     string date=Regex.Match(r.published_at??"",@"^[0-9]{4}-[0-9]{2}-[0-9]{2}").Value;
     best=new JournalRelease{Version=v,Number=number,Size=a.size,Url=link,Notes=(r.body??"").Trim(),Date=date};
    }
   }
   return best;
  }
  internal static JournalRelease Fetch(){
   ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
   var req=(HttpWebRequest)WebRequest.Create(Api);
   req.UserAgent="StarwardBattleJournal/"+Current;
   req.Accept="application/vnd.github+json";
   req.Timeout=req.ReadWriteTimeout=15000;
   req.AllowAutoRedirect=false;
   req.AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate;
   using(var resp=(HttpWebResponse)req.GetResponse())
   using(var stream=resp.GetResponseStream())
   using(var data=new MemoryStream()){
    if(resp.StatusCode!=HttpStatusCode.OK)throw new InvalidDataException();
    byte[] bytes=new byte[16384];int n;
    while((n=stream.Read(bytes,0,bytes.Length))>0){
     if(data.Length+n>4194304)throw new InvalidDataException();
     data.Write(bytes,0,n);
    }
    return Select(Encoding.UTF8.GetString(data.ToArray()));
   }
  }
 }

 sealed partial class NativeForm {
  // Only the first interactive window gets a startup source. Previews and language restarts stay offline.
  internal Func<JournalRelease> StartupUpdateSource;
  readonly CheckBox startupUpdate=new CheckBox{Name="startupUpdate",Checked=true,AutoSize=true};
  readonly FlowLayoutPanel updateNotice=new FlowLayoutPanel{Name="updateNotice",Dock=DockStyle.Top,
   AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Visible=false,Padding=new Padding(6,2,6,2)};
  void AddUpdateSettings(FlowLayoutPanel settings){
   bool ja=L10n.Language=="ja";
   var row=new FlowLayoutPanel{Name="updateRow",AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Margin=Padding.Empty};
   var title=FilterLabel((ja?"ソフトウェア更新    現在 v":"软件更新    当前 v")+JournalRelease.Current);
   title.Padding=new Padding(0,10,10,0);
   var status=new OutlineLabel{Name="updateResult",AutoSize=false,Width=540,Height=44,Visible=false,Padding=new Padding(0,2,0,4)};
   var actions=new FlowLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Visible=false,Margin=new Padding(0,0,0,8)};
   JournalRelease latest=null;
   startupUpdate.Text=ja?"起動時に更新を確認":"启动时自动检查更新";
   startupUpdate.CheckedChanged+=delegate{
    if(!startupUpdate.Checked)updateNotice.Visible=false;
    if(settingsReady)SaveSettings();
   };
   var message=FilterLabel("");
   message.Name="newVersion";
   message.Padding=new Padding(0,10,10,0);
   var view=Action(ja?"詳細を見る":"查看更新",()=>{
    updateNotice.Visible=false;
    modernTabs.SelectedTab=(TabPage)settings.Parent;
    settings.AutoScrollPosition=Point.Empty;
   });
   view.Name="viewUpdate";
   var later=Action(ja?"後で":"稍后",()=>updateNotice.Visible=false);
   later.Name="laterUpdate";
   updateNotice.Controls.AddRange(new Control[]{message,view,later});
   var download=Action(ja?"ZIP をダウンロード":"下载 Windows ZIP",()=>{
    if(latest!=null&&latest.Available)Process.Start(new ProcessStartInfo(latest.Url){UseShellExecute=true});
   });
   download.Name="updateDownload";
   var page=Action(ja?"公開ページ":"发布页",()=>Process.Start(new ProcessStartInfo(JournalRelease.Page){UseShellExecute=true}));
   var notes=Action(ja?"更新内容":"更新说明",()=>{
    if(latest==null)return;
    using(var dialog=new Form{Text=(ja?"更新内容":"更新说明")+" · v"+latest.Number,StartPosition=FormStartPosition.CenterParent,
      ClientSize=new Size(600,420),Font=Font,MinimizeBox=false,ShowInTaskbar=false}){
     dialog.Controls.Add(new TextBox{Multiline=true,ReadOnly=true,Dock=DockStyle.Fill,ScrollBars=ScrollBars.Vertical,
      Text=latest.Notes.Replace("\r\n","\n").Replace("\n","\r\n")});
     dialog.ShowDialog(this);
    }
   });
   actions.Controls.AddRange(new Control[]{download,notes,page});
   var check=new OutlineButton{Name="checkUpdate",Text=ja?"更新を確認":"检查更新",AutoSize=true,FlatStyle=FlatStyle.Flat,Padding=new Padding(10,4,10,4)};
   Action<bool> query=async automatic=>{
    if(!check.Enabled)return;
    check.Enabled=false;actions.Visible=false;updateNotice.Visible=false;
    status.Text=ja?"GitHub を確認中…":"正在检查 GitHub 发布版本…";
    status.Visible=true;latest=null;
    string error=ja?"確認できません。接続を確認して再試行してください。":"检查失败，请检查网络后重试，或打开发布页。";
    try{
     latest=await Task.Run(automatic?StartupUpdateSource:JournalRelease.Fetch);
     error=ja?"Windows 版が見つかりません。":"暂未找到 Windows 正式版安装包。";
    }catch(WebException ex){
     using(var http=ex.Response as HttpWebResponse){
      if(http!=null&&((int)http.StatusCode==403||(int)http.StatusCode==429))
       error=ja?"GitHub のアクセス制限です。後でもう一度お試しください。":"GitHub 暂时限制访问，请稍后重试。";
     }
    }catch(Exception){ /* Network or invalid response. Leave the release page accessible. */ }
    if(IsDisposed||check.IsDisposed)return;
    check.Enabled=true;
    if(automatic&&!startupUpdate.Checked){status.Visible=false;latest=null;return;}
    download.Visible=latest!=null&&latest.Available;
    notes.Visible=latest!=null&&latest.Notes.Length>0;
    if(latest==null)status.Text=error;
    else{
     string state=latest.Available?(ja?"新版あり":"发现新版本"):latest.Version==JournalRelease.Installed?
      (ja?"最新版です":"已是最新版本"):(ja?"現在のバージョンの方が新しいです":"本机版本高于发布版");
     status.Text=state+"   ·   GitHub v"+latest.Number+(latest.Date==""?"":"   ·   "+latest.Date)+"   ·   "+(latest.Size/1048576.0).ToString("0.##")+" MB";
    }
    actions.Visible=true;
    if(automatic&&latest!=null&&latest.Available&&modernTabs.SelectedTab!=settings.Parent){
     message.Text=(ja?"新版あり":"发现新版本")+" v"+latest.Number;
     updateNotice.Visible=true;
    }
   };
   check.Click+=delegate{query(false);};
   settings.VisibleChanged+=delegate{if(settings.Visible)updateNotice.Visible=false;};
   Shown+=delegate{
    if(!preview&&startupUpdate.Checked&&StartupUpdateSource!=null)query(true);
   };
   row.Controls.AddRange(new Control[]{title,check});
   settings.Controls.AddRange(new Control[]{row,startupUpdate,status,actions});
   System.Action fit=delegate{
    int w=Math.Max(220,settings.ClientSize.Width-52);
    row.MaximumSize=actions.MaximumSize=new Size(w,0);status.Width=w;
   };
   status.FontChanged+=delegate{status.Height=status.Font.Height*2+10;};settings.ClientSizeChanged+=delegate{fit();};fit();
  }
 }
}
