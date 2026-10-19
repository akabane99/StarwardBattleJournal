package org.json;
class JSONParser {
 final String s;int at;JSONParser(String s){this.s=s;}
 void space(){while(at<s.length()&&Character.isWhitespace(s.charAt(at)))at++;}
 Object parse()throws JSONException{Object v=value();space();if(at!=s.length())throw new JSONException("trailing");return v;}
 Object value()throws JSONException{
  space();if(at>=s.length())throw new JSONException("end");char c=s.charAt(at);
  if(c=='{'){at++;JSONObject o=new JSONObject();space();if(s.charAt(at)=='}'){at++;return o;}while(true){String k=(String)value();space();if(s.charAt(at++)!=':')throw new JSONException("colon");o.put(k,value());space();char end=s.charAt(at++);if(end=='}')return o;if(end!=',')throw new JSONException("comma");}}
  if(c=='['){at++;JSONArray a=new JSONArray();space();if(s.charAt(at)==']'){at++;return a;}while(true){a.put(value());space();char end=s.charAt(at++);if(end==']')return a;if(end!=',')throw new JSONException("comma");}}
  if(c=='"'){at++;StringBuilder out=new StringBuilder();while(at<s.length()){c=s.charAt(at++);if(c=='"')return out.toString();if(c=='\\'){c=s.charAt(at++);if(c=='n')out.append('\n');else if(c=='r')out.append('\r');else if(c=='t')out.append('\t');else if(c=='u'){out.append((char)Integer.parseInt(s.substring(at,at+4),16));at+=4;}else out.append(c);}else out.append(c);}throw new JSONException("string");}
  for(String word:new String[]{"true","false","null"})if(s.startsWith(word,at)){at+=word.length();return word.equals("null")?JSONObject.NULL:Boolean.valueOf(word);}
  int start=at;while(at<s.length()&&"-+0123456789.eE".indexOf(s.charAt(at))>=0)at++;String n=s.substring(start,at);try{if(n.contains(".")||n.contains("e")||n.contains("E"))return Double.valueOf(n);return Long.valueOf(n);}catch(Exception e){throw new JSONException("number");}
 }
 static String quote(String s){StringBuilder out=new StringBuilder("\"");for(char c:s.toCharArray()){if(c=='\\'||c=='"')out.append('\\').append(c);else if(c=='\n')out.append("\\n");else if(c=='\r')out.append("\\r");else if(c=='\t')out.append("\\t");else if(c<32)out.append(String.format("\\u%04x",(int)c));else out.append(c);}return out.append('"').toString();}
 static String string(Object v){return v==null||v==JSONObject.NULL?"null":v instanceof String?quote((String)v):v.toString();}
}
