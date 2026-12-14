package cn.local.starward;

import android.Manifest;
import android.app.Activity;
import android.content.ClipData;
import android.content.ContentResolver;
import android.content.ContentValues;
import android.content.Intent;
import android.content.pm.PackageManager;
import android.graphics.Bitmap;
import android.graphics.Rect;
import android.net.Uri;
import android.os.Build;
import android.os.Environment;
import android.provider.MediaStore;
import android.graphics.Canvas;
import android.view.PixelCopy;
import android.webkit.WebView;
import java.util.function.BiConsumer;
import java.io.File;
import java.io.IOException;
import java.io.OutputStream;
import java.util.UUID;
import java.util.concurrent.Executor;
import java.util.function.Consumer;

final class BattlePictures {
    static final int WRITE_PERMISSION = 214;
    private final Activity activity;
    private final Executor worker;
    private final BiConsumer<String, String> finish;
    private int session, written;
    private Bitmap picture, awaitingPermission;

    BattlePictures(Activity activity, Executor worker, BiConsumer<String, String> finish) {
        this.activity = activity;
        this.worker = worker;
        this.finish = finish;
    }

    void cancel(int id) {
        if (session != id) return;
        if (picture != null) picture.recycle();
        picture = null;
        session = written = 0;
    }
    void close() {
        cancel(session);
        if (awaitingPermission != null) awaitingPermission.recycle();
        awaitingPermission = null;
    }
    void capture(WebView web, int id, int offset, int total, int x, int y, int width, int height,
                 int viewportWidth, int viewportHeight, Consumer<String> result) {
        if (offset == 0) {
            cancel(session);
            session = id;
        }
        if (id != session || offset != written || offset < 0 || width <= 0 || height <= 0 ||
                total <= 0 || (long)width * total > 16000000 || (long)offset + height > total ||
                viewportWidth <= 0 || viewportHeight <= 0 ||
                !web.isShown() || web.getWidth() == 0 || web.getHeight() == 0) {
            result.accept("CAPTURE_BOUNDS");
            return;
        }
        // Browser viewport pixels can differ from the native View dimensions under display scaling.
        Rect region = new Rect(
                edge(x, viewportWidth, web.getWidth()), edge(y, viewportHeight, web.getHeight()),
                edge((long)x + width, viewportWidth, web.getWidth()), edge((long)y + height, viewportHeight, web.getHeight()));
        if (region.isEmpty()) { result.accept("CAPTURE_REGION"); return; }
        class Tile {
            boolean done, started;
            final Runnable fallback = () -> draw();
            void accept(Bitmap tile) {
                done = true;
                web.removeCallbacks(fallback);
                if (session != id || activity.isDestroyed()) { tile.recycle(); return; }
                try {
                    if (offset == 0 && height == total) picture = tile;
                    else {
                        if (picture == null) picture = Bitmap.createBitmap(width, total, Bitmap.Config.ARGB_8888);
                        Canvas canvas = new Canvas(picture);
                        canvas.drawBitmap(tile, null, new Rect(0, offset, width, offset + height), null);
                    }
                    written += height;
                    result.accept("");
                } catch (RuntimeException | OutOfMemoryError e) { result.accept("CAPTURE_BITMAP"); }
                finally { if (picture != tile) tile.recycle(); }
            }
            boolean expired() { return done || session != id || activity.isDestroyed(); }
            void draw() {
                if (expired()) return;
                Bitmap tile = null;
                try {
                    tile = Bitmap.createBitmap(width, height, Bitmap.Config.ARGB_8888);
                    Canvas canvas = new Canvas(tile);
                    canvas.scale(width / (float)region.width(), height / (float)region.height());
                    canvas.translate(-region.left - web.getScrollX(), -region.top - web.getScrollY());
                    web.draw(canvas);
                    accept(tile);
                } catch (RuntimeException | OutOfMemoryError e) {
                    if (tile != null && !tile.isRecycled()) tile.recycle();
                    done = true;
                    result.accept("WEBVIEW_DRAW");
                }
            }
            void copy() {
                if (expired() || started) return;
                started = true;
                Bitmap tile;
                try { tile = Bitmap.createBitmap(width, height, Bitmap.Config.ARGB_8888); }
                catch (OutOfMemoryError e) { done = true; result.accept("CAPTURE_MEMORY"); return; }
                int[] origin = new int[2];
                web.getLocationInWindow(origin);
                Rect inWindow = new Rect(region);
                inWindow.offset(origin[0], origin[1]);
                try {
                    PixelCopy.request(activity.getWindow(), inWindow, tile, status -> {
                        if (expired()) { tile.recycle(); return; }
                        if (status == PixelCopy.SUCCESS) accept(tile);
                        else { tile.recycle(); draw(); }
                    }, web.getHandler());
                } catch (RuntimeException e) { tile.recycle(); draw(); }
            }
        }
        Tile tile = new Tile();
        web.postDelayed(tile.fallback, 1800);
        try {
            web.postVisualStateCallback(id, new WebView.VisualStateCallback() {
                @Override public void onComplete(long requestId) {
                    web.postOnAnimation(() -> web.postOnAnimation(tile::copy));
                }
            });
        } catch (RuntimeException e) { tile.draw(); }
    }
    private static int edge(long value, int cssPixels, int viewPixels) {
        double fraction = Math.max(0, Math.min(1, value / (double)cssPixels));
        return (int)Math.round(fraction * viewPixels);
    }

    void start(String action, int id) {
        if (id != session || picture == null || written != picture.getHeight() ||
                !("save".equals(action) || "share".equals(action))) {
            cancel(id);
            finish.accept("无法生成或导出对局图片", "IMAGE_INCOMPLETE");
            return;
        }
        Bitmap image = picture;
        picture = null;
        cancel(id);
        if ("save".equals(action) && Build.VERSION.SDK_INT < 29 &&
                activity.checkSelfPermission(Manifest.permission.WRITE_EXTERNAL_STORAGE) != PackageManager.PERMISSION_GRANTED) {
            awaitingPermission = image;
            activity.requestPermissions(new String[]{Manifest.permission.WRITE_EXTERNAL_STORAGE}, WRITE_PERMISSION);
            return;
        }
        write(action, image);
    }
    void permissionResult(boolean granted) {
        Bitmap image = awaitingPermission;
        awaitingPermission = null;
        if (image == null) return;
        if (granted) write("save", image);
        else {
            image.recycle();
            finish.accept("需要存储权限才能保存到相册", "ALBUM_PERMISSION");
        }
    }
    private void write(String action, Bitmap image) {
        worker.execute(() -> {
            try {
                if (action.equals("save")) {
                    save(image);
                    finish.accept("已保存到相册 Starward", "");
                } else {
                    Uri uri = BattleImageProvider.cache(activity, image);
                    activity.runOnUiThread(() -> share(uri));
                }
            } catch (Exception | OutOfMemoryError e) {
                finish.accept(action.equals("save") ? "相册写入失败" : "分享图片写入失败",
                        (action.equals("save") ? "ALBUM_" : "SHARE_") + e.getClass().getSimpleName());
            } finally { image.recycle(); }
        });
    }
    static void writePng(Bitmap image, OutputStream out) throws IOException {
        if (!image.compress(Bitmap.CompressFormat.PNG, 100, out)) throw new IOException("PNG");
    }
    private void share(Uri uri) {
        if (activity.isDestroyed() || activity.isFinishing()) return;
        Intent send = new Intent(Intent.ACTION_SEND).setType("image/png");
        send.putExtra(Intent.EXTRA_STREAM, uri);
        send.setClipData(ClipData.newRawUri("PNG", uri));
        send.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
        try {
            activity.startActivity(Intent.createChooser(send, L10n.t("分享图片")));
            finish.accept("", "");
        } catch (RuntimeException e) {
            finish.accept("无法打开系统分享菜单", "SHARE_CHOOSER");
        }
    }
    private void save(Bitmap image) throws IOException {
        String name = "Starward-" + UUID.randomUUID() + ".png";
        ContentValues values = new ContentValues();
        values.put(MediaStore.Images.Media.DISPLAY_NAME, name);
        values.put(MediaStore.Images.Media.MIME_TYPE, "image/png");
        if (Build.VERSION.SDK_INT >= 29) {
            values.put(MediaStore.Images.Media.RELATIVE_PATH, Environment.DIRECTORY_PICTURES + "/Starward");
            values.put(MediaStore.Images.Media.IS_PENDING, 1);
        } else {
            File dir = new File(Environment.getExternalStoragePublicDirectory(Environment.DIRECTORY_PICTURES), "Starward");
            if (!dir.isDirectory() && !dir.mkdirs()) throw new IOException("Pictures");
            values.put(MediaStore.Images.Media.DATA, new File(dir, name).getAbsolutePath());
        }
        ContentResolver store = activity.getContentResolver();
        Uri uri = store.insert(MediaStore.Images.Media.EXTERNAL_CONTENT_URI, values);
        if (uri == null) throw new IOException("MediaStore");
        boolean complete = false;
        try {
            try (OutputStream out = store.openOutputStream(uri)) {
                if (out == null) throw new IOException("write");
                writePng(image, out);
            }
            if (Build.VERSION.SDK_INT >= 29) {
                values.clear();
                values.put(MediaStore.Images.Media.IS_PENDING, 0);
                if (store.update(uri, values, null, null) != 1) throw new IOException("publish");
            }
            complete = true;
        } finally {
            if (!complete) store.delete(uri, null, null);
        }
    }
}
