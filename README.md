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
  <a href="https://github.com/BPLA25/CsgoLegacyWorkshop/releases/latest"><img alt="İndir" src="https://img.shields.io/badge/indir-v1.1.1%20(64%20%2F%2032%20bit)-FF8A3D?style=for-the-badge" /></a>
  <a href="README.md#nasıl-çalışır"><img alt="Nasıl çalışır" src="https://img.shields.io/badge/nasıl%20çalışır-oku-4FD1C5?style=for-the-badge" /></a>
</p>

<p align="center">
  <img alt="Sürüm" src="https://img.shields.io/badge/s%C3%BCr%C3%BCm-v1.1.1-FF8A3D" />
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

### 12 dilli arayüz
- Türkçe, İngilizce, Almanca, Fransızca, İspanyolca, İtalyanca, Portekizce, Rusça, Lehçe, Japonca, Çince ve Korece.
- Açılışta **Windows'un arayüz diline göre otomatik** seçilir (desteklenmeyen dilde İngilizce).
- **Ayarlar → Dil**'den değiştirilir; "Sistem dili" seçeneğiyle otomatiğe dönülür. Dil değişince tüm arayüz ve mesajlar anında yenilenir.

### Atölye araması
- CS2 atölyesinde (appid 730) harita adına göre arama: `Popüler / Trend / Yeni` sıralaması.
- Sayfalama (atölye sayfa başına 30 öğe döndürür).
- **Bağlantıyla açma:** Steam atölye sayfası URL'sini (`https://steamcommunity.com/sharedfiles/filedetails/?id=...`), `?id=...` parçasını veya sadece ID'yi arama kutusuna yapıştırırsan o harita doğrudan getirilir ve seçilir.

### Uyumluluk filtresi (Hepsi / Legacy ✓ / CS2 / Favoriler)
- Eski CS:GO öğeleri zip içinde doğrudan `.bsp` taşır (Source 1) ve CS:GO Legacy'de çalışır.
- CS2 öğeleri Source 2 VPK'sıdır ve Legacy'de açılmaz.
- Uygulama bunu öğenin indirme adresine (`file_url`) bakarak ayırt eder; ekstra bir veri gerekmez.
- **Favoriler** sekmesi: yıldızladığın haritalar çevrimdışı da görünür (`Data/favorites.json`).

### Favoriler ve toplu kurulum kuyruğu
- Her kartta **★** düğmesiyle harita favorilere eklenir/çıkarılır; sağ tık menüsünde de vardır.
- **＋** düğmesiyle harita toplu kurulum kuyruğuna eklenir. "Kuyruğu Kur (N)" düğmesi kuyruktaki haritaları sırayla indirip kurar; kartta **KUYRUKTA**, kurulunca **KURULU** rozeti görünür.
- Kurulum sırasında **İptal** düğmesiyle indirme durdurulabilir; yarım kalan zip otomatik silinir.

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

### Yeni Eklenenler, doğrulama ve kuyruk iptali (v1.1.1)
- **Yeni Eklenenler:** Legacy arşiv şeridindeki düğme atölyenin en yeni 15 sayfasını (`browsesort=recent`) tarar, arşive yeni eklenen Legacy haritaları ekler; tam tarama gerekmez.
- **Kurulum doğrulama + yeniden deneme:** İndirme yarıda kalırsa (boyut uyuşmazlığı, ağ kesintisi) yarım dosya silinir ve en fazla 3 kez yeniden denenir.
- **Kuyrukta ilerleme + iptal:** Toplu kurulumda "Kuruluyor (2/5): harita • %45" satırı ve **İptal** düğmesi.
### Otomatik güncelleme
- Uygulama açılışta GitHub Releases'i kontrol eder; yeni sürüm varsa **çalışan mimariye uygun** (x64/x86) paketi indirir, geçici klasöre açar ve kendini değiştirip yeniden başlatır. `Data` klasörü (ayarlar, arşiv, favoriler) korunur.
- **Ayarlar → Güncelleme** bölümünden otomatik güncelleme kapatılabilir veya **Güncellemeyi Kontrol Et** ile elle tetiklenebilir.
- İnternet yoksa veya sürüm güncelse sessizce devam eder; hata `Data/crash.log` dosyasına yazılır.

### Ayarlar
- **Dil:** Sistem dili (Windows) veya 12 dil arasından seçim.
- **Hazır tasarımlar:** Klasik, Neon Gece, Okyanus, Orman, Gün Batımı, Kum, Buz — her tasarım zemin, panel, kart, çizgi ve vurgu renklerini birlikte değiştirir.
- **Tema:** Koyu / Açık (`Ctrl+T`).
- **Vurgu rengi:** Tasarımın kendi vurgusu veya Turuncu / Mor / Turkuaz / Mavi / Pembe.
- **Görünüm:** Liste (satır satır) veya Izgara (büyük önizlemeli kartlar).
- **Sayfa başına öğe:** 24 / 48 / 96.
- **Liste önizlemeleri:** Aç / Kapat.
- **Güncelleme:** Otomatik güncelleme anahtarı ve elle denetim düğmesi.
- **Hakkında:** Sürüm, lisans, GitHub sayfası, hata günlüğü ve telif bilgisi.
- Tüm tercihler `Data/settings.json` dosyasına kaydedilir ve bir sonraki açılışta hatırlanır (son açık sayfa dahil).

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
| 64-bit (önerilen) | `CsgoLegacyWorkshop-1.1.1-win-x64.zip` | 39,9 MB |
| 32-bit | `CsgoLegacyWorkshop-1.1.1-win-x86.zip` | 36,8 MB |

> SHA256 doğrulaması için: [SHA256SUMS-1.1.1.txt](https://github.com/BPLA25/CsgoLegacyWorkshop/releases/download/v1.1.1/SHA256SUMS-1.1.1.txt)

> Uygulama imzasız olduğu için Windows SmartScreen uyarısı gösterebilir: **Daha fazla bilgi → Yine de çalıştır** deyin.

### winget (onaylandıktan sonra)
```powershell
winget install BPLA25.CsgoLegacyWorkshop
```
Manifest şablonları `winget/` klasöründe; gönderim adımları [winget/README.md](winget/README.md) dosyasında.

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
├─ Assets/            logo.svg, app.ico, Lang/ (12 dil JSON'u: tr, en, de, fr, es, it, pt, ru, pl, ja, zh, ko)
├─ .github/workflows/release.yml  (v* etiketinde x64/x86 paketlerini otomatik yayınlar)
├─ Controls/          ProgressRing (Skia dairesel ilerleme), RemoteImage (önbellekli görsel)
├─ Models/            AppSettings, InstalledMap, SearchQuery, WorkshopItem
├─ Services/          WorkshopClient, WorkshopInstaller, LegacyArchiveService, InstalledMapService,
│                     SteamPaths, ImageCache, MemoryGuard, SettingsService, ThemeManager,
│                     Loc (yerelleştirme), FavoritesService, UpdateService, AppInfo
├─ ViewModels/        MainViewModel, WorkshopViewModel, InstalledViewModel, SettingsViewModel
├─ winget/            winget manifest şablonları (x64 + x86)
├─ Views/             MainWindow, WorkshopView, InstalledView, SettingsView (.axaml)
├─ Data/              settings.json, installed.json, legacy-archive.json, favorites.json (çalışma zamanında)
├─ docs/              logo.png, screenshot.png
├─ CHANGELOG.md       Sürüm geçmişi
├─ LICENSE            MIT lisansı
└─ README.md
```

## Sürümleme

Proje [Semantic Versioning](https://semver.org/lang/tr/) kullanır. Güncel sürüm: **v1.1.1** (bkz. [CHANGELOG.md](CHANGELOG.md)).
Sürüm numarası `CsgoLegacyWorkshop.csproj` içindeki `<Version>` alanından gelir ve uygulamanın sol menüsünde `v1.1.1 • CS:GO Legacy` olarak görünür.

### Sürüm yayınlama (otomatik)
1. `CsgoLegacyWorkshop.csproj` içindeki `<Version>` / `<InformationalVersion>` alanlarını artır (ör. 1.2.0).
2. `CHANGELOG.md` dosyasına yeni bölümü ekle, commit et ve `v1.2.0` etiketi at:
   ```powershell
   git tag v1.2.0
   git push origin main --tags
   ```
3. **GitHub Actions** (`release.yml`) etiketi görür; x64 + x86 paketlerini derler, SHA256 hesaplar ve GitHub Release'i oluşturur.
4. Uygulamadaki otomatik güncelleme yeni sürümü algılar; kullanıcıların uygulaması kendini günceller.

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

