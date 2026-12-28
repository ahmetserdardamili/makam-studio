package com.ahmet.makamstudio;

import android.Manifest;
import android.app.Activity;
import android.app.AlertDialog;
import android.content.ClipData;
import android.content.ClipboardManager;
import android.content.ContentUris;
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
import android.webkit.MimeTypeMap;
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
import com.chaquo.python.PyObject;
import com.chaquo.python.Python;
import com.chaquo.python.android.AndroidPlatform;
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
import java.util.concurrent.CompletableFuture;
import java.util.concurrent.TimeUnit;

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
        if (p.endsWith(".m4a")) return "audio/mp4";
        if (p.endsWith(".mp3")) return "audio/mpeg";
        if (p.endsWith(".webm")) return "audio/webm";
        if (p.endsWith(".opus") || p.endsWith(".ogg")) return "audio/ogg";
        if (p.endsWith(".mp4")) return "video/mp4";
        if (!p.endsWith(".js") && !p.endsWith("+esm")) return "application/octet-stream";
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

    /** Python ilk indirmede başlar; uygulamanın açılışını yavaşlatmaz. */
    private synchronized PyObject downloader() {
        boolean first = !Python.isStarted();
        if (first) Python.start(new AndroidPlatform(getApplicationContext()));
        PyObject module = Python.getInstance().getModule("indirici");
        if (first || solver == null) { solver = new Solver(); module.callAttr("hazirla", new File(getFilesDir(), "yt-dlp").getPath(), solver); }
        return module;
    }

    private Solver solver;

    /** yt-dlp'nin verdiği betiği, uygulamanın sayfalarından ayrı ve internete kapalı boş bir sayfada çalıştırır. */
    public final class Solver {
        public String calistir(String code) {
            CompletableFuture<String> answer = new CompletableFuture<>();
            runOnUiThread(() -> {
                WebView box = new WebView(MainActivity.this);
                box.getSettings().setJavaScriptEnabled(true);
                box.getSettings().setBlockNetworkLoads(true);
                box.evaluateJavascript("(function(){let out='';const console={log:x=>{out+=x;},warn(){},error(){}};try{" + code + "\n;return out;}catch(e){return JSON.stringify({type:'error',error:String(e)});}})()", r -> { answer.complete(r); box.destroy(); });
            });
            try {
                String json = answer.get(60, TimeUnit.SECONDS);
                String result = new org.json.JSONArray("[" + json + "]").optString(0, "");
                android.util.Log.i("MakamStudio", "JavaScript adımı: " + result.length() + " karakter, " + (result.startsWith("{\"type\":\"error\"") ? result.substring(0, Math.min(200, result.length())) : "tamam"));
                return result;
            } catch (Exception e) { return ""; }
        }
    }

    private final class Client extends WebViewClient {
        @Override public WebResourceResponse shouldInterceptRequest(WebView v, WebResourceRequest r) {
            Uri u = r.getUrl();
            if (HOST.equals(u.getHost())) {
                String path = u.getPath() == null ? "" : u.getPath();
                try { if (path.startsWith("/site/") && !path.contains("..")) return reply(type(path), getAssets().open(path.substring(1))); } catch (IOException ignored) { }
                if (path.equals("/indirilen")) try { File f = new File(downloader().callAttr("yol").toString()); return reply(type(f.getName()), new FileInputStream(f)); } catch (Exception ignored) { }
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

        /** Aynı ad varsa numarayı uzantıdan önce koyar; Android bazı türlerde uzantının sonuna ekliyor. */
        private String freeName(String name) {
            int dot = name.lastIndexOf('.');
            String stem = dot > 0 ? name.substring(0, dot) : name, extension = dot > 0 ? name.substring(dot) : "";
            for (int i = 1; i < 1000; i++) {
                try (Cursor c = getContentResolver().query(MediaStore.Downloads.EXTERNAL_CONTENT_URI, new String[]{MediaStore.Downloads._ID}, IN_FOLDER + " AND " + MediaStore.Downloads.DISPLAY_NAME + "=?", new String[]{folder[0], name}, null)) { if (c == null || c.getCount() == 0) return name; }
                name = stem + " (" + i + ")" + extension;
            }
            return name;
        }

        @JavascriptInterface public synchronized String ac(String name, String mime) {
            iptal();
            try {
                ContentValues v = new ContentValues();
                name = freeName(name.replaceAll("[\\\\/:*?\"<>|\\x00-\\x1f]", "_"));
                String known = MimeTypeMap.getSingleton().getMimeTypeFromExtension(name.substring(name.lastIndexOf('.') + 1).toLowerCase(java.util.Locale.ROOT));
                v.put(MediaStore.Downloads.DISPLAY_NAME, name);
                v.put(MediaStore.Downloads.MIME_TYPE, known != null ? known : mime);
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

        @JavascriptInterface public String indirBasla(String url, String kind) {
            try { return downloader().callAttr("basla", url, kind, new File(getCacheDir(), "indir").getPath()).toString(); } catch (RuntimeException e) { return "İndirme başlatılamadı: " + e.getMessage(); }
        }

        @JavascriptInterface public String indirDurum() { return downloader().callAttr("durum").toString(); }

        @JavascriptInterface public void indirIptal() { downloader().callAttr("iptal"); }

        /** İndirme motorunu yeniler; ağ beklediği için sonucu sayfaya ayrıca bildirir. */
        @JavascriptInterface public void indirGuncelle() {
            new Thread(() -> {
                String r;
                try { r = downloader().callAttr("guncelle").toString(); } catch (RuntimeException e) { r = "Güncellenemedi."; }
                String text = org.json.JSONObject.quote(r);
                runOnUiThread(() -> { if (web != null) web.evaluateJavascript("appGuncellendi(" + text + ")", null); });
            }).start();
        }

        /** İnen dosyayı olduğu gibi İndirilenler/Makam Studio klasörüne koyar. */
        @JavascriptInterface public synchronized String indirKaydet() {
            File f = new File(downloader().callAttr("yol").toString());
            String r = ac(f.getName(), type(f.getName()));
            if (!"ok".equals(r)) return r;
            try (InputStream in = new FileInputStream(f)) {
                byte[] buffer = new byte[65536];
                for (int n; (n = in.read(buffer)) > 0; ) out.write(buffer, 0, n);
            } catch (IOException e) { iptal(); return "Dosya yazılamadı. Telefonda yer kalmamış olabilir."; }
            return bitir();
        }

        private static final String IN_FOLDER = MediaStore.Downloads.RELATIVE_PATH + "=?";
        private final String[] folder = {Environment.DIRECTORY_DOWNLOADS + "/" + FOLDER + "/"};

        /** Uygulamanın İndirilenler/Makam Studio klasörüne kaydettiği dosyalar, yeniden eskiye. */
        @JavascriptInterface public String dosyalar() {
            org.json.JSONArray list = new org.json.JSONArray();
            String[] columns = {MediaStore.Downloads._ID, MediaStore.Downloads.DISPLAY_NAME, MediaStore.Downloads.SIZE, MediaStore.Downloads.DATE_ADDED};
            try (Cursor c = getContentResolver().query(MediaStore.Downloads.EXTERNAL_CONTENT_URI, columns, IN_FOLDER, folder, MediaStore.Downloads._ID + " DESC")) {
                while (c != null && c.moveToNext()) list.put(new org.json.JSONObject().put("id", c.getLong(0)).put("ad", c.getString(1)).put("boyut", c.getLong(2)).put("tarih", c.getLong(3)));
            } catch (Exception ignored) { }
            return list.toString();
        }

        /** Yalnızca o klasördeki dosyayı siler. */
        @JavascriptInterface public boolean dosyaSil(String id) {
            try { return getContentResolver().delete(ContentUris.withAppendedId(MediaStore.Downloads.EXTERNAL_CONTENT_URI, Long.parseLong(id)), IN_FOLDER, folder) > 0; } catch (RuntimeException e) { return false; }
        }

        @JavascriptInterface public String pano() {
            CompletableFuture<String> text = new CompletableFuture<>();
            runOnUiThread(() -> {
                ClipData c = ((ClipboardManager) getSystemService(CLIPBOARD_SERVICE)).getPrimaryClip();
                text.complete(c == null || c.getItemCount() == 0 ? "" : c.getItemAt(0).coerceToText(MainActivity.this).toString());
            });
            try { return text.get(3, TimeUnit.SECONDS); } catch (Exception e) { return ""; }
        }

        @JavascriptInterface public void ekranAcik(boolean on) { listening = on; keepScreen(); }

        @JavascriptInterface public void mesgul(boolean on) { working = on; keepScreen(); }

        @JavascriptInterface public String surum() { try { return getPackageManager().getPackageInfo(getPackageName(), 0).versionName; } catch (PackageManager.NameNotFoundException e) { return ""; } }
    }
}
