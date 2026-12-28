# Halı Saha Otomasyon Sistemi — Dönem Projesi Raporu

> Kapak bilgileri (ad-soyad, numara) teslim öncesi öğrenci tarafından doldurulmalıdır.

**Proje adı:** Halı Saha Otomasyon Sistemi  
**Ders:** Nesne Tabanlı Programlama  
**GitHub:** https://github.com/Emir-23/hali-saha-otomasyon

---

## 1. Özet ve amaç

Bu proje, bir halı saha tesisinin günlük işlerini masaüstünden yönetmek için geliştirilmiştir. Amaç; rezervasyon çakışmasını önlemek, kasa ve stok takibini tek yerde toplamak, personelin tezgâh işini hızlandırmak ve müşteriye kendi rezervasyonunu yaptırabilmektir. Uygulama C# WinForms, DevExpress, MySQL ve Gemini AI kullanır.

## 2. Kullanılan teknolojiler

| Alan | Seçim |
|------|--------|
| Dil / IDE | C# · Visual Studio |
| Arayüz | Windows Forms + DevExpress |
| Veritabanı | MySQL (XAMPP) — Access kullanılmadı |
| ORM | Entity Framework Core |
| Yapay zeka | Google Gemini (`HttpClient`) |
| Sürüm | Git + GitHub |

## 3. Veritabanı tasarımı

İlişkili tablolar:

- `Kullanicilar` — admin / görevli hesapları
- `Sahalar` — saha adı, ücret, açıklama
- `Musteriler` — müşteri, takım, portal şifresi
- `Rezervasyonlar` — saha + müşteri + tarih/saat + durum + tutar
- `Urunler` — stok ve birim fiyat
- `Satislar` / `SatisDetaylari` — POS ve ekstra sipariş
- `Odemeler` — rezervasyon ve satış tahsilatı

İlişkiler: Rezervasyon → Saha, Rezervasyon → Müşteri, Satış → Müşteri/Rezervasyon, SatışDetay → Ürün, Ödeme → Rezervasyon/Satış.

## 4. Sınıf yapısı ve mimari

Üç katman:

1. **UI** — formlar, oturum, tema
2. **Business** — servisler, fiyatlandırma, AI, doğrulama
3. **Data** — entity, DbContext, seed

OOP örnekleri:

- **Kalıtım:** tüm varlıklar `BaseEntity`’den türer (`Id`, `OlusturmaTarihi`, `Aktif`)
- **Kapsülleme:** `Musteri.Telefon` setter’ında boş değer reddedilir
- **Interface:** her iş kuralı bir `I*Service` arkasındadır
- **Çok biçimlilik:** `IFiyatlandirmaStratejisi` standart ve yoğun saat hesabını ayırır
- **İstisna:** iş kuralı ihlali `BusinessException` ile forma yansır
- **Koleksiyon:** rezervasyon, satış ve ürün listeleri `List<T>` ile taşınır

## 5. Uygulama tanıtımı

Giriş ekranında üç sekme vardır: Süper Admin, Personel, Müşteri.

- Admin: KPI’lı gösterge paneli, tüm yönetim ekranları
- Personel: vardiya paneli, hızlı rezervasyon, POS, kasa
- Müşteri: boş saat seçimi, rezervasyon listesi, ekstra sipariş, profil

Ekran görüntüleri canlı demo sırasında alınarak rapora eklenebilir.

## 6. Karşılaşılan zorluklar ve çözümler

- Stitch mockup’ları web HTML idi; WinForms + DevExpress ile yeniden yazıldı.
- WinForms’ta tek `DbContext` eşzamanlı sorguda çakışıyordu; servisler ve context transient yapıldı.
- `EnsureCreated` yeni kolon eklemediği için şema yaması (`ALTER TABLE`) uygulandı.
- Gemini anahtarı koda gömülmedi; User Secrets / yerel dosya kullanıldı.

Yapay zeka araçlarından kodlama sürecinde yardım alındı; iş kuralları ve mimari proje gereksinimine göre düzenlendi.

## 7. Sonuç

Uygulama föydeki zorunlu maddeleri karşılar: C# masaüstü, DevExpress, MySQL, CRUD, ilişkili tablolar, OOP, doğrulama, GitHub ve Gemini analizi. Kaynak: proje deposu ve kullanılan resmi belgeler (Microsoft EF Core, DevExpress, Google AI Studio).
