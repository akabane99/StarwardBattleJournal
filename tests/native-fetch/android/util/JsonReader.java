package android.util;
import java.io.*;import java.util.*;import org.json.*;
public class JsonReader implements Closeable {
 static class Event {JsonToken token;Object value;Event(JsonToken t,Object v){token=t;value=v;}}
 final List<Event> events=new ArrayList<>();int at;
 public JsonReader(Reader reader)throws IOException{StringBuilder text=new StringBuilder();char[] b=new char[4096];int n;while((n=reader.read(b))!=-1)text.append(b,0,n);try{walk(new JSONObject(text.toString()));}catch(Exception e){throw new IOException(e);}events.add(new Event(JsonToken.END_DOCUMENT,null));}
 void walk(Object v)throws Exception{if(v instanceof JSONObject){events.add(new Event(JsonToken.BEGIN_OBJECT,null));Iterator<String> keys=((JSONObject)v).keys();while(keys.hasNext()){String k=keys.next();events.add(new Event(JsonToken.NAME,k));walk(((JSONObject)v).get(k));}events.add(new Event(JsonToken.END_OBJECT,null));}else if(v instanceof JSONArray){events.add(new Event(JsonToken.BEGIN_ARRAY,null));for(int i=0;i<((JSONArray)v).length();i++)walk(((JSONArray)v).get(i));events.add(new Event(JsonToken.END_ARRAY,null));}else events.add(new Event(v==JSONObject.NULL?JsonToken.NULL:v instanceof Boolean?JsonToken.BOOLEAN:v instanceof Number?JsonToken.NUMBER:JsonToken.STRING,v));}
 public JsonToken peek(){return events.get(at).token;}
 void expect(JsonToken token)throws IOException{if(peek()!=token)throw new IOException("expected "+token+" got "+peek());at++;}
 public void beginObject()throws IOException{expect(JsonToken.BEGIN_OBJECT);}public void endObject()throws IOException{expect(JsonToken.END_OBJECT);}public void beginArray()throws IOException{expect(JsonToken.BEGIN_ARRAY);}public void endArray()throws IOException{expect(JsonToken.END_ARRAY);}
 public boolean hasNext(){return peek()!=JsonToken.END_OBJECT&&peek()!=JsonToken.END_ARRAY&&peek()!=JsonToken.END_DOCUMENT;}
 public String nextName()throws IOException{Object v=events.get(at).value;expect(JsonToken.NAME);return String.valueOf(v);}
 public String nextString(){return String.valueOf(events.get(at++).value);}public long nextLong(){return Long.parseLong(nextString());}public int nextInt(){return (int)nextLong();}public boolean nextBoolean(){return Boolean.parseBoolean(nextString());}public void nextNull()throws IOException{expect(JsonToken.NULL);}
 public void skipValue(){if(peek()!=JsonToken.BEGIN_ARRAY&&peek()!=JsonToken.BEGIN_OBJECT){at++;return;}int depth=0;do{JsonToken t=events.get(at++).token;if(t==JsonToken.BEGIN_ARRAY||t==JsonToken.BEGIN_OBJECT)depth++;if(t==JsonToken.END_ARRAY||t==JsonToken.END_OBJECT)depth--;}while(depth>0);}
 public void close(){}
}
