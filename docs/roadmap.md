# Notchwick — Yol haritası

Sonra ele alınacak fikirler ve notlar. Her madde, başlanmadan önce ayrıca tasarlanır.

## Medya sekmesi

- **Şarkı sözleri:** Çalan parçanın sözleri kapağın yanında gösterilir.
  - Windows'un medya kontrolü şarkı sözü vermez. Spotify'ın resmi API'sinde de şarkı sözü yoktur; uygulamanın
    kendi sözleri belgelenmemiş bir adresten gelir ve kullanım koşulları gereği kullanılmamalı.
  - Uygulanabilir kaynak: [LRCLIB](https://lrclib.net). Ücretsiz, anahtar gerektirmez; parça adı, sanatçı,
    albüm ve süreyle aranır. Çoğu şarkıda zamanlı söz (LRC) vardır.
  - Zamanlı sözlerde o an söylenen satır, Windows'un verdiği çalma konumuna göre vurgulanır. Spotify konumu
    seyrek bildirdiği için aradaki süre uygulamada tahmin edilmelidir.
  - Spotify'a özel değildir; adı ve sanatçısı belli her medyada çalışır.
  - Söz bulunamazsa alan gizlenir.
  - Bu özellik internete istek gönderir. README'deki "Notchwick internete hiçbir veri göndermez" cümlesi
    güncellenmeli; özelliğin ayarlardan kapatılabilmesi düşünülmeli.
  - Sözlerin telif hakkı sahiplerindedir; uygulama herkese dağıtılacaksa bu göz önünde bulundurulmalı.

## Pano geçmişi

- **Windows Hello:** Gizli bir öğe kopyalanmadan önce PIN veya parmak izi istenmesi (isteğe bağlı ayar).
- **Notch'u ekran paylaşımından gizlemek:** Ayrı bir ayar olarak. Notch'un penceresinde çalışıp çalışmadığı
  denenmeli; kullanıcının kendi ekran görüntülerinde de görünmez.

## Ses sekmesi

- Giriş ve çıkış bölümlerinde görsel iyileştirme (ayrıntıları beyin fırtınasında belirlenecek).

## Toplantı göstergesi

- Açık notch'ta sessize alma ve toplantıdan çıkma düğmeleri.
- Mikrofon durumunun Teams dışındaki uygulamalarda (Zoom, Discord, Slack, tarayıcı) gösterilmesi.
- Toplantı adını göstermek.

## Diğer

- **Saydam görev çubuğu:** Windows 11 kendi yarı saydam katmanını rengin üstüne çizer; dışarıdan yalnızca renk
  verilebiliyor. Tam saydamlık, Gezgin'in içine kod yerleştirmeyi gerektirdiği için yapılmadı.
- **Yüzen görev çubuğu:** Windows görev çubuğunun yerine ekranın altında ortalanmış, yuvarlak bir çubuk.
- Birden çok monitör desteği.
- Kısayolların ayarlardan değiştirilebilmesi.
- Tekrarlayan ve tüm gün süren takvim etkinlikleri.
