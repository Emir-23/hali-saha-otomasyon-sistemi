# Halı Saha Otomasyon Sistemi

📄 **Proje raporu:** [PDF olarak aç](RAPOR.pdf) · [GitHub'da oku](RAPOR.md)

Bu projeyi Nesne Tabanlı Programlama dersinin dönem projesi olarak hazırladım. Halı sahaların rezervasyon, kasa ve stok işlerini tek yerden yürüten bir Windows masaüstü programı.

Halı sahalarda rezervasyonlar çoğu zaman deftere yazılıyor. Böyle olunca aynı saate iki kişi yazılabiliyor, kimin ödediği karışıyor. Program aynı sahaya aynı saatte ikinci rezervasyonu almıyor ve ödemesi eksik maçları gösteriyor.

![Halı saha sahibinin ana sayfası](docs/gorseller/ekran-gosterge.png)

## Neler yapılabiliyor?

Programda üç tip kullanıcı var, herkes sadece kendi ekranlarını görüyor.

**Süper admin**
- Yeni halı saha ve sahibinin hesabını ekler, isterse kapatır
- Bütün halı sahaların genel durumunu ve müşteri hesaplarını görür
- Veritabanının yedeğini alır

**Halı saha sahibi**
- Takvimden rezervasyon ekler veya iptal eder
- Ödeme ve kapora alır, gelir gider girer
- Ürün satar, stoğu takip eder
- Raporları PDF veya Excel olarak kaydeder
- Yapay zekâya "Yarın hangi saatler boş?" gibi sorular sorar

**Müşteri**
- Halı saha, gün ve saat seçip rezervasyon yapar
- Maçı için içecek veya yelek gibi ürünler sipariş eder
- Yapay zekâya boş saatleri ve fiyatları sorar

## Ekran görüntüleri

Rezervasyon takvimi:

![Rezervasyon takvimi](docs/gorseller/ekran-rezervasyon.png)

Müşterinin rezervasyon ekranı:

![Müşterinin rezervasyon ekranı](docs/gorseller/ekran-portal-rezerve.png)

Yapay zekâ sohbeti:

![Yapay zekâ sohbeti](docs/gorseller/ekran-ai.png)

Diğer ekranlar [raporda](RAPOR.md) var.

## Kullandığım teknolojiler

- C# ve .NET 9 (Windows Forms)
- DevExpress 26.1 (takvim, tablo, grafik ve raporlar için)
- MySQL (XAMPP ile)
- Entity Framework Core
- Google Gemini API (yapay zekâ sohbeti için)
- xUnit (testler için)

## Projeyi çalıştırma

Bilgisayarda şunlar kurulu olmalı: Visual Studio, .NET 9 SDK, DevExpress 26.1.7 (deneme sürümü de olur) ve XAMPP.

1. Projeyi indirin:

   ```
   git clone https://github.com/Emir-23/hali-saha-otomasyon-sistemi.git
   ```

2. `src/HaliSaha.UI` klasöründeki `appsettings.example.json` dosyasını kopyalayın, kopyanın adını `appsettings.Development.json` yapın.

3. Bu dosyada `KULLANICI` ve `SIFRE` yazan yerleri kendi MySQL bilgilerinizle değiştirin. XAMPP'ta kullanıcı adı `root`, şifre boştur.

4. `HaliSahaOtomasyon.sln` dosyasını Visual Studio ile açın, `HaliSaha.UI` projesini başlangıç projesi yapın ve F5'e basın.

Veritabanını elle oluşturmaya gerek yok, program ilk açılışta tabloları ve örnek kayıtları kendisi ekliyor. XAMPP `C:\xampp` klasöründeyse MySQL'i de kendisi başlatıyor. Başka bir yerdeyse MySQL'i XAMPP panelinden başlatmak gerekiyor.

### Yapay zekâ için

Google AI Studio'dan ücretsiz bir Gemini anahtarı alınabiliyor. Programa süper admin olarak girip Ayarlar sayfasına yapıştırmak yeterli. Anahtar yoksa program yine çalışıyor, sohbette yapay zekâ cevabı yerine basit bir özet gösteriyor.

Veritabanı şifresi ve API anahtarı güvenlik için bu repoda yok.

## Deneme hesapları

| Kullanıcı | Giriş sekmesi | Kullanıcı adı / telefon | Şifre |
|---|---|---|---|
| Süper admin | Yönetim Girişi | `admin` | `admin123` |
| Halı saha sahibi | Yönetim Girişi | `sahip` | `sahip123` |
| İkinci halı sahanın sahibi | Yönetim Girişi | `sahip2` | `sahip123` |
| Müşteri | Müşteri Girişi | `0532 418 92 10` | `123456` |

## Proje yapısı

Projeyi üç katmana ayırdım:

- `HaliSaha.UI`: ekranlar
- `HaliSaha.Business`: iş kuralları (fiyat hesaplama, rezervasyon kontrolü gibi)
- `HaliSaha.Data`: veritabanı tabloları ve bağlantı

Projede kullandığım OOP konuları:

| Konu | Nerede? |
|---|---|
| Kalıtım ve soyut sınıf | `Rezervasyon` ve `Urun` gibi sınıflar `BaseEntity`, sayfalar `SayfaForm` sınıfından türüyor |
| Kapsülleme | `Musteri` sınıfı boş telefonu kabul etmiyor |
| Interface | Her servisin bir arayüzü var, örneğin `IRezervasyonService` |
| Çok biçimlilik | Fiyat iki farklı sınıfla hesaplanıyor: `StandartFiyatlandirma` ve `YogunSaatFiyatlandirma` |
| İstisna yönetimi | Kural hataları `BusinessException` ile kullanıcıya mesaj olarak gösteriliyor |

Testleri çalıştırmak için MySQL açıkken:

```
dotnet test tests/HaliSaha.Tests
```

Testler ayrı bir veritabanı kullanıyor, programdaki kayıtlara dokunmuyor.

## Eksik kalanlar

- Maçtan önce SMS veya e-posta ile hatırlatma yok
- Online ödeme yok, ödeme halı sahada alınıyor
- Müşteri ekranları sadece masaüstünde, ileride web veya mobil sürümü yapılabilir

## Rapor

Projenin ayrıntılı anlatımı [RAPOR.md](RAPOR.md) dosyasında.

Projeyi geliştirirken Cursor, Grok Build ve Claude Code'dan yararlandım. Nerede kullandığım raporda yazıyor.
