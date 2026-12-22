# GlassNotch — Yol haritası

Sonra ele alınacak fikirler ve notlar. Her madde, başlanmadan önce ayrıca tasarlanır.

## Medya sekmesi

- **Plak görünümü:** Kapak, bir plağın ortasına yerleştirilmiş olarak gösterilir. Müzik çalarken plak döner,
  duraklatılınca yavaşlayarak durur.
- **Şarkı sözleri:** Çalan parçanın sözleri kapağın yanında gösterilir.
  - Windows'un medya kontrolü şarkı sözü vermez. Spotify'ın resmi API'sinde de şarkı sözü yoktur; uygulamanın
    kendi sözleri belgelenmemiş bir adresten gelir ve kullanım koşulları gereği kullanılmamalı.
  - Uygulanabilir kaynak: [LRCLIB](https://lrclib.net). Ücretsiz, anahtar gerektirmez; parça adı, sanatçı,
    albüm ve süreyle aranır. Çoğu şarkıda zamanlı söz (LRC) vardır.
  - Zamanlı sözlerde o an söylenen satır, Windows'un verdiği çalma konumuna göre vurgulanır. Spotify konumu
    seyrek bildirdiği için aradaki süre uygulamada tahmin edilmelidir.
  - Spotify'a özel değildir; adı ve sanatçısı belli her medyada çalışır.
  - Söz bulunamazsa alan gizlenir.
  - Bu özellik internete istek gönderir. README'deki "GlassNotch internete hiçbir veri göndermez" cümlesi
    güncellenmeli; özelliğin ayarlardan kapatılabilmesi düşünülmeli.
  - Sözlerin telif hakkı sahiplerindedir; uygulama herkese dağıtılacaksa bu göz önünde bulundurulmalı.

## Ses sekmesi

- Giriş ve çıkış bölümlerinde görsel iyileştirme (ayrıntıları beyin fırtınasında belirlenecek).

## Toplantı göstergesi

- Açık notch'ta sessize alma ve toplantıdan çıkma düğmeleri.
- Mikrofon durumunun Teams dışındaki uygulamalarda (Zoom, Discord, Slack, tarayıcı) gösterilmesi.
- Toplantı adını göstermek.

## README

- Bildirimler ve Medya sekmelerinin ekran görüntüleri (bildirim merkezi temizlenip örnek bildirimler
  gönderildikten ve bir şarkı açıldıktan sonra).

## Diğer

- **Yüzen görev çubuğu:** Windows görev çubuğunun yerine ekranın altında ortalanmış, yuvarlak bir çubuk.
  `feat/floating-taskbar` dalında başlandı; main'in gerisinde kaldı.
- Birden çok monitör desteği.
- Kısayolların ayarlardan değiştirilebilmesi.
- Tekrarlayan ve tüm gün süren takvim etkinlikleri.
