package cn.local.starward;
import org.json.*;import java.io.*;
public final class ResponseChecks {
 static void check(boolean value,String why){if(!value)throw new RuntimeException(why);}
 static void failure(int http,int code,boolean auth)throws Exception{try{OfficialResponse.decode("battle_list",http,"response","{\"code\":"+code+",\"msg\":\"SECRET_COOKIE OTHER_UID\"}");throw new RuntimeException("should fail");}catch(OfficialFetchEngine.Failure e){check(e.auth==auth,"auth classification "+http+" / "+code);check(!e.getMessage().contains("SECRET")&&!e.getMessage().contains("OTHER_UID"),"safe error");check(e.getMessage().contains("HTTP "+http),"diagnostic HTTP preserved");}}
 public static void main(String[] args)throws Exception {
  failure(403,-1,false);failure(403,401,true);failure(200,401,true);failure(200,600,true);failure(200,402,true);failure(401,-1,true);
  for(int status:new int[]{200,401,403,503})try{OfficialResponse.decode("role_list",status,"response","{\"code\":401}");throw new RuntimeException("catalog should fail");}catch(IOException e){check(!(e instanceof OfficialFetchEngine.Failure),"catalog rejection is optional, never evidence of battle auth expiry");}
  try{OfficialResponse.decode("role_list",0,"scope","");throw new RuntimeException("scope should fail");}catch(OfficialFetchEngine.Failure e){check(!e.auth,"catalog account switch remains fatal");}
  try{OfficialResponse.decode("role_list",0,"login","");throw new RuntimeException("missing profile login should fail");}catch(OfficialFetchEngine.Failure e){check(e.auth,"missing profile session remains fatal");}
  try{OfficialResponse.decode("roles",200,"response","not JSON SECRET_COOKIE");throw new RuntimeException();}catch(IOException e){check(!e.getMessage().contains("SECRET"),"non-JSON body redacted");}
  try{OfficialResponse.decode("roles",429,"http","{}");throw new RuntimeException();}catch(IOException e){check(!(e instanceof OfficialFetchEngine.Failure),"rate limit not auth");}
  try{OfficialResponse.decode("roles",0,"scope","");throw new RuntimeException();}catch(OfficialFetchEngine.Failure e){check(!e.auth,"changed account not expired login");}
  JSONObject result=(JSONObject)OfficialResponse.decode("battle_detail2v2",200,"response","{\"code\":0,\"data\":{\"Id\":1791612737000000122}}");check(result.getString("Id").equals("1791612737000000122"),"lossless native decode");
  System.out.println("PASS response policy: 403 denial distinguished from explicit login errors, binding/expiry codes, rate limit, account changes, safe diagnostics and 19-digit IDs.");
 }
}
