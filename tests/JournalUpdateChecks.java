package cn.local.starward;
import java.nio.file.*;
import org.json.*;

// Host test using org.json. The app itself uses Android's built-in implementation.
public final class JournalUpdateChecks {
    static JSONObject release(String version) throws Exception {
        String name="StarwardBattleJournal-Android-v"+version+".apk";
        JSONObject asset=new JSONObject().put("name",name).put("state","uploaded").put("size",800000)
            .put("browser_download_url",JournalUpdate.PAGE+"/download/v2/"+name);
        return new JSONObject().put("tag_name","v2").put("assets",new JSONArray().put(asset));
    }
    static void check(boolean ok) { if(!ok) throw new AssertionError(); }
    public static void main(String[] args) throws Exception {
        JournalUpdate u=new JournalUpdate("1.53.0");
        JSONArray entries=new JSONArray().put(release("1.9")).put(release("1.100.0-20261214"))
            .put(release("1.99")).put(release("2.0").put("draft",true)).put(release("3.0").put("prerelease",true));
        check(new JSONObject(u.select(entries)).getString("state").equals("newer"));
        check(u.downloadUrl().equals(JournalUpdate.PAGE+"/download/v2/StarwardBattleJournal-Android-v1.100.0-20261214.apk"));
        check(new JSONObject(u.select(new JSONArray().put(release("1.53")))).getString("state").equals("same"));
        check(u.downloadUrl()==null);
        JSONObject bad=release("2.1");
        bad.getJSONArray("assets").getJSONObject(0).put("browser_download_url","https://example.org/not-a-release");
        check(new JSONObject(u.select(new JSONArray().put(bad).put(release("2.0-beta")).put(release("2.1").put("tag_name","..")))).getString("state").equals("missing"));
        check(u.downloadUrl()==null);
        if(args.length>0){
            JSONArray live=new JSONArray(new String(Files.readAllBytes(Paths.get(args[0])),"UTF-8"));
            JSONObject r=new JSONObject(u.select(live));
            check(r.getString("state").equals("older")&&u.downloadUrl()==null);
            System.out.println("Actual release "+r.getString("number")+" "+r.getString("date")+" "+r.getLong("size"));
            JournalUpdate old=new JournalUpdate("1.13");
            old.select(live);
            check(old.downloadUrl().endsWith("-Android-v1.38.apk"));
        }
        System.out.println("PASS Android platform, stable releases, numeric versions, download URL and downgrade checks");
    }
}
