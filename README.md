<p align="center">
  <img src="docs/logo.png" alt="CS:GO Legacy Atölye Haritaları" width="120" />
</p>

<h1 align="center">CS:GO Legacy Atölye Haritaları</h1>

<p align="center">
  <b>CS2 atölyesindeki eski CS:GO haritalarını bulup CS:GO Legacy'nin <code>csgo\maps</code> klasörüne tek tıkla kuran masaüstü uygulaması.</b>
</p>

<p align="center">
  <img src="docs/screenshot.png" alt="Uygulama ekran görüntüsü" width="900" />
</p>

<p align="center">
  <a href="https://github.com/BPLA25/CsgoLegacyWorkshop/releases/latest"><img alt="İndir" src="https://img.shields.io/badge/indir-v1.0.0%20(64%20%2F%2032%20bit)-FF8A3D?style=for-the-badge" /></a>
  <a href="README.md#nasıl-çalışır"><img alt="Nasıl çalışır" src="https://img.shields.io/badge/nasıl%20çalışır-oku-4FD1C5?style=for-the-badge" /></a>
</p>

<p align="center">
  <img alt="Sürüm" src="https://img.shields.io/badge/s%C3%BCr%C3%BCm-v1.0.0-FF8A3D" />
  <img alt="Platform" src="https://img.shields.io/badge/platform-Windows%2010%2F11-0078D6" />
  <img alt=".NET" src="https://img.shields.io/badge/.NET-8.0-512BD4" />
  <img alt="Arayüz" src="https://img.shields.io/badge/UI-Avalonia%2011-8B44AC" />
  <img alt="Lisans" src="https://img.shields.io/badge/lisans-MIT-3ddc84" />
</p>

---

## Bu uygulama ne yapar?

Steam atölyesinde CS:GO (Legacy) için yapılmış haritalar hâlâ duruyor; **ama CS2 çıktıktan sonra atölye arama sayfası CS2 haritalarıyla doldu.** Eski CS:GO haritalarını elle bulmak, zip'i indirip içinden `.bsp` çıkarmak ve `steamapps\common\csgo legacy\csgo\maps` klasörüne doğru adla kopyalamak zahmetlidir. Üstelik CS2'nin Source 2 VPK'ları ile eski Source 1 haritaları aynı listede karışır ve yanlış olanı indirince oyunda açılmaz.

Bu uygulama bu işi üç adıma indirir:

1. **Ara** — atölyede arama yap veya atölye sayfası bağlantısını yapıştır.
2. **Seç** — uygulama her öğenin Source 1 mi (Legacy'de çalışır) Source 2 mi olduğunu ayırt eder, yeşil **Legacy ✓** veya kırmızı **CS2 ✗** rozetiyle gösterir.
3. **Kur** — "Legacy'ye Kur" düğmesi zip'i indirir, `.bsp` dosyasını doğrular ve doğrudan oyunun `csgo\maps` klasörüne koyar. Oyun içinde konsola `map harita_adi` yazınca harita açılır.

Bunun yanında atölyenin **tüm sayfalarını tarayıp** Legacy uyumlu bütün haritaları kendi arşivine toplar; böylece bir daha atölyede arama yapmadan, 1300'den fazla eski haritayı yerel olarak anında arayabilirsin.

## Özellikler

### Atölye araması
- CS2 atölyesinde (appid 730) harita adına göre arama: `Popüler / Trend / Yeni` sıralaması.
- Sayfalama (atölye sayfa başına 30 öğe döndürür).
- **Bağlantıyla açma:** Steam atölye sayfası URL'sini (`https://steamcommunity.com/sharedfiles/filedetails/?id=...`), `?id=...` parçasını veya sadece ID'yi arama kutusuna yapıştırırsan o harita doğrudan getirilir ve seçilir.

### Uyumluluk filtresi (Hepsi / Legacy ✓ / CS2)
- Eski CS:GO öğeleri zip içinde doğrudan `.bsp` taşır (Source 1) ve CS:GO Legacy'de çalışır.
- CS2 öğeleri Source 2 VPK'sıdır ve Legacy'de açılmaz.
- Uygulama bunu öğenin indirme adresine (`file_url`) bakarak ayırt eder; ekstra bir veri gerekmez.

### Tüm Legacy arşivi
- Atölyenin tüm sayfalarını (1000 sayfaya kadar) 5 eşzamanlı istekle tarar, yalnızca Legacy uyumlu öğeleri `Data/legacy-archive.json` içine toplar.
- Tarama ilerlemektedir: uygulama kapansa bile "Tümünü Tara" kaldığı sayfadan devam eder.
- Arşiv dolduktan sonra **Legacy** sekmesi, oyun açık aramadan 1300+ haritanın tamamını gösterir; arama kutusu arşiv içinde yazdıkça süzer (Türkçe karakter duyarsız).
- "Baştan Tara" arşivi sıfırdan yeniler.

### Tek tıkla kurulum
- Zip indirilir, dairesel ilerleme göstergesi yüzdeyi gösterir.
- `.bsp` dosyasının `VBSP` imzası doğrulanır; Source 1 olmayan içerik kurulmaz.
- Dosya `csgo\maps` klasörüne kopyalanır; aynı klasördeki `.nav` gibi yardımcı dosyalar da taşınır.
- Kopyalama öncesi boş RAM kontrolü yapılır (bellek koruması).
- Kurulum başarılıysa kartta **KURULU** rozeti çıkar.

### Haritalarım
- `csgo\maps` içindeki tüm `.bsp` dosyalarını listeler; hangilerinin atölyeden kurulduğunu `Data/installed.json` ile eşleştirir.
- Seçili haritayı **Oyunda Aç (+map)** ile başlatır, `map harita_adi` komutunu panoya kopyalar, `.bsp` dosyasını siler, klasörü Windows Gezgini'nde açar.
- Listede çift tıklamak da haritayı başlatır.

### Ayarlar
- **Hazır tasarımlar:** Klasik, Neon Gece, Okyanus, Orman, Gün Batımı, Kum, Buz — her tasarım zemin, panel, kart, çizgi ve vurgu renklerini birlikte değiştirir.
- **Tema:** Koyu / Açık (`Ctrl+T`).
- **Vurgu rengi:** Tasarımın kendi vurgusu veya Turuncu / Mor / Turkuaz / Mavi / Pembe.
- **Görünüm:** Liste (satır satır) veya Izgara (büyük önizlemeli kartlar).
- **Sayfa başına öğe:** 24 / 48 / 96.
- **Liste önizlemeleri:** Aç / Kapat.
- Tüm tercihler `Data/settings.json` dosyasına kaydedilir ve bir sonraki açılışta hatırlanır.

### Arayüz
- Avalonia 11 + MVVM (CommunityToolkit.Mvvm), koyu/açık dinamik tema kaynakları.
- Animasyonlu sekmeler: alt çizgi göstergesi seçili sekmeye yumuşakça kayar.
- Seçim yokken görünmeyen, harita seçilince aşağıdan yukarı kayan eylem çubuğu.
- Sol menüde seçili öğe sola doğru gömülür, alt açıklaması gizlenir.
- Logo ve ikonlar vektörel SVG'dir (`Assets/logo.svg`), her boyutta keskindir.

### Bellek ve dayanıklılık
- Çalışma kümesi 700 MB'ı geçince görsel önbelleği boşaltılır, GC zorlanır.
- Büyük indirme öncesi sistemde yeterli boş RAM yoksa işlem başlatılmaz ve kullanıcı bilgilendirilir.
- Yakalanmamış hatalar uygulamayı düşürmez; `Data/crash.log` dosyasına yazılır.
- Görseller 420 px genişlikte çözülüp bellekte en fazla 120 tanesi tutulur; diskte önbelleğe alınır.

## Gereksinimler

| Gereksinim | Ayrıntı |
|---|---|
| İşletim sistemi | Windows 10 / 11 (x64 ve x86) |
| Çalışma zamanı | [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) |
| Derleme | [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) |
| Oyun | CS:GO Legacy kurulu (`csgo.exe` + `csgo\maps` klasörü) |
| İnternet | Atölye araması, arşiv taraması ve harita indirme için |

## Kurulum ve çalıştırma

### Hazır sürümden (önerilen)
[**Releases**](https://github.com/BPLA25/CsgoLegacyWorkshop/releases/latest) bölümünden sistemine uygun paketi indir, bir klasöre çıkar ve `CsgoLegacyWorkshop.exe` dosyasını çalıştır. Self-contained pakettir, **.NET kurulumu gerekmez**.

| Sistem | Dosya | Boyut |
|---|---|---|
| 64-bit (önerilen) | `CsgoLegacyWorkshop-v1.0.0-win-x64.zip` | 38,4 MB |
| 32-bit | `CsgoLegacyWorkshop-v1.0.0-win-x86.zip` | 35,7 MB |

> Uygulama imzasız olduğu için Windows SmartScreen uyarısı gösterebilir: **Daha fazla bilgi → Yine de çalıştır** deyin.

### Kaynaktan derleme

```powershell
git clone https://github.com/BPLA25/CsgoLegacyWorkshop.git
cd CsgoLegacyWorkshop
dotnet build -c Release
.\bin\Release\net8.0\CsgoLegacyWorkshop.exe
```

Geliştirme sırasında doğrudan çalıştırmak için:

```powershell
dotnet run -c Release
```

Eski GPU'larda (ör. Fermi mimarisi) arayüz bozulursa yazılım render zorlanabilir:

```powershell
$env:CSWS_SOFTWARE = "1"
.\bin\Release\net8.0\CsgoLegacyWorkshop.exe
```

## Kullanım

### 1. Harita ara ve kur
1. Uygulamayı aç — **Atölye** sayfası gelir.
2. Arama kutusuna harita adı yaz (örn. `aim_map`, `surf`, `bhop`) ve **Ara**'ya bas (veya Enter).
3. Sonuçlardaki yeşil **Legacy ✓** rozetliler CS:GO Legacy'de çalışır; kırmızı **CS2 ✗** olanlar Source 2 haritasıdır.
4. Haritayı seç — alttaki çubuk yukarı kayar — **Legacy'ye Kur**'a bas.
5. İndirme bitince harita `csgo\maps` klasöründe olur. Oyunu aç, konsola `map harita_adi` yaz (ya da **Haritalarım** sayfasında **Oyunda Aç**'a bas).

### 2. Bağlantıyla harita aç
Steam'de bir haritanın sayfasını aç, adres çubuğundaki bağlantıyı kopyala:

```
https://steamcommunity.com/sharedfiles/filedetails/?id=122443683
```

Arama kutusuna yapıştır — uygulama ID'yi algılar, haritayı getirir ve seçer. Tam URL yerine sadece `122443683` yazmak da yeterlidir.

### 3. Tüm Legacy haritalarını arşivle
1. **Legacy ✓** sekmesine geç.
2. Arşiv boşsa **Tümünü Tara**'ya bas. Uygulama atölyenin bütün sayfalarını tarar (birkaç dakika sürer; ilerleme çubuğu ve sayaç görünür).
3. Tarama bittikten sonra arama kutusu arşiv içinde anında süzer; sayfalama yerel çalışır.
4. Arşivi yenilemek için **Baştan Tara**, yarıda bırakılanı sürdürmek için **Tümünü Tara** kullanılır.

### 4. Kurulu haritaları yönet
**Haritalarım** sayfasında:
- Listeden harita seç → **Oyunda Aç (+map)** oyunu o haritayla başlatır (oyun kapalı olmalı).
- **Komutu Kopyala** → `map harita_adi` panoya kopyalanır; oyun içi konsola yapıştırılır.
- **Sil** → `.bsp` dosyasını (ve varsa `.nav` gibi yardımcılarını) siler.
- **Klasörü Aç** → `csgo\maps` klasörünü Gezgini'nde açar.

### 5. Görünümü kişiselleştir
**Ayarlar** sayfasından tasarım, tema, vurgu rengi, liste/ızgara görünümü ve sayfa boyutu değiştirilebilir. Değişiklikler anında uygulanır ve kaydedilir.

## Ekran görüntüsü

![Izgara görünümü](docs/screenshot.png)

## Nasıl çalışır?

```
┌──────────────────────────────────────────────────────────────────────┐
│  Steam atölye (appid 730)                                            │
│  ├─ /workshop/browse/?…  ──► WorkshopClient.SearchAsync              │
│  │     (gömülü JSON'dan "results" dizisi)                           │
│  └─ GetPublishedFileDetails (Web API) ──► WorkshopClient.GetByIdAsync│
│                                                                      │
│  LegacyArchiveService ──► tüm sayfaları paralel tara ──► legacy-archive.json
│                                                                      │
│  WorkshopInstaller ──► zip indir ──► VBSP imza doğrula ──► csgo\maps │
│                                                                      │
│  InstalledMapService ──► csgo\maps tara ──► Haritalarım listesi      │
└──────────────────────────────────────────────────────────────────────┘
```

- **Atölye taraması:** Steam atölye tarayıcı sayfası React tabanlıdır ve sonuçları sayfanın içine gömülü, kaçışlı bir JSON olarak yazar. `WorkshopClient`, gömülü `"results":[ ... ]` dizisini kaçış kurallarına göre ayıklayıp JSON olarak çözer. Eski CS:GO öğelerinde `file_url` alanı dolu gelir (doğrudan zip adresi); CS2 öğelerinde boştur — uyumluluk tespiti buna dayanır.
- **Bağlantıyla açma:** ID Steam Web API'sinden (`ISteamRemoteStorage/GetPublishedFileDetails`) çekilir, BBCode açıklaması temizlenir.
- **Legacy arşivi:** Boş aramayla atölye 1000 sayfa döndürür. `LegacyArchiveService` 5 eşzamanlı işçiyle sayfaları çeker, yalnızca `file_url`ı dolu öğeleri tekilleştirerek saklar. Her 10 sayfada diske yazılır; `scannedPages` listesi kaldığı yerden devam etmeyi sağlar.
- **Kurulum:** Zip geçici klasöre indirilir; her `.bsp` girişinin ilk 4 baytı `VBSP` mi diye bakılır; aynı klasördeki `.nav/.txt/.kv` yardımcıları da hedefe çıkarılır.
- **Haritalarım:** `csgo\maps` içindeki `.bsp` dosyaları taranır, `Data/installed.json` ile eşleştirilir.
- **Arayüz:** Avalonia 11, `ThemeManager` tüm renkleri `Application.Resources` üzerinde `DynamicResource` olarak uygular. Tasarımlar hazır paletlerdir; koyu/açık modda tüm yüzey renkleri değişir.
- **Bellek:** `ImageCache` görselleri 420 px genişliğe küçültüp en fazla 120'sini bellekte tutar; `MemoryGuard` 15 saniyede bir çalışma kümesini izler.

## Klasör yapısı

```
CsgoLegacyWorkshop/
├─ Assets/            logo.svg (vektörel, arayüz), logo-*.png, app.ico (uygulama ikonu)
├─ Controls/          ProgressRing (Skia dairesel ilerleme), RemoteImage (önbellekli görsel)
├─ Models/            AppSettings, InstalledMap, SearchQuery, WorkshopItem
├─ Services/          WorkshopClient, WorkshopInstaller, LegacyArchiveService, InstalledMapService,
│                     SteamPaths, ImageCache, MemoryGuard, SettingsService, ThemeManager
├─ ViewModels/        MainViewModel, WorkshopViewModel, InstalledViewModel, SettingsViewModel
├─ Views/             MainWindow, WorkshopView, InstalledView, SettingsView (.axaml)
├─ Data/              settings.json, installed.json, legacy-archive.json (çalışma zamanında oluşur)
├─ docs/              logo.png, screenshot.png
├─ CHANGELOG.md       Sürüm geçmişi
├─ LICENSE            MIT lisansı
└─ README.md
```

## Sürümleme

Proje [Semantic Versioning](https://semver.org/lang/tr/) kullanır. Güncel sürüm: **v1.0.0** (bkz. [CHANGELOG.md](CHANGELOG.md)).
Sürüm numarası `CsgoLegacyWorkshop.csproj` içindeki `<Version>` alanından gelir ve uygulamanın sol menüsünde `v1.0.0 • CS:GO Legacy` olarak görünür.

## Sık sorulan sorular

**Bir harita kuruldu ama oyunda çalışmadı, neden?**
Kartta **Legacy ✓** yazan haritalar Source 1'dir ve Legacy'de çalışır. **CS2 ✗** olanlar Source 2 VPK'sıdır; Legacy onları açamaz. Bir de zip içinde birden fazla `.bsp` veya farklı bir paket yapısı olabilir — bu durumda kurulum sonucu durum çubuğunda yazar.

**Atölye aramasında "sayfa yüklenemedi" diyor.**
Steam atölye sayfasının yapısı değişmiş olabilir ya da internet bağlantısı kesilmiştir. `Ara`'ya tekrar bas; sorun sürerse Steam atölye sayfası değişmiş demektir (bkz. sınırlamalar).

**Tümünü Tara neden uzun sürüyor?**
Atölye 1000 sayfaya kadar (35 bin öğe) döner. Saniyede birkaç sayfa çekilir; tam tarama birkaç dakika sürer. İstediğin an **İptal** ile durdurabilirsin; bulunanlar kaydedilir, sonra "Tümünü Tara" kaldığı yerden sürdürür.

**Haritalarım boş.**
Uygulama `csgo.exe` ve `csgo\maps` klasörünü Steam kütüphanelerinde arar (`libraryfolders.vdf`). Legacy kurulu değilse sol altta "CS:GO Legacy bulunamadı" yazar.

**Arayüz açılmıyor / siyah pencere.**
Eski GPU sürücülerinde yazılım render'a geçmek için `CSWS_SOFTWARE=1` ortam değişkeniyle başlat. Hata ayrıntıları `Data/crash.log` dosyasındadır.

## Sınırlamalar ve sorumluluk reddi

- **Valve / Steam / CS2 / CS:GO ile resmi bir ilişkisi yoktur.** Resmi bir ürün değildir; adlar ve markalar ilgili sahiplerine aittir.
- Uygulama **oyun belleğine okuma/yazma yapmaz, DLL enjeksiyonu kullanmaz**. Yalnızca herkese açık Steam atölye sayfalarını/API'sini okur, dosyayı indirir ve oyunun kendi `csgo\maps` klasörüne yazar. Oyun içi konsol komutlarını yalnızca panoya kopyalar.
- Atölye haritalarının telif hakları yazarlarına aittir; uygulama yalnızca indirme ve kurulum aracıdır.
- Steam atölye sayfasının yapısı değişirse arama/bağlantı çekme kısmı güncelleme gerektirebilir.
- Counter-Strike: Global Offensive (Legacy) Valve tarafından artık geliştirilmiyor; ileride kapatılırsa bu aracın hedefi de kalmaz.

## Katkı

Hata bildirimi ve öneriler için **Issues** bölümünü kullanabilirsin. Pull request'lerde `CHANGELOG.md` dosyasına kısa bir madde eklemen yeterlidir.

## Lisans

[MIT](LICENSE) © 2026 Barış Çevik
