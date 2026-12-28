"""docs/nota.html dosyasını masaüstündeki nota sayfasından üretir, metronomu kopyalar, site sürümünü yazar: python nota_hazirla.py

Site dosyaları değişince index.html içindeki ?v= sayılarını artır, sonra bu betiği çalıştır.
"""
from pathlib import Path
import hashlib
import re
root = Path(__file__).resolve().parent
docs = root / 'docs'
text = (root / 'KomaStudioNext/koma/desktop.html').read_text(encoding='utf-8')
old = 'const studioMsg = x => window.chrome?.webview?.postMessage(x);'
new = 'const studioMsg = x => { if (parent !== window) parent.postMessage(x, location.origin); };'
if text.count(old) != 1:
    raise SystemExit('Köprü satırı bulunamadı; desktop.html değişmiş.')
(docs / 'nota.html').write_text(text.replace(old, new), encoding='utf-8', newline='\n')
(docs / 'metronom.html').write_bytes((root / 'KomaStudioNext/koma/metronom.html').read_bytes())

# İnternetsiz çalışan kopya, dosyalar değişince yenilensin.
v = set(re.findall(r'\?v=(\d+)', (docs / 'index.html').read_text(encoding='utf-8')))
if len(v) != 1:
    raise SystemExit('index.html içindeki ?v= sayıları aynı olmalı.')
ozet = hashlib.sha256()
for f in sorted(docs.iterdir()):
    if f.is_file() and f.name != 'sw.js':
        ozet.update(f.name.encode() + f.read_bytes().replace(b'\r\n', b'\n'))
sw = docs / 'sw.js'
kod, n = re.subn(r'const V="[^"]*",SURUM="[^"]*";', f'const V="{v.pop()}",SURUM="{ozet.hexdigest()[:12]}";', sw.read_text(encoding='utf-8'))
if n != 1:
    raise SystemExit('sw.js sürüm satırı bulunamadı.')
sw.write_text(kod, encoding='utf-8', newline='\n')
