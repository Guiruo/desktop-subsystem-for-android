# Sorun giderme ve günlükler

[English](../troubleshooting.md) · [한국어](../ko/troubleshooting.md) · [日本語](../ja/troubleshooting.md) · [简体中文](../zh-CN/troubleshooting.md) · [繁體中文](../zh-TW/troubleshooting.md) · [Español](../es/troubleshooting.md) · [Français](../fr/troubleshooting.md) · [Deutsch](../de/troubleshooting.md) · [Português (Brasil)](../pt-BR/troubleshooting.md) · [Русский](../ru/troubleshooting.md) · [Italiano](../it/troubleshooting.md) · [Tiếng Việt](../vi/troubleshooting.md) · [Bahasa Indonesia](../id/troubleshooting.md) · **Türkçe**

Bu sayfa, Pixel for Windows (Pixel) çalışmadığında nedenini bulmanıza, Android'in
günlüğünü okumanıza ve bir sorun raporu göndermenize yardımcı olur. Windows'u ve belirtilen
yerlerde Linux'u kapsar.

## Önce durumu denetleyin

```
pixel status          # Android'in durumu, varsa sorunlar ve bekleyen güncellemeler
pixel start --wait    # Android'i başlatır ve önyükleme bitene kadar bekler
```

Pixel Settings'in **General** (genel) sayfası aynı durumu gösterir.

| `pixel status` | Pixel Settings | Anlamı |
|---|---|---|
| `Active` | **Running** | Android önyüklendi ve içindeki Pixel aracısı bağlı |
| `Dozing` | **Dozing (idle)** | Android boşta. Bkz. [Bellek](memory.md) |
| `Frozen` | **Frozen** | Android, pencerelerinden birini açana kadar donduruldu |
| `Stalled` | **Not ready** | Android çalışıyor ancak çok uzun sürdü. Sonraki satır nedenini ve ne yapılacağını söyler |

## Sık karşılaşılan sorunlar

| Sorun | Ne yapmalı |
|---|---|
| Kurulum, Sanal Makine Platformu'nun kapalı olduğunu söylüyor | Windows özelliğini açın, yeniden başlatın ve kurulumu yeniden çalıştırın. Bkz. [Başlarken](getting-started.md) |
| Hiçbir uygulama penceresi açılmıyor | Oturumu kapatıp yeniden açın. Pencere yöneticisi oturum açılırken başlar |
| Bir uygulama yanlış boyutta açılıyor | `pixel app-window <package> reset` |
| Bir görüntü güncellemesinden sonra Android önyükleme yapmıyor | Hiçbir şey. Pixel kendi başına bir önceki görüntüye döner ve `pixel status` bunu bildirir |
| Android'in ağı yok | Pixel Settings'in **Network** sayfasını açın veya `pixel network` komutunu çalıştırın. Modu, adresi, DNS sunucularını ve varsa sorunu gösterir |
| Android bozuk ve başka hiçbir şey işe yaramıyor | Android'in verilerini sıfırlayın (aşağıda) |

### Android'in verilerini sıfırlama

Sıfırlama, yüklediğiniz her uygulamayı, hesaplarınızı ve tüm uygulama verilerini siler. Ardından
Android ilk yüklendiği haliyle başlar. Android görüntüsü ve Pixel'nın ayarları kalır.

- Pixel Settings'te: **Advanced** (gelişmiş) sayfası > **Reset Android's data** > **Reset**.
- Komut satırında: `pixel reset-data` neyin kaybolacağını söyler. `pixel reset-data --yes` siler.

## Android'in günlüğünü okuma

Android'in günlüğü Android'de bellekte kalır ve hiçbir zaman bir dosyaya yazılmaz. Bilgisayarınıza
yalnızca bir şey onu okurken ulaşır.

- Pixel Settings'te: **Logs** (günlükler) sayfası. Etikete veya metne göre süzebilir ve
  duraklatabilirsiniz.
- Komut satırında:

  ```
  pixel logcat                        # günlüğü izler; Ctrl+C sonlandırır
  pixel logcat -d -b all *:W          # günlüğün şu an tuttukları, uyarılar ve üzeri
  pixel logcat ActivityManager:I *:S  # yalnızca bir etiket
  ```

## Sorun raporu gönderme

1. Tanılama bilgilerini kaydedin. **Logs** sayfasında **Save diagnostics** düğmesini seçin veya şunu
   çalıştırın:

   ```
   pixel logs collect -o diag.zip
   ```

   Bu bir dakika veya daha uzun sürer.
2. Zip dosyasını bir
   [soruna](https://github.com/Guiruo/desktop-subsystem-for-android/issues) ekleyin.

Arşiv; Android'in tüm günlüğünü, çökme kayıtlarını (tombstones, ANR izleri, dropbox, pstore),
Android sistem hizmetlerinin bir özetini ve bu bilgisayardaki sizi ilgilendiren Pixel günlüklerini
diğer kullanıcıların satırları olmadan içerir. Arşivdeki `summary.txt`, nelerin toplanamadığını
söyler.

## Windows'ta günlüklerin yeri

| Klasör | Dosyalar |
|---|---|
| `%LOCALAPPDATA%\Pixel\logs\` | `pixel-wm.log` (pencere yöneticisi), `pixel-app-window.log` (uygulama pencereleri) |
| `%ProgramData%\Pixel\logs\` | `pixel-hostd.log` (hizmet), `android-<SID>.log` (her kullanıcının Android konsolu, önyükleme başına en fazla 2 MiB), `setup-<version>.log` (kendi kendine güncellemeler) |

Bunları açmak için Pixel Settings'in **Advanced** sayfasındaki **Open my log folder** ve **Open the
service's log folder (administrators)** düğmelerini kullanın.

## Linux'ta günlüklerin yeri (henüz yayımlanmadı)

Hizmetler systemd günlüğüne (journal) yazar:

```
journalctl -u pixel-hostd
journalctl --user -u pixel-devices -u pixel-compositor
```

## Tüm komutlar

Bağımsız değişken olmadan `pixel` her komutu yazdırır. Programların okuyabileceği bir çıktı için
`--json` ekleyin.

---

Android, Google LLC'nin ticari markasıdır. Windows, Microsoft şirketler grubunun ticari markasıdır.
Pixel, Google veya Microsoft ile bağlantılı değildir, onlar tarafından onaylanmamış ve
desteklenmemektedir.
