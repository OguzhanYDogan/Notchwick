<div align="center">

<img src="docs/images/hero.svg" alt="Notchwick: farklı renk temalarındaki sekmeler kayarken etraflarında anahtar kelimeli bir şerit dolanıyor" width="100%">

**Windows için ekranın üst ortasında yaşayan, cam görünümlü bir kontrol merkezi.**

Medya, bildirimler, takvim, pano geçmişi, ses cihazları, sistem durumu ve hızlı ayarlar —
hepsi imleci ekranın tepesine götürünce açılan tek bir "notch"ta.

![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)
![WPF](https://img.shields.io/badge/UI-WPF-0C54C2)
![Windows](https://img.shields.io/badge/Windows-10%202004%2B%20%7C%2011-0078D4?logo=windows&logoColor=white)
![Testler](https://img.shields.io/badge/testler-361%20ge%C3%A7iyor-2EA043)

</div>

---

## İçindekiler

- [Neden Notchwick?](#neden-notchwick)
- [Temalar](#temalar)
- [Özellikler](#özellikler)
- [Kısayollar ve kullanım](#kısayollar-ve-kullanım)
- [Kurulum](#kurulum)
- [Mimari](#mimari)
- [Gizlilik ve güvenlik](#gizlilik-ve-güvenlik)
- [Performans](#performans)

---

## Neden Notchwick?

Windows'ta sık kullanılan şeyler ekranın dört bir yanına dağılmış durumda: medya kontrolleri bir yerde,
bildirimler sağ altta, ses cihazı seçimi tepside, takvim saatin arkasında. Notchwick bunları ekranın üst
ortasındaki tek bir yere toplar.

- **Göz önünde ama yolda değil.** Kapalıyken küçük bir hap. İmleç üstüne gelince yumuşak bir
  animasyonla açılır, uzaklaşınca kendiliğinden kapanır.
- **Odak çalmaz.** Notch'a tıklamak, o an yazdığınız penceredeki imleci kaybettirmez.
- **Tam ekranda kaybolur.** Oyun ya da video tam ekrana geçince notch su damlası gibi yukarı çekilip gizlenir.
- **Rengi size kalmış.** Yedi temadan biri seçilir; takvim, Windows'un vurgu rengini izler.

---

## Temalar

<img src="docs/images/themes.png" alt="Aynı sekme yedi temada: Siyah, Antrasit, Koyu mavi, Koyu yeşil, Koyu kırmızı, Açık, Sepya" width="100%">

**Ayarlar → Tema**'dan seçilir ve hemen uygulanır, yeniden başlatmak gerekmez. Yazıların ve sinyal renklerinin
her temada okunur kaldığı birim testleriyle denetlenir.

---

## Özellikler

### Medya

- Şu an çalan parçanın kapağı, adı, sanatçısı ve ilerleme çubuğu.
- Önceki / oynat-duraklat / sonraki düğmeleri — Spotify, tarayıcılar ve Windows'un medya kontrolünü
  destekleyen her uygulamayla çalışır.
- **Uygulamaya özel ses düzeyi:** Çalan uygulamanın sesi, sistem sesinden bağımsız olarak doğrudan
  buradan ayarlanır.
- Notch kapalıyken bile hapın içinde küçük kapak ve hareketli bir ses dalgası görünür.

### Ses ve toplantı göstergesi

<img src="docs/images/pills.png" alt="Kapalı notch: ses düzeyi şeridi, mikrofonu kapalı ve açık toplantı göstergesi">

- **Ses tuşları:** Windows'un ses göstergesi yerine notch genişleyip düzeyi gösterir. Ayarlardan kapatılabilir;
  tam ekran uygulamalarda Windows'un kendi göstergesi çıkar.
- **Toplantıdayken:** Uygulamanın simgesi, geçen süre ve gerçek sesi izleyen bir dalga görünür. Turuncu sizin,
  yeşil karşı tarafın sesidir.
- Teams'te mikrofonun açık mı kapalı mı olduğu da gösterilir.

### Bildirimler

- Windows bildirim merkezindeki bildirimlerin aynısı: uygulama simgesi, başlık, metin ve
  *şimdi · 5 dk · 2 sa · dün* biçiminde zaman.
- **Telefondaki gibi kaydırarak silme:** Satırı sola çektikçe arkasından bir çöp kutusu ve dolan bir
  ilerleme halkası belirir; eşik geçilip bırakılınca bildirim silinir.
- Tek tek silme (✕) ve iki tıklamayla onaylanan *Tümünü temizle*.
- Buradan silinen bildirim Windows bildirim merkezinden de silinir.
- Yeni bir bildirim geldiğinde notch genişleyerek onu kısa süre gösterir. Notch o sırada açıksa bildirim
  kaybolmaz; sıraya alınır ve notch kapanınca gösterilir.
- İsteğe bağlı: Windows'un sağ alttaki bildirim baloncukları gizlenir, bildirimler yalnızca notch'ta görünür.

### Takvim

<img src="docs/images/calendar.png" alt="Notchwick takvim sekmesi" width="560">

- Telefon widget'larını andıran iki sütunlu düzen: solda günün adı, büyük gün numarası ve o günün
  etkinlikleri; sağda ay görünümü.
- Gün değiştirildiğinde seçim halkası yeni güne kayar, büyük numara aradaki sayıları kaydırarak
  değişir.
- **Etkinlik ekleme ve düzenleme** notch'un içinde, ayrı bir pencere açmadan:
  - Başlık, saat ve dakika için oklu kutular (saat 1, dakika 10 adım; ara değerler elle yazılır).
  - Yeni etkinliğe akıllı varsayılan saat: bugün için bir sonraki tam saat, diğer günler için 09:00.
  - Renk noktasından açılan ince bir şeritte vurgu rengi ve 7 canlı renk.
- Etkinliği olan günler ay görünümünde bir noktayla işaretlenir; geçmiş etkinlikler soluklaşır.
- Etkinlikler yerelde, Notchwick'in kendi dosyasında saklanır.

### Pano geçmişi

<img src="docs/images/clipboard.png" alt="Notchwick pano geçmişi sekmesi" width="560">

- Kopyalanan metinler ve görseller listelenir; tıklayınca tekrar panoya kopyalanır.
- Arama, sabitleme ve silme. Sabitlenen öğeler sınır dolsa da silinmez.
- Geçmiş sınırı ayarlanabilir (varsayılan 200 öğe).
- Parola yöneticilerinden kopyalanan içerik **kaydedilmez** (bkz. [Gizlilik](#gizlilik-ve-güvenlik)).

### Ses cihazları

<img src="docs/images/audio.png" alt="Notchwick ses cihazları sekmesi" width="560">

- Çıkış (hoparlör, kulaklık) ve giriş (mikrofon) cihazları arasında tek tıkla geçiş.
- Çıkışı sessize alma, mikrofonu kapatma ve ses düzeyleri.
- Mikrofon kapalıyken notch kapalı haldeyken de küçük kırmızı bir nokta gösterir.

### Sistem

<img src="docs/images/system.png" alt="Notchwick sistem sekmesi" width="560">

- CPU, GPU ve RAM kullanımı ile son 60 saniyelik küçük grafikler.
- Değerler yalnızca Sistem sekmesi açıkken okunur; başka bir sekmedeyken ya da notch kapalıyken ölçüm durur.

### Kontrol paneli

<img src="docs/images/controls.png" alt="Notchwick kontrol paneli sekmesi" width="560">

- Parlaklık ve ses için dikey kaydırıcılar.
- Wi-Fi, Bluetooth, Gece ışığı, Sustur, Odaklanma ve Harici ekran kutucukları.
- Güç modu seçici: **Pil · Dengeli · Performans**.

### Ayarlar

<img src="docs/images/settings.png" alt="Notchwick ayarlar sekmesi" width="560">

- Tema seçimi (bkz. [Temalar](#temalar)).
- Windows ile başlatma.
- Pano geçmişi sınırı ve geçmişi temizleme.
- Windows bildirim baloncuklarını gizleme ve ses göstergesini notch'ta gösterme.
- Kısayolların listesi.

---

## Kısayollar ve kullanım

| Eylem | Nasıl |
|---|---|
| Notch'u aç | İmleci ekranın üst ortasındaki hapın üstüne getirin |
| Notch'u kapat | İmleci uzaklaştırın (400 ms sonra kapanır) |
| Notch'u aç / kapat | <kbd>Win</kbd> + <kbd>Alt</kbd> + <kbd>N</kbd> veya tepsi simgesine sol tık |
| Mikrofonu kapat / aç | <kbd>Win</kbd> + <kbd>Alt</kbd> + <kbd>U</kbd> |
| Ayarlar, Çıkış | Tepsi simgesine sağ tık |

Notch içinde bir yazı kutusuna (pano araması, etkinlik başlığı) tıklandığında klavye notch'a geçer ve notch
siz işinizi bitirene kadar açık kalır.

---

## Kurulum

### Gereksinimler

- Windows 10 sürüm 2004 (19041) veya üstü, ya da Windows 11
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

### Derleme ve çalıştırma

```powershell
git clone https://github.com/OguzhanYDogan/Notchwick.git
cd Notchwick
dotnet run --project src/Notchwick
```

Testler:

```powershell
dotnet test tests/Notchwick.Tests
```

Kurulum dosyasını üretmek için ([Inno Setup 6](https://jrsoftware.org/isinfo.php) gerekir):

```powershell
powershell -ExecutionPolicy Bypass -File installer/build.ps1
```

Sonuç `artifacts` klasörüne yazılır. .NET dahildir; kuran kişinin ayrıca bir şey yüklemesi gerekmez.

Uygulama tek örnek olarak çalışır; ikinci kez açılırsa kendiliğinden kapanır.

### Bildirim izni

Bildirimler sekmesi, Windows'ta **Ayarlar → Gizlilik ve güvenlik → Bildirimler** altındaki
"Uygulamaların bildirimlerime erişmesine izin ver" seçeneği açıksa çalışır. Kapalıysa yalnızca bu sekme
boş kalır; diğer sekmeler normal çalışmaya devam eder.

---

## Mimari

Notchwick iki projeden oluşur. Arayüzden bağımsız bütün kurallar ayrı bir kütüphanede durur ve birim
testleriyle sınanır.

```
Notchwick/
├─ src/
│  ├─ Notchwick/              WPF uygulaması
│  │  ├─ Notch/                notch penceresi, açılma animasyonu, sekme çubuğu
│  │  │  └─ Tabs/              her sekme: XAML + ViewModel
│  │  ├─ Services/             Windows ile konuşan katman (medya, ses, pano, bildirim…)
│  │  ├─ Interop/              Win32 ve COM tanımları
│  │  └─ Themes/               ortak stiller: düğmeler, kaydırıcılar, yazı tipleri
│  └─ Notchwick.Core/         arayüzsüz, test edilebilir mantık
│     ├─ Calendar/             ay ızgarası, saat girişi, etkinlik deposu
│     ├─ Notifications/        bildirim farkı, göreli zaman, kaydırarak silme eşiği
│     ├─ Clipboard/            geçmiş, sınır, sabitleme
│     ├─ Geometry/             notch ölçüleri ve hover kuralları
│     ├─ Stats/                CPU/GPU hesapları
│     ├─ Themes/               tema paletleri ve kontrast hesabı
│     ├─ Meetings/             toplantı uygulamaları ve ses dalgası
│     └─ …
├─ tests/Notchwick.Tests/     xUnit testleri
└─ docs/                       tasarım belgesi ve özellik planları
```

**Teknolojiler:** .NET 10, WPF, CommunityToolkit.Mvvm, NAudio (WASAPI), Windows Runtime API'leri.

Windows'a erişirken mümkün olan her yerde resmi arayüzler kullanılır:

| Özellik | Kaynak |
|---|---|
| Medya | `GlobalSystemMediaTransportControlsSessionManager` |
| Bildirimler | `UserNotificationListener` |
| Pano | `AddClipboardFormatListener` |
| Ses düzeyi ve sessize alma | `IAudioEndpointVolume`, ses oturumları |
| Wi-Fi ve Bluetooth | `Windows.Devices.Radios` |
| Parlaklık | WMI `WmiMonitorBrightnessMethods` |
| Güç modu | `PowerSetActiveOverlayScheme` |
| Vurgu rengi | `UISettings` |

---

## Gizlilik ve güvenlik

- **Her şey yerelde kalır.** Notchwick internete hiçbir veri göndermez. Ayarlar, pano geçmişi ve
  etkinlikler `%AppData%\Notchwick` klasöründe tutulur.
- **Pano geçmişi şifrelidir.** Metinler ve görseller Windows hesabınıza bağlı olarak şifrelenir; dosyaları başka
  bir hesap ya da bilgisayar açamaz.
- **Parolalar kaydedilmez.** Parola yöneticilerinin işaretlediği pano içeriği
  (`ExcludeClipboardContentFromMonitorProcessing`) geçmişe hiç alınmaz.
- **Ayarlarınız geri gelir.** Bildirim baloncuklarını gizleme seçeneği, değiştirdiği Windows ayarlarının
  önce bir yedeğini alır. Seçenek kapatıldığında, uygulama kapandığında ve bir çökmeden sonraki ilk
  açılışta asıl ayarlar geri yüklenir.
- **Kendi kendini sınırlar.** Hata günlüğü 1 MB'ı geçince eskisinin yerine yenisi başlar; disk dolmaz.

---

## Performans

Boştayken 30 saniye boyunca ölçülen değerler (Intel Core i7-1355U, 12 çekirdek):

| | |
|---|---|
| İşlemci | ~%0,2 |
| Ekran kartı | %0 |
| Bellek | ~150 MB |
| Diskte | ~27 MB program, birkaç MB veri |

Sistem ölçümleri yalnızca Sistem sekmesi açıkken çalışır. Notch kapalıyken tek hareket, müzik çalarken
hapın içindeki küçük ses dalgasıdır. Açılıp kapanırken sekme içeriği her karede yeniden yerleştirilmez;
animasyon yalnızca notch'un kabuğunu hareket ettirir.
