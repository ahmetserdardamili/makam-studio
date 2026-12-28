"""Bağlantıdan indirme: yt-dlp telefonun içinde çalışır. Java tarafı basla/durum/iptal/guncelle işlevlerini çağırır."""
import hashlib
import json
import os
import re
import shutil
import sys
import threading
import urllib.request

BICIM = {
    'ozgun': 'bestaudio[ext=m4a]/bestaudio/best',
    'ses': 'bestaudio/best',
    'video': 'best[ext=mp4]/best',
}
_durum = {'durum': 'bos'}
_iptal = threading.Event()
_ek = None  # güncellenmiş yt-dlp'nin klasörü
_js = None  # YouTube'un JavaScript adımını tarayıcı motorunda çalıştıran Java nesnesi


class _Iptal(BaseException):
    pass


def hazirla(ek, js):
    global _ek, _js
    _ek, _js = ek, js
    _yol_ekle()


def _yol_ekle():
    if os.path.isdir(_ek):
        for ad in sorted(os.listdir(_ek)):
            yol = os.path.join(_ek, ad)
            if ad.endswith('.whl') and yol not in sys.path:
                sys.path.insert(0, yol)


def _yt():
    try:
        import yt_dlp
    except Exception:
        _geri_al()
        import yt_dlp
    try:
        _js_bagla()
    except Exception:  # bu adım olmadan da çoğu bağlantı iner
        pass
    return yt_dlp


def _geri_al():
    """Bozuk güncellemeyi siler; uygulamayla gelen sürüm kullanılır."""
    shutil.rmtree(_ek, ignore_errors=True)
    sys.path[:] = [p for p in sys.path if not p.startswith(_ek)]
    _unut()


def _unut():
    for ad in [m for m in sys.modules if m.split('.')[0] in ('yt_dlp', 'yt_dlp_ejs')]:
        del sys.modules[ad]


def _js_bagla():
    from yt_dlp.extractor.youtube.jsc._builtin.ejs import EJSBaseJCP
    from yt_dlp.extractor.youtube.jsc.provider import JsChallengeProviderError, register_preference, register_provider
    from yt_dlp.extractor.youtube.pot._provider import BuiltinIEContentProvider
    if getattr(EJSBaseJCP, '_makam', False):
        return
    EJSBaseJCP._makam = True

    class WebViewJCP(EJSBaseJCP, BuiltinIEContentProvider):
        PROVIDER_NAME = 'webview'
        JS_RUNTIME_NAME = 'webview'

        def is_available(self, /):
            return self._available

        def _run_js_runtime(self, stdin, /):
            sonuc = _js.calistir(stdin)
            if not sonuc:
                raise JsChallengeProviderError('WebView yanıt vermedi')
            return str(sonuc)

    register_provider(WebViewJCP)
    register_preference(WebViewJCP)(lambda provider, requests: 1000)


def _ilerleme(d):
    if _iptal.is_set():
        raise _Iptal
    if d['status'] == 'downloading':
        toplam = d.get('total_bytes') or d.get('total_bytes_estimate') or 0
        _durum.update(durum='indiriliyor', yuzde=100 * (d.get('downloaded_bytes') or 0) / toplam if toplam else 0,
                      hiz=f"{d['speed'] / 1048576:.1f} MB/sn".replace('.', ',') if d.get('speed') else '',
                      kalan=f"{int(d['eta']) // 60}:{int(d['eta']) % 60:02d}" if d.get('eta') is not None else '')


def _calis(url, tur, klasor):
    try:
        shutil.rmtree(klasor, ignore_errors=True)
        os.makedirs(klasor)
        with _yt().YoutubeDL({
            'format': BICIM[tur], 'outtmpl': os.path.join(klasor, '%(title).100B.%(ext)s'), 'windowsfilenames': True,
            'noplaylist': True, 'playlist_items': '1', 'fixup': 'never', 'quiet': True, 'no_warnings': True, 'noprogress': True,
            'cachedir': False, 'js_runtimes': {}, 'socket_timeout': 20, 'progress_hooks': [_ilerleme],
        }) as y:
            y.extract_info(url)
        if _iptal.is_set():
            raise _Iptal
        dosyalar = [os.path.join(klasor, a) for a in os.listdir(klasor) if not a.endswith(('.part', '.ytdl'))]
        if not dosyalar:
            raise RuntimeError('Bu bağlantıda indirilebilir ses bulunamadı.')
        yol = max(dosyalar, key=os.path.getsize)
        _durum.update(durum='bitti', yuzde=100, yol=yol, dosya=os.path.basename(yol))
    except _Iptal:
        _durum.update(durum='iptal')
    except BaseException as e:
        mesaj = re.sub(r'\x1b\[[0-9;]*m', '', str(e)).split('; please report')[0].replace('ERROR: ', '')
        _durum.update(durum='hata', mesaj=mesaj[:300] or type(e).__name__)


def basla(url, tur, klasor):
    global _durum
    if _durum['durum'] in ('hazirlaniyor', 'indiriliyor'):
        return 'Bir indirme zaten sürüyor.'
    if not re.match(r'https?://\S+$', url, re.I) or tur not in BICIM:
        return 'Bağlantıyı kontrol et.'
    _iptal.clear()
    _durum = {'durum': 'hazirlaniyor', 'yuzde': 0}
    threading.Thread(target=_calis, args=(url, tur, klasor), daemon=True).start()
    return 'ok'


def durum():
    return json.dumps(_durum)


def yol():
    return _durum.get('yol', '') if _durum['durum'] == 'bitti' else ''


def iptal():
    _iptal.set()


def _paket(ad, surum=None):
    with urllib.request.urlopen(f"https://pypi.org/pypi/{ad}/{surum + '/' if surum else ''}json", timeout=20) as r:
        bilgi = json.load(r)
    return bilgi['info'], next(u for u in bilgi['urls'] if u['filename'].endswith('py3-none-any.whl'))


def guncelle():
    """yt-dlp'nin son sürümünü PyPI'den indirir, özetini doğrular ve hemen kullanıma alır."""
    try:
        from importlib.metadata import version
        simdiki = sys.modules['yt_dlp'].version.__version__ if 'yt_dlp' in sys.modules else version('yt-dlp')
        ana, tekerlek = _paket('yt-dlp')
        if tuple(map(int, ana['version'].split('.')[:3])) <= tuple(map(int, simdiki.split('.')[:3])):
            return 'İndirme motoru zaten güncel.'
        en_az = re.search(r'>=\s*3\.(\d+)', ana['requires_python'] or '')
        if en_az and sys.version_info[1] < int(en_az[1]):
            return "Yeni motor için uygulamanın yeni sürümü gerekiyor. GitHub'a bak."
        paketler = [tekerlek]
        ejs = next((m[1] for r in ana['requires_dist'] or [] if (m := re.match(r'yt-dlp-ejs==([\d.]+)', r))), None)
        if ejs:
            paketler.append(_paket('yt-dlp-ejs', ejs)[1])
        yeni = _ek + '.yeni'
        shutil.rmtree(yeni, ignore_errors=True)
        os.makedirs(yeni)
        for p in paketler:
            with urllib.request.urlopen(p['url'], timeout=60) as r:
                veri = r.read()
            if hashlib.sha256(veri).hexdigest() != p['digests']['sha256']:
                return 'Güncelleme doğrulanamadı.'
            with open(os.path.join(yeni, p['filename']), 'wb') as f:
                f.write(veri)
        _geri_al()
        os.rename(yeni, _ek)
        _yol_ekle()
        _yt()
        return 'İndirme motoru güncellendi. Yeniden dene.'
    except Exception as e:
        return f'Güncellenemedi: {e}'[:200]
