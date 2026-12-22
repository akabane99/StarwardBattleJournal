(function(){
 'use strict';
 const el=id=>document.getElementById(id);
 const check=el('checkUpdate'),download=el('downloadUpdate'),page=el('releasePage'),notes=el('releaseNotes');
 const messages={
  checking:['正在检查 GitHub 发布版本…','GitHub を確認中…'],
  newer:['发现新版本','新版あり'],same:['已是最新版本','最新版です'],
  older:['本机版本高于发布版','現在のバージョンの方が新しいです'],
  missing:['暂未找到安卓正式版安装包。','Android 版が見つかりません。'],
  limited:['GitHub 暂时限制访问，请稍后重试。','GitHub のアクセス制限です。後でもう一度お試しください。'],
  error:['检查失败，请检查网络后重试，或打开发布页。','接続を確認して再試行するか、公開ページを開いてください。'],
  open:['无法打开链接，请检查默认浏览器。','ブラウザーの設定を確認してください。']
 };
 const startup=el('startupUpdate'),notice=el('updateNotice');
 let result=null,openFailed=false,automatic=false;
 function render(){
  const ja=I18n.language()==='ja',state=result&&result.state;
  const version=window.Android&&Android.currentVersion?Android.currentVersion():'';
  el('installedVersion').textContent=(ja?'ソフトウェア更新　現在 v':'软件更新　当前 v')+(version||'—');
  check.textContent=ja?'更新を確認':'检查更新';
  check.disabled=state==='checking';
  el('startupLabel').textContent=ja?'起動時に更新を確認':'启动时自动检查更新';
  el('newVersion').textContent=state==='newer'?messages.newer[ja?1:0]+' v'+result.number:'';
  el('viewUpdate').textContent=ja?'詳細を見る':'查看更新';
  el('laterUpdate').textContent=ja?'後で':'稍后';
  download.textContent=ja?'APK をダウンロード':'下载 APK';
  download.hidden=state!=='newer';
  page.textContent=ja?'公開ページ':'发布页';
  el('releaseActions').hidden=!state||check.disabled;
  notes.hidden=!(result&&result.notes);
  notes.querySelector('summary').textContent=ja?'更新内容':'更新说明';
  notes.querySelector('div').textContent=result&&result.notes||'';
  const status=state?(messages[state]||messages.error)[ja?1:0]:'';
  const info=result&&result.number?['GitHub v'+result.number,result.date,(result.size/1048576).toFixed(2)+' MB'].filter(Boolean):[];
  el('releaseResult').textContent=[status,...info,openFailed?messages.open[ja?1:0]:''].filter(Boolean).join(' · ');
 }
 window.JournalUpdate={
  finish(data){
   const show=automatic&&startup.checked&&data.state==='newer';
   notice.hidden=!show||!el('data').hidden;
   result=automatic&&!startup.checked?null:data;
   automatic=false;
   openFailed=false;
   render();
  },
  openError(){openFailed=true;render();}
 };
 function query(auto){
  if(check.disabled)return;
  notes.open=false;
  notice.hidden=true;
  automatic=auto;
  result={state:'checking'};
  openFailed=false;
  render();
  try{Android.checkRelease();}catch(e){window.JournalUpdate.finish({state:'error'});}
 }
 check.onclick=()=>query(false);
 startup.onchange=()=>{
  if(!startup.checked)notice.hidden=true;
  Android.setStartupUpdate(startup.checked);
 };
 el('laterUpdate').onclick=()=>{notice.hidden=true;};
 const settings=document.querySelector('nav [data-tab="data"]');
 settings.addEventListener('click',()=>{notice.hidden=true;});
 el('viewUpdate').onclick=()=>settings.click();
 function open(download){
  try{Android.openRelease(download);}catch(e){window.JournalUpdate.openError();}
 }
 download.onclick=()=>{if(result&&result.state==='newer')open(true);};
 page.onclick=()=>open(false);
 document.addEventListener('languagechange',render);
 document.addEventListener('DOMContentLoaded',()=>{
  render();
  if(!window.Android||!Android.getStartupUpdate||!Android.checkRelease)return;
  startup.checked=Android.getStartupUpdate();
  if(startup.checked)query(true);
 },{once:true});
})();
