package cn.local.starward;
import android.app.*;
import android.os.Bundle;
import android.content.Intent;
import android.net.Uri;
import android.webkit.*;
import android.graphics.Color;
import android.util.AtomicFile;
import android.util.JsonReader;
import android.util.JsonToken;
import org.json.*;
import java.io.*;
import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
import java.util.*;
import java.util.concurrent.*;

public class BattleActivity extends Activity {
    @Override protected void onResume(){super.onResume();ScreenInsets.refresh(this);callback("window.BackgroundSync&&window.BackgroundSync.poll()");callback("window.OperationProgress&&window.OperationProgress.pollExport()");callback("window.collectOfficialInbox&&window.collectOfficialInbox()");consumeRefreshResult();}
    @Override protected void onNewIntent(Intent intent){super.onNewIntent(intent);setIntent(intent);consumeRefreshResult();}
    private void consumeRefreshResult(){String text=getIntent().getStringExtra("battle-refresh-result");if(text!=null){getIntent().removeExtra("battle-refresh-result");try{JSONObject result=new JSONObject(text);callback("window.finishBattleRefresh&&window.finishBattleRefresh("+result.toString()+")");}catch(JSONException e){status(L10n.t("刷新状态无法读取；已取得结果会在返回时自动导入。"));}}}
    private WebView web;private volatile byte[] exportBytes;private volatile boolean exportBusy;private volatile String exportProgressJson="";private boolean pageReady=false;private final List<String> pendingUi=new ArrayList<>();private final ExecutorService executor=Executors.newSingleThreadExecutor();
    private static final class ImportItem {final String text,fingerprint;ImportItem(String text,String fingerprint){this.text=text;this.fingerprint=fingerprint;}}
    private final Map<String,List<ImportItem>> pendingImports=new ConcurrentHashMap<>();
    private final ExecutorService rankExecutor=Executors.newFixedThreadPool(2);
    private static final int IMPORT=101,EXPORT=102,OFFICIAL=103,BACKGROUND=104,BACKGROUND_CROP=105,MAX=64*1024*1024;
    @Override public void onConfigurationChanged(android.content.res.Configuration config){super.onConfigurationChanged(config);ScreenInsets.refresh(this);}
    @Override public void onCreate(Bundle state){super.onCreate(state);getWindow().setStatusBarColor(Color.rgb(32,55,78));getWindow().setNavigationBarColor(Color.rgb(240,245,239));web=new WebView(this);web.setBackgroundColor(Color.rgb(240,245,239));WebSettings settings=web.getSettings();settings.setJavaScriptEnabled(true);settings.setTextZoom(100);settings.setMinimumFontSize(1);settings.setMinimumLogicalFontSize(1);settings.setDomStorageEnabled(false);settings.setAllowFileAccess(false);settings.setAllowContentAccess(false);settings.setAllowFileAccessFromFileURLs(false);settings.setAllowUniversalAccessFromFileURLs(false);settings.setMixedContentMode(WebSettings.MIXED_CONTENT_NEVER_ALLOW);web.setWebViewClient(new WebViewClient(){@Override public void onPageFinished(WebView view,String url){pageReady=true;for(String script:pendingUi)web.evaluateJavascript(script,null);pendingUi.clear();}@Override public boolean shouldOverrideUrlLoading(WebView view,WebResourceRequest request){return true;}@Override public WebResourceResponse shouldInterceptRequest(WebView view,WebResourceRequest request){if(CustomBackground.URL.equals(request.getUrl().buildUpon().clearQuery().fragment(null).build().toString()))return CustomBackground.response(BattleActivity.this);if(request.getUrl().toString().startsWith("file:///android_asset/")||request.getUrl().toString().startsWith("data:image/")||request.getUrl().toString().startsWith("https://sres.shengtiangames.com/uploads/"))return null;return new WebResourceResponse("text/plain","UTF-8",new ByteArrayInputStream(new byte[0]));}});web.addJavascriptInterface(new Bridge(),"Android");ScreenInsets.setContent(this,web);web.loadUrl("file:///android_asset/index.html");if(android.os.Build.VERSION.SDK_INT>=33)getOnBackInvokedDispatcher().registerOnBackInvokedCallback(android.window.OnBackInvokedDispatcher.PRIORITY_DEFAULT,()->goBack());}
    private String read(InputStream input)throws IOException{if(input==null)throw new IOException(L10n.t("无法读取文件"));try(InputStream in=input;ByteArrayOutputStream out=new ByteArrayOutputStream()){byte[] bytes=new byte[8192];int n;while((n=in.read(bytes))!=-1){if(out.size()+n>MAX)throw new IOException(L10n.t("文件超过 64 MB"));out.write(bytes,0,n);}return new String(out.toByteArray(),StandardCharsets.UTF_8);}}
    private void write(AtomicFile file,String text)throws IOException{writeBytes(file,text.getBytes(StandardCharsets.UTF_8));}
    private void writeBytes(AtomicFile file,byte[] bytes)throws IOException{synchronized(OfficialKnownIndex.LOCK){FileOutputStream out=null;try{out=file.startWrite();out.write(bytes);file.finishWrite(out);}catch(Exception e){if(out!=null)file.failWrite(out);throw new IOException(e);}}}
    private void copyBackup(AtomicFile source,AtomicFile target)throws IOException{FileOutputStream out=null;try(InputStream in=source.openRead()){out=target.startWrite();byte[] buffer=new byte[8192];int n,total=0;while((n=in.read(buffer))!=-1){total+=n;if(total>MAX)throw new IOException(L10n.t("文件超过 64 MB"));out.write(buffer,0,n);}target.finishWrite(out);}catch(Exception e){if(out!=null)target.failWrite(out);throw new IOException(e);}}
    private void validateDatabase(String text)throws IOException{String format=null;int version=-1,count=-1;try(JsonReader reader=new JsonReader(new StringReader(text))){reader.beginObject();while(reader.hasNext()){String name=reader.nextName();if("Format".equals(name))format=reader.nextString();else if("Version".equals(name))version=reader.nextInt();else if("Snapshots".equals(name)){count=0;reader.beginArray();while(reader.hasNext()){if(++count>500)throw new IOException(L10n.t("数据库格式无效"));reader.skipValue();}reader.endArray();}else reader.skipValue();}reader.endObject();if(reader.peek()!=JsonToken.END_DOCUMENT||!"XZY-BattleArchive".equals(format)||version!=1||count<0)throw new IOException(L10n.t("数据库格式无效"));}}
    private AtomicFile dbFile(){return new AtomicFile(new File(getFilesDir(),"battles.json"));}
    private AtomicFile backupFile(){return new AtomicFile(new File(getFilesDir(),"before-import.json"));}
    private void callback(String script){runOnUiThread(()->{if(web!=null){if(pageReady)web.evaluateJavascript(script,null);else pendingUi.add(script);}});}
    private void fileProgress(String message,int percent,boolean busy){try{exportProgressJson=new JSONObject().put("Message",L10n.t(message)).put("Percent",percent<0?JSONObject.NULL:Integer.valueOf(percent)).put("Busy",busy).put("UpdatedAt",System.currentTimeMillis()).toString();callback("window.exportProgress&&window.exportProgress("+exportProgressJson+")");}catch(JSONException ignored){}}
    private void launchBackgroundCrop(Uri selected,boolean edit){try{double aspect=web!=null&&web.getHeight()>0?web.getWidth()/(double)web.getHeight():.5;Intent intent=new Intent(this,BackgroundCropActivity.class).putExtra("aspect",aspect).putExtra("edit",edit).putExtra("restore",edit&&CustomBackground.hasOriginal(this));if(!edit)intent.setData(selected).addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);callback("window.customBackgroundProcessing&&window.customBackgroundProcessing()");startActivityForResult(intent,BACKGROUND_CROP);}catch(Exception e){backgroundResult(false,"背景导入失败，原背景保留："+e.getMessage());}}
    private void backgroundResult(boolean success,String message){callback("window.customBackgroundImported&&window.customBackgroundImported("+success+","+JSONObject.quote(message)+")");}
    private void status(String text){callback("window.nativeStatus("+JSONObject.quote(text)+")");}
    private final BattlePictures battlePictures = new BattlePictures(this, executor, (message, code) ->
            callback("window.finishBattlePicture(" + JSONObject.quote(message) + "," + JSONObject.quote(code) + ")"));
    @Override public void onRequestPermissionsResult(int request, String[] permissions, int[] results) {
        super.onRequestPermissionsResult(request, permissions, results);
        if (request == BattlePictures.WRITE_PERMISSION)
            battlePictures.permissionResult(results.length > 0 && results[0] == android.content.pm.PackageManager.PERMISSION_GRANTED);
    }
    private String installedVersion() {
        try { return getPackageManager().getPackageInfo(getPackageName(),0).versionName; }
        catch (Exception e) { return ""; }
    }
    private final java.util.concurrent.atomic.AtomicBoolean checkingRelease = new java.util.concurrent.atomic.AtomicBoolean();
    private JournalUpdate update;
    private class Bridge {
        @JavascriptInterface public String currentVersion() { return installedVersion(); }
        @JavascriptInterface public boolean getStartupUpdate() { return getSharedPreferences("display",MODE_PRIVATE).getBoolean("startup-update",true); }
        @JavascriptInterface public void setStartupUpdate(boolean value) { getSharedPreferences("display",MODE_PRIVATE).edit().putBoolean("startup-update",value).apply(); }
        @JavascriptInterface public void checkRelease() {
            if (!checkingRelease.compareAndSet(false,true)) return;
            if (update == null) update = new JournalUpdate(installedVersion());
            rankExecutor.execute(()->{
                String result = update.check();
                checkingRelease.set(false);
                callback("window.JournalUpdate.finish(JSON.parse("+JSONObject.quote(result)+"))");
            });
        }
        @JavascriptInterface public void openRelease(boolean download) {
            String url = download ? (update == null ? null : update.downloadUrl()) : JournalUpdate.PAGE;
            runOnUiThread(()->{
                try {
                    if (url == null) throw new IllegalStateException();
                    startActivity(new Intent(Intent.ACTION_VIEW,Uri.parse(url)).addCategory(Intent.CATEGORY_BROWSABLE));
                } catch (Exception e) { callback("window.JournalUpdate.openError()"); }
            });
        }
        @JavascriptInterface public void captureBattlePictureTile(int id, int offset, int total, int x, int y,
                int width, int height, int viewportWidth, int viewportHeight) {
            runOnUiThread(() -> {
                if (web != null) battlePictures.capture(web, id, offset, total, x, y, width, height, viewportWidth, viewportHeight,
                        error -> callback("window.receiveBattlePictureTile(" + id + "," + offset + "," + JSONObject.quote(error) + ")"));
            });
        }
        @JavascriptInterface public void cancelBattlePicture(int id) {
            runOnUiThread(() -> battlePictures.cancel(id));
        }
        @JavascriptInterface public void exportBattlePicture(String action, int id) {
            runOnUiThread(() -> battlePictures.start(action, id));
        }
        @JavascriptInterface public String getRefreshMethod(){return getSharedPreferences("display",MODE_PRIVATE).getString("refresh-method","latest");}
        @JavascriptInterface public void setRefreshMethod(String value){getSharedPreferences("display",MODE_PRIVATE).edit().putString("refresh-method","full".equals(value)?"full":"latest").commit();}
        @JavascriptInterface public String backgroundStatus(){return OfficialSyncService.status(BattleActivity.this);}
        @JavascriptInterface public String backgroundResults(){OfficialSyncService.recover(BattleActivity.this);return OfficialSyncService.results(BattleActivity.this);}
        @JavascriptInterface public void ackBackgroundResult(String id){OfficialSyncService.ack(BattleActivity.this,id);}
        @JavascriptInterface public void stopBackground(String id){OfficialSyncService.cancel(BattleActivity.this,id);}
        @JavascriptInterface public boolean backgroundRunning(){return OfficialSyncService.running();}

        @JavascriptInterface public String readWeeklyCache(){return LeaderboardService.readWeekly(BattleActivity.this);}
        @JavascriptInterface public String saveWeeklyCache(String text){return LeaderboardService.saveWeekly(BattleActivity.this,text);}
        @JavascriptInterface public String readRankCache(){return LeaderboardService.readCache(BattleActivity.this);}
        @JavascriptInterface public String saveRankCache(String text){return LeaderboardService.saveCache(BattleActivity.this,text);}
        @JavascriptInterface public void requestRank(final String id,final String endpoint,final String query){rankExecutor.execute(()->{String text="",error="";try{if(id==null||id.length()>80||query==null||query.length()>300)throw new IOException(L10n.t("排行榜请求无效"));text=LeaderboardService.fetch(endpoint,query);}catch(Exception e){error=L10n.t("官网读取失败：")+e.getMessage();}callback("window.resolveRankRequest("+JSONObject.quote(id)+","+JSONObject.quote(text)+","+JSONObject.quote(error)+")");});}

        @JavascriptInterface public String getBackgroundImage(){return getPreferences(MODE_PRIVATE).getString("backgroundImage","babel");}
        @JavascriptInterface public void setBackgroundImage(String value){if(!Arrays.asList("none","babel","nova","aods","united-cities","caesari","eden","dongzhou","izumo","war-machine","custom").contains(value))return;getPreferences(MODE_PRIVATE).edit().putString("backgroundImage",value).apply();}
        @JavascriptInterface public String getCustomBackgroundUrl(){return CustomBackground.url(BattleActivity.this);}
        @JavascriptInterface public void chooseCustomBackground(){runOnUiThread(()->{try{Intent intent=new Intent(Intent.ACTION_OPEN_DOCUMENT);intent.addCategory(Intent.CATEGORY_OPENABLE);intent.setType("image/*");startActivityForResult(intent,BACKGROUND);}catch(Exception e){backgroundResult(false,"打开图片选择器失败："+e.getMessage());}});}
        @JavascriptInterface public void editCustomBackground(){runOnUiThread(()->launchBackgroundCrop(null,true));}
        @JavascriptInterface public int getThemeTransparency(String theme){return getPreferences(MODE_PRIVATE).getInt("dark".equals(theme)?"darkTransparency":"lightTransparency",30);}
        @JavascriptInterface public void setThemeTransparency(String theme,int value){if(!Arrays.asList("light","dark").contains(theme)||value<0||value>100)return;getPreferences(MODE_PRIVATE).edit().putInt("dark".equals(theme)?"darkTransparency":"lightTransparency",value).apply();}
        @JavascriptInterface public String getColorTheme(){return getPreferences(MODE_PRIVATE).getString("colorTheme","light");}
        @JavascriptInterface public void setColorTheme(String value){if(!Arrays.asList("light","dark").contains(value))return;getPreferences(MODE_PRIVATE).edit().putString("colorTheme",value).apply();runOnUiThread(()->{boolean dark="dark".equals(value);getWindow().setStatusBarColor(dark?Color.rgb(18,32,44):Color.rgb(32,55,78));getWindow().setNavigationBarColor(dark?Color.rgb(15,27,36):Color.rgb(240,245,239));if(web!=null)web.setBackgroundColor(dark?Color.rgb(15,27,36):Color.rgb(240,245,239));});}

        @JavascriptInterface public String getLanguage(){return L10n.get();}
        @JavascriptInterface public void setLanguage(String value){L10n.set(BattleActivity.this,value);}
        @JavascriptInterface public String getFontScale(){return getPreferences(MODE_PRIVATE).getString("fontScale","1");}
        @JavascriptInterface public void setFontScale(String value){if(Arrays.asList("0.5","0.6","0.75","0.9","1","1.25","1.5").contains(value))getPreferences(MODE_PRIVATE).edit().putString("fontScale",value).apply();}

        @JavascriptInterface public synchronized String readDatabase(){try{AtomicFile file=dbFile();if(file.getBaseFile().exists()||new File(file.getBaseFile()+".bak").exists())return read(file.openRead());return "{\"Format\":\"XZY-BattleArchive\",\"Version\":1,\"Snapshots\":[]}";}catch(Exception e){return L10n.t("{\"Error\":\"缓存无法读取，请恢复备份\"}");}}
        @JavascriptInterface public synchronized String saveDatabase(String text){try{byte[] bytes=text.getBytes(StandardCharsets.UTF_8);if(bytes.length>MAX)throw new IOException(L10n.t("本机数据库超过 64 MB，请先导出备份"));validateDatabase(text);AtomicFile file=dbFile();if(file.getBaseFile().exists())copyBackup(file,backupFile());writeBytes(file,bytes);return "";}catch(Exception e){return L10n.t("保存失败：")+e.getMessage();}}
        @JavascriptInterface public String readImportWorker(){try{return read(getAssets().open("core.js"))+"\n"+read(getAssets().open("import-worker.js"));}catch(Exception e){throw new IllegalStateException(e);}}
        private ImportItem importItem(String token,int index){List<ImportItem> items=pendingImports.get(token);if(items==null||index<0||index>=items.size())throw new IllegalArgumentException("Import file unavailable");return items.get(index);}
        @JavascriptInterface public String readImportFile(String token,int index){return importItem(token,index).text;}
        @JavascriptInterface public String readImportFingerprint(String token,int index){return importItem(token,index).fingerprint;}
        @JavascriptInterface public void releaseImportFiles(String token){pendingImports.remove(token);}
        @JavascriptInterface public void saveDatabaseAsync(String id,String text){if(id==null||!id.matches("import-save-[0-9]+"))return;executor.execute(()->{String error=saveDatabase(text);callback("window.importSaved("+JSONObject.quote(id)+","+JSONObject.quote(error)+")");});}
        @JavascriptInterface public String fingerprint(String text){try{byte[] hash=MessageDigest.getInstance("SHA-256").digest(text.getBytes(StandardCharsets.UTF_8));StringBuilder out=new StringBuilder();for(byte b:hash)out.append(String.format(java.util.Locale.ROOT,"%02x",b&255));return out.toString();}catch(Exception e){throw new IllegalStateException(e);}}
        @JavascriptInterface public String readDemo(){try{return read(getAssets().open("demo.json"));}catch(Exception e){throw new IllegalStateException(e);}}
        @JavascriptInterface public String readExportWorker(){try{return read(getAssets().open("core.js"))+"\n"+read(getAssets().open("export-worker.js"));}catch(Exception e){throw new IllegalStateException(e);}}
        @JavascriptInterface public String getExportProgress(){return exportProgressJson;}
        @JavascriptInterface public void exportFile(String name,String mime,String text){runOnUiThread(()->{if(exportBusy){status(L10n.t("请先完成或取消当前导出"));return;}exportBusy=true;fileProgress("正在整理导出数据…",-1,true);executor.execute(()->{try{if(text==null)throw new IOException(L10n.t("导出数据为空"));byte[] bytes=text.getBytes(StandardCharsets.UTF_8);if(bytes.length>MAX)throw new IOException(L10n.t("文件超过 64 MB"));exportBytes=bytes;fileProgress("请选择保存位置",-1,true);runOnUiThread(()->{try{Intent intent=new Intent(Intent.ACTION_CREATE_DOCUMENT);intent.addCategory(Intent.CATEGORY_OPENABLE);intent.setType("text/csv".equals(mime)?"text/csv":"application/json");intent.putExtra(Intent.EXTRA_TITLE,name.replaceAll("[\\\\/:*?\"<>|]","_"));startActivityForResult(intent,EXPORT);}catch(Exception e){exportBytes=null;exportBusy=false;fileProgress(L10n.t("打开文件选择器失败：")+e.getMessage(),-1,false);}});}catch(Exception e){exportBytes=null;exportBusy=false;fileProgress(L10n.t("导出失败：")+e.getMessage(),-1,false);}});});}
        @JavascriptInterface public void importFile(){runOnUiThread(()->{try{Intent intent=new Intent(Intent.ACTION_OPEN_DOCUMENT);intent.addCategory(Intent.CATEGORY_OPENABLE);intent.setType("*/*");intent.putExtra(Intent.EXTRA_ALLOW_MULTIPLE,true);startActivityForResult(intent,IMPORT);}catch(Exception e){status(L10n.t("打开文件选择器失败：")+e.getMessage());}});}
        @JavascriptInterface public void openOfficial(){runOnUiThread(()->OfficialProfiles.choose(BattleActivity.this));}
        @JavascriptInterface public synchronized void refreshBattles(String spec){String request="";try{JSONObject target=new JSONObject(spec);String uid=target.getString("Uid"),game=target.getString("GameCode");request=target.getString("RequestId");int season=target.getInt("SeasonCode");if(request.length()>100||!request.matches("battle-[0-9-]+")||season<1||season>1000)throw new JSONException(L10n.t("刷新参数无效"));JSONObject database=new JSONObject(readDatabase());JSONArray snapshots=database.getJSONArray("Snapshots");boolean found=false;for(int i=0;i<snapshots.length();i++){JSONObject s=snapshots.getJSONObject(i);if(!s.optBoolean("Demo",false)&&uid.equals(s.optString("Uid"))&&game.equals(s.optString("GameCode"))&&season==s.optInt("SeasonCode")){found=true;break;}}if(!found)throw new JSONException(L10n.t("目标账号赛季不在已导入数据中"));String safe=target.toString();runOnUiThread(()->OfficialProfiles.refresh(BattleActivity.this,safe));}catch(Exception e){callback("window.finishBattleRefresh({RequestId:"+JSONObject.quote(request)+",Success:false,Saved:false,Message:"+JSONObject.quote(L10n.t("无法刷新：")+e.getMessage())+"})");}}
        @JavascriptInterface public void prepareOfficialImports(String request){if(request==null||!request.matches("inbox-[0-9]+"))return;executor.execute(()->{String token="";try{List<String> ids=OfficialInbox.list(BattleActivity.this);List<ImportItem> items=new ArrayList<>();int total=0;for(String id:ids){String text=OfficialInbox.readText(BattleActivity.this,id);byte[] bytes=text.getBytes(StandardCharsets.UTF_8);total+=bytes.length;if(total>MAX)throw new IOException(L10n.t("本批次文件超过 64 MB"));byte[] hash=MessageDigest.getInstance("SHA-256").digest(bytes);StringBuilder fingerprint=new StringBuilder();for(byte value:hash)fingerprint.append(String.format(java.util.Locale.ROOT,"%02x",value&255));items.add(new ImportItem(text,fingerprint.toString()));}if(!items.isEmpty()){token=UUID.randomUUID().toString();pendingImports.put(token,items);}callback("window.resolveOfficialPrepared("+JSONObject.quote(request)+","+JSONObject.quote(token)+","+new JSONArray(ids).toString()+",\"\")");}catch(Exception e){if(!token.isEmpty())pendingImports.remove(token);callback("window.resolveOfficialPrepared("+JSONObject.quote(request)+",\"\",[],"+JSONObject.quote(L10n.t("读取待导入官网结果失败：")+e.getMessage())+")");}});}
        @JavascriptInterface public synchronized String readOfficialInbox(){try{return OfficialInbox.read(BattleActivity.this);}catch(Exception e){throw new IllegalStateException(e);}}
        @JavascriptInterface public synchronized String ackOfficialInbox(String id){try{OfficialInbox.ack(BattleActivity.this,id);return "";}catch(Exception e){return e.getMessage();}}

        private void deletionResult(String text,String message){callback("window.accountDeletionFinished("+(text==null?"null":JSONObject.quote(text))+","+JSONObject.quote(message)+")");}
        private JSONObject withoutSelected(JSONObject current,JSONArray keys)throws JSONException{
            JSONArray all=current.getJSONArray("Snapshots"),keep=new JSONArray();Set<Integer> removed=new HashSet<>();if(keys.length()==0||keys.length()>500)throw new JSONException(L10n.t("请选择要删除的赛季"));
            for(int k=0;k<keys.length();k++){JSONArray key=new JSONArray(keys.getString(k));if(key.length()!=4)throw new JSONException(L10n.t("选择无效"));boolean found=false;for(int i=0;i<all.length();i++){JSONObject s=all.getJSONObject(i);if(s.getString("GameCode").equals(key.getString(0))&&s.getString("Uid").equals(key.getString(1))&&String.valueOf(s.getInt("SeasonCode")).equals(key.getString(2))&&(s.optBoolean("Demo")?"demo":"real").equals(key.getString(3))){removed.add(i);found=true;}}if(!found)throw new JSONException(L10n.t("所选资料已变化，请重新选择"));}
            for(int i=0;i<all.length();i++)if(!removed.contains(i))keep.put(all.getJSONObject(i));JSONObject next=new JSONObject(current.toString());next.put("Snapshots",keep);return next;
        }
        @JavascriptInterface public void deleteAccountData(String text){try{if(OfficialSyncService.running())throw new IOException(L10n.t("请先停止后台获取，再删除账号资料。"));if(new JSONArray(OfficialSyncService.results(BattleActivity.this)).length()>0)throw new IOException(L10n.t("请先返回设置合并后台获取结果，再删除账号资料。"));
            if(text.length()>100000)throw new JSONException(L10n.t("删除参数无效"));final JSONArray keys=new JSONArray(text);JSONObject current=new JSONObject(readDatabase()),next=withoutSelected(current,keys);JSONArray all=current.getJSONArray("Snapshots");int seasons=all.length()-next.getJSONArray("Snapshots").length(),games=0;String name="";for(int i=0;i<all.length();i++){JSONObject s=all.getJSONObject(i);for(int k=0;k<keys.length();k++){JSONArray key=new JSONArray(keys.getString(k));if(s.getString("GameCode").equals(key.getString(0))&&s.getString("Uid").equals(key.getString(1))&&String.valueOf(s.getInt("SeasonCode")).equals(key.getString(2))&&(s.optBoolean("Demo")?"demo":"real").equals(key.getString(3))){name=s.optString("Name")+"（"+s.optString("GameCode")+"）";games+=s.getJSONArray("Battles").length();break;}}}
            final String message=L10n.t("删除 ")+name+L10n.t(" 的 ")+seasons+L10n.t(" 个赛季，共 ")+games+L10n.t(" 场本机战绩？\n删除前会自动备份。官网账号、登录网页和其他账号战绩保留。");
            runOnUiThread(()->new AlertDialog.Builder(BattleActivity.this).setTitle(L10n.t("确认删除账号资料")).setMessage(message).setNegativeButton(L10n.t("取消"),(d,w)->deletionResult(null,L10n.t("已取消删除"))).setOnCancelListener(d->deletionResult(null,L10n.t("已取消删除"))).setPositiveButton(L10n.t("删除"),(d,w)->executor.execute(()->performDeletion(keys))).show());
        }catch(Exception e){deletionResult(null,L10n.t("删除失败：")+e.getMessage());}}
        private synchronized void performDeletion(JSONArray keys){try{String before=readDatabase();JSONObject next=withoutSelected(new JSONObject(before),keys);JSONObject saved=new JSONObject(before);JSONArray removed=new JSONArray(),all=saved.getJSONArray("Snapshots"),kept=next.getJSONArray("Snapshots");for(int i=0;i<all.length();i++){JSONObject s=all.getJSONObject(i);boolean retained=false;for(int j=0;j<kept.length();j++){JSONObject k=kept.getJSONObject(j);if(s.getString("GameCode").equals(k.getString("GameCode"))&&s.getString("Uid").equals(k.getString("Uid"))&&s.getInt("SeasonCode")==k.getInt("SeasonCode")&&s.optBoolean("Demo")==k.optBoolean("Demo")){retained=true;break;}}if(!retained)removed.put(s);}saved.put("Snapshots",removed);write(new AtomicFile(new File(getFilesDir(),"before-delete.json")),saved.toString());write(dbFile(),next.toString());deletionResult(next.toString(),L10n.t("已删除所选账号资料，可在设置恢复上次删除。"));}catch(Exception e){deletionResult(null,L10n.t("删除失败：")+e.getMessage());}}
        @JavascriptInterface public void restoreDeletedData(){runOnUiThread(()->new AlertDialog.Builder(BattleActivity.this).setTitle(L10n.t("恢复上次删除")).setMessage(L10n.t("将合并恢复上次删除前保存的账号资料，保留现在的战绩。")).setNegativeButton(L10n.t("取消"),(d,w)->deletionResult(null,L10n.t("已取消恢复"))).setOnCancelListener(d->deletionResult(null,L10n.t("已取消恢复"))).setPositiveButton(L10n.t("恢复"),(d,w)->executor.execute(()->{try{String backup=read(new AtomicFile(new File(getFilesDir(),"before-delete.json")).openRead());callback("window.restoreDeletedArchive("+JSONObject.quote(backup)+")");}catch(Exception e){deletionResult(null,L10n.t("恢复失败：")+e.getMessage());}})).show());}

        @JavascriptInterface public void closeApp(){runOnUiThread(()->finish());}
        @JavascriptInterface public void restoreBackup(){runOnUiThread(()->new AlertDialog.Builder(BattleActivity.this).setTitle(L10n.t("恢复上次导入前备份")).setMessage(L10n.t("将恢复上一次成功导入之前的全部账号和赛季。建议先导出当前数据备份。")).setNegativeButton(L10n.t("取消"),(d,w)->callback("window.backupRestoreFinished(null,"+JSONObject.quote(L10n.t("已取消恢复"))+")")).setOnCancelListener(d->callback("window.backupRestoreFinished(null,"+JSONObject.quote(L10n.t("已取消恢复"))+")")).setPositiveButton(L10n.t("恢复"),(dialog,which)->executor.execute(()->{try{String text=read(backupFile().openRead());JSONObject obj=new JSONObject(text);if(!"XZY-BattleArchive".equals(obj.getString("Format")))throw new IOException(L10n.t("备份格式不匹配"));write(dbFile(),text);callback("window.databaseRestored("+JSONObject.quote(text)+")");}catch(Exception e){callback("window.backupRestoreFinished(null,"+JSONObject.quote(L10n.t("恢复失败：")+e.getMessage())+")");}})).show());}
    }
    @Override protected void onActivityResult(int request,int result,Intent intent){super.onActivityResult(request,result,intent);if(request==BACKGROUND_CROP){if(result==RESULT_OK){getPreferences(MODE_PRIVATE).edit().putString("backgroundImage","custom").commit();backgroundResult(true,"自定义背景已保存并启用。");}else if(result==RESULT_FIRST_USER){backgroundResult(false,"背景导入失败，原背景保留："+(intent==null?"":intent.getStringExtra("error")));}else backgroundResult(false,"已取消裁剪，原背景保留。");return;}if(request==BACKGROUND){if(result!=RESULT_OK||intent==null||intent.getData()==null){backgroundResult(false,"已取消选择背景图片。");return;}launchBackgroundCrop(intent.getData(),false);return;}if(request==EXPORT){final byte[] bytes=exportBytes;exportBytes=null;if(result!=RESULT_OK||intent==null||intent.getData()==null||bytes==null){exportBusy=false;fileProgress("已取消导出",-1,false);return;}final Uri uri=intent.getData();executor.execute(()->{try{fileProgress("正在写入文件…",0,true);try(OutputStream out=getContentResolver().openOutputStream(uri,"wt")){if(out==null)throw new IOException(L10n.t("无法写入文件"));ExportBytes.write(out,bytes,percent->fileProgress("正在写入文件…",percent,true));}fileProgress("已导出到所选文件",100,false);}catch(Exception e){fileProgress(L10n.t("导出失败：")+e.getMessage(),-1,false);}finally{exportBusy=false;}});}else if(request==IMPORT&&result==RESULT_OK&&intent!=null){List<Uri> uris=new ArrayList<>();if(intent.getClipData()!=null)for(int i=0;i<intent.getClipData().getItemCount();i++)uris.add(intent.getClipData().getItemAt(i).getUri());else if(intent.getData()!=null)uris.add(intent.getData());executor.execute(()->{try{if(uris.size()>50)throw new IOException(L10n.t("单次最多选择 50 个文件"));List<ImportItem> files=new ArrayList<>();int total=0;for(Uri uri:uris){callback("window.importReadStatus("+(files.size()+1)+","+uris.size()+")");String text=read(getContentResolver().openInputStream(uri));byte[] bytes=text.getBytes(StandardCharsets.UTF_8);total+=bytes.length;if(total>MAX)throw new IOException(L10n.t("本批次文件超过 64 MB"));byte[] hash=MessageDigest.getInstance("SHA-256").digest(bytes);StringBuilder fingerprint=new StringBuilder();for(byte value:hash)fingerprint.append(String.format(java.util.Locale.ROOT,"%02x",value&255));files.add(new ImportItem(text,fingerprint.toString()));}String token=UUID.randomUUID().toString();pendingImports.put(token,files);callback("window.importFilesReady("+JSONObject.quote(token)+","+files.size()+")");}catch(Exception e){callback("window.importReadFailed("+JSONObject.quote(L10n.t("读取失败，本批次未导入：")+e.getMessage())+")");}});}else if(request==OFFICIAL&&result==RESULT_OK){executor.execute(()->{try{String text=read(new AtomicFile(new File(getFilesDir(),"official-export.json")).openRead());callback("window.importDatabase("+JSONObject.quote(text)+")");}catch(Exception e){status(L10n.t("官网结果读取失败：")+e.getMessage());}});}}
    private void goBack(){callback("if((window.ExportFiles&&window.ExportFiles.busy)||(window.isImportBusy&&window.isImportBusy())){window.nativeStatus("+JSONObject.quote(L10n.t("请先完成当前操作。"))+")}else if(document.getElementById('overview').hidden){document.querySelector('nav button[data-tab=overview]').click()}else{Android.closeApp()}");}
    @Override public void onBackPressed(){goBack();}
    @Override protected void onDestroy(){battlePictures.close();executor.shutdownNow();rankExecutor.shutdownNow();pendingImports.clear();if(web!=null){web.removeJavascriptInterface("Android");web.destroy();web=null;}super.onDestroy();}
}
