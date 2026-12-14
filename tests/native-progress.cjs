// Exercise the production native progress controller using deterministic widget/bridge doubles.
const fs=require('fs'),path=require('path'),cp=require('child_process'),assert=require('assert/strict');
const repo=path.resolve(__dirname,'..'),jdk=process.argv[2]||process.env.JAVA_HOME;assert(jdk,'Pass JDK path or set JAVA_HOME');
const out=path.join(repo,'.build','native-progress-'+Date.now()),src=path.join(out,'src'),files=[];
function file(name,text){const p=path.join(src,name+'.java');fs.mkdirSync(path.dirname(p),{recursive:true});fs.writeFileSync(p,text);files.push(p);}
file('android/content/DialogInterface','package android.content;public interface DialogInterface {interface OnClickListener {void onClick(DialogInterface d,int w);}}');
file('android/content/SharedPreferences',`package android.content;import java.util.*;public class SharedPreferences {Map<String,String> values=new HashMap<>();public String getString(String k,String fallback){return values.getOrDefault(k,fallback);}public Editor edit(){return new Editor();}public class Editor {public Editor putString(String k,String v){values.put(k,v);return this;}public Editor remove(String k){values.remove(k);return this;}public void apply(){}}}`);
file('android/app/Activity','package android.app;import android.content.*;public class Activity {public static final int MODE_PRIVATE=0;public final SharedPreferences prefs=new SharedPreferences();public SharedPreferences getPreferences(int m){return prefs;}}');
file('android/app/AlertDialog',`package android.app;import android.content.*;public class AlertDialog {public static Builder last;public static class Builder {public String title,message,negativeText;public DialogInterface.OnClickListener negative;public Builder(Activity a){last=this;}public Builder setTitle(String s){title=s;return this;}public Builder setMessage(String s){message=s;return this;}public Builder setPositiveButton(String s,DialogInterface.OnClickListener l){return this;}public Builder setNegativeButton(String s,DialogInterface.OnClickListener l){negativeText=s;negative=l;return this;}public void show(){}}}`);
file('android/text/TextUtils','package android.text;public class TextUtils {public enum TruncateAt {END}}');
file('android/widget/TextView','package android.widget;import android.text.*;public class TextView {public volatile String text="";public boolean single;public void setText(String s){text=s;}public void setSingleLine(boolean b){single=b;}public void setEllipsize(TextUtils.TruncateAt t){}}');
file('android/widget/Button','package android.widget;public class Button extends TextView {}');
file('android/webkit/WebView','package android.webkit;public class WebView {public boolean panel;public volatile int calls;public interface ValueCallback {void onReceiveValue(String s);}public void evaluateJavascript(String code,ValueCallback cb){calls++;if(cb!=null)cb.onReceiveValue(panel?"true":"false");}}');
file('android/os/Looper','package android.os;public class Looper {public static Looper getMainLooper(){return new Looper();}}');
file('android/os/Handler',`package android.os;import java.util.*;import java.util.concurrent.*;public class Handler {static final ScheduledExecutorService queue=Executors.newSingleThreadScheduledExecutor(r->{Thread t=new Thread(r);t.setDaemon(true);return t;});final Map<Runnable,Future<?>> tasks=new ConcurrentHashMap<>();public Handler(Looper l){}public static void sync(Runnable r){try{queue.submit(r).get();}catch(Exception e){throw new RuntimeException(e);}}public void post(Runnable r){postDelayed(r,0);}public void postDelayed(Runnable r,long ms){tasks.put(r,queue.schedule(r,ms,TimeUnit.MILLISECONDS));}public void removeCallbacks(Runnable r){Future<?> f=tasks.remove(r);if(f!=null)f.cancel(false);}}`);
file('cn/local/starward/L10n','package cn.local.starward;public class L10n {static String t(String s){return s;}}');
file('cn/local/starward/OfficialSyncService',`package cn.local.starward;import java.io.*;import java.nio.file.*;import android.app.Activity;public class OfficialSyncService {static File dir;static int stops;static File folder(Activity a){return dir;}static String read(File f)throws Exception{return new String(Files.readAllBytes(f.toPath()),"UTF-8");}static void cancel(Activity a,String id){stops++;}}`);
file('cn/local/starward/ProgressChecks',`package cn.local.starward;
import android.app.*;import android.webkit.*;import android.widget.*;import java.io.*;import java.nio.file.*;import java.util.function.*;import org.json.*;
public class ProgressChecks {
static void check(boolean v,String message){if(!v)throw new AssertionError(message);}
static void waitFor(BooleanSupplier f)throws Exception{long end=System.currentTimeMillis()+4000;while(!f.getAsBoolean()){if(System.currentTimeMillis()>end)throw new AssertionError("progress update timeout");Thread.sleep(20);}}
static String id="00000000-0000-0000-0000-000000000001";
static void status(int slot,String state,String message)throws Exception{Files.write(new File(OfficialSyncService.dir,id+".status.json").toPath(),new JSONObject().put("Id",id).put("Slot",slot).put("State",state).put("Message",message).toString().getBytes("UTF-8"));}
public static void main(String[] args)throws Exception {
 OfficialSyncService.dir=new File(args[0]);OfficialSyncService.dir.mkdirs();Activity a=new Activity();WebView web=new WebView();Button button=new Button();TextView hint=new TextView();OfficialExportProgress p=new OfficialExportProgress(a,web,button,hint,2);
 try {
 p.panelState("选择赛季",false,true);check(button.text.equals("收起进度")&&hint.single,"compact expanded controls");p.panelState("选择赛季",true,true);check(button.text.equals("展开进度"),"collapsed controls");
 final int[] starts={0};web.panel=true;p.openOrStart(()->starts[0]++);check(starts[0]==0,"existing panel must not restart acquisition");web.panel=false;p.panelState("",true,false);p.openOrStart(()->starts[0]++);check(starts[0]==1,"no existing task may start selection");
 p.watch(id);status(1,"running","PRIVATE_OTHER_ACCOUNT");p.resume();Thread.sleep(150);check(!hint.text.contains("PRIVATE_OTHER_ACCOUNT"),"foreign profile status must be ignored");status(2,"running","详情 23 / 100");p.resume();waitFor(()->hint.text.equals("详情 23 / 100"));
 p.openOrStart(()->starts[0]++);check(starts[0]==1&&AlertDialog.last.message.equals("详情 23 / 100"),"return to running task without duplicate start");AlertDialog.last.negative.onClick(null,0);check(OfficialSyncService.stops==1&&hint.text.contains("正在停止"),"native stop targets current task");
 android.os.Handler.sync(()->p.pause());int calls=web.calls;status(2,"done","完成并保存");Thread.sleep(1100);check(calls==web.calls,"paused page must not update WebView");p.resume();waitFor(()->hint.text.equals("完成并保存"));android.os.Handler.sync(()->{});check(a.prefs.getString("export-progress-job","").isEmpty(),"completed task must not persist stale running pointer");
 p.panelState("完成并保存",true,false);p.openOrStart(()->starts[0]++);check(starts[0]==2,"completed panel can close and start next season");
 status(2,"running","重返账号进度");p.watch(id);p.pause();WebView secondWeb=new WebView();Button secondButton=new Button();TextView secondHint=new TextView();OfficialExportProgress second=new OfficialExportProgress(a,secondWeb,secondButton,secondHint,2);
 try{second.resume();waitFor(()->secondHint.text.equals("重返账号进度"));check(secondButton.text.equals("获取进度"),"activity recreation restores saved progress");}finally{second.destroy();}
 android.os.Handler.sync(()->p.destroy());int stoppedCalls=web.calls;Thread.sleep(100);check(stoppedCalls==web.calls,"destroy stops all UI polling");
 System.out.println("PASS native top progress: compact state, existing panel toggle, no duplicate start, profile isolation, actual status files, stop, pause/resume, completion and activity recreation.");
 }finally{p.destroy();}
}}
`);
for(const name of fs.readdirSync(path.join(repo,'tests/native-fetch/org/json')).filter(n=>n.endsWith('.java')))files.push(path.join(repo,'tests/native-fetch/org/json',name));
files.push(path.join(repo,'android/src/cn/local/starward/OfficialExportProgress.java'));
const bin=name=>path.join(jdk,'bin',name+'.exe');let r=cp.spawnSync(bin('javac'),['-encoding','UTF-8','-d',out,...files],{encoding:'utf8'});assert.equal(r.status,0,r.stderr);
r=cp.spawnSync(bin('java'),['-cp',out,'cn.local.starward.ProgressChecks',path.join(out,'jobs')],{encoding:'utf8',timeout:20000});assert.equal(r.status,0,r.stderr);console.log(r.stdout.trim());
