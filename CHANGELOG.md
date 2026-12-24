# Değişiklik Günlüğü

Bu projede tüm önemli değişiklikler bu dosyada tutulur.
Biçim [Keep a Changelog](https://keepachangelog.com/tr/1.1.0/) esas alınır; sürümleme [Semantic Versioning](https://semver.org/lang/tr/) kullanır.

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

[1.0.0]: https://github.com/BPLA25/CsgoLegacyWorkshop/releases/tag/v1.0.0
