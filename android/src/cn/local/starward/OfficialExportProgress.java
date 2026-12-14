package cn.local.starward;

import android.app.Activity;
import android.app.AlertDialog;
import android.os.Handler;
import android.os.Looper;
import android.text.TextUtils;
import android.webkit.WebView;
import android.widget.Button;
import android.widget.TextView;
import org.json.JSONObject;
import java.io.File;
import java.util.Arrays;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

/** Keeps export controls outside the official page; background work owns its own lifetime. */
final class OfficialExportProgress {
    private final Activity activity;
    private final WebView web;
    private final Button button;
    private final TextView hint;
    private final int slot;
    private final Handler main = new Handler(Looper.getMainLooper());
    private final ExecutorService reader = Executors.newSingleThreadExecutor();
    private String job = "", message = "", state = "queued";
    private boolean resumed, destroyed, panel, collapsed = true, stopping;
    private final Runnable poll = () -> readStatus();

    OfficialExportProgress(Activity activity, WebView web, Button button, TextView hint, int slot) {
        this.activity = activity;
        this.web = web;
        this.button = button;
        this.hint = hint;
        this.slot = slot;
        String saved = activity.getPreferences(Activity.MODE_PRIVATE).getString("export-progress-job", "");
        if (validId(saved)) job = saved;
    }

    private static boolean validId(String id) { return id != null && id.matches("[0-9a-f-]{36}"); }
    private boolean active() { return Arrays.asList("queued", "running").contains(state); }

    void panelState(String text, boolean minimized, boolean exists) {
        if (destroyed) return;
        panel = exists;
        collapsed = minimized;
        if (job.isEmpty()) message = text == null ? "" : text.substring(0, Math.min(500, text.length()));
        if (!exists && !active()) clearJob();
        render();
    }

    void watch(String id) {
        if (destroyed || !validId(id)) return;
        job = id;
        state = "queued";
        stopping = false;
        message = "后台获取已开始";
        activity.getPreferences(Activity.MODE_PRIVATE).edit().putString("export-progress-job", id).apply();
        render();
        schedule();
    }

    void openOrStart(Runnable start) {
        if (destroyed) return;
        web.evaluateJavascript("(function(){var p=window.__xzyExportPanel;if(p&&document.getElementById('xzy-season-export-progress')){p.toggle();return true;}return false;})()", value -> {
            if (destroyed || "true".equals(value)) return;
            panel = false;
            if (job.isEmpty()) { render(); start.run(); return; }
            AlertDialog.Builder dialog = new AlertDialog.Builder(activity)
                .setTitle(L10n.t("战绩获取进度"))
                .setMessage(L10n.t(message))
                .setPositiveButton(L10n.t("收起"), (d, w) -> {});
            if (active()) dialog.setNegativeButton(L10n.t("停止后台获取"), (d, w) -> stop());
            else dialog.setNegativeButton(L10n.t("选择赛季并获取"), (d, w) -> { clearJob(); render(); start.run(); });
            dialog.show();
        });
    }

    private void stop() {
        if (!job.isEmpty() && active() && !stopping) {
            stopping = true;
            OfficialSyncService.cancel(activity, job);
            message = "正在停止，已取得记录会保留。";
            render();
        }
    }

    private void render() {
        button.setText(L10n.t(panel ? (collapsed ? "展开进度" : "收起进度") : (!job.isEmpty() ? "获取进度" : "获取战绩")));
        if (panel || !job.isEmpty()) {
            hint.setSingleLine(true);
            hint.setEllipsize(TextUtils.TruncateAt.END);
            hint.setText(L10n.t(message));
        } else {
            hint.setSingleLine(true);
            hint.setEllipsize(TextUtils.TruncateAt.END);
        }
    }

    void resume() { resumed = true; schedule(); }
    void pause() { resumed = false; main.removeCallbacks(poll); }
    void destroy() { destroyed = true; pause(); reader.shutdownNow(); }

    private void schedule() {
        main.removeCallbacks(poll);
        if (resumed && !destroyed && !job.isEmpty()) main.post(poll);
    }

    private void clearJob() {
        job = "";
        activity.getPreferences(Activity.MODE_PRIVATE).edit().remove("export-progress-job").apply();
        main.removeCallbacks(poll);
    }

    private void readStatus() {
        if (!resumed || destroyed || job.isEmpty()) return;
        final String id = job;
        reader.execute(() -> {
            JSONObject status = null;
            try {
                File file = new File(OfficialSyncService.folder(activity), id + ".status.json");
                if (file.exists()) {
                    JSONObject row = new JSONObject(OfficialSyncService.read(file));
                    if (id.equals(row.optString("Id")) && row.optInt("Slot") == slot) status = row;
                } else {
                    File result = new File(OfficialSyncService.folder(activity), id + ".result.json");
                    if (result.exists()) {
                        JSONObject row = new JSONObject(OfficialSyncService.read(result));
                        if (id.equals(row.optString("Id"))) status = row.put("State", row.optBoolean("Success") ? "done" : "failed");
                    }
                }
            } catch (Exception ignored) { /* An atomic replacement may be in progress; retry. */ }
            final JSONObject row = status;
            main.post(() -> {
                if (destroyed || !resumed || !id.equals(job)) return;
                if (row != null) {
                    state = row.optString("State");
                    if (!stopping || !active()) message = row.optString("Message");
                    render();
                    // The page overlay can be opened again, but never covers the page automatically.
                    web.evaluateJavascript("if(window.__xzyExportPanel)window.__xzyExportPanel.background(" + JSONObject.quote(message) + "," + (!active()) + ");", null);
                    if (!active()) activity.getPreferences(Activity.MODE_PRIVATE).edit().remove("export-progress-job").apply();
                }
                main.removeCallbacks(poll);
                if (active()) main.postDelayed(poll, 1000);
            });
        });
    }
}
