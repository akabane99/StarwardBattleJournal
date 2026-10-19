package cn.local.starward;

import org.json.*;
import java.io.*;
import java.util.*;
import java.util.concurrent.*;
import java.util.concurrent.atomic.AtomicBoolean;

/** Native collector: no Activity, WebView, page timers or credentials in the output. */
final class OfficialFetchEngine {
    interface Gateway {Object call(String endpoint,JSONObject query)throws Exception;}
    interface Observer {void progress(String text);void checkpoint(JSONObject raw)throws Exception;}
    static final class Failure extends IOException {final boolean auth;Failure(String text,boolean auth){super(text);this.auth=auth;}}
    private final JSONObject spec;private final Gateway gateway;private final Observer observer;private final ExecutorService workers;private final AtomicBoolean cancelled;
    private final Map<String,JSONObject> known;private final Object lock=new Object();private final Set<String> seen=new HashSet<>();private final Map<Integer,List<JSONObject>> listed=new HashMap<>();
    private final List<Future<?>> futures=new ArrayList<>();private JSONObject raw,incremental;private long lastSave;private int completed,missing;
    OfficialFetchEngine(JSONObject spec,Map<String,JSONObject> known,Gateway gateway,Observer observer,ExecutorService workers,AtomicBoolean cancelled){this.spec=spec;this.known=known;this.gateway=gateway;this.observer=observer;this.workers=workers;this.cancelled=cancelled;}
    void check()throws InterruptedException{if(cancelled.get()||Thread.currentThread().isInterrupted())throw new InterruptedException("已停止获取");}
    Object call(String endpoint,JSONObject query)throws Exception{check();return gateway.call(endpoint,query);}
    private JSONObject query(int mode,long end,int page)throws JSONException{return new JSONObject().put("role_id",spec.getString("Uid")).put("season_code",spec.getInt("SeasonCode")).put("match_type",String.valueOf(mode)).put("time_start",raw.getLong("SeasonStart")).put("time_end",end).put("page",page);}
    private static boolean truth(Object v){return Boolean.TRUE.equals(v)||(v instanceof Number&&((Number)v).doubleValue()==1)||"1".equals(String.valueOf(v))||"true".equals(String.valueOf(v));}
    private static boolean same(JSONObject k,JSONObject r)throws JSONException{Object result=r.opt("BattleResult");if(!Arrays.asList(true,false,1,0,"1","0","true","false").contains(result)&&!(result instanceof Number&&(((Number)result).doubleValue()==0||((Number)result).doubleValue()==1)))return false;return k.getInt("Mode")==r.getInt("BattleType")&&k.getLong("Start")==r.getLong("StartTime")&&k.getString("Result").equals(truth(r.opt("BattleResult"))?"win":"loss")&&k.getLong("Damage")==r.optLong("TotalDamage")&&k.getInt("Kills")==r.optInt("BeatHeroNum")&&k.getInt("Deaths")==r.optInt("DeathHeroNum")&&k.getBoolean("Mvp")==truth(r.opt("IsMvp"));}
    static final class Boundary {
        final Map<String,JSONObject> anchors=new HashMap<>();final Set<String> found=new HashSet<>();long time,previous=Long.MAX_VALUE;boolean enabled,reached;String fallback="";
        Boundary(Map<String,JSONObject> known,int mode,long start,long end,boolean requested)throws JSONException{if(!requested)return;for(JSONObject row:known.values())if(row.getInt("Mode")==mode&&row.getLong("Start")>=start&&row.getLong("Start")<=end)time=Math.max(time,row.getLong("Start"));for(Map.Entry<String,JSONObject> e:known.entrySet())if(e.getValue().getInt("Mode")==mode&&e.getValue().getLong("Start")==time)anchors.put(e.getKey(),e.getValue());enabled=time>0&&!anchors.isEmpty();if(!enabled)fallback="没有本地记录，完整扫描";}
        boolean page(JSONArray rows)throws JSONException{if(!enabled)return false;if(rows.length()==0){reached=found.size()==anchors.size();return reached;}long last=previous;for(int i=0;i<rows.length();i++){JSONObject row=rows.getJSONObject(i);long t=row.getLong("StartTime");if(t>last){enabled=false;fallback="官网列表顺序异常，完整扫描";return false;}last=t;}previous=last;for(int i=0;i<rows.length();i++){JSONObject row=rows.getJSONObject(i),anchor=anchors.get(row.optString("BattleId"));if(anchor!=null&&same(anchor,row))found.add(row.getString("BattleId"));}if(last<time){if(found.size()==anchors.size()){reached=true;return true;}enabled=false;fallback="未找到本地最新记录重合，完整扫描";}return false;}
    }
    private final Map<Integer,Boundary> boundaries=new ConcurrentHashMap<>();
    private boolean latest(){return "latest".equals(spec.optString("FetchStrategy","full"));}
    private void totals(int mode,JSONObject audit)throws JSONException{ synchronized(lock){List<JSONObject> rows=listed.get(mode);long first=Long.MAX_VALUE,last=0;for(JSONObject r:rows){long t=r.getLong("StartTime");first=Math.min(first,t);last=Math.max(last,t);}audit.put("Count",rows.size()).put("FirstTime",rows.isEmpty()?JSONObject.NULL:first).put("LastTime",rows.isEmpty()?JSONObject.NULL:last);}}
    private boolean range(int mode,long end,JSONObject audit,JSONArray first)throws Exception{
        for(int page=1;page<=10000;page++){check();observer.progress("读取列表："+mode+" / 第 "+page+" 页");Object response=page==1&&first!=null?first:call("battle_list",query(mode,end,page));if(!(response instanceof JSONArray))throw new IOException("官网列表结构发生变化");JSONArray list=(JSONArray)response;int added=0;
            synchronized(lock){audit.getJSONArray("Pages").put(new JSONObject().put("Page",page).put("TimeEnd",end).put("Count",list.length()).put("Added",0));}
            if(list.length()==0){Boundary b=boundaries.get(mode);boolean matched=b!=null&&b.page(list);if(matched)synchronized(lock){audit.put("BoundaryTime",b.time).put("BoundaryReached",true);}return !matched;}
            for(int i=0;i<list.length();i++){JSONObject row=list.getJSONObject(i);long t=row.getLong("StartTime");if(row.optString("BattleId").isEmpty()||row.getInt("BattleType")!=mode||t<raw.getLong("SeasonStart")||t>end)throw new IOException("官网返回了错误模式、时间范围或缺少 ID 的记录");}
            Boundary boundary=boundaries.get(mode);boolean stop=boundary!=null&&boundary.page(list);if(boundary!=null)synchronized(lock){audit.put("BoundaryTime",boundary.time).put("BoundaryReached",stop).put("Fallback",boundary.fallback);}

            for(int i=0;i<list.length();i++){JSONObject row=list.getJSONObject(i);String id=row.optString("BattleId");long start=row.getLong("StartTime");if(id.isEmpty()||row.getInt("BattleType")!=mode||start<raw.getLong("SeasonStart")||start>end)throw new IOException("官网返回了错误模式、时间范围或缺少 ID 的记录");
                if(stop&&start<boundary.time)continue;
                synchronized(lock){if(!seen.add(id))continue;if(seen.size()>150000)throw new IOException("对局数量超过上限");added++;row.put("BattleId",id);listed.get(mode).add(row);JSONObject k=known.get(id);if(spec.optBoolean("Incremental",true)&&k!=null&&k.optBoolean("Complete")&&same(k,row)){incremental.put("Skipped",incremental.getInt("Skipped")+1);continue;}String counter=k==null?"NewRecords":"RetriedDetails";incremental.put(counter,incremental.getInt(counter)+1);raw.getJSONArray("Matches").put(new JSONObject().put("Row",row).put("Detail",JSONObject.NULL).put("Error",""));}
            }
            synchronized(lock){JSONArray pages=audit.getJSONArray("Pages");pages.getJSONObject(pages.length()-1).put("Added",added);}
            if(stop){observer.progress("已与本地最新记录重合："+mode+"，停止该模式翻页");save(true);return false;}
            if(added==0)throw new IOException("官网重复返回同一页，当前列表不完整");save(false);
        }throw new IOException("列表达到分页上限，当前数据不完整");
    }
    private void mode(int mode,JSONObject audit,long end)throws Exception{
        boundaries.put(mode,new Boundary(known,mode,raw.getLong("SeasonStart"),end,latest()));boolean empty=range(mode,end,audit,null);synchronized(lock){audit.put("EmptyPageReached",empty);}
        if(audit.optBoolean("BoundaryReached")){totals(mode,audit);return;}
        for(int attempt=0;attempt<20;attempt++){check();long earliest; synchronized(lock){List<JSONObject> rows=listed.get(mode);if(rows.isEmpty())break;earliest=Long.MAX_VALUE;for(JSONObject r:rows)earliest=Math.min(earliest,r.getLong("StartTime"));}if(earliest<=raw.getLong("SeasonStart"))break;
            long earlier=earliest-1;try{Object value=call("battle_list",query(mode,earlier,1));if(!(value instanceof JSONArray))throw new IOException("较早时间段列表结构发生变化");JSONArray older=(JSONArray)value;synchronized(lock){audit.getJSONArray("EarlierProbes").put(new JSONObject().put("TimeStart",raw.getLong("SeasonStart")).put("TimeEnd",earlier).put("FirstPageCount",older.length()));}if(older.length()==0)break;boolean invalid=false;for(int i=0;i<older.length();i++){long t=older.getJSONObject(i).getLong("StartTime");if(t>earlier||t<raw.getLong("SeasonStart")){invalid=true;break;}}if(invalid){warn("较早时间段复核：官网未遵循时间筛选，未合并这些返回记录。");break;}range(mode,earlier,audit,older);if(attempt==19)warn("较早时间段补查达到次数上限，仍不能确认整季覆盖。");}
            catch(Exception e){if(e instanceof InterruptedException||(e instanceof Failure))throw e;warn("较早时间段复核未完成："+e.getMessage());break;}
        }
        totals(mode,audit);
    }
    private void warn(String message)throws JSONException{synchronized(lock){raw.getJSONArray("Warnings").put(message);}}
    private void save(boolean force)throws Exception{synchronized(lock){long now=System.currentTimeMillis();if(!force&&now-lastSave<30000)return;observer.checkpoint(raw);lastSave=now;}}
    JSONObject run()throws Exception{
        try{
            observer.progress("正在读取赛季与已导入记录…");Object value=call("season_list",new JSONObject());if(!(value instanceof JSONArray))throw new IOException("官网赛季列表结构发生变化");JSONObject season=null;JSONArray seasons=(JSONArray)value;long now=System.currentTimeMillis()/1000;
            for(int i=0;i<seasons.length();i++){JSONObject s=seasons.getJSONObject(i);if(s.getInt("Code")==spec.getInt("SeasonCode")&&s.getLong("StartTime")<=now&&s.getLong("EndTime")>s.getLong("StartTime"))season=s;}if(season==null)throw new IOException("所选赛季不在官网可查询列表中");
            raw=new JSONObject().put("Format","XZY-RawBattleStats").put("Version",1).put("Uid",spec.getString("Uid")).put("Name",spec.optString("Name")).put("GameCode",spec.getString("GameCode")).put("SeasonCode",season.getInt("Code")).put("SeasonName",season.getString("Name")).put("SeasonStart",season.getLong("StartTime")).put("SeasonEnd",season.getLong("EndTime")).put("DataAsOf",now).put("ListComplete",false).put("Warnings",new JSONArray()).put("OfficialSummary",JSONObject.NULL).put("Roles",JSONObject.NULL).put("Matches",new JSONArray());
            incremental=new JSONObject().put("Enabled",spec.optBoolean("Incremental",true)).put("Compared",known.size()).put("Skipped",0).put("NewRecords",0).put("RetriedDetails",0);raw.put("Incremental",incremental);
            JSONArray audits=new JSONArray();raw.put("ListAudit",new JSONObject().put("Version",1).put("Strategy",latest()?"latest-overlap":"per-mode-until-empty-plus-earlier-range").put("LatestScanComplete",false).put("Modes",audits));final long end=Math.min(now,season.getLong("EndTime"));
            for(final int m:new int[]{11,12,21,22}){listed.put(m,new ArrayList<JSONObject>());JSONObject audit=new JSONObject().put("Mode",m).put("Pages",new JSONArray()).put("EarlierProbes",new JSONArray()).put("EmptyPageReached",false);audits.put(audit);}
            for(int i=0;i<audits.length();i++){final JSONObject audit=audits.getJSONObject(i);final int m=audit.getInt("Mode");futures.add(workers.submit(()->{try{mode(m,audit,end);}catch(Exception e){throw new CompletionException(e);}}));}
            for(Future<?> f:futures)await(f);futures.clear();boolean complete=true;for(int i=0;i<audits.length();i++)complete&=audits.getJSONObject(i).optBoolean("EmptyPageReached");raw.put("ListComplete",complete);save(true);
            try{raw.put("OfficialSummary",call("battle_seasonsummary",new JSONObject().put("role_id",spec.getString("Uid")).put("season_code",season.getInt("Code"))));raw.put("OfficialSummaryAsOf",System.currentTimeMillis()/1000);}catch(Exception e){if(e instanceof InterruptedException||(e instanceof Failure))throw e;warn("官方赛季汇总未取得，统计以逐场记录为准。"+e.getMessage());}
            // role_list is the playable-character catalog. roles is a separate authenticated
            // account endpoint; its rejection must not prevent match details from being fetched.
            try{raw.put("Roles",call("role_list",new JSONObject()));}catch(Exception e){if(e instanceof InterruptedException||(e instanceof Failure))throw e;warn("角色目录未取得，将尝试使用详情中的角色字段。"+e.getMessage());}
            JSONObject summary=raw.optJSONObject("OfficialSummary");for(int i=0;i<audits.length();i++){JSONObject audit=audits.getJSONObject(i);int m=audit.getInt("Mode");JSONObject total=summary==null?null:summary.optJSONObject(m==12?"T1":m==22?"T2":"");if(total!=null&&total.has("TotalCnt")){int n=total.getInt("TotalCnt");audit.put("OfficialCount",n);if(!audit.optBoolean("BoundaryReached")&&n!=audit.getInt("Count"))warn("[场数核对] "+m+"：官网汇总 "+n+" 场，逐场列表 "+audit.getInt("Count")+" 场。分页结束不代表整季记录齐全。");}else audit.put("OfficialCount",JSONObject.NULL);}
            final JSONArray matches=raw.getJSONArray("Matches");CompletionService<Void> completion=new ExecutorCompletionService<>(workers);int submitted=0,finished=0,inflight=0;while(finished<matches.length()){check();while(submitted<matches.length()&&inflight<4){final JSONObject match=matches.getJSONObject(submitted++);futures.add(completion.submit(()->{check();try{Object detail=call(match.getJSONObject("Row").getInt("BattleType")<20?"battle_detail1v1":"battle_detail2v2",new JSONObject().put("id",match.getJSONObject("Row").getString("BattleId")));if(!(detail instanceof JSONObject))throw new IOException("官网详情结构发生变化");check();synchronized(lock){match.put("Detail",detail);}}catch(Exception e){synchronized(lock){match.put("Error",e.getMessage()==null?"详情暂未取得":e.getMessage());missing++;}if(e instanceof InterruptedException||(e instanceof Failure))throw e;}return null;}));inflight++;}
                await(completion.take());inflight--;finished++;completed=finished;observer.progress("正在获取详情 "+finished+" / "+matches.length()+" · 已跳过 "+incremental.getInt("Skipped")+" 场");save(false);
            }
            if(missing>0)warn(missing+" 场详情暂未取得，可再次增量获取补齐。");raw.getJSONObject("ListAudit").put("LatestScanComplete",latest());if(latest())warn("快速刷新战绩已完成；历史缺口和旧详情可使用全量刷新战绩补查。");save(true);return raw;
        }catch(Exception e){cancelled.set(true);for(Future<?> f:futures)f.cancel(true);synchronized(lock){if(raw!=null){raw.getJSONArray("Warnings").put("后台获取未完成："+(e.getMessage()==null?"已停止":e.getMessage()));try{observer.checkpoint(raw);}catch(Exception ignored){}}}throw e;}
    }
    private static void await(Future<?> future)throws Exception{try{future.get();}catch(ExecutionException e){Throwable cause=e.getCause();while(cause instanceof CompletionException&&cause.getCause()!=null)cause=cause.getCause();if(cause instanceof Exception)throw (Exception)cause;throw new IOException("获取失败",cause);}}
    JSONObject partial(){synchronized(lock){try{return raw==null?null:new JSONObject(raw.toString());}catch(JSONException e){return null;}}}
}
