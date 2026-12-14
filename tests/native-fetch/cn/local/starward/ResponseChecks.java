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
  String unchanged="[999999999999999,2.1234567890123456,1234567890123456.5,1234567890123456e-2,1E+0000000000000001,\"中𠮷\\\"1234567890123456\\\\\"]";
  check(OfficialResponse.lossless(unchanged)==unchanged,"no copy for quoted IDs, decimals, exponents or short integers");
  String body="{\"code\":0,\"data\":{\"Id\":1791612737000000122,\"negative\":-1234567890123456,\"quoted\":\"12345678901234567\",\"short\":999999999999999,\"n\":2.5,\"ids\":[1234567890123456,18446744073709551615]}}";
  JSONObject result=(JSONObject)OfficialResponse.decode("battle_detail2v2",200,"response",body);
  check("1791612737000000122".equals(result.opt("Id"))&&"-1234567890123456".equals(result.opt("negative")),"lossless signed numeric IDs");
  check("12345678901234567".equals(result.opt("quoted"))&&result.opt("short") instanceof Number&&Double.valueOf(2.5).equals(result.opt("n")),"mixed JSON types");
  check("1234567890123456".equals(result.getJSONArray("ids").get(0))&&"18446744073709551615".equals(result.getJSONArray("ids").get(1)),"adjacent IDs including unsigned 64-bit maximum");
  System.out.println("PASS response policy: 403 denial distinguished from explicit login errors, binding/expiry codes, rate limit, account changes, safe diagnostics and 19-digit IDs.");
 }
}
