"""docs/nota.html dosyasını masaüstündeki nota sayfasından üretir, metronomu da kopyalar: python nota_hazirla.py"""
from pathlib import Path
root = Path(__file__).resolve().parent
text = (root / 'KomaStudioNext/koma/desktop.html').read_text(encoding='utf-8')
old = 'const studioMsg = x => window.chrome?.webview?.postMessage(x);'
new = 'const studioMsg = x => { if (parent !== window) parent.postMessage(x, location.origin); };'
if text.count(old) != 1:
    raise SystemExit('Köprü satırı bulunamadı; desktop.html değişmiş.')
(root / 'docs/nota.html').write_text(text.replace(old, new), encoding='utf-8', newline='\n')
(root / 'docs/metronom.html').write_bytes((root / 'KomaStudioNext/koma/metronom.html').read_bytes())
