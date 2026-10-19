package cn.local.starward;

import android.content.Context;
import android.util.AtomicFile;
import android.util.JsonReader;
import android.util.JsonToken;
import org.json.*;
import java.io.*;
import java.nio.charset.StandardCharsets;
import java.util.*;

/** Read only row fingerprints and completeness; skip role/avatar/metric payloads in the database. */
final class OfficialKnownIndex {
    static final Object LOCK=new Object();
    static final class Players {int count;boolean one=true,two=true,scores=true;}
    static String text(JsonReader r)throws IOException{if(r.peek()==JsonToken.NULL){r.nextNull();return "";}return r.nextString();}
    static Players players(JsonReader r)throws IOException{Players result=new Players();r.beginArray();while(r.hasNext()){result.count++;Set<String> present=new HashSet<>();r.beginObject();while(r.hasNext()){String key=r.nextName();if(r.peek()!=JsonToken.NULL)present.add(key);r.skipValue();}r.endObject();result.one&=present.containsAll(Arrays.asList("ExportDamage","AliveCnt","BeatAwakeCnt"));result.two&=present.containsAll(Arrays.asList("ExportDamage","Debarrass","BeatCnt","BeatedCnt","BeatFreidnCnt","BeatAwakeCnt"));result.scores&=present.containsAll(Arrays.asList("ScoreBefore","ScoreAfter"));}r.endArray();return result;}
    static JSONObject battle(JsonReader r)throws Exception{JSONObject row=new JSONObject();String detail="",team="",mateId="",mateName="";boolean scoresBefore=false,scoresAfter=false;Players mine=new Players(),enemy=new Players();r.beginObject();while(r.hasNext()){String key=r.nextName();switch(key){case "Id":case "Result":row.put(key,text(r));break;case "Mode":case "Start":case "Damage":case "Kills":case "Deaths":row.put(key,r.nextLong());break;case "Mvp":row.put(key,r.nextBoolean());break;case "DetailStatus":detail=text(r);break;case "TeamDetailStatus":team=text(r);break;case "AllyUid":mateId=text(r);break;case "AllyName":mateName=text(r);break;case "ScoreBefore":scoresBefore=r.peek()!=JsonToken.NULL;r.skipValue();break;case "ScoreAfter":scoresAfter=r.peek()!=JsonToken.NULL;r.skipValue();break;case "MyTeamPlayers":mine=players(r);break;case "EnemyTeamPlayers":enemy=players(r);break;default:r.skipValue();}}r.endObject();int mode=row.getInt("Mode"),size=mode<20?1:2;boolean complete="ok".equals(detail)&&mine.count==size&&enemy.count==size&&(mode<20?mine.one&&enemy.one:"ok".equals(team)&&(!mateId.isEmpty()||!mateName.isEmpty())&&mine.two&&enemy.two);if(mode==12||mode==22)complete&=scoresBefore&&scoresAfter&&mine.scores&&enemy.scores;return row.put("Complete",complete);}
    static Map<String,JSONObject> read(Context context,JSONObject spec)throws Exception{Map<String,JSONObject> result=new HashMap<>();if(!spec.optBoolean("Incremental",true)&&!"latest".equals(spec.optString("FetchStrategy","full")))return result;AtomicFile file=new AtomicFile(new File(context.getFilesDir(),"battles.json"));if(!file.getBaseFile().exists()&&!new File(file.getBaseFile()+".bak").exists())return result;
        synchronized(LOCK){try(JsonReader r=new JsonReader(new InputStreamReader(file.openRead(),StandardCharsets.UTF_8))){r.beginObject();while(r.hasNext()){if(!"Snapshots".equals(r.nextName())){r.skipValue();continue;}r.beginArray();while(r.hasNext()){String uid="",game="";int season=0;boolean demo=false;List<JSONObject> rows=new ArrayList<>();r.beginObject();while(r.hasNext()){String key=r.nextName();switch(key){case "Uid":uid=text(r);break;case "GameCode":game=text(r);break;case "SeasonCode":season=r.nextInt();break;case "Demo":demo=r.nextBoolean();break;case "Battles":r.beginArray();while(r.hasNext()){if(rows.size()>=150000)throw new IOException("已导入记录超过上限");rows.add(battle(r));}r.endArray();break;default:r.skipValue();}}r.endObject();if(!demo&&uid.equals(spec.getString("Uid"))&&game.equalsIgnoreCase(spec.getString("GameCode"))&&season==spec.getInt("SeasonCode"))for(JSONObject row:rows)result.put(row.getString("Id"),row);}r.endArray();}r.endObject();}return result;}
    }
}
