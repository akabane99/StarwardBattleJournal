package cn.local.starward;
import org.json.*;import java.util.*;import java.util.concurrent.*;import java.util.concurrent.atomic.*;import java.nio.file.*;
public class FetchChecks {
 static void check(boolean ok,String s){if(!ok)throw new RuntimeException(s);}
 static JSONObject spec()throws Exception{return new JSONObject().put("Uid","100").put("Name","合成账号").put("GameCode","XZY").put("UiGameCode","XZY").put("Lang","zh-cn").put("SeasonCode",15).put("Token","SECRET_NO_EXPORT").put("Cookie","SECRET_COOKIE").put("Incremental",true);}
 static class Gateway implements OfficialFetchEngine.Gateway {
  final AtomicInteger current=new AtomicInteger(),max=new AtomicInteger(),details=new AtomicInteger();final int latency;boolean auth,denied,catalogUnavailable,catalogScope;
  Gateway(int latency){this.latency=latency;}
  String id(int mode,int i){return "17916127370000"+String.format("%02d%03d",mode,i);}
  JSONObject row(int mode,int i)throws Exception{return new JSONObject().put("BattleId",id(mode,i)).put("BattleType",mode).put("StartTime",1000+mode*100+i).put("BattleResult",i%2==0).put("TotalDamage",10).put("BeatHeroNum",2).put("DeathHeroNum",1).put("IsMvp",false);}
  public Object call(String endpoint,JSONObject q)throws Exception{int n=current.incrementAndGet();max.updateAndGet(v->Math.max(v,n));try{
   Thread.sleep(latency);
   if(endpoint.equals("season_list"))return new JSONArray().put(new JSONObject().put("Code",15).put("Name","S15").put("StartTime",1).put("EndTime",9007199254740991L));
   if(endpoint.equals("battle_list")){check(q.getString("role_id").equals("100"),"account scope");int m=Integer.parseInt(q.getString("match_type"));JSONArray a=new JSONArray();if(q.getInt("page")==1&&q.getLong("time_end")>9000)for(int i=0;i<20;i++)a.put(row(m,i));return a;}
   if(endpoint.equals("battle_seasonsummary"))return new JSONObject().put("T1",new JSONObject().put("ArenaScore",8030).put("TotalCnt",20)).put("T2",new JSONObject().put("ArenaScore",8030).put("TotalCnt",20));
   if(endpoint.equals("roles"))throw new RuntimeException("Account roles endpoint must never be used for character catalog");
   if(endpoint.equals("role_list")){if(catalogScope)return OfficialResponse.decode(endpoint,0,"scope","");if(catalogUnavailable)return OfficialResponse.decode(endpoint,200,"response","{\"code\":401,\"msg\":\"not login\"}");return new JSONArray().put(new JSONObject().put("id",1).put("name","小玲"));}
   details.incrementAndGet();if(auth)throw new OfficialFetchEngine.Failure("login expired",true);if(denied)throw new OfficialFetchEngine.Failure("account changed or denied",false);int m=Integer.parseInt(q.getString("id").substring(14,16));int i=Integer.parseInt(q.getString("id").substring(16));boolean win=i%2==0;
   JSONObject self=member("100",m,true),ally=member("200",m,false),enemy=member("300",m,false),other=member("400",m,false),d=new JSONObject().put("BattleType",m);
   if(m<20)d.put("WinnerDetail",win?self:enemy).put("LoserDetail",win?enemy:self);
   else d.put("WinnerDetails",new JSONArray().put(win?self:enemy).put(win?ally:other)).put("LoserDetails",new JSONArray().put(win?enemy:self).put(win?other:ally));
   return d;
  }finally{current.decrementAndGet();}}
  JSONObject member(String uid,int mode,boolean self)throws Exception{JSONObject user=new JSONObject().put("Id",uid).put("Name",self?"合成账号":"合成玩家").put("LockedDurationRatio",0.1).put("ScoreBefore",8000).put("ScoreAfter",8030),info=new JSONObject().put("RoleId",1).put("Name","小玲").put("ExportDamage",10).put("BeatCnt",2).put("BeatedCnt",1).put("Debarrass",2).put("BeatFreidnCnt",0).put("BeatAwakeCnt",1);return new JSONObject().put("UserInfo",user).put("BattleInfo",info).put("RoleDamageList",new JSONArray().put(new JSONObject().put("RoleId",1).put("Name","小玲"))).put("ExportInfo",new JSONObject().put("DamageCnt",10).put("AliveCnt",1).put("BeatAwakeAneryCnt",1));}
 }
 static class Observer implements OfficialFetchEngine.Observer {
  int saves;AtomicBoolean stop;
  public void checkpoint(JSONObject raw){saves++;check(!raw.toString().contains("SECRET"),"credentials never exported");}
  public void progress(String text){if(stop!=null&&text.startsWith("正在获取详情"))stop.set(true);}
 }
 static JSONObject run(int threads,Gateway gate,Map<String,JSONObject> known,Observer observer,AtomicBoolean stop)throws Exception{ExecutorService pool=Executors.newFixedThreadPool(threads);try{return new OfficialFetchEngine(spec(),known,gate,observer,pool,stop).run();}finally{pool.shutdownNow();}}
 public static void main(String[] args)throws Exception {
  Gateway sequential=new Gateway(20),parallel=new Gateway(20);long before=System.nanoTime();JSONObject first=run(1,sequential,new HashMap<>(),new Observer(),new AtomicBoolean());long one=System.nanoTime()-before;
  before=System.nanoTime();JSONObject raw=run(4,parallel,new HashMap<>(),new Observer(),new AtomicBoolean());long four=System.nanoTime()-before;
  check(first.getJSONArray("Matches").length()==80&&raw.getJSONArray("Matches").length()==80,"all four modes retained");check(raw.getBoolean("ListComplete")&&parallel.max.get()<=4&&parallel.max.get()>1,"bounded concurrency");check(parallel.details.get()==80,"each detail once");Files.write(Paths.get(args[0]),raw.toString().getBytes("UTF-8"));
  Map<String,JSONObject> known=new HashMap<>();JSONObject r=parallel.row(22,0);known.put(r.getString("BattleId"),new JSONObject().put("Id",r.getString("BattleId")).put("Mode",22).put("Start",r.getLong("StartTime")).put("Result","win").put("Damage",10).put("Kills",2).put("Deaths",1).put("Mvp",false).put("Complete",true));
  Gateway inc=new Gateway(0);JSONObject incremental=run(4,inc,known,new Observer(),new AtomicBoolean());check(incremental.getJSONArray("Matches").length()==79&&inc.details.get()==79&&incremental.getJSONObject("Incremental").getInt("Skipped")==1,"skip complete existing detail");
  Gateway catalogDown=new Gateway(0);catalogDown.catalogUnavailable=true;JSONObject recovered=run(4,catalogDown,new HashMap<>(),new Observer(),new AtomicBoolean());check(catalogDown.details.get()==80&&recovered.getBoolean("ListComplete"),"catalog 401 must not abort match collection");check(recovered.opt("Roles")==JSONObject.NULL&&recovered.getJSONArray("Warnings").toString().contains("角色目录"),"unavailable optional catalog recorded without implying expired battle login");Files.write(Paths.get(args[0]+".catalog-unavailable"),recovered.toString().getBytes("UTF-8"));
  Gateway changedCatalog=new Gateway(0);changedCatalog.catalogScope=true;try{run(4,changedCatalog,new HashMap<>(),new Observer(),new AtomicBoolean());throw new RuntimeException("catalog scope change must stop");}catch(OfficialFetchEngine.Failure e){check(!e.auth&&changedCatalog.details.get()==0,"account scope guard retained even for optional catalog");}
  Gateway expired=new Gateway(0);expired.auth=true;AtomicBoolean cancel=new AtomicBoolean();ExecutorService pool=Executors.newFixedThreadPool(4);OfficialFetchEngine engine=new OfficialFetchEngine(spec(),known,expired,new Observer(),pool,cancel);
  try{engine.run();throw new RuntimeException("auth should stop");}catch(OfficialFetchEngine.Failure e){check(e.auth&&engine.partial()!=null,"auth stop retains partial");}finally{pool.shutdownNow();}
  Gateway denied=new Gateway(5);denied.denied=true;try{run(4,denied,known,new Observer(),new AtomicBoolean());throw new RuntimeException("changed account/denial should stop");}catch(OfficialFetchEngine.Failure e){check(!e.auth&&denied.details.get()<80,"non-login fatal failure stops instead of marking every detail missing");}
  AtomicBoolean stopped=new AtomicBoolean();Observer stopping=new Observer();stopping.stop=stopped;try{run(4,new Gateway(5),known,stopping,stopped);throw new RuntimeException("cancel should stop");}catch(InterruptedException expected){}
  JSONObject exact=new JSONObject(OfficialFetchHttp.lossless("{\"Id\":1791612737000000122,\"quoted\":\"12345678901234567\",\"n\":2.5}"));check(exact.getString("Id").equals("1791612737000000122")&&exact.opt("Id") instanceof String,"lossless native numeric IDs");
  System.out.println("PASS native collector: four modes, parallel limit, incremental skip, authentication stop, cancellation, checkpoints, ID precision and no exported credentials. Simulated 20ms API latency: sequential "+one/1000000+"ms / parallel "+four/1000000+"ms.");
 }
}
