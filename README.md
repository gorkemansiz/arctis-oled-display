# AudioHub

SteelSeries Arctis Pro Wireless hub'ının ekranını masa saatine çevirir.

*Turns the OLED screen of an unused SteelSeries Arctis Pro Wireless base station into a desk display: clock,
current song, Claude Code usage gauges, volume, Bluetooth notices and a pixel-art screensaver. Windows only;
the on-screen text is Turkish.*

- **Saat:** ana ekran, büyük saat ve tarih
- **Şarkı:** Spotify, tarayıcı ya da başka bir oynatıcıda müzik çaldığı sürece ekranda kalır
- **Claude:** 5 saatlik ya da haftalık limit %50, %80, %95'e ulaşınca ve kullanılmış bir limit sıfırlanınca 20 saniye çıkar
- **Ses:** bilgisayarın sesi değişince kısa süre seviye çubuğu
- **Bluetooth:** bilgisayara bir cihaz bağlanınca ya da ayrılınca adıyla bildirim

- **Ekran koruyucu:** karanlıkta açılıp etrafa bakan gözler. Windows kilitliyken ya da
  müzik çalmıyorken 5 dakika fare ve klavyeye dokunulmayınca oynar

**Ctrl+Alt+Sol / Sağ** ile saat, Claude, şarkı ve ekran koruyucu sayfaları arasında gezilir. Seçilen sayfa 30 saniye kalır.

Monitörler uyuyunca hub ekranı kararır. Ekran koruyucu menüden kapatılırsa kilitliyken de kararır.

### Kendi GIF'lerin

Tepsi menüsündeki **GIF klasörünü aç** ile açılan klasöre (`%APPDATA%\AudioHub\gifs`) `.gif` dosyası koyup
uygulamayı yeniden başlat; ekran koruyucuya katılır; gözler ve GIF'ler birer dakika arayla döner. Resim 128×48'e doldurulup siyah-beyaza çevrilir, üstten ve
alttan kırpılır. Az ayrıntılı, iri şekilli GIF'ler en iyi görünür.

## Gerekenler

- Windows 10/11 ve .NET 8 Desktop Runtime
- Açık duran SteelSeries GG (ekrana onun üzerinden çizilir)
- Claude sayfası için terminalde bir kez `claude auth login`. Girişin süresi dolunca sayfada "eski"
  yazar, komutu tekrarlamak yeterli.

## Kurulum

```powershell
dotnet publish src/AudioHub -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o dist
.\dist\AudioHub.exe
```

Uygulama sistem tepsisinde durur. Sağ tık menüsünde duraklatma, sayfaları açıp kapatma,
"Windows ile başlat" ve çıkış var.

Süreler `%APPDATA%\AudioHub\settings.json` içinde: `AlertSeconds` (Claude uyarısı), `BrowseSeconds`
(klavyeyle seçilen sayfa) ve `ScreensaverMinutes` (ekran koruyucuya kadar geçen süre). Dosya, menüden bir ayar değiştirilince oluşur; elle değişiklik yeniden
başlatınca geçerli olur.

## Hub'ın düğmesi neden çalışmıyor?

Düğme, hub'ın kendi kulaklık ses seviyesini ayarlar ve çevrildiğini bilgisayara bildirmez: USB kayıtlarında
hiçbir sinyal görülmedi. Bu yüzden sayfalar klavyeyle gezilir, ses çubuğu da Windows'un ses seviyesini gösterir.

## Gizlilik ve güvenlik

- Uygulama internete bağlanmaz. Görüntüler yalnızca bu bilgisayardaki SteelSeries GG'ye gönderilir, başka adres reddedilir.
- Claude limitleri 5 dakikada bir `claude -p /usage` ile okunur. O bağlantıyı Claude Code kurar; uygulama giriş
  bilgilerine dokunmaz.
- Şarkı adı, cihaz adı ve limitler diske yazılmaz. Diskte yalnızca ayarlar durur.
- Yönetici izni gerekmez.

## Geliştirme

```powershell
dotnet test AudioHub.sln
dotnet run --project src/AudioHub -- --preview preview   # sayfaları PNG olarak yazar
```

Yeni sayfa eklemek için `IPage` uygulayıp `TrayApp` içindeki `PageDirector` listesine ekle. Sayfalar dört kenarda
1 piksel boş bırakmalı: görüntü, OLED'de iz kalmasın diye 2 dakikada bir 1 piksel kayar.

## Lisans

[MIT](LICENSE). Bu bağımsız bir projedir; SteelSeries ve Anthropic ile bağlantısı yoktur, adlar sahiplerinin markasıdır.
