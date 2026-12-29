<div align="center">

<img src="docs/images/hero.svg" alt="Notchwick: farklı renk temalarındaki sekmeler kayarken etraflarında anahtar kelimeli bir şerit dolanıyor" width="100%">

**Windows için ekranın üst ortasında yaşayan, cam görünümlü bir kontrol merkezi.**

Medya, bildirimler, takvim, zamanlayıcı ve alarmlar, pano geçmişi, telefona dosya gönderme, ses cihazları, sistem durumu ve hızlı ayarlar —
hepsi imleci ekranın tepesine götürünce açılan tek bir "notch"ta.

![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)
![WPF](https://img.shields.io/badge/UI-WPF-0C54C2)
![Windows](https://img.shields.io/badge/Windows-10%202004%2B%20%7C%2011-0078D4?logo=windows&logoColor=white)
![Testler](https://img.shields.io/badge/testler-643%20ge%C3%A7iyor-2EA043)
[![Lisans: MIT](https://img.shields.io/badge/lisans-MIT-lightgrey)](LICENSE)

**[⬇ Son sürümü indir](https://github.com/OguzhanYDogan/Notchwick/releases/latest)** · [Nasıl kurulur?](#kurulum) · [English](#english)

</div>

---

## İçindekiler

- [Neden Notchwick?](#neden-notchwick)
- [Temalar](#temalar)
- [Özellikler](#özellikler)
- [Kısayollar ve kullanım](#kısayollar-ve-kullanım)
- [Kurulum](#kurulum)
- [Kaynaktan derleme](#kaynaktan-derleme)
- [Mimari](#mimari)
- [Gizlilik ve güvenlik](#gizlilik-ve-güvenlik)
- [Performans](#performans)
- [English](#english)
- [Lisans](#lisans)

---

## Neden Notchwick?

Windows'ta sık kullanılan şeyler ekranın dört bir yanına dağılmış durumda: medya kontrolleri bir yerde,
bildirimler sağ altta, ses cihazı seçimi tepside, takvim saatin arkasında. Notchwick bunları ekranın üst
ortasındaki tek bir yere toplar.

- **Göz önünde ama yolda değil.** Kapalıyken küçük bir hap. İmleç üstüne gelince yumuşak bir
  animasyonla açılır, uzaklaşınca kendiliğinden kapanır.
- **Odak çalmaz.** Notch'a tıklamak, o an yazdığınız penceredeki imleci kaybettirmez.
- **Tam ekranda kaybolur.** Oyun ya da video tam ekrana geçince notch su damlası gibi yukarı çekilip gizlenir.
- **Camdan yapılmış gibi.** Açık notch arkasındaki ekranı büker, seçtiğiniz öğeye ışığı kıran bir mercek kayar.
- **Rengi size kalmış.** Yedi temadan biri seçilir; çubuklar, anahtarlar, açık düğmeler ve
  takvim Windows'un vurgu rengini izler.

---

## Temalar

<img src="docs/images/themes.png" alt="Aynı sekme yedi temada: Siyah, Antrasit, Koyu mavi, Koyu yeşil, Koyu kırmızı, Açık, Sepya" width="100%">

**Ayarlar → Tema**'dan seçilir ve hemen uygulanır, yeniden başlatmak gerekmez. Yazıların ve sinyal renklerinin
her temada okunur kaldığı birim testleriyle denetlenir.

Çubukların, anahtarların, açık düğmelerin ve takvimin rengi temadan değil **Windows'un vurgu renginden** gelir
(Ayarlar → Kişiselleştirme → Renkler). Orada değiştirince notch da hemen değişir; renk temaya göre açılır ya da
koyulaşır. Buradaki görsellerde vurgu rengi mavi.

---

## Özellikler

### Cam görünümü

- Yatay kaydırıcıların ve anahtarların tutamağı ile seçili sekmenin, günün, cihazın ve güç modunun üstündeki mercek
  camdan: altlarındakini büker, hareket ederken ışığı renklerine ayırır.
- Kenarlar yalnızca imlecin yakınında parlar.
- Windows'ta animasyonlar kapalıysa mercekler hareket etmez. Ekran kartı efektleri desteklemiyorsa düz bir görünüm
  kullanılır.
- Arkadaki ekranın bükülmesi [ayarlardan](#ayarlar) kapatılabilir.

### Medya

<img src="docs/images/media.png" alt="Notchwick medya sekmesi: albüm kapağı, plak, ilerleme çubuğu ve uygulama sesi" width="560">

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

<img src="docs/images/notifications.png" alt="Notchwick bildirimler sekmesi" width="560">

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
- **Hatırlatma:** Etkinlik vaktinde ya da 5, 15, 30 dakika, 1 saat önce haber verilir. Notch genişler ve bir kez kısa çalar;
  kapalı notch, etkinlik başlayana kadar kalan dakikayı sayar.

<img src="docs/images/calendar-pills.png" alt="Kapalı notch: etkinliğe kalan dakika ve etkinlik hatırlatması">

- Etkinliği olan günler ay görünümünde bir noktayla işaretlenir; geçmiş etkinlikler soluklaşır.
- Etkinlikler yerelde, Notchwick'in kendi dosyasında saklanır.

### Zaman

<img src="docs/images/time.png" alt="Notchwick zaman sekmesi: dakika ve saniye halkası, hazır süreler ve Başlat düğmesi" width="560">

- **Zamanlayıcı:** Dıştaki halka dakikayı, içteki ince halka saniyeyi ayarlar. Boncuğu tutup çevirin, çizgiye tıklayın ya
  da üzerinde fare tekerleğini kullanın. 5 saniyeden 3 saate kadar kurulur; hazır süreler tek tıktır.
- **Pomodoro:** 25 dakika odak, 5 dakika mola, dört odakta bir uzun mola; süreler değiştirilebilir. Mola kendiliğinden
  başlar, odak sizi bekler.
- **Kronometre:** Onda bir saniyeyle, tur kaydederek.
- **Alarmlar ve hatırlatıcılar:** Bir kez ya da seçilen günlerde. Satırın sağ ucu üstüne gelince halı gibi kıvrılır,
  altından çıkan çöp kutusu bir saniye basılı tutulunca siler.

<img src="docs/images/time-alarms.png" alt="Alarmlar: on iki saatlik kadran ve alarm listesi" width="410"> <img src="docs/images/time-pomodoro.png" alt="Pomodoro: odak ve mola bölümlü halka" width="410">

<img src="docs/images/time-pills.png" alt="Kapalı notch: geri sayan zamanlayıcı ve süresi dolunca çıkan uyarı">

- Notch kapalıyken kalan süre hapın içinde sayar. Süre dolunca notch genişler ve siz **Durdur** diyene kadar uyarı kalır;
  ses kısık başlar, 10 dakika sonra kendiliğinden susar.
- Tam ekran uygulamalarda da görünür. Toplantıdayken yalnızca bir kez kısa çalar.
- Kapatıp açınca kalınan yerden sürer. Alarmların çalması için Notchwick'in açık olması gerekir; bilgisayar uykudayken
  geçen alarm 5 dakikadan çok geciktiyse çalmaz, kaçırıldı diye gösterilir.

### Pano geçmişi

<img src="docs/images/clipboard.png" alt="Notchwick pano geçmişi sekmesi" width="560">

- Kopyalanan metinler ve görseller listelenir; tıklayınca tekrar panoya kopyalanır.
- Arama, sabitleme ve silme. Sabitlenen öğeler sınır dolsa da silinmez.
- **Gizli öğeler:** Sabitlenen bir metne kilit simgesiyle ad verilir; listede içeriği yerine adı görünür. Tıklayınca
  içerik ekrana gelmeden kopyalanır ve 30 saniye sonra panodan silinir.
- Geçmiş sınırı ayarlanabilir (varsayılan 200 öğe).
- Parola yöneticilerinden kopyalanan içerik **kaydedilmez** (bkz. [Gizlilik](#gizlilik-ve-güvenlik)).

### Dosya çekmecesi

<img src="docs/images/drawer.png" alt="Notchwick dosya çekmecesi: üç dosya ve Telefona gönder düğmesi" width="560">

Dosyaları telefonunuza kablosuz gönderir. Telefona uygulama kurmak gerekmez.

1. Dosyaları notch'un üstüne sürükleyin; notch kendiliğinden açılır. Dosyalar kopyalanmaz, yalnızca yerleri hatırlanır.
2. **Telefona gönder**'e basın ve telefonunuzun kamerasını QR koda tutun.
3. Açılan sayfadan dosyaları tek tek ya da topluca zip olarak indirin. İlerleme notch'taki cam halkada görünür.

<img src="docs/images/drawer-qr.png" alt="Çekmecede QR kod" width="410"> <img src="docs/images/drawer-ring.png" alt="Aktarımın ilerlemesini gösteren cam halka" width="410">

- Telefonda açılan sayfa, Notchwick'te seçili temanın ve Windows vurgu renginin renklerini kullanır.
- Telefon ve bilgisayar aynı ağda olmalıdır. Windows'ta *Ortak* olarak işaretli ağlarda paylaşım açılmaz.
- İlk gönderimde Windows Güvenlik Duvarı izin sorabilir: **özel ağlar** için izin verin.
- Gönderim bitince çekmece boşalır; **Geri al** dosyaları yerine koyar. Notchwick kapanınca liste silinir.

### Ses cihazları

<img src="docs/images/audio.png" alt="Notchwick ses cihazları sekmesi" width="560">

- Çıkış (hoparlör, kulaklık) ve giriş (mikrofon) cihazları arasında tek tıkla geçiş; her cihaz türünün kendi
  simgesi var.
- Çıkışı sessize alma, mikrofonu kapatma ve ses düzeyleri.
- Mikrofon kapalıyken notch kapalı haldeyken de küçük kırmızı bir nokta gösterir.

### Sistem

<img src="docs/images/system.png" alt="Notchwick sistem sekmesi" width="560">

- CPU, GPU ve RAM kullanımı ile son 60 saniyelik küçük grafikler.
- Değerler yalnızca Sistem sekmesi açıkken okunur; başka bir sekmedeyken ya da notch kapalıyken ölçüm durur.

### Kontrol paneli

<img src="docs/images/controls.png" alt="Notchwick kontrol paneli sekmesi" width="560">

- Parlaklık ve ses için dikey çubuklar: içlerindeki renkli cam seviyeyle yükselir, ses kapalıyken griye döner.
- Düğmeler kalın camdandır; açılınca renk simgeden yayılır.
- Wi-Fi, Bluetooth, Gece ışığı, Sustur, Odaklanma ve Harici ekran kutucukları.
- Güç modu seçici: **Pil · Dengeli · Performans**.

### Ayarlar

<img src="docs/images/settings.png" alt="Notchwick ayarlar sekmesi" width="560">

- Tema seçimi (bkz. [Temalar](#temalar)).
- **Görev çubuğunu temaya uydur:** Windows görev çubuğu temanın rengini alır. Bunun için Windows'un modu da temaya
  uyar: Açık ve Sepya'da açık, diğerlerinde koyu olur; Başlat menüsü ve bildirim merkezi de değişir, uygulamalar
  değişmez. Kapatınca veya Notchwick'ten çıkınca eski görünüm döner.
- **Arkadaki ekranı camda kır:** Açık notch, arkasındaki ekranı cam gibi büker. Görüntü açılırken bir kez alınır,
  sonradan değişenleri izlemez.
- Windows ile başlatma.
- **Alarm sesi:** Damla, Kalimba ya da Şafak. Düğmeye basınca sıradaki ses seçilir ve çalar.
- **Yeni sürüm haberi:** Yeni bir sürüm çıkınca ayarlar düğmesinde bir nokta belirir. Sürüm düğmesine basınca yenilikler ve
  indirme sayfası açılır. Kapatılabilir.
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

Windows 10 sürüm 2004 (19041) veya üstü ya da Windows 11, 64 bit gerekir. Başka bir şey kurmanız gerekmez.

1. [Sürümler sayfasından](https://github.com/OguzhanYDogan/Notchwick/releases/latest) `Notchwick-Setup-<sürüm>.exe` dosyasını indirin.
2. Dosyayı çalıştırın. Yönetici izni istemez, yalnızca sizin hesabınıza kurulur.
3. İmleci ekranın üst ortasına götürün.

**"Windows bilgisayarınızı korudu" uyarısı çıkarsa:** Kurulum dosyası ücretli bir sertifikayla imzalı olmadığı
için Windows onu tanımaz. **Ek bilgi → Yine de çalıştır** ile devam edebilirsiniz. Dosyanın değişmediğinden emin
olmak için özetini sürüm sayfasındaki SHA-256 değeriyle karşılaştırın:

```powershell
Get-FileHash .\Notchwick-Setup-*.exe
```

**Güncelleme:** Yeni sürümün kurulum dosyasını çalıştırmanız yeterli. Açık olan Notchwick'i kendisi kapatır,
ayarlarınız ve geçmişiniz korunur.

**Kaldırma:** Windows'ta **Ayarlar → Uygulamalar → Yüklü uygulamalar → Notchwick → Kaldır**.
Ayarların ve geçmişin de silinip silinmeyeceğini sorar.

### Bildirim izni

Bildirimler sekmesi, Windows'ta **Ayarlar → Gizlilik ve güvenlik → Bildirimler** altındaki
"Uygulamaların bildirimlerime erişmesine izin ver" seçeneği açıksa çalışır. Kapalıysa yalnızca bu sekme
boş kalır; diğer sekmeler normal çalışmaya devam eder.

---

## Kaynaktan derleme

[.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) gerekir.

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
Yeni sürüm çıkarma adımları: [docs/releasing.md](docs/releasing.md).

Uygulama tek örnek olarak çalışır; ikinci kez açılırsa kendiliğinden kapanır.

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
│  │  ├─ Effects/              cam gölgelendiricileri (HLSL) ve derleme betiği
│  │  ├─ Services/             Windows ile konuşan katman (medya, ses, pano, bildirim…)
│  │  ├─ Interop/              Win32 ve COM tanımları
│  │  ├─ Themes/               ortak stiller: düğmeler, kaydırıcılar, yazı tipleri
│  │  └─ Controls/             cam mercek, kaydırıcı, anahtar ve paneller
│  └─ Notchwick.Core/         arayüzsüz, test edilebilir mantık
│     ├─ Calendar/             ay ızgarası, saat girişi, etkinlik deposu
│     ├─ Clocks/               zamanlayıcı, pomodoro, kronometre, alarmlar ve alarm sesleri
│     ├─ Notifications/        bildirim farkı, göreli zaman, kaydırarak silme eşiği
│     ├─ Clipboard/            geçmiş, sınır, sabitleme
│     ├─ Drawer/               dosya çekmecesi, paylaşım sunucusu, telefon sayfası, halkanın hareketi
│     ├─ Geometry/             notch ölçüleri ve hover kuralları
│     ├─ Stats/                CPU/GPU hesapları
│     ├─ Updates/              yeni sürüm bilgisinin okunması
│     ├─ Themes/               tema paletleri, vurgu rengi ve kontrast hesabı
│     ├─ Glass/                camın arka planı ve gölgesi
│     ├─ Motion/               merceklerin yay hareketi
│     ├─ Meetings/             toplantı uygulamaları ve ses dalgası
│     └─ …
├─ tests/Notchwick.Tests/     xUnit testleri
├─ installer/                  kurulum dosyası
└─ docs/                       görseller ve yol haritası
```

**Teknolojiler:** .NET 10, WPF, CommunityToolkit.Mvvm, NAudio (WASAPI), QRCoder, Windows Runtime API'leri.

Windows'a erişirken mümkün olan her yerde resmi arayüzler kullanılır:

| Özellik | Kaynak |
|---|---|
| Medya | `GlobalSystemMediaTransportControlsSessionManager` |
| Bildirimler | `UserNotificationListener` |
| Pano | `AddClipboardFormatListener` |
| Görev çubuğu rengi | `SetWindowCompositionAttribute` (belgelenmemiş) |
| Ses düzeyi ve sessize alma | `IAudioEndpointVolume`, ses oturumları |
| Wi-Fi ve Bluetooth | `Windows.Devices.Radios` |
| Parlaklık | WMI `WmiMonitorBrightnessMethods` |
| Güç modu | `PowerSetActiveOverlayScheme` |
| Vurgu rengi | `UISettings` |

---

## Gizlilik ve güvenlik

- **Her şey yerelde kalır.** Verileriniz internete gönderilmez; dosya çekmecesi yalnızca ev ağınızda çalışır. Tek internet
  isteği, günde bir kez GitHub'a son sürümün sorulmasıdır: sizinle ilgili bilgi içermez, ama her istek gibi IP adresiniz
  GitHub'a görünür. **Ayarlar → sürüm düğmesi → Yeni sürümü haber ver** ile kapatılır. Ayarlar, pano geçmişi,
  alarmlar ve etkinlikler `%AppData%\Notchwick` klasöründe tutulur.
- **Pano geçmişi şifrelidir.** Metinler ve görseller Windows hesabınıza bağlı olarak şifrelenir; dosyaları başka
  bir hesap ya da bilgisayar açamaz.
- **Parolalar kaydedilmez.** Parola yöneticilerinin işaretlediği pano içeriği
  (`ExcludeClipboardContentFromMonitorProcessing`) geçmişe hiç alınmaz.
- **Gizli öğeler ekranda görünmez.** Kopyalandıklarında Windows'un pano geçmişine (<kbd>Win</kbd> + <kbd>V</kbd>)
  ve bulut eşitlemesine alınmamaları istenir. Aramada yalnızca adlarıyla bulunurlar. Oturumunuz açıkken
  bilgisayarın başına geçen biri yine de kopyalayabilir.
- **Ayarlarınız geri gelir.** Bildirim baloncuklarını gizleme ve görev çubuğunu temaya uydurma seçenekleri,
  değiştirdikleri Windows ayarlarının önce bir yedeğini alır. Seçenek kapatıldığında, uygulama kapandığında ve bir çökmeden sonraki ilk
  açılışta asıl ayarlar geri yüklenir.
- **Dosya paylaşımı kısa sürelidir.** Telefona gönderirken bilgisayarda küçük bir sunucu açılır; aktarım bitince,
  vazgeçince ya da 10 dakika indirme olmayınca kapanır. Yalnızca çekmecedeki dosyaları, her seferinde değişen rastgele
  bir adresten verir. Bağlantı şifreli değildir (HTTP); QR kodu gören ve aynı ağda olan biri dosyaları indirebilir.
- **Ekran görüntüsü saklanmaz.** Cam görünümü için notch açılırken (ya da bu seçenek açılınca) yalnızca arkasında
  kalan alanın görüntüsü alınır; bellekte durur, diske yazılmaz ve notch kapanınca bırakılır. Ayarlardan kapatılabilir.
- **Kendi kendini sınırlar.** Hata günlüğü 1 MB'ı geçince eskisinin yerine yenisi başlar; disk dolmaz.

---

## Performans

Boştayken 30 saniye boyunca ölçülen değerler (Intel Core i7-1355U, 12 çekirdek):

| | |
|---|---|
| İşlemci | ~%0,2 |
| Ekran kartı | %0 |
| Bellek | ~150 MB |
| Diskte | ~185 MB program (.NET dahil), birkaç MB veri |

Sistem ölçümleri yalnızca Sistem sekmesi açıkken çalışır. Notch kapalıyken tek hareket, müzik çalarken
hapın içindeki küçük ses dalgasıdır. Açılıp kapanırken sekme içeriği her karede yeniden yerleştirilmez;
animasyon yalnızca notch'un kabuğunu hareket ettirir.

---

## English

Notchwick is a glass-look control center for Windows that lives at the top centre of the screen. Move the pointer
to the small pill and it opens; move away and it closes. It never takes focus from the window you are typing in.
The open notch bends the desktop behind it like glass, and filled controls follow the Windows accent colour.

- **Media:** cover, progress, playback buttons and the volume of the playing app
- **Notifications:** the Windows notification center, with swipe to delete
- **Calendar:** month view and your own events with reminders, stored on your computer
- **Time:** timer, pomodoro, stopwatch and alarms; the countdown stays visible in the closed notch
- **Clipboard history:** text and images, searchable and encrypted; password manager content is skipped
- **File drawer:** drop files on the notch and download them on your phone by scanning a QR code (same network, no app)
- **Audio devices, system usage and quick settings**, plus a meeting indicator and seven colour themes

**Install:** download `Notchwick-Setup-<version>.exe` from the
[latest release](https://github.com/OguzhanYDogan/Notchwick/releases/latest) and run it. It needs 64-bit Windows 10
version 2004 or later, or Windows 11, and no administrator rights. The installer is not code-signed, so Windows may show
"Windows protected your PC": choose **More info → Run anyway**.

The app's interface is in Turkish for now. Your data never leaves your computer; the file drawer works within your
own network only. Once a day Notchwick asks GitHub for the latest version, which can be switched off in the settings.

---

## Lisans

[MIT](LICENSE) © 2026 Oğuzhan Yusuf Doğan. Kullanılan kütüphaneler:
[THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).
