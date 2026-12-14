package cn.local.starward;

import android.content.ContentProvider;
import android.content.ContentValues;
import android.content.Context;
import android.database.Cursor;
import android.database.MatrixCursor;
import android.net.Uri;
import android.graphics.Bitmap;
import android.os.ParcelFileDescriptor;
import android.provider.OpenableColumns;
import java.io.File;
import java.io.FileNotFoundException;
import java.io.FileOutputStream;
import java.io.IOException;
import java.util.UUID;

/** Read-only, per-image grants for the Android Sharesheet. */
public final class BattleImageProvider extends ContentProvider {
    static Uri cache(Context context, Bitmap image) throws IOException {
        File dir = new File(context.getCacheDir(), "battle-pictures");
        if (!dir.isDirectory() && !dir.mkdirs()) throw new IOException("cache");
        File[] entries = dir.listFiles();
        long expiry = System.currentTimeMillis() - 86400000L;
        if (entries != null) for (File entry : entries) {
            if (entry.lastModified() < expiry) entry.delete();
        }
        String name = "Starward-" + UUID.randomUUID() + ".png";
        File file = new File(dir, name);
        try (FileOutputStream out = new FileOutputStream(file)) {
            BattlePictures.writePng(image, out);
        } catch (IOException e) {
            file.delete();
            throw e;
        }
        return new Uri.Builder().scheme("content").authority(context.getPackageName() + ".battleimages")
                .appendPath(name).build();
    }
    private File file(Uri uri) {
        String name = uri.getLastPathSegment();
        if (uri.getPathSegments().size() != 1 || name == null ||
                !name.matches("Starward-[a-f0-9-]{36}\\.png")) throw new IllegalArgumentException("image");
        return new File(new File(getContext().getCacheDir(), "battle-pictures"), name);
    }
    @Override public boolean onCreate() { return true; }
    @Override public String getType(Uri uri) { file(uri); return "image/png"; }
    @Override public ParcelFileDescriptor openFile(Uri uri, String mode) throws FileNotFoundException {
        if (!"r".equals(mode)) throw new FileNotFoundException("read only");
        return ParcelFileDescriptor.open(file(uri), ParcelFileDescriptor.MODE_READ_ONLY);
    }
    @Override public Cursor query(Uri uri, String[] projection, String selection, String[] args, String sort) {
        File file = file(uri);
        String[] columns = projection != null ? projection : new String[]{OpenableColumns.DISPLAY_NAME, OpenableColumns.SIZE};
        MatrixCursor cursor = new MatrixCursor(columns);
        if (file.isFile()) {
            MatrixCursor.RowBuilder row = cursor.newRow();
            for (String column : columns) {
                if (OpenableColumns.DISPLAY_NAME.equals(column)) row.add(file.getName());
                else if (OpenableColumns.SIZE.equals(column)) row.add(file.length());
                else row.add(null);
            }
        }
        return cursor;
    }
    @Override public Uri insert(Uri uri, ContentValues values) { throw new UnsupportedOperationException(); }
    @Override public int update(Uri uri, ContentValues values, String s, String[] args) { throw new UnsupportedOperationException(); }
    @Override public int delete(Uri uri, String s, String[] args) { throw new UnsupportedOperationException(); }
}
