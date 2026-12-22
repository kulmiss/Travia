package com.myapk.travia;

import android.app.Activity;
import android.content.ClipData;
import android.content.ContentProvider;
import android.content.ContentValues;
import android.content.Intent;
import android.database.Cursor;
import android.database.MatrixCursor;
import android.net.Uri;
import android.os.ParcelFileDescriptor;
import android.provider.OpenableColumns;
import java.io.File;
import java.io.FileNotFoundException;

/** Lets the app that the player picks read the score picture, and nothing else. */
public final class SharePicture extends ContentProvider {
    public static void open(Activity a, String name, String text) {
        Uri u = Uri.parse("content://" + a.getPackageName() + ".share/" + name);
        Intent i = new Intent(Intent.ACTION_SEND).setType("image/png").putExtra(Intent.EXTRA_STREAM, u).putExtra(Intent.EXTRA_TEXT, text).addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
        i.setClipData(ClipData.newRawUri("", u));
        a.startActivity(Intent.createChooser(i, null));
    }

    private File file(Uri u) throws FileNotFoundException {
        File f = new File(new File(getContext().getExternalCacheDir() != null ? getContext().getExternalCacheDir() : getContext().getCacheDir(), "share"), "travia.png");
        if (!f.exists()) f = new File(new File(getContext().getCacheDir(), "share"), "travia.png");
        if (!"travia.png".equals(u.getLastPathSegment()) || !f.exists()) throw new FileNotFoundException();
        return f;
    }

    @Override public boolean onCreate() { return true; }
    @Override public String getType(Uri u) { return "image/png"; }
    @Override public ParcelFileDescriptor openFile(Uri u, String mode) throws FileNotFoundException { return ParcelFileDescriptor.open(file(u), ParcelFileDescriptor.MODE_READ_ONLY); }
    @Override public Cursor query(Uri u, String[] cols, String s, String[] args, String order) {
        MatrixCursor c = new MatrixCursor(new String[] { OpenableColumns.DISPLAY_NAME, OpenableColumns.SIZE });
        try { c.addRow(new Object[] { "travia.png", file(u).length() }); } catch (FileNotFoundException e) { /* nothing to show */ }
        return c;
    }
    @Override public Uri insert(Uri u, ContentValues v) { return null; }
    @Override public int delete(Uri u, String s, String[] a) { return 0; }
    @Override public int update(Uri u, ContentValues v, String s, String[] a) { return 0; }
}
