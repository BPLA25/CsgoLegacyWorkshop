# Değişiklik Günlüğü

Bu projede tüm önemli değişiklikler bu dosyada tutulur.
Biçim [Keep a Changelog](https://keepachangelog.com/tr/1.1.0/) esas alınır; sürümleme [Semantic Versioning](https://semver.org/lang/tr/) kullanır.

## [1.1.1] - 2026-12-25

### Düzeltildi
- **Otomatik güncelleme Türkçe karakterli yollarda çalışmıyordu.** Güncelleme betiği .cmd dosyası olarak ANSI kodlamayla yazılıyor, cmd.exe ise OEM kod sayfasıyla okuyordu; C:\Users\...\Yeni klasör (8)\... gibi yollar bozuluyor, copy/start başarısız oluyordu. Güncelleme artık **PowerShell -EncodedCommand** (UTF-16LE base64) kullanıyor: yollar Unicode taşınır, Türkçe/boşluklu klasörlerde sorunsuz çalışır. Kopyalama 20 kez denenir, Assets (diller dahil) güncellenir, geçici klasör temizlenir.
- **Kurulum doğrulama + yeniden deneme:** İndirme yarıda kalırsa (boyut uyuşmazlığı, ağ kesintisi, HTTP hatası) yarım dosya silinip en fazla 3 kez yeniden denenir; kullanıcı iptali yeniden denenmez.

### Eklendi
- **"Yeni Eklenenler" taraması:** Atölyenin en yeni sayfalarını (rowsesort=recent, ilk 15 sayfa) tarayıp arşive yeni eklenen Legacy haritaları ekler; tam 1000 sayfalık taramaya gerek kalmaz, mevcut arşivi bozmaz.
- **Kuyrukta ilerleme + iptal:** Toplu kurulum sırasında "Kuruluyor (2/5): harita adı • %45" satırı ve **İptal** düğmesi; o ana kadar kurulanlar korunur, iptal sonrası "Kuyruk iptal edildi: X kuruldu, Y başarısız" mesajı.
- **Haritalarım'da animasyonlu seçim çubuğu:** Seçim yokken gizli; harita seçilince aşağıdan yukarı kayar (Atölye sayfasındaki gibi).
## [1.1.0] - 2026-12-25

### Eklendi
- **12 dilli arayüz:** Türkçe, İngilizce, Almanca, Fransızca, İspanyolca, İtalyanca, Portekizce, Rusça, Lehçe, Japonca, Çince, Korece. Açılışta Windows'un arayüz diline göre otomatik seçilir; **Ayarlar → Dil**'den değiştirilebilir ("Sistem dili" seçeneğiyle otomatiğe dönülür).
- **Favoriler:** Kartlardaki yıldız düğmesi veya sağ tık menüsüyle harita favorilere eklenir/çıkarılır. **Favoriler** sekmesi çevrimdışı da çalışır (`Data/favorites.json`).
- **Toplu kurulum kuyruğu:** Haritalar `＋` düğmesiyle kuyruğa eklenir; "Kuyruğu Kur (N)" düğmesi hepsini sırayla indirip kurar, kartlarda **KUYRUKTA** rozeti görünür.
- **İndirme iptali:** Kurulum sırasında seçim çubuğunda çıkan **İptal** düğmesi indirmeyi durdurur; yarım kalan zip temizlenir.
- **Otomatik güncelleme:** Açılışta GitHub Releases kontrol edilir; yeni sürüm varsa mimariye uygun (x64/x86) zip indirilir, uygulama kendini değiştirip yeniden başlatır. Ayarlar'dan kapatılabilir ve **Güncellemeyi Kontrol Et** ile elle tetiklenebilir. `Data` klasörü korunur.
- **Ayarlar → Hakkında:** Sürüm, lisans, GitHub sayfası, hata günlüğünü açma ve telif bilgisi.
- **Son sayfa hatırlama:** Uygulama son açık sayfayla başlar.
- **GitHub Actions otomatik release:** `v*` etiketi atıldığında x64/x86 paketleri derlenir, SHA256 hesaplanır ve release'e eklenir (`.github/workflows/release.yml`).
- **winget manifesti:** `winget/manifests/...` altında hazır şablonlar ve gönderim adımları (`winget/README.md`).
- **32-bit sürüm:** `win-x86` paketi release'e eklendi.

### Değişti
- Arama sıralaması artık dile göre yerelleştirilir (Popüler/Trend/Yeni → Popular/Trend/New...).
- Kurulum/hata mesajları etkin dile göre üretilir; dil değişince arayüz anında yenilenir.
- Proje sürümü 1.1.0.

## [1.0.0] - 2026-12-24

İlk kararlı sürüm.

### Eklendi
- **Atölye araması:** CS2 atölyesinde (appid 730) harita arama; Popüler / Trend / Yeni sıralaması ve sayfalama.
- **Uyumluluk filtreleri:** Hepsi / Legacy ✓ / CS2 — eski CS:GO öğeleri (`file_url` dolu) ile CS2 (Source 2) öğeleri ayrılır.
- **Tüm Legacy arşivi:** Atölyenin tüm sayfalarını (1000 sayfaya kadar) paralel tarayıp Legacy uyumlu bütün haritaları `Data/legacy-archive.json` içine toplar; kaldığı yerden devam edebilir.
- **Bağlantıyla açma:** Atölye sayfası URL'si (`sharedfiles/filedetails/?id=...`), `?id=` parçası veya salt ID yapıştırıldığında harita doğrudan gelir.
- **Tek tıkla kurulum:** Zip indirme, `.bsp` `VBSP` imza doğrulaması, `csgo\maps` klasörüne kopyalama; dairesel ilerleme göstergesi.
- **Haritalarım:** Kurulu `.bsp` listesi, oyunda açma (`+map`), konsol komutunu kopyalama, silme, klasörü açma, çift tıkla başlatma.
- **Ayarlar:** Hazır tasarımlar (Klasik, Neon Gece, Okyanus, Orman, Gün Batımı, Kum, Buz), koyu/açık tema, vurgu rengi, Liste/Izgara görünümü, sayfa başına öğe (24/48/96), liste önizlemeleri; `Data/settings.json` kalıcılığı.
- **Bellek koruması:** Çalışma kümesi eşiğinde görsel önbelleği boşaltma, büyük indirme öncesi boş RAM kontrolü, yakalanmamış hata günlüğü (`Data/crash.log`).
- **Arayüz:** Avalonia 11 + MVVM; animasyonlu sekme göstergesi, seçim yokken gizlenen ve seçilince yukarı kayan eylem çubuğu, sola gömülen menü öğeleri.
- **Logo:** AWP dürbünü içinde katlanmış atölye haritası ve altında "CS" — uygulama ikonu (`.ico`), pencere ikonu ve kenar çubuğu logosu.

[1.1.1]: https://github.com/BPLA25/CsgoLegacyWorkshop/releases/tag/v1.1.1
[1.1.0]: https://github.com/BPLA25/CsgoLegacyWorkshop/releases/tag/v1.1.0
[1.0.0]: https://github.com/BPLA25/CsgoLegacyWorkshop/releases/tag/v1.0.0
