package cn.local.starward;
import org.json.*;import java.util.*;import java.nio.file.*;import android.content.Context;
public class IndexChecks {
 public static void main(String[] args)throws Exception {
  Context context=new Context(Paths.get(args[0]).getParent().toFile());JSONObject spec=new JSONObject().put("Uid","100").put("GameCode","XZY").put("SeasonCode",15).put("Incremental",true);
  Map<String,JSONObject> index=OfficialKnownIndex.read(context,spec);if(index.size()!=80)throw new RuntimeException("index row count");
  long complete=index.values().stream().filter(r->r.optBoolean("Complete")).count();if(complete!=80)throw new RuntimeException("full metrics/scores complete: "+complete);
  spec.put("GameCode","XZYJP");if(!OfficialKnownIndex.read(context,spec).isEmpty())throw new RuntimeException("server isolation");
  spec.put("GameCode","XZY").put("Uid","different");if(!OfficialKnownIndex.read(context,spec).isEmpty())throw new RuntimeException("account isolation");
  spec.put("Uid","100").put("SeasonCode",14);if(!OfficialKnownIndex.read(context,spec).isEmpty())throw new RuntimeException("season isolation");
  spec.put("SeasonCode",15).put("Incremental",false);if(!OfficialKnownIndex.read(context,spec).isEmpty())throw new RuntimeException("optional incremental disabled");
  spec.put("FetchStrategy","latest");if(OfficialKnownIndex.read(context,spec).size()!=80)throw new RuntimeException("boundary index available when detail skip disabled");
  System.out.println("PASS streamed known-record index: all modes, detailed-player completeness, scores, disabled incremental and account/server/season isolation.");
 }
}
