package cn.local.starward;
import org.json.*;import java.io.*;
/** Safe diagnostics: never include response bodies, credentials or player IDs. */
final class OfficialResponse {
 static Object decode(String endpoint,int status,String kind,String body)throws Exception{
  if("scope".equals(kind))throw new OfficialFetchEngine.Failure("账号网页已切换或未绑定目标账号，请打开对应网页后重试",false);
  if("login".equals(kind))throw new OfficialFetchEngine.Failure("账号网页未登录，请在对应网页完成验证",true);
  if("cancelled".equals(kind))throw new InterruptedException("已停止获取");
  if("size".equals(kind))throw new IOException(endpoint+"：单次官网响应超过上限");
  if("network".equals(kind))throw new IOException(endpoint+"：官网连接失败，请检查网络后重试");
  JSONObject response=null;try{response=new JSONObject(OfficialFetchHttp.lossless(body));}catch(JSONException ignored){}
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
