# Halı Saha Otomasyon Sistemi

Nesne Tabanlı Programlama dönem projesi: C# WinForms + DevExpress masaüstü uygulaması. Halı saha rezervasyonu, ürün satışı, kasa, rapor ve Gemini destekli doluluk/gelir analizi.

## Teknolojiler

- C# / .NET 9 / Windows Forms
- DevExpress WinForms 26.1.7 (`XtraForm`, `GridControl`, `SimpleButton`, `TextEdit` …)
- MySQL (XAMPP) + Entity Framework Core
- Katmanlı mimari: `HaliSaha.UI` · `HaliSaha.Business` · `HaliSaha.Data`
- Google Gemini API (işletme analizi)
- GitHub sürüm kontrolü

## Kurulum

### 1. MySQL (XAMPP)

1. XAMPP Control Panel’den **MySQL**’i başlatın.
2. Varsayılan bağlantı: `root` / şifresiz. Veritabanı (`halisaha`) ilk açılışta oluşur.

### 2. Yapılandırma

Bağlantı bilgisi ve API anahtarı repoda **bulunmaz**. Örnek dosyayı kopyalayıp doldurun:

```powershell
cd src/HaliSaha.UI
copy appsettings.example.json appsettings.Development.json
```

`appsettings.Development.json` içinde `ConnectionStrings:Default` alanına kendi MySQL kullanıcı adınızı ve şifrenizi yazın (XAMPP varsayılanı: `root`, şifre boş). Bu dosya `.gitignore` ile hariç tutulur.

Gemini anahtarı aynı dosyaya veya User Secrets'a yazılabilir:

```powershell
cd src/HaliSaha.UI
dotnet user-secrets set "Gemini:ApiKey" "SizinAnahtarınız"
```

### 3. Çalıştırma

Visual Studio ile `HaliSahaOtomasyon.sln` açın, başlangıç projesi **HaliSaha.UI**, **F5**.

veya:

```powershell
dotnet run --project src/HaliSaha.UI
```

### 4. Testler

MySQL açıkken:

```powershell
dotnet test tests/HaliSaha.Tests
```

Testler ayrı bir `halisaha_test` veritabanı oluşturur ve bitince siler; uygulama verisine dokunmaz.

## Girişler (3 rol)

Giriş ekranında üç sekme vardır:

| Sekme | Kullanıcı / Telefon | Şifre | Açılan menü |
|-------|---------------------|-------|-------------|
| Süper Admin | `admin` | `admin123` | Tam yönetim |
| Personel | `gorevli` | `gorevli123` | Tezgâh operasyonu |
| Müşteri | `0532 418 92 10` | `123456` | Oyuncu portalı |

## Modüller

**Süper Admin:** gösterge paneli, rezervasyon, saha, POS, stok, kasa, müşteri, rapor, AI analiz, ayarlar.

**Personel:** ana panel, hızlı rezervasyon, POS, kasa, müşteri hızlı kayıt.

**Müşteri:** ana sayfa, saha rezerve, rezervasyonlarım, ekstra sipariş, profil.

## OOP vurguları

- Kalıtım: `BaseEntity`
- Kapsülleme: entity property doğrulamaları
- Interface: `IAuthService`, `IRezervasyonService`, …
- Çok biçimlilik: `IFiyatlandirmaStratejisi` (`Standart` / `YoğunSaat`)
- İstisna: `BusinessException` + `try/catch`
- Koleksiyonlar ve katmanlı yapı

## Teslim belgeleri

- Yazılı rapor taslağı: [RAPOR.md](RAPOR.md)
- GitHub: https://github.com/Emir-23/hali-saha-otomasyon
