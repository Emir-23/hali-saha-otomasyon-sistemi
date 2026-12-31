using System.Text;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Enums;

namespace HaliSaha.Business.Services;

/// <summary>Halı saha sahibinin sohbeti: işletmenin gelir, doluluk ve stok bilgisi. Müşteri adı, telefonu ve notları gönderilmez.</summary>
public class SahipSohbetService(IGeminiAiService gemini, IAnalizService analiz, IRezervasyonService rezervasyonlar,
    IKasaService kasa, IUrunService urunler, ISahaService sahalar, IIsletmeService isletmeler) : SohbetService(gemini)
{
    protected override string Kurallar => """
        Sen bir halı saha işletmesinin sahibine yardım eden sohbet asistanısın.
        - Dönem toplamları hazır verilmiştir, onları kullan.
        - Boş saat sorulursa her saha için tek satır yaz. Örnek satır: "- Saha 9: 09:00-17:00, 21:00-23:00".
        - Gelir veya kazanç sorulursa kasaya giren parayı söyle.
        - Bilgi veride yoksa bunu söyle ve bakılacak sayfayı yaz: Rezervasyonlar, Ürün Satışı, Kasa, Müşteriler, Ürünler ve Stok, Sahalar, Raporlar.
        - Müşteri adları ve telefonları sana verilmez; sorulursa Müşteriler sayfasına yönlendir.
        - Rezervasyon açamaz, kayıt değiştiremez, ödeme alamazsın. İstenirse hangi sayfadan yapılacağını söyle, yaptım deme.
        - Öneri istenirse veriye dayanan, uygulanabilir en çok dört öneri ver.
        """;

    protected override async Task<string> VeriAsync(DateTime simdi)
    {
        var bugun = simdi.Date;
        var ayBasi = new DateTime(bugun.Year, bugun.Month, 1);
        var haftaBasi = bugun.AddDays(-(((int)bugun.DayOfWeek + 6) % 7));
        var ilkGun = ayBasi.AddMonths(-1);
        var maclar = (await rezervasyonlar.AralikListeleAsync(bugun.AddMonths(-2), bugun.AddDays(7)))
            .Where(x => x.Durum != RezervasyonDurumu.Iptal).ToList();
        var odemeler = await kasa.ListeleAsync(ilkGun, bugun);

        var sb = new StringBuilder();
        sb.AppendLine($"Şu an: {simdi.ToString("d MMMM yyyy dddd HH:mm", Tr)}");

        sb.AppendLine("\nSAHALAR");
        var sahaListesi = await sahalar.ListeleAsync();
        foreach (var s in sahaListesi)
            sb.AppendLine($"- {s.Ad}: saatlik {Para(s.SaatlikUcret)}, {Saat(s.AcilisSaati)}-{Saat(s.KapanisSaati)} açık");
        if (sahaListesi.Count > 0 && await isletmeler.GetirAsync(sahaListesi[0].IsletmeId) is { } isletme)
            sb.AppendLine(isletme.YogunSaatZammi
                ? "Yoğun saat zammı açık: saatlik ücrete hafta sonu %15, 18:00 sonrasında %10 kendiliğinden eklenir. Ayarlar sayfasından kapatılır."
                : "Yoğun saat zammı kapalı: her saat aynı ücret alınır. Ayarlar sayfasından açılırsa hafta sonu %15, 18:00 sonrasında %10 eklenir.");

        sb.AppendLine("\nDÖNEM TOPLAMLARI");
        foreach (var (ad, bas, bit) in new[]
                 {
                     ("Bugün", bugun, bugun), ("Dün", bugun.AddDays(-1), bugun.AddDays(-1)),
                     ("Bu hafta, bugüne kadar", haftaBasi, bugun), ("Geçen hafta", haftaBasi.AddDays(-7), haftaBasi.AddDays(-1)),
                     ("Bu ay, bugüne kadar", ayBasi, bugun), ("Geçen ay", ilkGun, ayBasi.AddDays(-1)),
                     ("Son 30 gün", bugun.AddDays(-29), bugun), ("Yarından başlayan 7 gün", bugun.AddDays(1), bugun.AddDays(7))
                 })
        {
            var o = await analiz.DonemOzetiAsync(bas, bit);
            var hareketler = odemeler.Where(x => x.OdemeTarihi.Date >= bas && x.OdemeTarihi.Date <= bit).ToList();
            decimal Giren(OdemeTipi? tip = null) => hareketler.Where(x => x.Tutar > 0 && (tip is null || x.OdemeTipi == tip)).Sum(x => x.Tutar);
            sb.AppendLine($"{ad} ({bas:dd.MM} - {bit:dd.MM}): {o.ToplamRezervasyon} rezervasyon, {o.IptalSayisi} iptal; rezervasyon tutarı {Para(o.RezervasyonGeliri)}, ürün satışı {Para(o.UrunSatisGeliri)}");
            if (bas <= bugun)
                sb.AppendLine($"  Kasaya giren {Para(Giren())} (nakit {Para(Giren(OdemeTipi.Nakit))}, kart {Para(Giren(OdemeTipi.Kart))}, havale {Para(Giren(OdemeTipi.Havale))}), gider {Para(-hareketler.Where(x => x.Tutar < 0).Sum(x => x.Tutar))}");
            sb.AppendLine("  Doluluk: " + string.Join(", ", o.SahaOzetleri.Select(x => $"{x.SahaAdi} %{x.DolulukYuzdesi.ToString("0.#", Tr)}")));
            if (o.CokSatanUrunler.Count > 0)
                sb.AppendLine("  Çok satan ürünler: " + string.Join(", ", o.CokSatanUrunler.Select(x => $"{x.UrunAdi} {x.Adet} adet")));
        }

        var sonAy = maclar.Where(x => x.Tarih > bugun.AddDays(-30) && x.Tarih <= bugun).ToList();
        sb.AppendLine("\nSON 30 GÜNDE REZERVASYON SAYISI");
        // Hiç kiralanmayan açık saatler de 0 olarak yazılır; asıl doldurulacak saatler onlardır.
        var saatler = Enumerable.Range(0, 24).Where(x => sahaListesi.Any(s => s.AcilisSaati.TotalHours <= x && x < s.KapanisSaati.TotalHours));
        sb.AppendLine("Saate göre: " + string.Join(", ", saatler.Select(x => $"{x:00}:00 {sonAy.Count(r => r.BaslangicSaati.TotalHours < x + 1 && r.BitisSaati.TotalHours > x)}")));
        sb.AppendLine("Güne göre: " + string.Join(", ", Enumerable.Range(1, 7).Select(x => (DayOfWeek)(x % 7))
            .Select(g => $"{Tr.DateTimeFormat.GetDayName(g)} {sonAy.Count(r => r.Tarih.DayOfWeek == g)}")));

        sb.AppendLine("\nBOŞ SAATLER (bugün ve sonraki 7 gün)");
        for (var gun = bugun; gun <= bugun.AddDays(7); gun = gun.AddDays(1))
            sb.AppendLine($"{gun.ToString("d MMMM dddd", Tr)}: " + string.Join("; ", (await analiz.TumSahalarGunlukAsync(gun)).Select(x => $"{x.SahaAdi} {Araliklar(x.Slotlar.Where(s => s.Musait))}")));

        sb.AppendLine("\nÜRÜNLER");
        foreach (var u in await urunler.ListeleAsync())
            sb.AppendLine($"- {u.Ad}: {Para(u.BirimFiyat)}, stok {u.StokAdedi}, uyarı sınırı {u.KritikStok}{(u.StokAdedi <= u.KritikStok ? " (azaldı)" : "")}");

        var borclu = maclar.Where(x => x.Tarih <= bugun && x.KalanTutar > 0).ToList();
        sb.AppendLine($"\nÖDEMESİ EKSİK MAÇLAR (son iki ay): {borclu.Count} maç, toplam {Para(borclu.Sum(x => x.KalanTutar))}. Listesi Kasa sayfasındadır.");
        return sb.ToString();
    }

    protected override async Task<string> HazirOzetAsync()
    {
        var o = await analiz.DonemOzetiAsync(DateTime.Today.AddDays(-29), DateTime.Today);
        var sb = new StringBuilder("Gemini anahtarı tanımlı olmadığı için sorunuzu yorumlayamıyorum. Son 30 günün özeti:\n");
        sb.AppendLine($"• {o.ToplamRezervasyon} rezervasyon ({Para(o.RezervasyonGeliri)}), ürün satışı {Para(o.UrunSatisGeliri)}");
        foreach (var s in o.SahaOzetleri.OrderBy(x => x.DolulukYuzdesi))
            sb.AppendLine($"• {s.SahaAdi}: %{s.DolulukYuzdesi.ToString("0.#", Tr)} dolu, {s.BosSlot} saat boş");
        sb.AppendLine("• En az tercih edilen saatler: " + string.Join(", ", o.EnBosSaatler));
        sb.Append("• Azalan ürünler: " + (o.KritikStokUrunleri.Count == 0 ? "yok" : string.Join(", ", o.KritikStokUrunleri)));
        return sb.ToString();
    }
}
