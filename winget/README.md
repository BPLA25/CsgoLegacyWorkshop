# winget manifest gönderimi

Bu klasördeki üç dosya **winget-pkgs** (Windows Package Manager Community Repository) deposuna
eklenmek üzere hazırlanmıştır:

```
manifests/b/BPLA25/CsgoLegacyWorkshop/1.1.0/
├─ BPLA25.CsgoLegacyWorkshop.yaml               (sürüm)
├─ BPLA25.CsgoLegacyWorkshop.locale.en-US.yaml  (İngilizce)
├─ BPLA25.CsgoLegacyWorkshop.locale.tr-TR.yaml  (Türkçe)
└─ BPLA25.CsgoLegacyWorkshop.installer.yaml     (x64 + x86 zip, SHA256)
```

## Gönderim adımları

1. https://github.com/microsoft/winget-pkgs deposunu forklayın (GitHub hesabınızla).
2. Bu klasörü depodaki `manifests/b/BPLA25/CsgoLegacyWorkshop/1.1.0/` yoluna ekleyin.
3. Pull request açın. Bot doğrulaması: `winget validate` + paket URL/SHA kontrolü.
4. PR onaylandıktan sonra kurulum:

```powershell
winget install BPLA25.CsgoLegacyWorkshop
```

## Yeni sürümde güncelleme

- Yeni sürümü yayınladıktan sonra klasör adını (`1.1.0` → `1.2.0`), `PackageVersion` alanlarını,
  `InstallerUrl` ve `InstallerSha256` değerlerini güncelleyin (SHA256'lar release asset'lerinden
  veya `SHA256SUMS-<sürüm>.txt` dosyasından alınır).
- winget aynı `PackageIdentifier` ile güncellemeyi otomatik algılar (`winget upgrade`).
