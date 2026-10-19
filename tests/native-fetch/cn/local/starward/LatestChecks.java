package cn.local.starward;
import org.json.*;import java.util.*;import java.util.concurrent.*;import java.util.concurrent.atomic.*;
public class LatestChecks {
 static void check(boolean b,String s){if(!b)throw new RuntimeException(s);}
 static class Gateway extends FetchChecks.Gateway {
  final Map<Integer,Integer> pages=new ConcurrentHashMap<>();boolean reverse,tie,changed,cap;
  Gateway(){super(0);}
  @Override JSONObject row(int mode,int i)throws Exception{JSONObject r=super.row(mode,i);if(tie&&mode==22&&(i==16||i==18))r.put("StartTime",3217);if(changed&&mode==22&&i==17)r.put("TotalDamage",99);return r;}
  @Override public Object call(String endpoint,JSONObject q)throws Exception{if(!endpoint.equals("battle_list"))return super.call(endpoint,q);int m=Integer.parseInt(q.getString("match_type")),p=q.getInt("page");pages.merge(m,1,Integer::sum);List<JSONObject> eligible=new ArrayList<>();for(int i=19;i>=0;i--){if(cap&&m==22&&i<17)continue;JSONObject r=row(m,i);if(r.getLong("StartTime")<=q.getLong("time_end"))eligible.add(r);}JSONArray result=new JSONArray();int a=(p-1)*3;for(int i=a;i<Math.min(a+3,eligible.size());i++)result.put(eligible.get(i));if(reverse&&m==22&&p==1)result=new JSONArray().put(eligible.get(0)).put(eligible.get(2)).put(eligible.get(1));return result;}
 }
 static JSONObject fingerprint(JSONObject r,boolean complete)throws Exception{return new JSONObject().put("Id",r.getString("BattleId")).put("Mode",r.getInt("BattleType")).put("Start",r.getLong("StartTime")).put("Result",r.getBoolean("BattleResult")?"win":"loss").put("Damage",r.getLong("TotalDamage")).put("Kills",r.getInt("BeatHeroNum")).put("Deaths",r.getInt("DeathHeroNum")).put("Mvp",r.getBoolean("IsMvp")).put("Complete",complete);}
 static JSONObject run(Gateway g,Map<String,JSONObject> known,boolean incremental)throws Exception{ExecutorService pool=Executors.newFixedThreadPool(4);try{return new OfficialFetchEngine(FetchChecks.spec().put("FetchStrategy","latest").put("Incremental",incremental),known,g,new FetchChecks.Observer(),pool,new AtomicBoolean()).run();}finally{pool.shutdownNow();}}
 static JSONObject audit(JSONObject raw,int mode)throws Exception{JSONArray modes=raw.getJSONObject("ListAudit").getJSONArray("Modes");for(int i=0;i<modes.length();i++)if(modes.getJSONObject(i).getInt("Mode")==mode)return modes.getJSONObject(i);throw new Exception("audit not found");}
 public static void main(String[] args)throws Exception{
  Gateway g=new Gateway();JSONObject marker=fingerprint(g.row(22,17),true);Map<String,JSONObject> known=new HashMap<>();known.put(marker.getString("Id"),marker);JSONObject raw=run(g,known,true);
  check(g.pages.get(22)==2&&audit(raw,22).getBoolean("BoundaryReached")&&audit(raw,22).getInt("Count")==3,"exact overlap stops before older pages");
  check(g.pages.get(11)>2&&audit(raw,11).getBoolean("EmptyPageReached"),"mode without local marker uses full scan");
  check(raw.getJSONArray("Matches").length()==62&&!raw.getBoolean("ListComplete")&&raw.getJSONObject("ListAudit").getBoolean("LatestScanComplete"),"partial list clearly distinguished from quick completion");
  for(int i=0;i<raw.getJSONArray("Warnings").length();i++)check(!raw.getJSONArray("Warnings").getString(i).startsWith("[场数核对] 22"),"partial-list count not compared with season total");
  Gateway capped=new Gateway();capped.cap=true;check(audit(run(capped,known,true),22).getBoolean("BoundaryReached")&&capped.pages.get(22)==2,"overlap at empty tail skips historical probes");
  Gateway tied=new Gateway();tied.tie=true;JSONObject tieResult=run(tied,known,true);check(audit(tieResult,22).getInt("Count")==4&&tieResult.getJSONArray("Matches").length()==63,"same second new row on next page retained");
  marker.put("Complete",false);Gateway incomplete=new Gateway();check(run(incomplete,known,true).getJSONArray("Matches").length()==63,"incomplete latest anchor repaired");marker.put("Complete",true);
  check(run(new Gateway(),known,false).getJSONArray("Matches").length()==63,"quick boundary independent of detail skip option");
  Gateway bad=new Gateway();bad.reverse=true;check(run(bad,known,true).getBoolean("ListComplete")&&bad.pages.get(22)>2,"unordered listing falls back to full scan");
  Gateway absent=new Gateway();known.clear();JSONObject noMarker=fingerprint(absent.row(22,17),true);noMarker.put("Id","missing");known.put("missing",noMarker);check(run(absent,known,true).getBoolean("ListComplete")&&absent.pages.get(22)>2,"missing latest ID full scan");
  Gateway changed=new Gateway();changed.changed=true;known.clear();known.put(marker.getString("Id"),marker);check(run(changed,known,true).getJSONArray("Matches").length()==80,"changed latest fingerprint never closes boundary");
  JSONObject empty=run(new Gateway(),new HashMap<>(),true);check(empty.getBoolean("ListComplete")&&empty.getJSONArray("Matches").length()==80,"first-time quick refresh uses full scan");
  System.out.println("PASS native quick refresh: exact-ID stop, per-mode fallback, timestamp ties, incomplete anchor repair, optional skip, missing/changed/unordered fallback, metadata and official count scope.");
 }
}
