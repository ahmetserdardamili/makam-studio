# Makam Studio

Türk müziği kayıtları için Windows uygulaması: eski kayıtları temizle, perde ve notasını çıkar, kendi ahengine transpoze et. Bütün işlemler bilgisayarında yapılır, kayıtların hiçbir yere gönderilmez. İnternet yalnızca bağlantıdan indirme ve model kurulumu için gerekir.

Bu depo daha önce **Ses Studio 7** adıyla yayımlanıyordu. Eski sürüm [geçmişte](https://github.com/ahmetserdardamili/makam-studio/tree/52fc85b) duruyor.

**[Tarayıcıda aç: Makam Studio Web](https://ahmetserdardamili.github.io/makam-studio/)** · [Android uygulaması](#android-uygulaması) · [Windows uygulaması](#kurulum)

![Temizle sayfası](gorseller/temizle.png)

## Neler yapar?

- **Temizle:** Eski kayıtlar için sesin tonunu değiştirmeyen *Hafif temizlik*, ayrıca daha güçlü filtreler ve isteğe bağlı yapay zekâ modelleri. Orijinal, temizlenmiş ses ve çıkarılan fark aynı konumdan dinlenir.
- **3 sn dene:** Yöntemleri kısa bir bölümde yan yana karşılaştırır.
- **Perde ve nota:** 53 komalık AEU sisteminde perde izi, nota, 154 makam ve ahenk. PDF ve MusicXML olarak dışa aktarılır.
- **Canlı dinle:** Mikrofondan gelen perdeyi büyük harflerle, kaç koma tiz ya da pes olduğuyla gösterir.
- **Metronom:** 46 usûl ve mertebe, kudüm, bendir ve kaşık sesiyle. Ön sayım, ara klik ve vurarak tempo bulma vardır.
- **Transpoze:** Ahenk, koma, cent ya da yarım sesle; hız değişmez.
- **İndir:** İzinli bağlantılardan ses ya da video (yt-dlp).
- Temizlenen ve transpoze edilen her sonuç kayıpsız FLAC olarak kendiliğinden saklanır.

![Perde ve nota sayfası](gorseller/perde.png)

## Web sürümü

[Makam Studio Web](https://ahmetserdardamili.github.io/makam-studio/) kurulum istemez, telefonda da açılır. Temizleme, 3 sn deneme, perde ve nota, transpoze ve dışa aktarma tarayıcıda çalışır. Kayıtların cihazında işlenir ve o tarayıcıda saklanır; hiçbir sunucuya gönderilmez.

- **Bağlantıdan indirme:** Tarayıcı bunu tek başına yapamaz. Windows'ta [MakamStudioIndirici.exe](MakamStudioIndirici.exe) dosyasını açıp sitede **İndir › Bağlan** de. Site, dosyanın hangi klasöre ineceğini yazar. yt-dlp ve FFmpeg kurulu olmalı (komutlar aşağıda).
- **Yalnızca Windows uygulamasında olanlar:** Yapay zekâ modelleri ve deneysel dalgacık filtresi.
- Bilgisayar tarayıcısında en fazla 1 saatlik, telefonda 15–30 dakikalık kayıt açılır.

İndirici yalnızca kendi bilgisayarından ve yalnızca `ahmetserdardamili.github.io` adresindeki sayfalardan gelen isteği kabul eder. Kayıt klasörünü site değiştiremez; klasör Windows penceresinden seçilir.

## iPhone ve ana ekrana ekleme

Ayrı bir iPhone uygulaması yoktur; site ana ekrandan uygulama gibi açılır. Safari'de siteyi aç, **Paylaş › Ana Ekrana Ekle** de. Android'de Chrome'da da eklenebilir, ama APK bağlantıdan da indirebilir.

- Tam ekran açılır. İlk açılıştan sonra internetsiz çalışır; ses motoru (yaklaşık 10 MB) ilk kullanımda iner.
- iPhone'da dışa aktarılan dosya paylaşma penceresiyle kaydedilir ya da gönderilir.
- iPhone'da en fazla 15 dakikalık kayıt açılır. Bağlantıdan indirme yoktur.
- Safari'deki kayıtlar ana ekrandaki uygulamaya geçmez. Safari, 7 gün girilmeyen sitenin kayıtlarını silebilir; ana ekrana eklenen sürümde bu olmaz.

## Android uygulaması

**[MakamStudio.apk](https://github.com/ahmetserdardamili/makam-studio/raw/refs/heads/main/MakamStudio.apk)** dosyasını (24 MB) telefona indirip aç. Android, bilinmeyen kaynaktan kurulum için izin ister. Android 10 ve üstü gerekir.

- Temizleme, 3 sn deneme, perde ve nota, canlı dinleme, metronom, transpoze ve dışa aktarma web sürümüyle aynıdır.
- Dışa aktarılan dosyalar **İndirilenler › Makam Studio** klasörüne kaydedilir.
- Ses motoru ilk kullanımda iner (yaklaşık 10 MB). Sonra internet gerekmez.
- Belleği 4 GB ve altındaki telefonlarda en fazla 15, diğerlerinde 30 dakikalık kayıt açılır.
- **İndir:** İzinli bağlantılardan ses indirir ve aynı klasöre kaydeder. Video, sitenin tek dosya olarak verdiği düşük çözünürlükte iner. İndirme bozulursa **İndirme motorunu güncelle** düğmesi yt-dlp'yi yeniler. Klasördeki dosyalar aynı sayfada listelenir ve silinebilir.
- Yapay zekâ modelleri yoktur.
- Uygulamayı kaldırırsan içindeki kayıtlar da silinir; saklamak istediklerini dışa aktar.

## Kurulum

1. Depoyu **Code › Download ZIP** ile indir ve bir klasöre çıkart. Dosyaların yerini değiştirme.
2. FFmpeg'i kur. Bağlantıdan indirme için yt-dlp ve Deno da gerekir:

   ```powershell
   winget install --id Gyan.FFmpeg -e
   winget install --id yt-dlp.yt-dlp -e
   winget install --id DenoLand.Deno -e
   ```

3. `Makam Studio.exe` dosyasını başlat.

Windows x64, .NET Framework 4.8 ve WebView2 Runtime gerekir (Windows 11'de hazır gelir). Uygulama imzalı olmadığı için Windows ilk açılışta uyarı gösterebilir.

Ayrıntılı kullanım: [MakamStudio_KULLANIM.txt](MakamStudio_KULLANIM.txt)

## Yapay zekâ modelleri (isteğe bağlı)

Temel temizlik ve nota özellikleri modelsiz çalışır. Model ağırlıkları bu depoda yoktur; betik onları resmî kaynaklarından indirir. Python 3.11 x64 gerekir.

```powershell
.\setup-ai.ps1 -Model aalto -Python python
.\setup-ai.ps1 -Model sony -Python python
```

- **[Aalto](https://github.com/eloimoliner/denoising-historical-recordings):** İşlemcide çalışır.
- **[Sony](https://github.com/SonyResearch/historical_music_restoration)** ve **[SAME-L](https://huggingface.co/stabilityai/SAME-L):** NVIDIA ekran kartı ve yaklaşık 12 GB disk alanı ister. RTX 4060 Laptop (8 GB) üzerinde denendi.
- **[BABE-2](https://github.com/eloimoliner/BABE2-music-restoration):** Yalnızca uyarlama kodu var, otomatik kurulumu yok. Çok yavaştır ve eksik tizleri tahminle üretir.

Kurulumdan sonra **İnce ayar › Modelleri tara** düğmesine bas. Kurulum betikleri temiz bir bilgisayarda baştan sona denenmedi. Yapay zekâ her kayıtta daha iyi sonuç vermez; orijinal dosyanı sakla.

## Kaynaktan derleme

```powershell
powershell -ExecutionPolicy Bypass -File .\build_makam.ps1
```

İndirici için `build_indirici.ps1`, web sürümünün nota sayfası için `python nota_hazirla.py` çalıştırılır. Web sürümü `docs` klasöründedir ve derleme istemez. Android uygulaması aynı sayfaları kullanır; `android` klasöründe `gradlew assembleRelease` ile derlenir (JDK 17, Android SDK 34, Python 3.11).

Windows'la gelen .NET Framework derleyicisi yeterlidir. Kaynak kod `KomaStudioNext` klasöründedir.

## Lisanslar

Bu deponun özgün kodu için ayrıca bir dağıtım lisansı belirlenmemiştir. Üçüncü taraf bileşenler kendi lisanslarına tabidir: [perde ve nota bileşenleri](KomaStudioNext/koma/UCUNCU_TARAF.md), [WebView2](KomaStudioNext/WebView2-LICENSE.txt), [FFmpeg](https://ffmpeg.org/), [yt-dlp](https://github.com/yt-dlp/yt-dlp). Web sürümü [ffmpeg.wasm](https://github.com/ffmpegwasm/ffmpeg.wasm) (GPL) ve [rubberband-wasm](https://github.com/Daninet/rubberband-wasm) (GPL) kitaplıklarını çalışırken jsDelivr'den yükler. Metronomdaki kudüm ve bendir kayıtları [CC BY-NC 4.0](https://creativecommons.org/licenses/by-nc/4.0/) lisanslıdır ve ticari kullanılamaz. Modelleri kurmadan önce kendi lisanslarını incele.
