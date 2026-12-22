# Arctis OLED Display tasarım notu

**Amaç:** Kullanılmayan Arctis Pro Wireless hub'ının (USB 1038:1290) 128×48 OLED ekranı masada
saat, Claude Code limitleri ve çalan şarkıyı göstersin.

**Kararlar**
- Saat ana ekran; müzik çalarken şarkı kalır. Claude, ses ve Bluetooth yalnızca bir şey olunca çıkar.
- Sayfalar Ctrl+Alt+Sol / Sağ ile gezilir; hub düğmesi bilgisayara sinyal göndermiyor (README).
- Çizim SteelSeries GG'nin resmi GameSense arayüzünden yapılır, GG açık kalır.
- Windows kilitliyken ya da bilgisayara dokunulmayınca ekran koruyucu oynar, monitör uyuyunca ekran kararır.

**Yaklaşımlar**
- *GameSense (seçildi):* belgelenmiş, hub üzerinde saniyede 20 kareye kadar denendi. Bedeli GG'nin açık kalması.
- *Doğrudan USB HID (elendi):* resmi değil; sık güncellemede görüntünün bozulduğu raporlanmış.

**Kullanım verisi**
- `claude -p /usage` yerel bir komuttur: maliyeti 0, model çağrısı yok.
- Komut tanınmazsa metin modele gider ve limitten harcar. Yanıtta `total_cost_usd` ya da
  `duration_api_ms` sıfırdan büyükse uygulama sorgulamayı durdurur.
- Uydurma değer gösterilmez: veri yoksa sayfa atlanır, 15 dakikadan eskiyse "eski" yazar.

**Kapsam dışı:** hub düğmesi, hava durumu, bilgisayar durumu.
