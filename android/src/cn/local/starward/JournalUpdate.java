package cn.local.starward;

import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.net.URL;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import javax.net.ssl.HttpsURLConnection;
import org.json.JSONArray;
import org.json.JSONObject;

final class JournalUpdate {
    static final String PAGE = "https://github.com/akabane99/StarwardBattleJournal/releases";
    private static final String API = "https://api.github.com/repos/akabane99/StarwardBattleJournal/releases?per_page=30";
    private static final Pattern APK = Pattern.compile("StarwardBattleJournal-Android-v([0-9]{1,5}\\.[0-9]{1,5}(?:\\.[0-9]{1,5})?)(?:-[0-9]{8})?\\.apk");
    private final String current;
    private volatile String download;

    JournalUpdate(String current) { this.current = current; }
    String downloadUrl() { return download; }

    static long version(String text) {
        if (!text.matches("[0-9]{1,5}\\.[0-9]{1,5}(?:\\.[0-9]{1,5})?")) throw new IllegalArgumentException();
        String[] parts = text.split("\\.");
        return Long.parseLong(parts[0])*10000000000L + Long.parseLong(parts[1])*100000L
            + (parts.length == 3 ? Long.parseLong(parts[2]) : 0);
    }

    String select(JSONArray entries) throws Exception {
        download = null;
        JSONObject best = null;
        long highest = -1, installed = version(current);
        String link = null;
        for (int i=0; i<entries.length(); i++) {
            JSONObject r = entries.optJSONObject(i);
            if (r == null || r.optBoolean("draft") || r.optBoolean("prerelease")) continue;
            String tag = r.optString("tag_name");
            JSONArray assets = r.optJSONArray("assets");
            if (!tag.matches("[A-Za-z0-9][A-Za-z0-9._-]{0,99}") || assets == null) continue;
            for (int j=0; j<assets.length(); j++) {
                JSONObject a = assets.optJSONObject(j);
                if (a == null || !"uploaded".equals(a.optString("state")) || a.optLong("size") <= 0) continue;
                String name = a.optString("name");
                Matcher m = APK.matcher(name);
                String url = PAGE + "/download/" + tag + "/" + name;
                if (!m.matches() || !url.equals(a.optString("browser_download_url"))) continue;
                long v = version(m.group(1));
                if (v <= highest) continue;
                highest = v;
                String date = r.optString("published_at","");
                String notes = r.optString("body","").trim();
                best = new JSONObject().put("number",m.group(1)).put("size",a.optLong("size"))
                    .put("date", date.matches("[0-9]{4}-[0-9]{2}-[0-9]{2}T.*") ? date.substring(0,10) : "")
                    .put("notes",notes.length()>16000 ? notes.substring(0,16000)+"…" : notes)
                    .put("state",v>installed ? "newer" : v==installed ? "same" : "older");
                link = v>installed ? url : null;
            }
        }
        download = link;
        return best == null ? "{\"state\":\"missing\"}" : best.toString();
    }

    String check() {
        download = null;
        HttpsURLConnection c = null;
        try {
            c = (HttpsURLConnection)new URL(API).openConnection();
            c.setUseCaches(false);
            c.setInstanceFollowRedirects(false);
            c.setConnectTimeout(15000);
            c.setReadTimeout(15000);
            c.setRequestProperty("Accept","application/vnd.github+json");
            c.setRequestProperty("User-Agent","StarwardBattleJournal/"+current);
            int status = c.getResponseCode();
            if (status == 403 || status == 429) return "{\"state\":\"limited\"}";
            if (status != 200) throw new IOException();
            try (InputStream in=c.getInputStream(); ByteArrayOutputStream out=new ByteArrayOutputStream()) {
                byte[] block=new byte[16384];
                int n;
                while ((n=in.read(block))!=-1) {
                    if (out.size()+n>4194304) throw new IOException();
                    out.write(block,0,n);
                }
                return select(new JSONArray(out.toString("UTF-8")));
            }
        } catch (Exception e) {
            return "{\"state\":\"error\"}";
        } finally { if (c!=null) c.disconnect(); }
    }
}
