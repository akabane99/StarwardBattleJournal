package cn.local.starward;
import org.json.*;import java.io.*;
/** Safe diagnostics: never include response bodies, credentials or player IDs. */
final class OfficialResponse {
 // Protect unquoted integers of 16+ digits before org.json can round them.
 // Copy spans only when needed. Most strings and small numbers pass through unchanged.
 static String lossless(String text) {
  StringBuilder out=null;
  int copied=0, length=text.length();
  boolean quoted=false;
  for(int i=0;i<length;i++) {
   char c=text.charAt(i);
   if(quoted) {
    if(c=='\\')i++;
    else if(c=='"')quoted=false;
    continue;
   }
   if(c=='"'){quoted=true;continue;}
   if(c!='-'&&!digit(c))continue;

   int digits=c=='-'?i+1:i, end=digits;
   while(end<length&&digit(text.charAt(end)))end++;
   // Never interpret fractional or exponent digits as a separate ID.
   boolean integer=true;
   if(end<length&&text.charAt(end)=='.') {
    integer=false;
    end++;
    while(end<length&&digit(text.charAt(end)))end++;
   }
   if(end<length&&(text.charAt(end)=='e'||text.charAt(end)=='E')) {
    integer=false;
    end++;
    if(end<length&&(text.charAt(end)=='+'||text.charAt(end)=='-'))end++;
    while(end<length&&digit(text.charAt(end)))end++;
   }
   if(integer&&end-digits>=16) {
    if(out==null)out=new StringBuilder(length+64);
    out.append(text,copied,i).append('"').append(text,i,end).append('"');
    copied=end;
   }
   i=end-1;
  }
  return out==null?text:out.append(text,copied,length).toString();
 }
 private static boolean digit(char c){return c>='0'&&c<='9';}

 static Object decode(String endpoint,int status,String kind,String body)throws Exception{
  if("scope".equals(kind))throw new OfficialFetchEngine.Failure("账号网页已切换或未绑定目标账号，请打开对应网页后重试",false);
  if("login".equals(kind))throw new OfficialFetchEngine.Failure("账号网页未登录，请在对应网页完成验证",true);
  if("cancelled".equals(kind))throw new InterruptedException("已停止获取");
  if("size".equals(kind))throw new IOException(endpoint+"：单次官网响应超过上限");
  if("network".equals(kind))throw new IOException(endpoint+"：官网连接失败，请检查网络后重试");
  JSONObject response=null;try{response=new JSONObject(lossless(body));}catch(JSONException ignored){}
  int code=response==null?-1:response.optInt("code",-1);
  String where=endpoint+" [HTTP "+status+(code>=0?" / code "+code:"")+"]：";
  // Catalog availability does not establish whether the match session is valid.
  // Scope/login guards above still abort; battle endpoints retain strict auth handling.
  if("role_list".equals(endpoint)&&(status!=200||code!=0))throw new IOException(where+"角色目录暂不可用");
  if(code==402)throw new OfficialFetchEngine.Failure(where+"官网要求重新绑定角色，请在对应网页完成绑定",true);
  if(code==401||code==600||status==401)throw new OfficialFetchEngine.Failure(where+"官网验证已过期，请在对应账号网页重新登录",true);
  if(status==403)throw new OfficialFetchEngine.Failure(where+"官网拒绝了请求，请稍后重试或刷新对应账号网页",false);
  if(status==429)throw new IOException(where+"官网限流，正在等待后重试");
  if(status!=200)throw new IOException(where+"官网请求失败，请稍后重试");
  if(response==null)throw new IOException(where+"官网返回了非 JSON 数据，请稍后重试");
  if(code!=0)throw new IOException(where+"官网接口暂不可用");
  Object data=response.opt("data");if(data==null||data==JSONObject.NULL)throw new IOException(where+"官网没有返回数据");return data;
 }
}
