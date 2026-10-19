package cn.local.starward;

import org.json.*;
import java.io.*;
import java.net.*;
import java.nio.charset.StandardCharsets;
import java.util.*;
import java.util.concurrent.*;
import java.util.concurrent.atomic.AtomicBoolean;
import javax.net.ssl.HttpsURLConnection;

final class OfficialFetchHttp implements OfficialFetchEngine.Gateway {
    private static final Set<String> ENDPOINTS=new HashSet<>(Arrays.asList("season_list","battle_seasonsummary","battle_list","roles","role_list","battle_detail1v1","battle_detail2v2"));
    private static final Semaphore NETWORK=new Semaphore(4,true);private static volatile long retryAt;
    private final JSONObject spec;private final AtomicBoolean cancelled;private final Set<HttpsURLConnection> connections=ConcurrentHashMap.newKeySet();
    OfficialFetchHttp(JSONObject spec,AtomicBoolean cancelled){this.spec=spec;this.cancelled=cancelled;}
    static String lossless(String text){StringBuilder out=new StringBuilder(text.length()+64);boolean quoted=false,escaped=false;for(int i=0;i<text.length();i++){char c=text.charAt(i);if(quoted){out.append(c);if(escaped)escaped=false;else if(c=='\\')escaped=true;else if(c=='"')quoted=false;continue;}if(c=='"'){quoted=true;out.append(c);continue;}if(c=='-'||(c>='0'&&c<='9')){int start=i,j=i;if(c=='-')j++;int digits=j;while(j<text.length()&&text.charAt(j)>='0'&&text.charAt(j)<='9')j++;boolean integer=true;if(j<text.length()&&text.charAt(j)=='.'){integer=false;j++;while(j<text.length()&&text.charAt(j)>='0'&&text.charAt(j)<='9')j++;}if(j<text.length()&&(text.charAt(j)=='e'||text.charAt(j)=='E')){integer=false;j++;if(j<text.length()&&(text.charAt(j)=='+'||text.charAt(j)=='-'))j++;while(j<text.length()&&text.charAt(j)>='0'&&text.charAt(j)<='9')j++;}if(j>digits){if(integer&&j-digits>=16)out.append('"').append(text,start,j).append('"');else out.append(text,start,j);i=j-1;continue;}}out.append(c);}return out.toString();}
    void cancel(){cancelled.set(true);for(HttpsURLConnection c:connections)c.disconnect();}
    private void check()throws InterruptedException{if(cancelled.get()||Thread.currentThread().isInterrupted())throw new InterruptedException("已停止获取");}
    public Object call(String endpoint,JSONObject query)throws Exception{
        if(!ENDPOINTS.contains(endpoint))throw new IOException("不支持的官网接口");Exception last=null;
        for(int attempt=0;attempt<3;attempt++){check();while(System.currentTimeMillis()<retryAt){check();Thread.sleep(Math.max(1,Math.min(200,retryAt-System.currentTimeMillis())));}boolean acquired=false;HttpsURLConnection c=null;
            try{NETWORK.acquire();acquired=true;check();while(System.currentTimeMillis()<retryAt){check();Thread.sleep(Math.max(1,Math.min(200,retryAt-System.currentTimeMillis())));}StringBuilder url=new StringBuilder("https://xzy.shengtiangames.com/mini-game/xzy/battle-record/").append(endpoint);Iterator<String> keys=query.keys();boolean first=true;while(keys.hasNext()){String key=keys.next();url.append(first?'?':'&');first=false;url.append(URLEncoder.encode(key,"UTF-8")).append('=').append(URLEncoder.encode(String.valueOf(query.get(key)),"UTF-8"));}
                c=(HttpsURLConnection)new URL(url.toString()).openConnection();connections.add(c);c.setConnectTimeout(25000);c.setReadTimeout(25000);c.setInstanceFollowRedirects(false);c.setRequestMethod("GET");c.setUseCaches(false);c.setRequestProperty("Referer","https://xzy.shengtiangames.com/gamerecords_2/dist/index.html");if(!spec.optString("UserAgent").isEmpty())c.setRequestProperty("User-Agent",spec.optString("UserAgent"));c.setRequestProperty("lang",spec.optString("Lang","zh-cn"));c.setRequestProperty("game-code",endpoint.startsWith("battle_detail")||endpoint.equals("season_list")?spec.getString("UiGameCode"):spec.getString("GameCode"));c.setRequestProperty("token",spec.getString("Token"));String cookie=spec.optString("Cookie");if(!cookie.isEmpty())c.setRequestProperty("Cookie",cookie);int status=c.getResponseCode();
                if(status==401)throw new OfficialFetchEngine.Failure("官网登录已失效，请重新验证",true);if(status==403)throw new OfficialFetchEngine.Failure("官网拒绝了请求 [HTTP 403]，请稍后重试",false);if(status==429){int delay=10;try{delay=Integer.parseInt(c.getHeaderField("Retry-After"));}catch(Exception ignored){}synchronized(OfficialFetchHttp.class){retryAt=Math.max(retryAt,System.currentTimeMillis()+Math.max(1,Math.min(120,delay))*1000L);}throw new IOException("官网限流，已自动等待后重试");}if(status!=200)throw new IOException("官网请求失败 HTTP "+status);
                String text;try(InputStream in=c.getInputStream();ByteArrayOutputStream out=new ByteArrayOutputStream()){byte[] buffer=new byte[8192];int n;while((n=in.read(buffer))!=-1){check();if(out.size()+n>8*1024*1024)throw new IOException("单次官网响应超过 8 MB");out.write(buffer,0,n);}text=new String(out.toByteArray(),StandardCharsets.UTF_8);}
                JSONObject response=new JSONObject(lossless(text));int code=response.optInt("code",-1);if(code!=0){if(code==401||code==402||code==600)throw new OfficialFetchEngine.Failure("官网登录或绑定已失效，请重新验证",true);throw new IOException("官网接口返回错误 "+code);}check();Object data=response.opt("data");if(data==null||data==JSONObject.NULL)throw new IOException("官网没有返回数据");return data;
            }catch(Exception e){if(e instanceof InterruptedException||(e instanceof OfficialFetchEngine.Failure&&((OfficialFetchEngine.Failure)e).auth))throw e;last=e;check();}
            finally{if(c!=null){connections.remove(c);c.disconnect();}if(acquired)NETWORK.release();}
            if(attempt<2)Thread.sleep(800L*(attempt+1));
        }throw last==null?new IOException("官网请求失败"):last;
    }
}
