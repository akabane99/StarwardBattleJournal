package org.json;
import java.util.*;
public class JSONObject {
 public static String quote(String text){return JSONParser.quote(text);}
 public static final Object NULL=new Object(){public String toString(){return "null";}};
 final Map<String,Object> map=new LinkedHashMap<>();
 public JSONObject(){}
 public JSONObject(String text)throws JSONException{Object v=new JSONParser(text).parse();if(!(v instanceof JSONObject))throw new JSONException("object expected");map.putAll(((JSONObject)v).map);}
 public JSONObject put(String k,Object v)throws JSONException{map.put(k,v==null?NULL:v);return this;}
 public Object get(String k)throws JSONException{if(!map.containsKey(k))throw new JSONException("missing "+k);return map.get(k);}
 public Object opt(String k){return map.get(k);}
 public String getString(String k)throws JSONException{return String.valueOf(get(k));}
 public String optString(String k){return optString(k,"");}
 public String optString(String k,String d){Object v=opt(k);return v==null||v==NULL?d:String.valueOf(v);}
 public int getInt(String k)throws JSONException{return (int)getLong(k);}
 public long getLong(String k)throws JSONException{try{return Long.parseLong(String.valueOf(get(k)));}catch(Exception e){throw new JSONException("number "+k);}}
 public int optInt(String k){return optInt(k,0);}
 public int optInt(String k,int d){try{return getInt(k);}catch(Exception e){return d;}}
 public long optLong(String k){try{return getLong(k);}catch(Exception e){return 0;}}
 public boolean getBoolean(String k)throws JSONException{Object v=get(k);return Boolean.TRUE.equals(v)||"true".equals(String.valueOf(v));}
 public boolean optBoolean(String k){return optBoolean(k,false);}
 public boolean optBoolean(String k,boolean d){try{return getBoolean(k);}catch(Exception e){return d;}}
 public JSONObject getJSONObject(String k)throws JSONException{Object v=get(k);if(!(v instanceof JSONObject))throw new JSONException("object "+k);return (JSONObject)v;}
 public JSONArray getJSONArray(String k)throws JSONException{Object v=get(k);if(!(v instanceof JSONArray))throw new JSONException("array "+k);return (JSONArray)v;}
 public JSONObject optJSONObject(String k){Object v=opt(k);return v instanceof JSONObject?(JSONObject)v:null;}
 public boolean has(String k){return map.containsKey(k);}
 public Object remove(String k){return map.remove(k);}
 public Iterator<String> keys(){return map.keySet().iterator();}
 public String toString(){StringBuilder out=new StringBuilder("{");for(Map.Entry<String,Object> e:map.entrySet()){if(out.length()>1)out.append(',');out.append(JSONParser.quote(e.getKey())).append(':').append(JSONParser.string(e.getValue()));}return out.append('}').toString();}
}
