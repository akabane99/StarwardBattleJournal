package cn.local.starward;
import android.app.Service;import android.content.Intent;import android.os.*;import android.webkit.*;
import org.json.*;import java.io.*;import java.nio.charset.StandardCharsets;import java.util.*;import java.util.concurrent.*;

/** Bound by the dataSync foreground service, in the same process/profile as login.
 * A small same-origin document performs requests using Chromium's cookie jar. */
public class OfficialWebService extends Service {
 static final int REQUEST=1,CANCEL=2,RESULT=3;
 static final String PAGE="https://xzy.shengtiangames.com/gamerecords_2/dist/index.html";
 private final Handler main=new Handler(Looper.getMainLooper());private final Map<String,Pending> requests=new ConcurrentHashMap<>();
 private WebView web;private boolean ready;private String startupError="";
 private final Messenger inbox=new Messenger(new Handler(Looper.getMainLooper()){public void handleMessage(Message message){receive(message);}});
 private static final Set<String> ENDPOINTS=new HashSet<>(Arrays.asList("season_list","battle_seasonsummary","battle_list","roles","role_list","battle_detail1v1","battle_detail2v2"));
 private static final class Pending {final String id,text;final Messenger client;int next,total,chars;Runnable timeout;Pending(String id,String text,Messenger client){this.id=id;this.text=text;this.client=client;}}
 @Override public void onCreate(){super.onCreate();try{
  web=new WebView(this);WebSettings settings=web.getSettings();settings.setJavaScriptEnabled(true);settings.setDomStorageEnabled(true);settings.setAllowFileAccess(false);settings.setAllowContentAccess(false);settings.setMixedContentMode(WebSettings.MIXED_CONTENT_NEVER_ALLOW);
  CookieManager.getInstance().setAcceptCookie(true);CookieManager.getInstance().setAcceptThirdPartyCookies(web,false);
  if(Build.VERSION.SDK_INT>=26)web.setRendererPriorityPolicy(WebView.RENDERER_PRIORITY_IMPORTANT,false);
  web.addJavascriptInterface(new Bridge(),"OfficialTransport");
  web.setWebViewClient(new WebViewClient(){
   @Override public boolean shouldOverrideUrlLoading(WebView v,WebResourceRequest r){return true;}
   @Override public void onPageFinished(WebView v,String url){if(ready)return;ready=true;for(Pending p:requests.values())dispatch(p);}
   @Override public boolean onRenderProcessGone(WebView v,RenderProcessGoneDetail detail){ready=false;startupError="网页请求组件已中断，请重新开始获取";for(Pending p:requests.values())fail(p,startupError);if(web!=null){web.destroy();web=null;}return true;}
  });
  String driver;try(InputStream in=getAssets().open("official-transport.js");ByteArrayOutputStream out=new ByteArrayOutputStream()){byte[] b=new byte[8192];int n;while((n=in.read(b))!=-1)out.write(b,0,n);driver=new String(out.toByteArray(),StandardCharsets.UTF_8);}
  web.loadDataWithBaseURL(PAGE,"<!doctype html><meta charset=\"utf-8\"><script>"+driver.replace("</script","<\\/script")+"</script>","text/html","UTF-8",PAGE);
  web.onResume();
 }catch(Exception e){startupError="无法初始化官网请求组件，请更新系统 WebView 后重试";}}
 private void receive(Message message){if(message.sendingUid!=getApplicationInfo().uid)return;Bundle bundle=message.getData();String id=bundle.getString("Id","");if(!id.matches("[0-9a-f-]{36}"))return;
  if(message.what==CANCEL){Pending old=requests.remove(id);if(old!=null){main.removeCallbacks(old.timeout);if(ready&&web!=null)web.evaluateJavascript("OfficialBrowserTransport.cancel("+JSONObject.quote(id)+")",null);}return;}
  if(message.what!=REQUEST||message.replyTo==null||requests.containsKey(id))return;
  String text=bundle.getString("Request","");Pending p=new Pending(id,text,message.replyTo);try{
   if(text.length()>20000)throw new IOException();JSONObject request=new JSONObject(text),expected=request.getJSONObject("Expected");
   if(!id.equals(request.optString("Id"))||!ENDPOINTS.contains(request.optString("Endpoint"))||!expected.optString("Uid").matches("[0-9A-Za-z_-]{1,80}")||!Arrays.asList("XZY","XZYSteam","XZYJP","XZYGAT","XZYTW").contains(expected.optString("GameCode")))throw new IOException();
   requests.put(id,p);p.timeout=()->{if(requests.containsKey(id)){if(ready&&web!=null)web.evaluateJavascript("OfficialBrowserTransport.cancel("+JSONObject.quote(id)+")",null);fail(p,"官网请求超时，请重试");}};main.postDelayed(p.timeout,35000);
   if(!startupError.isEmpty())fail(p,startupError);else if(ready)dispatch(p);
  }catch(Exception e){fail(p,"官网请求参数无效");}
 }
 private void dispatch(Pending p){if(web!=null&&requests.containsKey(p.id))web.evaluateJavascript("OfficialBrowserTransport.request("+p.text+")",null);}
 private void fail(Pending p,String error){requests.remove(p.id);if(p.timeout!=null)main.removeCallbacks(p.timeout);try{Message reply=Message.obtain(null,RESULT);Bundle b=new Bundle();b.putString("Id",p.id);b.putString("Error",error);reply.setData(b);p.client.send(reply);}catch(RemoteException ignored){}}
 private final class Bridge {
  @JavascriptInterface public void result(String id,int status,String kind,String chunk,int index,int total){Pending p=requests.get(id);if(p==null)return;
   synchronized(p){if(index!=p.next||total<1||total>400||chunk==null||chunk.length()>24000||p.chars+chunk.length()>8*1024*1024||(index>0&&p.total!=total)){main.post(()->fail(p,"官网响应传输失败，请重试"));return;}p.total=total;p.chars+=chunk.length();p.next++;}
   try{Message reply=Message.obtain(null,RESULT);Bundle b=new Bundle();b.putString("Id",id);b.putInt("Status",status);b.putString("Kind",kind);b.putString("Chunk",chunk);b.putInt("Index",index);b.putInt("Total",total);reply.setData(b);p.client.send(reply);}catch(RemoteException e){main.post(()->fail(p,"获取任务已关闭"));return;}
   if(index==total-1){requests.remove(id,p);main.removeCallbacks(p.timeout);}
  }
 }
 @Override public IBinder onBind(Intent intent){return inbox.getBinder();}
 @Override public void onDestroy(){for(Pending p:requests.values())fail(p,"官网请求组件已关闭");requests.clear();main.removeCallbacksAndMessages(null);if(web!=null){web.evaluateJavascript("OfficialBrowserTransport.cancelAll()",null);web.stopLoading();web.removeJavascriptInterface("OfficialTransport");web.destroy();web=null;}super.onDestroy();}
 public static class Page2 extends OfficialWebService{}public static class Page3 extends OfficialWebService{}public static class Page4 extends OfficialWebService{}public static class Page5 extends OfficialWebService{}public static class Page6 extends OfficialWebService{}public static class Page7 extends OfficialWebService{}public static class Page8 extends OfficialWebService{}
}
