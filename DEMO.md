# Canlı demo senaryosu

Uygulamayı masaüstündeki “Halı Saha” simgesiyle veya Visual Studio’dan F5 ile başlatın. “Çıkış Yap” giriş ekranına döner, uygulamayı yeniden açmak gerekmez.

## 1. Süper admin

1. **Yönetim Girişi** sekmesi → `admin` / `admin123` → Giriş Yap
2. **Genel Durum** → bugünün maçlarını, günlere göre alınan ödemeyi ve halı sahalara dağılımını gösterin
3. **Halı Sahalar** → sağdaki formla yeni halı saha ekleyin; sahibinin kullanıcı adını ve şifresini yazıp kaydedin
4. **Müşteri Hesapları** → bir müşteri seçin; şifre yenileme ve hesap kapatmanın burada olduğunu gösterin
5. Çıkış Yap

## 2. Halı saha sahibi

1. **Yönetim Girişi** → `sahip` / `sahip123`
2. **Ana Sayfa** → günün rakamları, sıradaki maçlar ve ödeme bekleyenler; “Bugünün Saatleri” çizelgesinde boş bir saate tıklayınca yeni rezervasyon açılır, “… ₺ al” düğmesi Kasa’ya götürür
3. **Rezervasyonlar** → yarına geçin, takvimde boş saate tıklayın, müşteri seçip kaydedin; akşam saatinde fiyata %10 zam eklendiğini gösterin. Aynı saati başlangıç ve bitiş kutularından seçip tekrar kaydedin (uyarı gelmeli)
4. Aynı ekranda dolu saate tıklayın → ayrıntı kartı açılır → **Ödeme Al** sizi Kasa’ya götürür, tutar hazır gelir → Ödemeyi Kaydet
5. **Ürün Satışı** → ürünlere tıklayıp sepete ekleyin, Satışı Tamamla
6. **Raporlar** → grafikleri gösterin, PDF kaydedin
7. **Yapay Zekâ Sohbeti** → “Yarın hangi saatler boş?” kartına tıklayın, ardından kutuya “Peki cumartesi?” yazıp gönderin (API anahtarı ve internet gerekir)
8. Çıkış Yap
9. İsteğe bağlı: 1. bölümde eklediğiniz sahibin hesabıyla girin; önceki halı sahanın kayıtlarının görünmediğini gösterin

## 3. Müşteri

1. **Müşteri Girişi** → `0532 418 92 10` / `123456`
2. **Rezervasyon Yap** → halı saha, saha, gün ve saat seçin, yanına ürün ekleyin, tamamlayın
3. **Rezervasyonlarım** ve **Ürün Siparişi**
4. **Yapay Zekâ Sohbeti** → “Cumartesi en ucuz neresi?” kartına tıklayın; cevabın altındaki **Rezervasyon Yap** düğmesinin ilgili sayfayı açtığını gösterin (API anahtarı ve internet gerekir)
5. İsteğe bağlı: giriş ekranında “Hesabım yok, kayıt olmak istiyorum” ile yeni hesap

## Teknik anlatım (1–2 dk)

- 3 katman: UI / Business / Data
- OOP: `BaseEntity`, interface’ler, fiyat stratejisi
- Halı sahaların ayrılması: `HaliSahaDbContext` içindeki tek süzgeç
- MySQL tabloları ve rezervasyon çakışma kontrolü
- Gemini sohbeti: sahip kendi halı sahasını, müşteri boş saatleri ve kendi maçlarını sorar; ad ve telefon gönderilmez
