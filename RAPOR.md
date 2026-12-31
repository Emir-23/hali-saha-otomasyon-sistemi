# Halı Saha Otomasyon Sistemi

| | |
|---|---|
| **Üniversite** | Fırat Üniversitesi, Teknoloji Fakültesi, Yazılım Mühendisliği Bölümü |
| **Ders** | Nesne Tabanlı Programlama — Dönem Projesi |
| **Yazarı** | Muhammed Emir Demirtaş |
| **Öğrenci No** | 240541052 |
| **Öğretim Üyesi** | Dr. Öğr. Üyesi Cem Baydoğan |
| **Araştırma Görevlisi** | Arş. Gör. Beyzanur Durmuş |
| **Teslim Tarihi** | 31.12.2026 |

## Özet

Halı sahalarda rezervasyon, ödeme ve stok bilgilerinin ayrı yerlerde tutulması, aynı saatin iki kişiye verilmesine ve borçların takip edilememesine yol açabilir. Bu projenin amacı, bu işlemleri tek yerde toplayan bir masaüstü uygulaması geliştirmektir. Projenin dayandığı temel düşünce, iş kurallarının arayüzden ayrı bir katmanda toplanması ve kayıt sırasında veritabanı kilidi kullanılmasıyla tutarsız kayıtların önlenebileceğidir.

Uygulama C#, .NET 9 ve Windows Forms ile yazılmış; arayüzünde DevExpress bileşenleri, veritabanında MySQL, veri erişiminde Entity Framework Core kullanılmıştır. Arayüz, iş kuralları ve veri erişimi üç ayrı katmandadır; veritabanı on ilişkili tablodan oluşur. Süper admin halı sahaları ekler, halı saha sahibi yalnızca kendi tesisini yönetir, müşteri istediği halı sahadan yer ayırtır. Sahip ve müşteri, Google Gemini ile çalışan sohbet ekranından Türkçe soru sorabilir.

İş kuralları 46 otomatik testle denetlenmiş ve testlerin tamamı geçmiştir. Aynı saat için aynı anda gönderilen rezervasyon isteklerinden yalnızca birinin kaydedildiği, bir sahibin başka halı sahanın kayıtlarını göremediği ve programın müşteri adını ve telefonunu yapay zekâya göndermediği doğrulanmıştır. Sonuç olarak, birden çok halı sahanın rezervasyondan tahsilata kadar temel işlerini yürüten, nesne tabanlı ve katmanlı bir uygulama elde edilmiştir.

**Anahtar Kelimeler:** Halı saha otomasyonu, Nesne tabanlı programlama, Rezervasyon sistemi, DevExpress, Entity Framework Core, Yapay zekâ

## 1. Giriş

Halı sahalarda rezervasyonlar çoğu zaman defterde veya telefon mesajlarında, ödemeler ise ayrı bir yerde tutulur. Bu düzende aynı saat iki kişiye verilebilir; kimin ne kadar borcu olduğu ve hangi saatlerin boş kaldığı kolayca görülemez. Müşteri de boş saati öğrenmek için tesisi aramak zorunda kalır.

Bu projede, halı sahaların rezervasyon, kasa, ürün satışı, stok ve müşteri işlemlerini tek yerde toplayan bir Windows masaüstü uygulaması geliştirilmiştir. Çalışma, Nesne Tabanlı Programlama dersinin dönem projesi yönergesine göre hazırlanmıştır [1].

Projenin ilk amacı, aynı sahanın aynı saatinin iki kez satılmasını, iki kişi aynı anda denese bile engellemektir. İkinci amaç; rezervasyon, ürün satışı ve ödemeleri birbirine bağlayarak her müşterinin kalan borcunu doğru göstermektir. Müşterinin telefon etmeden boş saati ve fiyatını görüp yer ayırtabilmesi, sahibin gelir, doluluk ve stok durumunu grafiklerle ve raporla izlemesi, iki tarafın da aradığı bilgiyi soru sorarak bulabilmesi de hedeflenmiştir. Son amaç, derste işlenen nesne tabanlı programlama kavramlarını gerçek bir uygulamada kullanmaktır.

Aynı sistemde birden çok halı saha çalışabilir. Süper admin halı sahaları ekler, her halı saha sahibi yalnızca kendi tesisini yönetir, müşteriler ise tek hesapla istedikleri halı sahadan yer ayırtır. Sahipler ve müşteriler, Google Gemini ile çalışan bir sohbet ekranından Türkçe soru sorarak boş saatler, fiyatlar ve gelir hakkında bilgi alır.

Raporun ikinci bölümünde kullanılan araçlar ve çalışma yöntemi, üçüncü bölümünde veritabanı, dördüncü bölümünde sınıf yapısı ve nesne tabanlı programlama kavramları anlatılmıştır. Beşinci bölüm iş kurallarını ve güvenliği, altıncı bölüm yapay zekâ desteğini, yedinci bölüm uygulamanın ekranlarını ele alır. Sekizinci bölümde test sonuçları ile karşılaşılan zorluklar, dokuzuncu bölümde ulaşılan sonuçlar ve eksikler değerlendirilmiştir. Yönergede istenenlerin projedeki karşılığı Ek-1'de tablo hâlinde verilmiştir.

## 2. Materyal ve Metot

Bu bölümde projede kullanılan araçlar, arayüz bileşenleri, izlenen çalışma yöntemi ve uygulamanın kurulumu anlatılmıştır.

### 2.1. Kullanılan Teknolojiler

Uygulama C# ile yazılmıştır [2]. Arayüzde DevExpress WinForms bileşenleri [3], veri erişiminde Entity Framework Core [4] ve onun MySQL sağlayıcısı Pomelo [5] kullanılmıştır. Yapay zekâ sohbeti Google Gemini API ile çalışır [6], otomatik testler xUnit ile yazılmıştır [7]. Tablo 2.1, araçların sürümlerini ve projedeki görevlerini gösterir.

Tablo 2.1. Kullanılan teknolojiler

| Teknoloji | Sürüm | Projede ne için kullanıldı |
|---|---|---|
| Visual Studio | 2022 (17.14) | Çözümün açılması ve derlenmesi |
| C# ve .NET | .NET 9 | Uygulamanın dili ve çalışma ortamı |
| Windows Forms | .NET 9 | Masaüstü pencereleri |
| DevExpress WinForms | 26.1.7 (deneme) | Takvim, grafik, tablo, menü, form ve rapor bileşenleri |
| MySQL / MariaDB | MariaDB 10.4 (XAMPP) | Verilerin saklanması; satır kilidi ve transaction desteği |
| Entity Framework Core | 9.0 | Tabloların sınıf olarak kullanılması, LINQ sorguları, migration |
| Pomelo MySQL sağlayıcısı | 9.0 | Entity Framework Core'un MySQL'e bağlanması |
| Google Gemini API | gemini-3.5-flash-lite | Yapay zekâ sohbeti; `HttpClient` ile çağrılır |
| Microsoft Dependency Injection | 9.0 | Servislerin ve formların oluşturulması |
| xUnit | 2.9 | Otomatik testler |
| Git ve GitHub | — | Sürüm kontrolü |

### 2.2. DevExpress Bileşenleri

Arayüz DevExpress bileşenleriyle kurulmuştur. Tablo 2.2, bileşenlerin hangi sayfalarda ve ne amaçla kullanıldığını gösterir.

Tablo 2.2. DevExpress bileşenlerinin kullanıldığı yerler

| Bileşen | Kullanıldığı yer |
|---|---|
| SchedulerControl | Rezervasyonlar sayfasındaki takvim; sahalar yan yana sütunlar hâlinde durur |
| ChartControl | Raporlar ve Genel Durum sayfalarındaki günlük ödeme grafikleri |
| GridControl, GridView | Müşteri, ürün, kasa, rezervasyon ve halı saha listeleri; arama ve sıralama |
| XtraReport | Gelir ve doluluk raporu; PDF, Excel ve baskı önizleme |
| AccordionControl | Soldaki gruplu menü |
| SearchLookUpEdit, LookUpEdit | Müşteri, bekleyen ödeme, saha ve halı saha seçimi |
| TextEdit, SpinEdit, DateEdit, ComboBoxEdit, MemoEdit, CheckEdit | Bütün kayıt formlarındaki giriş kutuları |
| SimpleButton, LabelControl, XtraScrollableControl | Ortak düğme, yazı ve kaydırma bileşenlerinin temeli |
| XtraMessageBox, SplashScreenManager | Uyarı ve onay pencereleri, açılıştaki bekleme penceresi |

Pencerelerde DevExpress'in WXI teması kullanılmıştır. Yazı tipi olarak açık lisanslı Plus Jakarta Sans seçilmiştir [8]. Renkler, yazı tipi ve kart görünümü `Theme` klasöründe tek yerden ayarlanır, bu nedenle bütün sayfalar aynı düzeni taşır.

DevExpress 30 günlük deneme sürümüyle kullanıldığı için kaydedilen PDF ve Excel dosyalarında DevExpress'in kendi deneme notu görünür.

### 2.3. Çalışma Yöntemi

Önce yönergedeki istekler maddelere ayrılmış ve bir çalışma planı çıkarılmıştır. Ardından iş kurallarındaki hatalar düzeltilmiş, arayüz yenilenmiş, üç rollü yapı ve yapay zekâ sohbeti eklenmiştir. Kurallar arayüzden ayrı bir katmanda toplandığı için ekran açılmadan otomatik testlerle denetlenebilmiştir.

Değişikliklerden sonra çözüm derlenmiş, otomatik testler çalıştırılmış ve ilgili sayfalar açılarak denenmiştir. Veritabanının yapısını değiştiren adımlar önce veritabanının kopyasında denenmiş, uygulanmadan önce yedek alınmıştır.

### 2.4. Kurulum ve Çalıştırma

Ayrıntılı adımlar depodaki README dosyasındadır. Özet olarak:

1. .NET 9 SDK, XAMPP (MySQL) ve DevExpress 26.1 kurulur.
2. `src/HaliSaha.UI/appsettings.example.json` dosyası `appsettings.Development.json` adıyla kopyalanır, veritabanı kullanıcı adı ve şifresi yazılır.
3. Proje klasöründe `dotnet run --project src/HaliSaha.UI` komutu çalıştırılır veya çözüm Visual Studio'da açılıp başlatılır.

Veritabanını elle kurmak gerekmez. Uygulama ilk açılışta tabloları oluşturur, iki örnek halı saha ile deneme hesaplarını ekler. XAMPP `C:\xampp` klasöründeyse ve MySQL kapalıysa uygulama açılırken onu da başlatır.

## 3. Veritabanı Tasarımı

Bu bölümde veritabanının tabloları, tablolar arasındaki ilişkiler ve tasarım sırasında verilen kararlar açıklanmıştır.

### 3.1. Genel Yapı

Veritabanında on tablo vardır. Merkezde halı sahayı temsil eden `Isletmeler` tablosu bulunur; saha, ürün, satış ve ödeme kayıtlarının hangi halı sahaya ait olduğu `IsletmeId` alanıyla tutulur. Şekil 3.1 tabloları ve aralarındaki ilişkileri gösterir.

![Şekil 3.1. ER şeması](docs/gorseller/er-semasi.png)

### 3.2. Tablolar

`IsletmeMusterileri` dışındaki bütün tablolarda şu üç ortak alan vardır ve aşağıdaki tablolarda tekrar yazılmamıştır: `Id` (birincil anahtar), `OlusturmaTarihi` ve `Aktif`. Para alanları yuvarlama hatası olmaması için `decimal(18,2)` türündedir. Tablo 3.1 ile Tablo 3.10 arasındaki tablolar her tablonun alanlarını listeler; **PK** birincil anahtarı, **FK** yabancı anahtarı, **?** boş bırakılabilen alanı gösterir.

Tablo 3.1. Isletmeler (halı sahalar)

| Alan | Tür | Açıklama |
|---|---|---|
| Ad | varchar(100) | Halı sahanın adı |
| Adres ? | varchar(200) | Müşterinin halı saha seçerken gördüğü adres |
| Telefon ? | varchar(20) | Tesisin telefonu |
| YogunSaatZammi | bool | Akşam ve hafta sonu zammı uygulansın mı |

Tablo 3.2. Kullanicilar (süper admin ve halı saha sahipleri)

| Alan | Tür | Açıklama |
|---|---|---|
| KullaniciAdi | varchar(50), benzersiz | Giriş adı |
| SifreHash | varchar(128) | Şifrenin PBKDF2 özeti; şifrenin kendisi saklanmaz |
| AdSoyad | varchar(100) | Ekranda görünen ad |
| Rol | int | 1: süper admin, 3: halı saha sahibi |
| IsletmeId (FK) ? | int | Sahibin halı sahası; süper adminde boştur |

Tablo 3.3. Sahalar

| Alan | Tür | Açıklama |
|---|---|---|
| IsletmeId (FK) | int | Sahanın ait olduğu halı saha |
| Ad | varchar(100) | Örneğin "Saha 1 (Ana)" |
| Aciklama ? | text | Saha boyu, zemin, aydınlatma gibi bilgiler |
| SaatlikUcret | decimal(18,2) | Zamsız bir saatlik ücret |
| AcilisSaati, KapanisSaati | time | Rezervasyon alınan saat aralığı |

Tablo 3.4. Musteriler

| Alan | Tür | Açıklama |
|---|---|---|
| AdSoyad | varchar(100) | Müşterinin adı |
| Telefon | varchar(20) | Giriş için kullanılan numara |
| AktifTelefon ? | varchar(20), benzersiz | Veritabanının hesapladığı 10 haneli numara; pasif müşteride boştur |
| Email ?, TakimAdi ? | varchar(100), varchar(120) | İsteğe bağlı bilgiler |
| SifreHash ? | varchar(128) | Telefonla yer ayırtan, hesap açmamış müşteride boştur |
| SmsHatirlatma, BosSahaBildirim | bool | İleride eklenecek bildirimler için ayrıldı, şu anda kullanılmıyor |

Tablo 3.5. IsletmeMusterileri (halı saha ile müşteri arasındaki ara tablo)

| Alan | Tür | Açıklama |
|---|---|---|
| IsletmeId (PK, FK) | int | Halı saha |
| MusteriId (PK, FK) | int | Müşteri |
| Notlar ? | text | Sahibin müşteri hakkındaki notu; diğer halı sahalar görmez |

Tablo 3.6. Rezervasyonlar

| Alan | Tür | Açıklama |
|---|---|---|
| SahaId (FK) | int | Kiralanan saha |
| MusteriId (FK) | int | Rezervasyonun sahibi |
| Tarih | datetime | Maç günü |
| BaslangicSaati, BitisSaati | time | Maçın saat aralığı |
| Durum | int | 0: beklemede, 1: onaylandı, 2: iptal |
| Tutar | decimal(18,2) | Kayıt anında hesaplanan saha ücreti |
| Notlar ? | text | Rezervasyon notu |
| OlusturanKullaniciId (FK) ? | int | Kaydı açan sahip; müşterinin kendi rezervasyonunda boştur |

Tablo 3.7. Urunler

| Alan | Tür | Açıklama |
|---|---|---|
| IsletmeId (FK) | int | Ürünü satan halı saha |
| Ad | varchar(100) | Ürün adı |
| Kategori ? | varchar(50) | İçecek, kiralama, ekipman gibi |
| BirimFiyat | decimal(18,2) | Güncel satış fiyatı |
| StokAdedi | int | Kalan adet |
| KritikStok | int | Stok bu sayıya düşünce uyarı çıkar (varsayılan 5) |

Tablo 3.8. Satislar (kasadan satış ve müşteri siparişi)

| Alan | Tür | Açıklama |
|---|---|---|
| IsletmeId (FK) | int | Satışı yapan halı saha |
| MusteriId (FK) ? | int | Kayıtsız müşteriye satışta boştur |
| RezervasyonId (FK) ? | int | Sipariş bir maç içinse o maç |
| SatisiYapanKullaniciId (FK) ? | int | Satışı yapan sahip; müşteri siparişinde boştur |
| SatisTarihi | datetime | Satış zamanı |
| ToplamTutar | decimal(18,2) | Satış satırlarının toplamı |

Tablo 3.9. SatisDetaylari

| Alan | Tür | Açıklama |
|---|---|---|
| SatisId (FK) | int | Bağlı olduğu satış |
| UrunId (FK) | int | Satılan ürün |
| Adet | int | Satılan adet |
| BirimFiyat | decimal(18,2) | Satış anındaki fiyat |

Tablo 3.10. Odemeler (tahsilatlar ve kasa hareketleri)

| Alan | Tür | Açıklama |
|---|---|---|
| IsletmeId (FK) | int | Kasası etkilenen halı saha |
| RezervasyonId (FK) ? | int | Saha ücreti ödemesiyse o rezervasyon |
| SatisId (FK) ? | int | Ürün ödemesiyse o satış |
| AlanKullaniciId (FK) ? | int | Ödemeyi alan sahip |
| OdemeTarihi | datetime | Ödeme zamanı |
| Tutar | decimal(18,2) | Gelirde artı, giderde eksi değer |
| OdemeTipi | int | 1: nakit, 2: kart, 3: havale |
| Aciklama ? | text | Örneğin "Kapora" veya gider açıklaması |

### 3.3. İlişkiler

Tablo 3.11, tabloların birbirine nasıl bağlandığını ve bir ana kayıt silindiğinde bağlı kayıtlara ne olduğunu gösterir.

Tablo 3.11. Tablolar arasındaki ilişkiler ve silme kuralları

| İlişki | Tür | Ana kayıt silinirse |
|---|---|---|
| Isletmeler – Sahalar, Urunler, Satislar, Odemeler, Kullanicilar | 1 – N | Silme engellenir (Restrict) |
| Isletmeler – Musteriler | N – N | `IsletmeMusterileri` satırı da silinir (Cascade) |
| Sahalar – Rezervasyonlar | 1 – N | Rezervasyonlar da silinir (Cascade) |
| Musteriler – Rezervasyonlar | 1 – N | Rezervasyonlar da silinir (Cascade) |
| Musteriler – Satislar | 1 – N | Satış kalır, müşterisi boşalır (SetNull) |
| Rezervasyonlar – Satislar, Odemeler | 1 – N | Satış ve ödeme kalır, bağlantı boşalır (SetNull) |
| Satislar – Odemeler | 1 – N | Ödeme kalır, bağlantı boşalır (SetNull) |
| Satislar – SatisDetaylari | 1 – N | Satış satırları da silinir (Cascade) |
| Urunler – SatisDetaylari | 1 – N | Satış satırları da silinir (Cascade) |
| Kullanicilar – Rezervasyonlar, Satislar, Odemeler | 1 – N | Kayıt kalır, kullanıcı alanı boşalır (SetNull) |

Uygulama sahaları, ürünleri, müşterileri ve halı sahaları veritabanından silmez, `Aktif` alanını kapatır. Yalnızca müşteri bir halı sahanın listesinden çıkarılınca ara tablodaki satır silinir. Tablodaki silme kuralları bu nedenle günlük kullanımda pek çalışmaz; veritabanına dışarıdan müdahale edildiğinde devreye giren ikinci bir önlemdir.

### 3.4. Anahtarlar, İndeksler ve Bütünlük

Bazı kurallar yalnızca programda değil, veritabanında da tanımlanmıştır. Tablo 3.12, yabancı anahtarların dışındaki anahtar ve indeksleri amaçlarıyla birlikte gösterir.

Tablo 3.12. Yabancı anahtarlar dışında tanımlanan anahtar ve indeksler

| Alanlar | Tür | Amacı |
|---|---|---|
| Kullanicilar.KullaniciAdi | Benzersiz | Aynı kullanıcı adıyla iki hesap açılamaz |
| Musteriler.AktifTelefon | Benzersiz | Aynı numara iki aktif müşteride olamaz |
| IsletmeMusterileri (IsletmeId, MusteriId) | Birleşik anahtar | Müşteri aynı halı sahanın listesine iki kez giremez |
| Rezervasyonlar (SahaId, Tarih, BaslangicSaati) | İndeks | Takvim ve çakışma sorguları |
| Odemeler (IsletmeId, OdemeTarihi) | İndeks | Kasa ve dönem raporu sorguları |

`AktifTelefon`, veritabanının kendi hesapladığı bir kolondur. Numaradaki boşluk, tire ve parantezleri atar, son 10 haneyi alır; müşteri pasifse boş kalır. Böylece "0532 418 92 10" ile "05324189210" aynı numara sayılır, listeden çıkarılan müşterinin numarası ise yeniden kullanılabilir.

### 3.5. Tasarım Kararları

Veritabanı tasarlanırken geçmiş kayıtların bozulmaması ve halı sahaların birbirinin verisini görmemesi esas alınmıştır:

- **Halı sahaların ayrılması:** Bir halı sahaya ait her kayıt `IsletmeId` taşır. Tek veritabanında birden çok halı saha tutulur, sorgular oturumdaki halı sahayla sınırlanır (Bölüm 5.5).
- **Ortak müşteri hesabı, ayrı not:** Müşteri tek hesapla bütün halı sahalarda oynar. Halı sahanın müşteri hakkındaki notu ise ara tablodadır; böylece bir sahibin notunu diğeri görmez.
- **Yumuşak silme:** Kullanımdan kaldırılan saha, ürün veya müşterinin kaydı durur. Geçmiş rezervasyonlar ve raporlar bozulmaz.
- **O anki fiyatın saklanması:** `SatisDetaylari.BirimFiyat` ve `Rezervasyonlar.Tutar` kayıt anındaki değeri tutar. Ürüne veya sahaya zam gelince eski kayıtların tutarı değişmez.
- **Borcun saklanmaması:** Kalan borç ayrı bir kolonda tutulmaz, ücret ve ödemelerden hesaplanır. Böylece ödeme ile borç birbirinden farklı görünemez.
- **Tek ödeme tablosu:** Rezervasyon ödemesi, ürün ödemesi, kapora ve gider aynı tablodadır. Kasa toplamı tek sorguyla alınır.

### 3.6. Şema Güncellemeleri

Tablolar elle değil, Entity Framework Core migration ile oluşturulur. Uygulama açılırken eksik migration varsa uygular. Tablo 3.13 bugüne kadarki adımları gösterir.

Tablo 3.13. Migration adımları

| Migration | Değişiklik |
|---|---|
| IlkSema | İlk tablolar ve ilişkiler |
| AktifTelefonBenzersiz | Hesaplanan telefon kolonu ve benzersiz indeksi |
| UcRol | Halı saha tablosu, ara tablo ve `IsletmeId` alanları; eski kayıtlar ilk halı sahaya bağlanır |
| OtomatikFiyat | Yoğun saat zammı ayarı; "oynandı" durumu kaldırılır |

`SemaGuncelleyici` sınıfı, migration kullanılmaya başlanmadan önce kurulmuş veritabanını da tanır: eksik kolonları ekler, ilk migration'ı uygulanmış sayar ve kayıtlara dokunmadan devam eder. Bu geçiş iki otomatik testle denetlenir.

## 4. Sınıf Yapısı ve Mimari

Bu bölümde çözümün katmanları, varlık, servis ve ekran sınıfları ile nesne tabanlı programlama kavramlarının projedeki kullanımı anlatılmıştır.

### 4.1. Katmanlar

Çözüm, her katman ayrı bir proje olacak şekilde bölünmüştür. Üst katman alttakini kullanır, alt katman üsttekini tanımaz. Şekil 4.1, katmanları ve aralarındaki bağlantıları gösterir.

- **HaliSaha.UI (arayüz):** Formlar, ortak bileşenler, tema ve rapor. Kullanıcıdan bilgiyi alır, servisi çağırır, sonucu gösterir.
- **HaliSaha.Business (iş kuralları):** Servisler, fiyat hesabı ve yapay zekâ sohbeti. Bir işlemin yapılıp yapılamayacağına bu katman karar verir.
- **HaliSaha.Data (veri erişimi):** Varlık sınıfları, `HaliSahaDbContext`, migration'lar ve şifre özetleme.

![Şekil 4.1. Katmanlar ve servisler](docs/gorseller/mimari.png)

Kuralların formlarda değil servislerde durması iki yarar sağlar. Aynı kural hem sahibin hem müşterinin ekranında geçerli olur ve kurallar ekran açılmadan test edilebilir. Çözümün klasör yapısı aşağıdaki gibidir:

```
HaliSahaOtomasyon.sln
├── src
│   ├── HaliSaha.UI          Forms, Controls, Helpers, Reports, Theme, Program.cs
│   ├── HaliSaha.Business    Interfaces, Services, Pricing, Models, Exceptions
│   └── HaliSaha.Data        Entities, Enums, Context, Migrations, Seed, Security
├── tests
│   └── HaliSaha.Tests       46 otomatik test
└── docs/gorseller           Bu rapordaki şema ve ekran görüntüleri
```

Migration dosyaları dışında uygulama 133 C# dosyasından ve yaklaşık 9.700 satırdan oluşur: arayüz 7.100, iş kuralları 1.900, veri erişimi 700 satırdır.

### 4.2. Varlık Sınıfları

Veritabanındaki her tablonun bir sınıf karşılığı vardır. Dokuz varlık, ortak alanları taşıyan soyut `BaseEntity` sınıfından türer. `IsletmeMusteri` yalnızca iki kaydı bağladığı ve anahtarı iki alandan oluştuğu için bu sınıftan türemez. Sınıflar ve aralarındaki bağlar Şekil 4.2 üzerinde görülmektedir.

![Şekil 4.2. Varlık sınıfları](docs/gorseller/varlik-siniflari.png)

Varlıklar yalnızca veri taşımaz, kendi verisinden çıkan bilgiyi de verir. `KalanTutar` rezervasyonun borcunu, `Oynandi` maçın bitip bitmediğini, `AraToplam` satış satırının tutarını hesaplar.

### 4.3. Servisler

Formlar servisleri sınıf adıyla değil, interface üzerinden kullanır. Tablo 4.1, her interface'in görevini gösterir.

Tablo 4.1. Servisler ve görevleri

| Interface | Görevi |
|---|---|
| IAuthService | Süper admin ve sahip girişi, şifre değiştirme |
| IIsletmeService | Halı saha ve sahip hesabı kaydı, kapatma, süper adminin özetleri |
| ISahaService | Saha ekleme, güncelleme, listeleme |
| IMusteriService | Müşteri kaydı ve girişi, telefonla arayan müşteri, sahibin notu, müşteri hesapları |
| IRezervasyonService | Rezervasyon oluşturma, iptal ve listeleme |
| IUrunService | Ürün ve stok kaydı |
| ISatisService | Kasadan satış ve müşteri siparişi, stok düşme |
| IKasaService | Ödeme alma, gelir ve gider kaydı, kasa hareketleri |
| IAnalizService | Günlük saat durumu, dönem geliri, doluluk oranı, çok satan ürünler |
| ISohbetService | Yapay zekâ sohbeti; sahip ve müşteri için iki ayrı sınıf uygular |
| IGeminiAiService | Gemini'ye istek gönderme, hata çevirme, yeniden deneme |

Doluluk oranı, dolu saat sayısının sahanın açık olduğu toplam saate bölünmesidir. Örneğin 14 saat açık bir saha 31 günde 434 saat eder; 59 saat doluysa doluluk %13,6 olur.

### 4.4. Ekran Sınıfları

Üç rolün ana penceresi soyut `KabukForm` sınıfından, pencerenin içinde açılan yirmi sayfa soyut `SayfaForm` sınıfından türer. Menü, üst bölüm ve bildirim bir kez yazılmıştır; `SuperAdminForm`, `MainForm` ve `MusteriShellForm` yalnızca kendi menülerini verir (Şekil 4.3).

![Şekil 4.3. Ekran sınıflarının kalıtımı](docs/gorseller/ekran-siniflari.png)

### 4.5. Nesne Tabanlı Programlama Kavramları

Tablo 4.2, yönergede beklenen kavramların projede nerede kullanıldığını özetler. Alt başlıklarda bu kavramlar koddan örneklerle açıklanmıştır.

Tablo 4.2. Yönergede beklenen kavramların projedeki yeri

| Kavram | Projedeki yeri |
|---|---|
| Sınıf ve nesne | Varlıklar, servisler, formlar ve ortak ekran bileşenleri |
| Kapsülleme | `Musteri.Telefon` doğrulaması; `KalanTutar`, `Oynandi` ve `AraToplam` salt okunur; `Oturum` bilgisi yalnızca `Baslat` ve `Bitir` ile değişir |
| Kalıtım | `BaseEntity`, `KabukForm`, `SayfaForm`, `SohbetForm`, `SohbetService` |
| Soyut sınıf | Yukarıdaki beş sınıfın hepsi `abstract` olarak tanımlıdır |
| Interface | On bir servis interface'i, `IFiyatlandirmaStratejisi`, `IIsletmeKaydi`, `IIsletmeBaglami`, `IMusteriBaglami`, `IBoyuUyan` |
| Çok biçimlilik | Fiyat hesabı ve yapay zekâ sohbeti, çalışırken seçilen sınıfa göre farklı davranır |
| Koleksiyon | `List`, `Dictionary`, `HashSet` ve `ILookup` |
| Generic yapı | `SecimCubugu<T>`, `DbSet<T>`, `ChangeTracker.Entries<IIsletmeKaydi>()` |
| İstisna yönetimi | `BusinessException` ve bütün ekranların kullandığı ortak hata yakalama |

#### 4.5.1. Soyut Sınıf ve Kalıtım

Bütün varlıkların ortak alanları tek yerde tanımlanır:

```csharp
public abstract class BaseEntity
{
    public int Id { get; set; }
    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
    public bool Aktif { get; set; } = true;
}

public class Saha : BaseEntity, IIsletmeKaydi { ... }
```

`BaseEntity` tek başına bir kaydı temsil etmediği için soyuttur ve nesnesi oluşturulamaz.

#### 4.5.2. Kapsülleme

Telefon alanına boş değer yazılamaz; kalan borç dışarıdan değiştirilemez, yalnızca okunur:

```csharp
// Musteri
private string _telefon = string.Empty;
public string Telefon
{
    get => _telefon;
    set
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Telefon boş olamaz.");
        _telefon = value.Trim();
    }
}

// Rezervasyon
public decimal KalanTutar =>
    Math.Max(0, Tutar - Odemeler.Sum(o => o.Tutar)) + EkstraKalan;
```

#### 4.5.3. Interface ve Çok Biçimlilik

Fiyat hesabı `IFiyatlandirmaStratejisi` ile soyutlanmıştır. Rezervasyon servisi hangi sınıfla çalıştığını bilmez, yalnızca `Hesapla` metodunu çağırır:

```csharp
public static IFiyatlandirmaStratejisi Icin(Isletme isletme) =>
    isletme.YogunSaatZammi ? new YogunSaatFiyatlandirma() : new StandartFiyatlandirma();

// RezervasyonService
IFiyatlandirmaStratejisi strateji = Fiyatlandirma.Icin(isletme);
rezervasyon.Tutar = strateji.Hesapla(saha, rezervasyon.Tarih,
    rezervasyon.BaslangicSaati, rezervasyon.BitisSaati);
```

Bu yapı Strategy tasarım desenidir. Örneğin öğrenci indirimi eklenmek istenirse yeni bir sınıf yazılıp `Fiyatlandirma.Icin` içinde seçilir; rezervasyon kodu değişmez.

İkinci örnek yapay zekâ sohbetidir. Ortak akış soyut `SohbetService` sınıfında durur, neyin gönderileceğine alt sınıf karar verir (Template Method deseni):

```csharp
public abstract class SohbetService(IGeminiAiService gemini) : ISohbetService
{
    protected abstract string Kurallar { get; }
    protected abstract Task<string> VeriAsync(DateTime simdi);
    protected abstract Task<string> HazirOzetAsync();

    public async Task<string> CevaplaAsync(IReadOnlyList<SohbetMesaji> mesajlar)
    {
        if (!gemini.YapilandirilmisMi) return await HazirOzetAsync();
        return Sadelestir(await gemini.YanitUretAsync(
            $"{Kurallar}\n{OrtakKurallar}\n\n{await VeriAsync(DateTime.Now)}",
            Gecmis(mesajlar)));
    }
}
```

#### 4.5.4. Koleksiyonlar ve Generic Yapılar

`SecimCubugu<T>` yan yana duran seçeneklerden birini seçtiren ortak bileşendir. Kasada dönem, satışta ödeme türü, müşteri ekranında gün seçimi için ayrı ayrı bileşen yazılmamış, aynı sınıf farklı türlerle kullanılmıştır:

```csharp
public class SecimCubugu<T> : TableLayoutPanel where T : notnull
{
    private readonly List<(T Deger, YuvarlakDugme Dugme)> _dugmeler = [];
    public event Action<T>? Secildi;
    public T Secili { get; private set; }
}
```

Ana pencere, sayfaları anahtarıyla bulmak için `Dictionary<string, ...>` tutar. Takvim, tıklanan randevunun hangi rezervasyon olduğunu `Dictionary<Appointment, Rezervasyon>` ile bulur.

#### 4.5.5. İstisna Yönetimi

Kural ihlalleri `BusinessException` ile bildirilir. Ekranlar işlemlerini ortak `GuvenliCalistirAsync` metoduyla çalıştırır; `try/catch` her düğmede yeniden yazılmaz (kısaltılmış kod):

```csharp
try
{
    await action();
}
catch (Exception ex)
{
    if (ex is BusinessException)          // kullanıcının düzeltebileceği durum
        XtraMessageBox.Show(ex.Message, "Uyarı", ...);
    else                                  // beklenmeyen hata
        XtraMessageBox.Show("Beklenmeyen bir hata oluştu.\n\n" + ex.Message, "Hata", ...);
}
finally
{
    sira?.Release();                      // hata olsa da sıradaki işlem beklemesin
}
```

#### 4.5.6. Bağımlılık Enjeksiyonu

Formlar ihtiyaç duyduğu servisi kendisi oluşturmaz, kurucu metodunda ister. Hangi sınıfın verileceği `AddHaliSahaBusiness` metodunda tek yerde yazılıdır. Bu sayede testlerde gerçek Gemini yerine sahte bir sunucu verilebilir; sohbet sayfası da giriş yapan role göre doğru sohbet sınıfını alır.

## 5. İş Kuralları ve Güvenlik

Bu bölümde rezervasyon, ücret, ödeme ve stok kuralları ile verilerin nasıl korunduğu anlatılmıştır.

### 5.1. Rezervasyon

Rezervasyon, sahibin takviminden veya müşterinin Rezervasyon Yap sayfasından oluşturulur. İkisi de aynı `RezervasyonService.OlusturAsync` metodunu çağırır. Şekil 5.1, bir rezervasyonun hangi denetimlerden geçerek kaydedildiğini gösterir.

![Şekil 5.1. Rezervasyonun kaydedilme adımları](docs/gorseller/rezervasyon-akisi.png)

En önemli kural, aynı saatin iki kişiye verilmemesidir. Yalnızca "bu saat boş mu?" diye bakmak yetmez; iki kişi aynı anda bakarsa ikisi de boş görür. Bu nedenle kayıt sırasında saha satırı `FOR UPDATE` ile kilitlenir [9] ve çakışma kilit altında denetlenir:

```csharp
await using var tx = await _db.Database.BeginTransactionAsync();
var saha = (await _db.Sahalar.FromSqlInterpolated(
    $"SELECT * FROM `Sahalar` WHERE `Id` = {rezervasyon.SahaId} FOR UPDATE")...

// İki aralık, biri diğeri bitmeden başlıyorsa çakışır
x.Durum != RezervasyonDurumu.Iptal &&
yeni.BaslangicSaati < x.BitisSaati && yeni.BitisSaati > x.BaslangicSaati
```

Diğer rezervasyon kuralları:

- Müşteri bugün dahil yedi gün için, birer saatlik rezervasyon yapar. Sahip takvimden istediği günü ve süreyi seçer.
- Saati geçen maç kendiliğinden oynanmış sayılır, ayrıca işaretlemek gerekmez.
- Müşteri yalnızca kendi ve henüz başlamamış rezervasyonunu iptal eder. Sahip, müşteri gelmediyse geçmiş ama ödenmemiş maçı da iptal edebilir; oynanmış ve ödenmiş maç iptal edilemez.
- İptalde maça bağlı, ödenmemiş ürün siparişleri de geri alınır ve ürünler stoğa döner.

### 5.2. Ücret Hesabı

Saha ücreti saatlik ücret ile sürenin çarpımıdır. Halı sahanın yoğun saat zammı açıksa hafta sonu maçın tamamına %15, 18:00'den sonraki saatlere %10 eklenir. Tablo 5.1, saatlik ücreti 1.600 ₺ olan bir sahanın fiyatlarını gösterir.

Tablo 5.1. Saatlik ücreti 1.600 ₺ olan sahada ücret örnekleri

| Maç | Hesap | Ücret |
|---|---|---|
| Çarşamba 16:00 – 18:00 | 1.600 × 2 | 3.200 ₺ |
| Çarşamba 17:00 – 19:00 | 1.600 × 2 + 1.600 × 1 × 0,10 | 3.360 ₺ |
| Cumartesi 10:00 – 11:00 | 1.600 × 1,15 | 1.840 ₺ |
| Cumartesi 17:00 – 19:00 | 1.600 × 2 × 1,15 + 1.600 × 1 × 0,10 | 3.840 ₺ |

Ücret ekranda değil serviste hesaplanır. Bu nedenle aynı saati sahip de kaydetse müşteri de alsa tutar aynıdır. Hesaplanan tutar rezervasyona yazılır, sonradan yapılan ücret değişikliği eski rezervasyonları etkilemez.

### 5.3. Ödeme ve Kasa

Ödemeler tesiste nakit, kart veya havaleyle alınır. Sahip rezervasyonu açarken ödemeyi maç gününe bırakabilir, 500 ₺ kapora veya tutarın tamamını alabilir.

Bir ödeme önce saha ücretine, kalanı o maçın ödenmemiş ürün siparişlerine yazılır. Örneğin saha ücreti 1.600 ₺, kaporası 500 ₺ ve ürün siparişi 100 ₺ olan bir maçın kalan borcu 1.200 ₺'dir. Sahip 1.200 ₺ aldığında kasaya iki kayıt düşer: 1.100 ₺ rezervasyon, 100 ₺ sipariş ödemesi. Kalan borçtan fazla ödeme kabul edilmez.

Elektrik faturası gibi giderler aynı sayfadan eksi tutarla kaydedilir, böylece kasa toplamı gelir ile giderin farkını gösterir.

### 5.4. Satış ve Stok

Satış tek transaction içinde yapılır: ürün satırı kilitlenir, stok yetiyorsa düşülür, satış ve ödeme kaydedilir. Sepetteki ürünlerden birinin stoğu yetmezse satışın tamamı geri alınır. Müşterinin siparişinde ise ödeme kaydı oluşmaz; tutar maçın borcuna eklenir ve kasadan tahsil edilir.

### 5.5. Halı Sahaların Birbirinden Ayrılması

Halı saha sahibi yalnızca kendi kayıtlarını görmelidir. Bu koşul her sorguya ayrı ayrı yazılsaydı bir yerde unutulması başka tesisin verisini açığa çıkarırdı. Bunun yerine `HaliSahaDbContext` içinde yedi varlık için ortak süzgeç tanımlanmıştır:

```csharp
modelBuilder.Entity<Saha>().HasQueryFilter(
    x => IsletmeId == null || x.IsletmeId == IsletmeId);
```

`IsletmeId` oturumdan gelir; süper adminde ve müşteride boştur. Yazma tarafında da ikinci bir denetim vardır: `SaveChanges` çağrılınca yeni kayda oturumun halı sahası yazılır, başka halı sahanın kaydını değiştirme denemesi hata verip durdurulur.

### 5.6. Şifreler ve Gizli Bilgiler

Hesapların ve bağlantı bilgilerinin korunması için şu önlemler alınmıştır:

- Şifreler açık olarak saklanmaz. Her şifre için rastgele bir tuz üretilir ve PBKDF2 (SHA-512, 210.000 tekrar) özeti yazılır. Eski biçimdeki şifreler ilk başarılı girişte yeni biçime çevrilir.
- Veritabanı bağlantı bilgisi ve Gemini anahtarı repoya girmez. Bağlantı bilgisi `appsettings.Development.json` dosyasında, anahtar programın çalıştığı `bin` klasöründedir; ikisi de `.gitignore` ile dışarıda bırakılmıştır. Depoda yalnızca boş örnek dosya vardır.
- SQL içine kullanıcı girdisi metin olarak eklenmez. Sorgular LINQ ile, kilitli sorgular parametreli `FromSqlInterpolated` ile yazılmıştır.
- Kapatılan halı sahanın sahibi giriş yapamaz, müşteriler de o halı sahayı göremez.

### 5.7. Girdi Doğrulama ve Hata Mesajları

Kurallar servislerde denetlenir, kullanıcı ne yapması gerektiğini söyleyen Türkçe bir uyarı görür. Tablo 5.2 bu uyarılardan örnekler verir.

Tablo 5.2. Denetlenen kurallardan örnekler

| Durum | Gösterilen mesaj |
|---|---|
| Dolu saate rezervasyon | Bu saha seçilen saatte dolu. Başka bir saat seçin. |
| Çalışma saati dışında rezervasyon | Saha çalışma saatleri: 09:00 - 23:00 |
| Geçmiş saate rezervasyon | Geçmiş bir saate rezervasyon yapılamaz. |
| Stoktan fazla satış | Yetersiz stok: Su 0.5L (mevcut: 3). |
| Borçtan fazla ödeme | Fazla ödeme. Kalan: 1.200,00 ₺ |
| Hatalı telefon | Telefon numarası geçersiz. Örnek: 0532 111 22 33 |
| Kayıtlı telefonla yeni hesap | Bu telefon numarası ile zaten bir hesap var. |
| Kısa şifre | Şifre en az 6 karakter olmalıdır. |
| Kullanılan kullanıcı adı | Bu kullanıcı adı kullanılıyor. Başka bir ad yazın. |
| Yaklaşan maçı olan müşteriyi listeden çıkarma | Müşterinin yaklaşan rezervasyonu var. Önce rezervasyonun iptal edilmesi gerekir. |
| Ücreti sıfır olan saha | Saatlik ücret 0'dan büyük olmalıdır. |

Ekranlar da hatayı baştan azaltır: müşteri dolu ve geçmiş saatleri seçemez, sayı kutularına harf yazılamaz, saatler listeden seçilir, iptal gibi geri alınamayan işlemler onay ister.

## 6. Yapay Zekâ Desteği

Bu bölümde uygulamadaki iki yapay zekâ sohbetinin çalışma biçimi, Gemini'ye gönderilen bilgiler ve doğru cevap için alınan önlemler açıklanmıştır.

### 6.1. Nasıl Çalışır

Uygulamada iki sohbet vardır. Halı saha sahibi "Bu ay kasaya ne kadar girdi?" veya "Boş saatleri nasıl doldurabilirim?", müşteri "Cumartesi en ucuz neresi?" veya "Sıradaki maçım ne zaman?" gibi sorular sorar. Cevabı Google'ın Gemini modeli verir.

Model halı sahanın verisini kendiliğinden bilmez. Her soruda şu adımlar izlenir:

1. Program, giriş yapan kişinin görmeye yetkili olduğu güncel bilgileri veritabanından toplar ve kısa bir metne çevirir.
2. Bu metin, cevap kuralları ve son altı soru-cevap ile birlikte Gemini'ye gönderilir. Önceki sorular gönderildiği için "Peki pazar günü?" gibi devam soruları anlaşılır.
3. Cevap ekranda sohbet balonu olarak gösterilir. Saatler ve tutarlar etiket hâline gelir, adı geçen sayfa cevabın altındaki düğmeyle açılır.

İstek `HttpClient` ile yapılır (kısaltılmış kod):

```csharp
using var istek = new HttpRequestMessage(HttpMethod.Post, url)
{
    Content = JsonContent.Create(payload)
};
istek.Headers.Add("x-goog-api-key", _apiKey);   // anahtar adres satırında görünmesin
using var response = await _http.SendAsync(istek);
```

Sohbet yalnızca bilgi verir. Rezervasyon açamaz, kayıt değiştiremez; kullanıcıyı işlemi yapacağı sayfaya yönlendirir.

### 6.2. Gönderilen ve Gönderilmeyen Bilgiler

Sohbet için yalnızca gerekli bilgiler gönderilir. Tablo 6.1, iki sohbette gönderilen ve gönderilmeyen bilgileri karşılaştırır.

Tablo 6.1. Yapay zekâya giden bilgiler

| Sohbet | Gönderilen | Gönderilmeyen |
|---|---|---|
| Sahip | Kendi halı sahasının dönem gelirleri, giderleri, doluluğu, sekiz günlük boş saatleri, ürün ve stok durumu, ödemesi eksik maçların sayısı ve toplamı | Müşteri adları, telefonları, notlar; diğer halı sahaların bilgisi |
| Müşteri | Bütün halı sahaların yedi günlük boş saatleri, fiyatları, ürünleri; müşterinin kendi maçları ve borcu | Müşterinin adı ve telefonu, dolu saatte kimin oynadığı, halı sahaların kazancı |

Bu ayrım otomatik testlerle de denetlenir: test, gönderilen metinde müşteri adının ve telefonunun bulunmadığını kontrol eder. Kullanıcının soru kutusuna kendi yazdığı bilgi ise olduğu gibi gider.

### 6.3. Doğruluk, Sınırlar ve Hatalar

Dil modelleri hesapta yanılabildiği için hesaplar modele bırakılmamıştır. Dönem toplamları, saat saat fiyatlar ve en ucuz saatler programda hesaplanıp hazır gönderilir. Modele veride olmayan sayıyı uydurmaması, bilmediğini söylemesi yazılıdır. Sayfada ayrıca "Yapay zekâ yanılabilir" uyarısı ve kesin rakamın hangi sayfada olduğu yazar. Bir sorun çıktığında uygulama şöyle davranır:

- Gemini yoğunsa istek 1 ve 3 saniye sonra kendiliğinden yeniden denenir.
- İnternet yoksa, anahtar geçersizse veya kullanım sınırı dolduysa nedeni Türkçe olarak sohbete yazılır, uygulama çalışmaya devam eder.
- Anahtar tanımlı değilse Gemini'ye istek gitmez. Sahip son 30 günün özetini, müşteri bugünün boş saatlerini görür.

## 7. Uygulamanın Tanıtımı

Bu bölümdeki görüntüler uygulamanın çalışan hâlinden alınmıştır. Görünen kişi, telefon ve tutarlar örnek veridir.

### 7.1. Kullanıcı Rolleri

Uygulamada üç rol vardır. Giriş yapan kişi yalnızca kendi rolünün menüsünü görür. Tablo 7.1, rollerin sayfa sayısını ve yetkilerini gösterir.

Tablo 7.1. Kullanıcı rolleri ve yetkileri

| Rol | Sayfa | Yapabildikleri |
|---|---|---|
| Süper admin | 4 | Halı saha ve sahibinin hesabını ekler, düzenler, kapatır. Bütün halı sahaların maç ve ödeme durumunu görür. Müşteri hesabını kapatır veya şifresini yeniler. Yapay zekâ anahtarını tanımlar, veritabanı yedeği alır. |
| Halı saha sahibi | 10 | Yalnızca kendi halı sahasının saha, rezervasyon, ürün, satış, kasa, müşteri ve raporlarını yönetir. Yapay zekâya kendi işletmesiyle ilgili soru sorar. |
| Müşteri | 6 | Halı saha, gün ve saat seçip yer ayırtır, maçı için ürün sipariş eder, kendi rezervasyonunu iptal eder. Yapay zekâya boş saat, fiyat ve kendi maçlarını sorar. |

### 7.2. Giriş Ekranı

Süper admin ve halı saha sahibi Yönetim Girişi sekmesinden kullanıcı adıyla, müşteri Müşteri Girişi sekmesinden telefon numarasıyla girer. Hangi pencerenin açılacağını hesabın rolü belirler. Müşteri buradan yeni hesap da açabilir; daha önce telefonla yer ayırttıysa aynı ad ve numarayla kayıt olunca eski rezervasyonları hesabına gelir (Şekil 7.1).

![Şekil 7.1. Giriş ekranı](docs/gorseller/ekran-giris.png)

### 7.3. Süper Admin Ekranları

Süper admin bütün halı sahaları yönetir. Menüsünde Genel Durum, Halı Sahalar, Müşteri Hesapları ve Ayarlar sayfaları vardır.

#### 7.3.1. Genel Durum

Bütün halı sahaların durumu tek sayfadadır. Üstte son 30 günde alınan ödeme, maç sayısı, açık halı saha ve müşteri hesabı sayısı yazar. Grafik ödemeleri gün gün gösterir, yanında bugünün maçları listelenir. Altta halı sahaların tablosu ve ödemenin halı sahalara dağılımı bulunur (Şekil 7.2).

![Şekil 7.2. Süper adminin Genel Durum sayfası](docs/gorseller/ekran-super-genel.png)

#### 7.3.2. Halı Sahalar

Yeni halı saha, sahibinin kullanıcı adı ve şifresiyle birlikte tek formdan eklenir. Kapatılan halı saha müşterilere görünmez ve sahibi giriş yapamaz; kayıtları silinmez, yeniden açılabilir (Şekil 7.3).

![Şekil 7.3. Halı saha ve sahip hesabı yönetimi](docs/gorseller/ekran-super-isletme.png)

#### 7.3.3. Müşteri Hesapları ve Ayarlar

Müşteri Hesapları sayfası bütün müşterileri ve oynadıkları halı sahaları listeler. Şifresini unutan müşteriye buradan yeni şifre verilir, gerekirse hesap kapatılır (Şekil 7.4).

![Şekil 7.4. Müşteri hesapları](docs/gorseller/ekran-super-hesaplar.png)

Süper adminin Ayarlar sayfasında Gemini anahtarı tanımlanır ve "Şimdi Yedek Al" düğmesiyle veritabanının tam SQL yedeği alınır. Yedekler Belgeler klasöründeki "HaliSaha Yedekleri" klasörüne tarih ve saatle kaydedilir (Şekil 7.5).

![Şekil 7.5. Süper adminin Ayarlar sayfası](docs/gorseller/ekran-super-ayarlar.png)

### 7.4. Halı Saha Sahibinin Ekranları

Halı saha sahibi, tesisinin günlük işlerini on sayfadan yürütür. Bütün sayfalarda yalnızca kendi halı sahasının kayıtları görünür.

#### 7.4.1. Ana Sayfa

Sahip programı açınca günün özetini görür. Üstteki dört kart bugün kasaya giren parayı, bugünün boş saatlerini, önümüzdeki yedi günün maç sayısını ve bekleyen ödemeyi gösterir; karta tıklanınca ilgili sayfa açılır. "Bugünün Saatleri" çizelgesinde boş saate tıklanınca yeni rezervasyon, dolu saate tıklanınca o rezervasyonun ayrıntısı açılır. Altta sıradaki maçlar, ödeme bekleyen müşteriler ve son yedi günün geliri yer alır. Müşterinin yanındaki düğme Kasa sayfasını o ödeme hazır olarak açar. Stok azaldığında bu sayfada uyarı çıkar (Şekil 7.6).

![Şekil 7.6. Halı saha sahibinin ana sayfası](docs/gorseller/ekran-gosterge.png)

#### 7.4.2. Rezervasyonlar

Sahalar takvimde yan yana durur. Boş saat tıklanarak veya sürüklenerek seçilir, sağdaki form saha ve saatlerle dolar, ücret zamla birlikte hesaplanır. Kayıtlı müşteri listeden seçilir; telefonla arayan biri için ad ve numara yazmak yeterlidir. Numara zaten kayıtlıysa rezervasyon o müşteriye açılır (Şekil 7.7).

![Şekil 7.7. Rezervasyon takvimi ve yeni rezervasyon formu](docs/gorseller/ekran-rezervasyon.png)

Dolu saate tıklanınca müşterinin adı, telefonu, ücret ve kalan borç görünür; ödeme alma ve iptal bu karttadır. Takvimde ödenmiş maçlar yeşil, ödeme bekleyenler sarıdır (Şekil 7.8).

![Şekil 7.8. Dolu saatin ayrıntısı](docs/gorseller/ekran-rezervasyon-ayrinti.png)

#### 7.4.3. Ürün Satışı

Ürüne tıklanınca sepete eklenir. Kategori düğmeleri ve arama kutusu listeyi daraltır. Müşteri seçmek isteğe bağlıdır. Ödeme türü seçilip satış tamamlanınca stok düşer ve tutar kasaya girer (Şekil 7.9).

![Şekil 7.9. Ürün satışı](docs/gorseller/ekran-satis.png)

#### 7.4.4. Kasa

Seçilen dönemin toplamı nakit, kart ve havale olarak ayrılır, altında bütün para hareketleri listelenir. Sağda ödemesi bekleyen rezervasyonun tutarı alınır, gelir ve gider kaydı eklenir (Şekil 7.10).

![Şekil 7.10. Kasa](docs/gorseller/ekran-kasa.png)

#### 7.4.5. Müşteriler

Listede o halı sahada rezervasyonu olan müşteriler bulunur. Sahip müşteri eklemez; müşteri kendisi kayıt olur veya telefonla yer ayırtır ve ilk rezervasyonuyla listeye girer. Seçilen müşterinin rezervasyon sayısı, son maçı ve borcu yazar, sahip yalnızca kendisinin göreceği bir not tutabilir. Kendi hesabı olan müşterinin adını ve telefonunu sahip değiştiremez (Şekil 7.11).

![Şekil 7.11. Müşteri listesi ve sahibin notu](docs/gorseller/ekran-musteri.png)

#### 7.4.6. Ürünler ve Stok

Ürün eklenir, düzenlenir ve satışa kapatılır. "Uyarı Sınırı" her ürün için ayrı yazılır; stok bu sayıya düşünce durum sütununda ve ana sayfada uyarı görünür (Şekil 7.12).

![Şekil 7.12. Ürün ve stok yönetimi](docs/gorseller/ekran-urun.png)

#### 7.4.7. Sahalar

Her saha adı, açıklaması, saatlik ücreti ve çalışma saatleriyle bir kart olarak görünür. Karta tıklanınca bilgiler sağdaki forma gelir. Bakımdaki saha kullanıma kapatılabilir; geçmiş rezervasyonları korunur (Şekil 7.13).

![Şekil 7.13. Sahalar](docs/gorseller/ekran-saha.png)

#### 7.4.8. Raporlar

Seçilen dönemin rezervasyon geliri, ürün satışı, alınan ödemesi ve kalan borcu kartlarda; günlük ödemeler, saha dolulukları ve çok satan ürünler altında yer alır (Şekil 7.14).

![Şekil 7.14. Gelir ve doluluk raporu ekranı](docs/gorseller/ekran-rapor.png)

Aynı bilgiler DevExpress XtraReport ile hazırlanmış A4 rapor olarak yazdırılır, PDF veya Excel dosyasına kaydedilir (Şekil 7.15).

![Şekil 7.15. PDF olarak kaydedilen raporun ilk sayfasından bir bölüm](docs/gorseller/pdf-rapor.png)

#### 7.4.9. Yapay Zekâ Sohbeti

Sayfa ilk açıldığında örnek sorular görünür, sahip isterse kendi sorusunu yazar. Boş saat cevapları saha saha etiketlerle gösterilir. Sohbet başka sayfaya geçince korunur, çıkış yapınca silinir (Şekil 7.16).

![Şekil 7.16. Halı saha sahibinin yapay zekâ sohbeti](docs/gorseller/ekran-ai.png)

#### 7.4.10. Ayarlar

Halı sahanın adı, adresi ve telefonu, yoğun saat zammı, şifre ve tabloların satır sıklığı buradan değiştirilir (Şekil 7.17).

![Şekil 7.17. Halı saha sahibinin Ayarlar sayfası](docs/gorseller/ekran-ayarlar.png)

### 7.5. Müşteri Ekranları

Müşteri, telefon etmeden boş saatleri görür ve rezervasyonlarını kendisi yönetir. Menüsünde altı sayfa vardır.

#### 7.5.1. Ana Sayfa

En üstte müşterinin sıradaki maçı ve tesiste ödeyeceği tutar vardır. Altında seçilen halı sahanın bugünkü boş saatleri ve müşterinin yaklaşan maçları listelenir (Şekil 7.18).

![Şekil 7.18. Müşterinin ana sayfası](docs/gorseller/ekran-portal.png)

#### 7.5.2. Rezervasyon Yap

Müşteri dört adımda yer ayırtır: halı saha, saha, gün ve saat. Yalnızca boş saatler görünür ve her saatin altında zamlı son fiyatı yazar. Sağdaki özette zam açıklaması, istenirse eklenecek ürünler ve toplam bulunur (Şekil 7.19).

![Şekil 7.19. Müşterinin rezervasyon yapması](docs/gorseller/ekran-portal-rezerve.png)

#### 7.5.3. Rezervasyonlarım

Yaklaşan, geçmiş ve iptal edilen rezervasyonlar ayrı listelenir. Müşteri başlamamış maçını buradan iptal eder veya o maça ürün sipariş eder (Şekil 7.20).

![Şekil 7.20. Müşterinin rezervasyonları](docs/gorseller/ekran-portal-rezervasyonlarim.png)

#### 7.5.4. Ürün Siparişi

Müşteri siparişin hangi maçı için olduğunu seçer. Listede o maçın oynanacağı halı sahanın ürünleri görünür. Sipariş tutarı maçın borcuna eklenir ve tesiste ödenir (Şekil 7.21).

![Şekil 7.21. Maç için ürün siparişi](docs/gorseller/ekran-portal-siparis.png)

#### 7.5.5. Yapay Zekâ Sohbeti ve Profilim

Müşterinin sohbeti bütün halı sahaların boş saatlerini fiyatlarıyla karşılaştırır. Cevabın altındaki düğme Rezervasyon Yap sayfasını açar; rezervasyonu müşteri kendisi tamamlar. Profilim sayfasında müşteri adını, telefonunu, takımını ve e-postasını günceller. Sohbet sayfası Şekil 7.22 üzerinde görülmektedir.

![Şekil 7.22. Müşterinin yapay zekâ sohbeti](docs/gorseller/ekran-portal-ai.png)

## 8. Bulgular ve Tartışma

Bu bölümde testlerden elde edilen sonuçlar verilmiş, geliştirme sırasında karşılaşılan zorluklar ve çözümleri tartışılmıştır.

### 8.1. Test Sonuçları

İş kuralları xUnit ile yazılmış 46 otomatik testle denetlenir ve hepsi geçmektedir. Testler gerçek MySQL üzerinde, `halisaha_test` adlı ayrı bir veritabanında çalışır; veritabanı testten önce kurulur, sonra silinir. Böylece satır kilidi, benzersiz indeks ve migration gibi veritabanına bağlı davranışlar da denenmiş olur. Yapay zekâ testlerinde Gemini'nin yerine hazır cevap veren sahte bir sunucu kullanılır. Tablo 8.1, testlerin konulara göre dağılımını gösterir.

Tablo 8.1. Testlerin konulara göre dağılımı

| Konu | Test | Denetlenen davranışlardan örnekler |
|---|---|---|
| Müşteri ve giriş | 11 | Telefon hangi biçimde yazılırsa yazılsın müşteri bulunur; aynı numara ikinci kez kaydedilemez; eski şifre yeni biçime çevrilir |
| Rezervasyon | 4 | Çakışan ve çalışma saati dışındaki kayıt reddedilir; aynı anda gelen isteklerden yalnızca biri kabul edilir |
| Satış ve kasa | 2 | Aynı anda yapılan satışlar stoğu aşamaz; müşteri siparişi kasada tahsil edilince görünür |
| Ücret | 6 | Zam yalnızca geçerli saatlere eklenir; sahibe ve müşteriye aynı ücret uygulanır |
| Dönem özeti | 1 | Hiç rezervasyon almamış saatler de sayılır |
| Halı sahaların ayrılması ve süper admin | 6 | Sahip başka halı sahanın kaydını göremez ve değiştiremez; kapatılan halı sahada giriş ve rezervasyon durur |
| Veritabanı güncelleme | 2 | Eski veritabanı kayıt kaybı olmadan yeni yapıya taşınır |
| Yapay zekâ | 14 | Müşteri bilgisi gönderilmez; anahtar yokken istek gitmez; yoğunlukta yeniden denenir; hatalar doğru çevrilir |
| **Toplam** | **46** | |

Eş zamanlılık testi, projedeki en kritik kuralı denetler: aynı saha ve saat için aynı anda birden çok rezervasyon isteği gönderilir, yalnızca birinin kaydedildiği doğrulanır.

Otomatik testlere ek olarak üç rolün sayfaları büyük ve küçük pencerede açılmış; rezervasyon, çakışma, kapora, iptal, satış, gider ve sipariş adımları geçici bir veritabanında ekrandaki düğmelerle denenmiştir.

### 8.2. Karşılaşılan Zorluklar ve Çözümler

Bu başlık altında projenin yapısını en çok etkileyen dört sorun ayrıntılı, diğerleri tablo hâlinde verilmiştir.

#### 8.2.1. Aynı Saatin İki Kişiye Verilmesi

**Sorun:** Kayıttan önce saatin boş olup olmadığına bakılıyordu. İki istek aynı anda geldiğinde ikisi de saati boş görüyor ve iki rezervasyon birden oluşabiliyordu.

**Çözüm:** Kontrol ve kayıt tek transaction içine alındı, saha satırı `SELECT ... FOR UPDATE` ile kilitlendi. İkinci istek birincinin bitmesini bekliyor ve saati dolu görüyor. Aynı yöntem stok için de kullanıldı.

#### 8.2.2. Aynı Ekranda İki Sorgunun Çakışması

**Sorun:** Entity Framework Core'da bir `DbContext` aynı anda yalnızca bir sorgu çalıştırabilir. Liste yüklenirken düğmeye basılınca uygulama hata veriyordu.

**Çözüm:** Her ekran kendi servislerini ve onların `DbContext` nesnelerini aldı. Bir ekranın işlemleri de `GuvenliCalistirAsync` içinde sıraya kondu; ikinci işlem birincinin bitmesini bekliyor.

#### 8.2.3. Tek Halı Sahadan Çok Halı Sahaya Geçiş

**Sorun:** Proje başta tek tesis için yazılmıştı. Birden çok halı sahaya geçerken hem sahiplerin birbirinin verisini görmemesi hem de eski kayıtların korunması gerekiyordu.

**Çözüm:** Ayrım tek tek sorgularda değil, veritabanı bağlamındaki ortak süzgeçte yapıldı. Eski kayıtlar migration ile ilk halı sahaya bağlandı. Geçiş önce veritabanının kopyasında denendi, sonra uygulandı.

#### 8.2.4. Yapay Zekânın Fiyatı Yanlış Hesaplaması

**Sorun:** 17:00 – 19:00 gibi iki farklı fiyata yayılan maçta model toplamı yanlış söylüyordu: doğru tutar 3.840 ₺ iken 3.680 ₺ demişti. Dolu saate fiyat verdiği de oldu.

**Çözüm:** Hesap modelden alındı. Her saatin fiyatı veya dolu olduğu ayrı ayrı yazılarak gönderildi, en ucuz saatler programda hesaplandı. Model yalnızca hazır bilgiyi anlatıyor.

#### 8.2.5. Diğer Sorunlar

Geliştirme sırasında çözülen daha küçük sorunlar Tablo 8.2 içinde özetlenmiştir.

Tablo 8.2. Karşılaşılan diğer sorunlar

| Sorun | Çözüm |
|---|---|
| Müşteri, telefonunu boşluklu veya boşluksuz yazınca bulunamıyordu. | Numara karşılaştırmadan önce tek biçime çevrildi, benzersizliği veritabanı da denetliyor. |
| Yoğun saat zammını sahip elle seçiyordu, müşterinin kendi rezervasyonuna eklenmiyordu. | Zam halı sahanın ayarına bağlandı, ücret herkes için serviste hesaplandı. |
| Takvimde saat seçince form ile takvim birbirini sürekli tetikliyor, program donuyordu. | Seçimin nereden geldiği tutuldu; takvimden gelen seçim takvime geri yazılmıyor. |
| Sayfa yüklenirken başka sayfaya geçilince başlık eski sayfada kalıyordu. | Kapanan sayfanın üst bölümü değiştirmesi engellendi. |
| Kullanılan Gemini modeli kapatıldı, yeni model de bazen yoğun oluyordu. | Güncel modele geçildi, yoğunlukta istek kendiliğinden yeniden deneniyor. |
| Bağlantı bilgisi ilk sürümde repodaki ayar dosyasındaydı. | Bilgi Git dışında bırakılan yerel dosyaya taşındı, depoda boş örnek dosya kaldı. |
| Büyük ekran ölçeğinde ve küçük pencerede yazılar ve düğmeler kesiliyordu. | Bütün ölçüler ekran ölçeğine göre hesaplanıyor, sığmayan sayfa kaydırılıyor. |

## 9. Sonuçlar

Bu bölümde projenin amaçlarına ne ölçüde ulaştığı değerlendirilmiş, eksikler ve öneriler sıralanmış, yapay zekâ araçlarının kullanımı ve kaynak kodun adresi verilmiştir.

### 9.1. Değerlendirme

Proje, birden çok halı sahanın rezervasyondan tahsilata kadar temel işlerini tek uygulamada yürütür. Başta belirlenen amaçlar karşılanmıştır: aynı saat iki kez satılamaz, her maçın borcu ödemelerden hesaplanır, müşteri boş saati ve fiyatı kendisi görüp yer ayırtır, sahip gelir ve doluluğu izler, iki rol de yapay zekâya soru sorabilir.

Nesne tabanlı yapı geliştirme sırasında işe yaramıştır. Tek tesisten çok tesise geçerken ortak süzgeç sayesinde sorguların tek tek değişmesi gerekmemiş, müşteri sohbeti eklenirken `SohbetService` sınıfındaki ortak akış yeniden kullanılmıştır.

### 9.2. Bilinen Eksikler ve Geliştirme Önerileri

Uygulama temel işleri karşılamakla birlikte şu konular geliştirmeye açıktır:

- Maç öncesi SMS veya e-posta hatırlatması yoktur. Müşteri tablosunda bunun için ayrılmış iki alan hazırdır.
- Çevrim içi ödeme yoktur, ödeme tesiste alınır.
- Kaporası alınmış rezervasyon iptal edilince para kendiliğinden iade edilmez; iade, kasadan gider olarak kaydedilir.
- Her halı sahanın tek sahip hesabı vardır, çalışanlar için ayrı yetki yoktur.
- Müşteri ekranları masaüstündedir. İş kuralları ayrı katmanda olduğu için aynı servisler kullanılarak web veya mobil sürüm yapılabilir.
- Veritabanı bağlantısı doğrudan masaüstünden kurulur. Farklı bilgisayarlarda gerçek kullanım için araya bir web servisi eklenmesi daha güvenli olur.

### 9.3. Yapay Zekâ Araçlarının Kullanımı

Proje geliştirilirken üç yapay zekâ aracından yararlanılmıştır:

- **Cursor:** 4 Aralık 2026 tarihli ilk sürüm. Katmanlı yapı, veritabanı sınıfları, servisler ve ilk ekranlar bu sürümde yer almıştır.
- **Grok Build:** 17 Aralık 2026 tarihli sürüm. Role göre ayrılan menüler, müşteri ekranları, kasa ve rapor ekranları bu sürümde eklenmiştir.
- **Claude Code:** 28 Aralık 2026 ve sonrasındaki çalışmalar.

Claude Code şu işlerde kullanılmıştır:

- Hataların bulunması ve düzeltilmesi
- Kod yazımı: üç rollü yapı, yapay zekâ sohbeti ve servislerin önemli bir bölümü
- Arayüzün yenilenmesi
- Otomatik testlerin yazılması ve çalıştırılması
- Şemaların, ekran görüntülerinin ve bu raporun hazırlanması

Roller, eklenecek özellikler, tasarım seçimi ve ekranlardaki değişiklikler öğrencinin isteği ve onayıyla belirlenmiştir.

Uygulamanın içindeki yapay zekâ özelliği ise Google Gemini API'sidir ve Bölüm 6 içinde anlatılmıştır.

### 9.4. GitHub Deposu

Projenin kaynak kodu ve kurulum adımlarını anlatan README dosyası herkese açık GitHub deposundadır: https://github.com/Emir-23/hali-saha-otomasyon-sistemi

## Kaynaklar

- [1] Nesne Tabanlı Programlama Dersi. *Dönem Projesi Yönergesi*, ders föyü
- [2] Microsoft. *C# Belgeleri*, https://learn.microsoft.com/dotnet/csharp (Erişim tarihi: 31.12.2026)
- [3] DevExpress. *WinForms Belgeleri*, https://docs.devexpress.com/WindowsForms (Erişim tarihi: 31.12.2026)
- [4] Microsoft. *Entity Framework Core Belgeleri*, https://learn.microsoft.com/ef/core (Erişim tarihi: 31.12.2026)
- [5] Pomelo Foundation. *Pomelo.EntityFrameworkCore.MySql*, https://github.com/PomeloFoundation/Pomelo.EntityFrameworkCore.MySql (Erişim tarihi: 31.12.2026)
- [6] Google. *Gemini API Belgeleri*, https://ai.google.dev/gemini-api/docs (Erişim tarihi: 31.12.2026)
- [7] xUnit.net. *xUnit Belgeleri*, https://xunit.net (Erişim tarihi: 31.12.2026)
- [8] Tokotype. *Plus Jakarta Sans* (SIL Open Font License), https://github.com/tokotype/PlusJakartaSans (Erişim tarihi: 31.12.2026)
- [9] MariaDB. *SELECT ... FOR UPDATE*, https://mariadb.com/docs/server/reference/sql-statements/data-manipulation/selecting-data/for-update (Erişim tarihi: 31.12.2026)

## Ekler

### Ek-1: Yönergede İstenenlerin Projedeki Karşılığı

Tablo E1.1, dönem projesi yönergesinde istenenlerin projedeki yerini ve bu raporda anlatıldığı bölümü gösterir.

Tablo E1.1. Yönergede istenenler ve projedeki karşılıkları

| İstenen | Projedeki karşılığı | Bölüm |
|---|---|---|
| Windows Forms ve C# | .NET 9 üzerinde Windows Forms uygulaması | 2.1 |
| DevExpress arayüz | Takvim, grafik, tablo, menü, form ve rapor bileşenleri | 2.2, 7 |
| Access dışında veritabanı | MySQL / MariaDB, Entity Framework Core 9 | 3 |
| Birden fazla ilişkili tablo | On tablo, on sekiz yabancı anahtar | 3 |
| CRUD işlemleri | Saha, ürün, müşteri, halı saha ve rezervasyonlarda ekleme, listeleme, güncelleme ve silme (pasife alma, iptal) | 5, 7 |
| Girdi doğrulama ve anlamlı mesajlar | Servislerde kural denetimi, ekranda Türkçe uyarı | 5.7 |
| OOP kavramları | Soyut sınıf, kalıtım, kapsülleme, interface, çok biçimlilik, generic, istisna yönetimi | 4.5 |
| Katmanlı yapı | Arayüz, iş kuralları ve veri erişimi ayrı projelerde | 4.1 |
| Yapay zekâ desteği | Sahip ve müşteri için iki ayrı Gemini sohbeti | 6 |
| Raporlama (isteğe bağlı) | Gelir ve doluluk raporu; PDF, Excel ve yazdırma | 7.4 |
| GitHub ve README | Herkese açık depo, kurulum adımlarını anlatan README | 9.4 |
