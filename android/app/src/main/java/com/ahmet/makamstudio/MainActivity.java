package com.ahmet.makamstudio;

import android.Manifest;
import android.app.Activity;
import android.app.AlertDialog;
import android.content.ClipData;
import android.content.ContentValues;
import android.content.Intent;
import android.content.pm.PackageInfo;
import android.content.pm.PackageManager;
import android.database.Cursor;
import android.net.Uri;
import android.os.Bundle;
import android.os.Environment;
import android.provider.MediaStore;
import android.util.Base64;
import android.view.WindowManager;
import android.webkit.JavascriptInterface;
import android.webkit.JsResult;
import android.webkit.PermissionRequest;
import android.webkit.RenderProcessGoneDetail;
import android.webkit.ValueCallback;
import android.webkit.WebChromeClient;
import android.webkit.WebResourceRequest;
import android.webkit.WebResourceResponse;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import android.widget.Toast;
import java.io.File;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.net.HttpURLConnection;
import java.net.URL;
import java.security.MessageDigest;
import java.util.HashMap;
import java.util.Map;

/** Web sürümünü telefonda çalıştırır; dosya seçme, kaydetme, mikrofon ve geri tuşunu Android'e bağlar. */
public class MainActivity extends Activity {
    /** Android'in uygulama içi dosyalar için ayırdığı adres; internete çıkmaz. */
    private static final String HOST = "appassets.androidplatform.net", HOME = "https://" + HOST + "/site/index.html";
    private static final String CDN = "https://cdn.jsdelivr.net/npm/", FOLDER = "Makam Studio";
    private static final int PICK = 1, MIC = 2;
    private WebView web;
    private ValueCallback<Uri[]> picking;
    private PermissionRequest asking;
    private boolean listening, working;

    @Override protected void onCreate(Bundle state) {
        super.onCreate(state);
        PackageInfo engine = WebView.getCurrentWebViewPackage();
        int version = 0;
        try { version = Integer.parseInt(engine.versionName.split("\\.")[0]); } catch (RuntimeException ignored) { }
        if (version > 0 && version < 108) Toast.makeText(this, "Android System WebView eski. Play Store'dan güncelle.", Toast.LENGTH_LONG).show();
        web = new WebView(this);
        web.setBackgroundColor(getColor(R.color.zemin));
        WebSettings s = web.getSettings();
        s.setJavaScriptEnabled(true);
        s.setDomStorageEnabled(true);
        s.setMediaPlaybackRequiresUserGesture(false);
        s.setAllowFileAccess(false);
        s.setAllowContentAccess(false);
        s.setTextZoom(100);
        web.addJavascriptInterface(new Bridge(), "MakamAndroid");
        web.addJavascriptInterface(new Bridge(), "KomaAndroid"); // nota sayfasının beklediği ad
        web.setWebViewClient(new Client());
        web.setWebChromeClient(new Chrome());
        setContentView(web);
        web.loadUrl(HOME);
    }

    @Override protected void onStop() { super.onStop(); if (web != null) web.evaluateJavascript("window.appDuraklat&&appDuraklat()", null); }

    @Override protected void onDestroy() { if (web != null) { web.destroy(); web = null; } super.onDestroy(); }

    @Override public void onBackPressed() {
        if (web == null) { super.onBackPressed(); return; }
        web.evaluateJavascript("!!(window.appGeri&&appGeri())", done -> { if (!"true".equals(done)) moveTaskToBack(true); });
    }

    @Override protected void onActivityResult(int code, int result, Intent data) {
        if (code != PICK || picking == null) return;
        Uri[] files = null;
        if (result == RESULT_OK && data != null) {
            ClipData many = data.getClipData();
            if (many != null) { files = new Uri[many.getItemCount()]; for (int i = 0; i < files.length; i++) files[i] = many.getItemAt(i).getUri(); }
            else if (data.getData() != null) files = new Uri[]{data.getData()};
        }
        picking.onReceiveValue(files);
        picking = null;
    }

    @Override public void onRequestPermissionsResult(int code, String[] names, int[] results) {
        if (code != MIC || asking == null) return;
        if (results.length > 0 && results[0] == PackageManager.PERMISSION_GRANTED) asking.grant(new String[]{PermissionRequest.RESOURCE_AUDIO_CAPTURE});
        else asking.deny();
        asking = null;
    }

    private void open(Uri uri) { try { startActivity(new Intent(Intent.ACTION_VIEW, uri)); } catch (RuntimeException e) { Toast.makeText(this, "Bağlantı açılamadı.", Toast.LENGTH_SHORT).show(); } }

    private void keepScreen() {
        runOnUiThread(() -> { if (listening || working) getWindow().addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON); else getWindow().clearFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON); });
    }

    private static String type(String path) {
        String p = path.toLowerCase(java.util.Locale.ROOT);
        if (p.endsWith(".html")) return "text/html";
        if (p.endsWith(".css")) return "text/css";
        if (p.endsWith(".png")) return "image/png";
        if (p.endsWith(".wasm")) return "application/wasm";
        return "text/javascript";
    }

    private static WebResourceResponse reply(String type, InputStream body) {
        Map<String, String> head = new HashMap<>();
        head.put("Access-Control-Allow-Origin", "*");
        head.put("Cache-Control", "no-store");
        return new WebResourceResponse(type, type.startsWith("text/") ? "utf-8" : null, 200, "OK", head, body);
    }

    /** Ses motorları ilk kullanımda iner ve telefonda saklanır; sonra internet gerekmez. Sayfa, dosyaların özetini ayrıca doğrular. */
    private InputStream engine(String url) throws Exception {
        StringBuilder name = new StringBuilder();
        for (byte b : MessageDigest.getInstance("SHA-256").digest(url.getBytes("UTF-8"))) name.append(String.format("%02x", b));
        synchronized (name.toString().intern()) {
            File dir = new File(getFilesDir(), "motor"), file = new File(dir, name.toString());
            if (!file.exists()) {
                dir.mkdirs();
                File part = File.createTempFile("iniyor", null, getCacheDir());
                try {
                    HttpURLConnection c = (HttpURLConnection) new URL(url).openConnection();
                    c.setConnectTimeout(20000);
                    c.setReadTimeout(30000);
                    if (c.getResponseCode() != 200) throw new IOException("HTTP " + c.getResponseCode());
                    try (InputStream in = c.getInputStream(); OutputStream out = new FileOutputStream(part)) {
                        byte[] buffer = new byte[65536];
                        for (int n; (n = in.read(buffer)) > 0; ) out.write(buffer, 0, n);
                    }
                    if (!part.renameTo(file)) throw new IOException("Dosya saklanamadı");
                } finally { part.delete(); }
            }
            return new FileInputStream(file);
        }
    }

    private final class Client extends WebViewClient {
        @Override public WebResourceResponse shouldInterceptRequest(WebView v, WebResourceRequest r) {
            Uri u = r.getUrl();
            if (HOST.equals(u.getHost())) {
                String path = u.getPath() == null ? "" : u.getPath();
                try { if (path.startsWith("/site/") && !path.contains("..")) return reply(type(path), getAssets().open(path.substring(1))); } catch (IOException ignored) { }
                return new WebResourceResponse("text/plain", "utf-8", 404, "Not Found", new HashMap<>(), null);
            }
            if ("GET".equals(r.getMethod()) && u.toString().startsWith(CDN)) try { return reply(type(u.getPath()), engine(u.toString())); } catch (Exception e) { return null; }
            return null;
        }

        @Override public boolean shouldOverrideUrlLoading(WebView v, WebResourceRequest r) {
            Uri u = r.getUrl();
            if (HOST.equals(u.getHost())) return false;
            if ("https".equals(u.getScheme()) || "http".equals(u.getScheme())) open(u);
            return true;
        }

        /** Çok uzun kayıtlarda bellek yetmezse uygulama kapanmaz, baştan açılır. */
        @Override public boolean onRenderProcessGone(WebView v, RenderProcessGoneDetail d) {
            Toast.makeText(MainActivity.this, "Bellek yetmedi, yeniden açılıyor. Daha kısa bir kayıt dene.", Toast.LENGTH_LONG).show();
            web = null;
            v.destroy();
            recreate();
            return true;
        }
    }

    private final class Chrome extends WebChromeClient {
        @Override public boolean onShowFileChooser(WebView v, ValueCallback<Uri[]> callback, FileChooserParams p) {
            if (picking != null) picking.onReceiveValue(null);
            picking = callback;
            Intent i = new Intent(Intent.ACTION_OPEN_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE).setType("*/*")
                .putExtra(Intent.EXTRA_MIME_TYPES, new String[]{"audio/*", "video/*", "application/ogg"})
                .putExtra(Intent.EXTRA_ALLOW_MULTIPLE, p.getMode() == FileChooserParams.MODE_OPEN_MULTIPLE);
            try { startActivityForResult(i, PICK); } catch (RuntimeException e) { picking = null; return false; }
            return true;
        }

        @Override public void onPermissionRequest(PermissionRequest r) {
            boolean mic = r.getResources().length == 1 && PermissionRequest.RESOURCE_AUDIO_CAPTURE.equals(r.getResources()[0]);
            if (!mic || !HOST.equals(r.getOrigin().getHost())) { r.deny(); return; }
            if (checkSelfPermission(Manifest.permission.RECORD_AUDIO) == PackageManager.PERMISSION_GRANTED) { r.grant(r.getResources()); return; }
            asking = r;
            requestPermissions(new String[]{Manifest.permission.RECORD_AUDIO}, MIC);
        }

        @Override public boolean onJsConfirm(WebView v, String url, String text, JsResult r) {
            new AlertDialog.Builder(MainActivity.this).setMessage(text).setPositiveButton("Tamam", (d, w) -> r.confirm()).setNegativeButton("Vazgeç", (d, w) -> r.cancel()).setOnCancelListener(d -> r.cancel()).show();
            return true;
        }
    }

    /** Sayfanın çağırabildiği işler. Dosyalar yalnızca İndirilenler/Makam Studio klasörüne yazılır. */
    private final class Bridge {
        private Uri target;
        private OutputStream out;

        @JavascriptInterface public synchronized String ac(String name, String mime) {
            iptal();
            try {
                ContentValues v = new ContentValues();
                v.put(MediaStore.Downloads.DISPLAY_NAME, name.replaceAll("[\\\\/:*?\"<>|\\x00-\\x1f]", "_"));
                v.put(MediaStore.Downloads.MIME_TYPE, mime);
                v.put(MediaStore.Downloads.RELATIVE_PATH, Environment.DIRECTORY_DOWNLOADS + "/" + FOLDER);
                v.put(MediaStore.Downloads.IS_PENDING, 1);
                target = getContentResolver().insert(MediaStore.Downloads.EXTERNAL_CONTENT_URI, v);
                out = getContentResolver().openOutputStream(target);
                return "ok";
            } catch (Exception e) { iptal(); return "Dosya oluşturulamadı."; }
        }

        @JavascriptInterface public synchronized String yaz(String base64) {
            try { out.write(Base64.decode(base64, Base64.DEFAULT)); return "ok"; } catch (Exception e) { iptal(); return "Dosya yazılamadı. Telefonda yer kalmamış olabilir."; }
        }

        /** Kaydedilen adı "ok|ad" biçiminde döndürür; aynı ad varsa Android sonuna numara ekler. */
        @JavascriptInterface public synchronized String bitir() {
            try {
                out.close();
                out = null;
                ContentValues v = new ContentValues();
                v.put(MediaStore.Downloads.IS_PENDING, 0);
                getContentResolver().update(target, v, null, null);
                String name = "";
                try (Cursor c = getContentResolver().query(target, new String[]{MediaStore.Downloads.DISPLAY_NAME}, null, null, null)) { if (c != null && c.moveToFirst()) name = c.getString(0); }
                target = null;
                return "ok|" + name;
            } catch (Exception e) { iptal(); return "Dosya kaydedilemedi."; }
        }

        @JavascriptInterface public synchronized void iptal() {
            try { if (out != null) out.close(); } catch (IOException ignored) { }
            if (target != null) try { getContentResolver().delete(target, null, null); } catch (RuntimeException ignored) { }
            out = null;
            target = null;
        }

        /** Nota sayfası PDF ve MusicXML'i bununla kaydeder. */
        @JavascriptInterface public String kaydet(String name, String base64) {
            String mime = name.endsWith(".pdf") ? "application/pdf" : name.endsWith(".mxl") ? "application/vnd.recordare.musicxml" : "application/octet-stream";
            String r = ac(name, mime);
            if ("ok".equals(r)) r = yaz(base64);
            if ("ok".equals(r)) r = bitir();
            if (!r.startsWith("ok|")) return r;
            String saved = r.substring(3);
            runOnUiThread(() -> Toast.makeText(MainActivity.this, "İndirilenler › " + FOLDER + ": " + saved, Toast.LENGTH_LONG).show());
            return "ok";
        }

        @JavascriptInterface public void ekranAcik(boolean on) { listening = on; keepScreen(); }

        @JavascriptInterface public void mesgul(boolean on) { working = on; keepScreen(); }

        @JavascriptInterface public String surum() { try { return getPackageManager().getPackageInfo(getPackageName(), 0).versionName; } catch (PackageManager.NameNotFoundException e) { return ""; } }
    }
}
