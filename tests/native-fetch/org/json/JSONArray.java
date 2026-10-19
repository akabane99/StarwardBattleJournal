package org.json;import java.util.*;
public class JSONArray {
 final List<Object> list=new ArrayList<>();
 public JSONArray(){}
 public JSONArray(String text)throws JSONException{Object v=new JSONParser(text).parse();if(!(v instanceof JSONArray))throw new JSONException("array expected");list.addAll(((JSONArray)v).list);}
 public JSONArray put(Object v){list.add(v==null?JSONObject.NULL:v);return this;}
 public int length(){return list.size();}
 public JSONObject getJSONObject(int i)throws JSONException{Object v=list.get(i);if(!(v instanceof JSONObject))throw new JSONException("object expected");return (JSONObject)v;}
 public String getString(int i){return String.valueOf(list.get(i));}
 public Object get(int i){return list.get(i);}
 public String toString(){StringBuilder s=new StringBuilder("[");for(Object v:list){if(s.length()>1)s.append(',');s.append(JSONParser.string(v));}return s.append(']').toString();}
}
