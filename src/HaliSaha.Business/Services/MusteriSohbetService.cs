using System.Text;
using HaliSaha.Business.Interfaces;
using HaliSaha.Business.Models;
using HaliSaha.Business.Pricing;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;

namespace HaliSaha.Business.Services;

/// <summary>
/// Müşterinin sohbeti: halı sahaların boş saatleri, fiyatları ve ürünleri ile müşterinin kendi maçları.
/// Halı sahanın kazancı, dolu saatlerde kimin oynadığı ve müşterinin adı ile telefonu gönderilmez.
/// </summary>
public class MusteriSohbetService(IGeminiAiService gemini, IIsletmeService isletmeler, ISahaService sahalar, IUrunService urunler,
    IAnalizService analiz, IRezervasyonService rezervasyonlar, IMusteriBaglami oturum) : SohbetService(gemini)
{
    protected override string Kurallar => $"""
        Sen halı saha rezervasyon uygulamasında müşteriye yardım eden sohbet asistanısın.
        - Boş saat sorulursa her saha için tek satır yaz, yalnızca sorulan günü ve sahayı. Örnek satır: "- Örnek Tesis, Saha 9: 12:00-18:00 saati 1.000 ₺, 19:00-20:00 saati 1.100 ₺".
        - Belirli bir saat veya süre sorulursa o günün "saat saat" satırına bak; her başlangıç saatinin yanında fiyatı ya da "dolu" yazar. Doluysa bunu söyle, fiyat verme, en yakın boş saati öner. O saatte müşterinin kendi maçı varsa hatırlat, yoksa bundan söz etme.
        - Birden çok saat istenirse, örneğin 17:00-19:00 için 17:00 ve 18:00 başlangıçlarını al, her birini "saat saat" satırındaki fiyatıyla ayrı satıra yaz: "- 17:00-18:00 saati 1.000 ₺". En son satıra toplamı yaz: "Toplam 2.100 ₺".
        - En uygun, en ucuz veya en hesaplı sorulursa hazır verilen en ucuz saatlerden cevapla ve satırları aynen yaz. Bugün, yarın veya bir gün adı geçiyorsa o günün satırlarını, geçmiyorsa gün söylenmeden sorulan bölümün satırlarını kullan.
        - Gündüz 18:00'den öncesi, akşam 18:00 ve sonrasıdır; akşam sorulursa yalnızca akşamı, gündüz sorulursa yalnızca gündüzü yaz.
        - Fiyatlar bir saatliktir ve son fiyattır, zam içindedir; üzerine ekleme yapma.
        - Ürün sorulursa hangi halı sahada kaç lira olduğunu yaz. Ürün, rezervasyonu olan maç için Ürün Siparişi sayfasından istenir.
        - Uygulamadan bugün dahil {IRezervasyonService.MusteriGunSayisi} gün için rezervasyon yapılır. Her rezervasyon bir saattir; iki saat isteyen iki ayrı rezervasyon yapar.
        - Rezervasyon yapamaz, iptal edemez, sipariş veremezsin; yaptım deme. Yalnızca şu sayfalara yönlendir: Rezervasyon Yap; iptal ve borç için Rezervasyonlarım; ürün için Ürün Siparişi; kendi bilgileri için Profilim.
        - Ödeme tesiste nakit, kart veya havaleyle yapılır.
        - Dolu saatte kimin oynadığı veya halı sahanın kazancı sorulursa bilmediğini söyle.
        - Bilgi veride yoksa bunu söyle ve halı sahanın telefonunu ver.
        """;

    protected override async Task<string> VeriAsync(DateTime simdi)
    {
        var musteriId = oturum.MusteriId;
        var sahaListesi = await sahalar.ListeleAsync();
        var urunListesi = (await urunler.ListeleAsync()).Where(x => x.StokAdedi > 0).ToList();
        var gunler = new List<(DateTime Gun, ILookup<int, SaatSlotu> Slotlar)>();
        for (var i = 0; i < IRezervasyonService.MusteriGunSayisi; i++)
        {
            var gun = simdi.Date.AddDays(i);
            gunler.Add((gun, (await analiz.TumSahalarGunlukAsync(gun)).SelectMany(x => x.Slotlar.Select(s => (x.SahaId, s))).ToLookup(x => x.SahaId, x => x.s)));
        }

        var bosSaatler = new List<(DateTime Gun, string Yer, SaatSlotu Slot, decimal Fiyat)>();
        var sb = new StringBuilder();
        sb.AppendLine($"Şu an: {simdi.ToString("d MMMM yyyy dddd HH:mm", Tr)}");
        foreach (var isletme in await isletmeler.ListeleAsync())
        {
            var fiyat = Fiyatlandirma.Icin(isletme);
            sb.AppendLine($"\nHALI SAHA: {isletme.Ad}. Adres: {isletme.Adres ?? "yazılmamış"}. Telefon: {isletme.Telefon ?? "yazılmamış"}");
            foreach (var saha in sahaListesi.Where(x => x.IsletmeId == isletme.Id))
            {
                sb.AppendLine($"{saha.Ad}{(string.IsNullOrWhiteSpace(saha.Aciklama) ? "" : $" ({saha.Aciklama})")}, {Saat(saha.AcilisSaati)}-{Saat(saha.KapanisSaati)} açık:");
                foreach (var (gun, slotlar) in gunler)
                {
                    var bos = slotlar[saha.Id].Where(x => x.Musait).ToDictionary(x => x, x => fiyat.Hesapla(saha, gun, x.Baslangic, x.Bitis));
                    bosSaatler.AddRange(bos.Select(x => (gun, $"{isletme.Ad}, {saha.Ad}", x.Key, x.Value)));
                    var baslik = $"- {gun.ToString("d MMMM dddd", Tr)}, {saha.Ad}";
                    sb.AppendLine($"{baslik}, boş aralıklar: {Araliklar(bos.Keys, s => $" (saati {Para(bos[s])})")}");
                    // Tek tek yazılır: küçük model aralıktan saat fiyatı bulurken yanılabiliyor.
                    sb.AppendLine($"{baslik}, saat saat: " + string.Join(", ", slotlar[saha.Id].Where(x => !x.Gecti)
                        .Select(x => $"{Saat(x.Baslangic)} {(x.Dolu ? "dolu" : Para(bos[x]))}")));
                }
            }
            var satilan = urunListesi.Where(x => x.IsletmeId == isletme.Id).Select(x => $"{x.Ad} {Para(x.BirimFiyat)}").ToList();
            sb.AppendLine("Ürünler: " + (satilan.Count == 0 ? "yok" : string.Join(", ", satilan)));
        }

        sb.AppendLine("\nBELİRLİ BİR GÜNÜN EN UCUZ SAATLERİ (bugün, yarın veya bir gün adı söylendiyse)");
        foreach (var gun in bosSaatler.GroupBy(x => x.Gun).OrderBy(x => x.Key))
        {
            sb.AppendLine(gun.Key.ToString("d MMMM dddd", Tr) + ":");
            EnUcuzYaz(sb, gun, haftalik: false);
        }
        sb.AppendLine("\nGÜN SÖYLENMEDEN SORULURSA EN UCUZ SAATLER");
        EnUcuzYaz(sb, bosSaatler, haftalik: true);

        if (musteriId is not { } id) return sb.ToString();
        var maclar = (await rezervasyonlar.MusteriyeGoreListeleAsync(id)).Where(x => x.Durum != RezervasyonDurumu.Iptal).ToList();
        MaclariYaz(sb, "MÜŞTERİNİN YAKLAŞAN MAÇLARI", maclar.Where(x => !x.Oynandi).OrderBy(x => x.BaslangicDateTime));
        MaclariYaz(sb, "MÜŞTERİNİN SON OYNADIĞI MAÇLAR", maclar.Where(x => x.Oynandi).Take(5));
        sb.AppendLine($"\nMüşterinin toplam ödenecek tutarı: {Para(maclar.Sum(x => x.KalanTutar))}");
        return sb.ToString();
    }

    /// <summary>Gündüzün ve akşamın en düşük fiyatlı saatlerini, cevapta istenen biçimle aynı satırlar hâlinde yazar.</summary>
    /// <param name="haftalik">true: saatler günden güne değiştiği için yalnızca günler ve fiyat yazılır.</param>
    private static void EnUcuzYaz(StringBuilder sb, IEnumerable<(DateTime Gun, string Yer, SaatSlotu Slot, decimal Fiyat)> saatler, bool haftalik)
    {
        foreach (var bolum in saatler.ToLookup(x => x.Slot.Baslangic >= YogunSaatFiyatlandirma.AksamBaslangici ? "akşam" : "gündüz").OrderByDescending(x => x.Key))
            foreach (var yer in bolum.GroupBy(x => x.Fiyat).MinBy(x => x.Key)!.GroupBy(x => x.Yer))
                sb.AppendLine($"- {yer.Key}, {bolum.Key}: " + (haftalik
                    ? $"{Para(yer.First().Fiyat)}, günler: {string.Join(", ", yer.Select(x => x.Gun.ToString("dddd", Tr)).Distinct())}"
                    : Araliklar(yer.Select(x => x.Slot), x => $" saati {Para(yer.First().Fiyat)}")));
    }

    private static void MaclariYaz(StringBuilder sb, string baslik, IEnumerable<Rezervasyon> maclar)
    {
        sb.AppendLine("\n" + baslik);
        var satirlar = maclar.Select(x => $"- {x.Tarih.ToString("d MMMM dddd", Tr)} {Saat(x.BaslangicSaati)}-{Saat(x.BitisSaati)}, {x.Saha.Isletme.Ad}, {x.Saha.Ad}: " +
                                          $"ücret {Para(x.Tutar)}, " + (x.KalanTutar > 0 ? $"ödenecek {Para(x.KalanTutar)}" : "ödendi")).ToList();
        sb.AppendLine(satirlar.Count == 0 ? "yok" : string.Join('\n', satirlar));
    }

    protected override async Task<string> HazirOzetAsync()
    {
        var bugun = (await analiz.TumSahalarGunlukAsync(DateTime.Today)).ToLookup(x => x.SahaId);
        var adlar = (await isletmeler.ListeleAsync()).ToDictionary(x => x.Id, x => x.Ad);
        var satirlar = (await sahalar.ListeleAsync()).Where(x => adlar.ContainsKey(x.IsletmeId)).OrderBy(x => adlar[x.IsletmeId])
            .Select(x => $"• {adlar[x.IsletmeId]}, {x.Ad}: {Araliklar(bugun[x.Id].SelectMany(d => d.Slotlar).Where(s => s.Musait))}");
        return "Yapay zekâ şu anda kapalı olduğu için sorunuzu yorumlayamıyorum. Bugünün boş saatleri:\n" + string.Join('\n', satirlar);
    }
}
