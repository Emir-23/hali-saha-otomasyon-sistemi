using DevExpress.XtraEditors;
using DevExpress.XtraScheduler;
using DevExpress.XtraScheduler.Drawing;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Controls;

/// <summary>
/// Sahaların günlük doluluğunu yan yana gösteren takvim (DevExpress SchedulerControl).
/// Boş aralık seçilince <see cref="AralikSecildi"/>, dolu saate tıklanınca <see cref="RezervasyonSecildi"/> tetiklenir.
/// </summary>
public class SahaTakvimi : XtraUserControl
{
    private readonly SchedulerControl _takvim = new() { Dock = DockStyle.Fill };
    private readonly SchedulerDataStorage _depo = new();
    private List<Saha> _sahalar = [];
    private readonly Dictionary<Appointment, Rezervasyon> _kayitlar = [];
    private bool _yukleniyor;
    private bool _secimGorunur; // Takvim her an bir hücreyi seçili tutar; yalnızca kullanıcının seçtiği gösterilir

    public event Action<Saha, TimeSpan, TimeSpan>? AralikSecildi;
    public event Action<Rezervasyon>? RezervasyonSecildi;

    public SahaTakvimi()
    {
        _takvim.DataStorage = _depo;
        _takvim.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        _takvim.ActiveViewType = SchedulerViewType.Day;
        _takvim.GroupType = SchedulerGroupType.Resource;
        _takvim.DateNavigationBar.Visible = false;
        _takvim.ResourceNavigator.Visibility = ResourceNavigatorVisibility.Never;

        var gun = _takvim.DayView;
        gun.DayCount = 1;
        gun.ShowAllDayArea = false;
        gun.ShowDayHeaders = false;
        gun.ShowMoreButtons = false;
        gun.TimeScale = TimeSpan.FromHours(1);
        gun.RowHeight = 46.Px();
        gun.AppointmentDisplayOptions.StatusDisplayType = AppointmentStatusDisplayType.Never;
        gun.TimeIndicatorDisplayOptions.Visibility = TimeIndicatorVisibility.Never; // Geçmiş saatler zaten soluk çizilir

        // Takvim yalnızca gösterir ve seçtirir; kayıt kuralları servis katmanındadır.
        var izin = _takvim.OptionsCustomization;
        izin.AllowAppointmentCreate = UsedAppointmentType.None;
        izin.AllowAppointmentDelete = UsedAppointmentType.None;
        izin.AllowAppointmentDrag = UsedAppointmentType.None;
        izin.AllowAppointmentResize = UsedAppointmentType.None;
        izin.AllowAppointmentCopy = UsedAppointmentType.None;
        izin.AllowInplaceEditor = UsedAppointmentType.None;
        izin.AllowDisplayAppointmentForm = AllowDisplayAppointmentForm.Never;

        _takvim.PopupMenuShowing += (_, e) => e.Menu?.Items.Clear();
        _takvim.AppointmentViewInfoCustomizing += Renklendir;
        _takvim.InitAppointmentDisplayText += (_, e) =>
        {
            if (!_kayitlar.TryGetValue(e.Appointment, out var r)) return;
            e.Text = r.Musteri.AdSoyad;
            e.Description = r.KalanTutar > 0 ? $"{Metin.Para(r.KalanTutar)} ödenecek" : "Ödendi";
        };
        // Izgara çizgileri yerine hücreler arasındaki beyaz boşluk kullanılır.
        _takvim.CustomDrawView += (_, e) =>
        {
            e.DrawDefault();
            CizgileriSil(e);
            e.Handled = true;
        };
        _takvim.CustomDrawResourceHeader += BaslikCiz;
        _takvim.CustomDrawTimeCell += HucreCiz;
        _takvim.CustomDrawAppointmentBackground += KayitZeminiCiz;
        _takvim.SelectionChanged += (_, _) => SecimiBildir();
        _takvim.MouseUp += (_, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            var yer = _takvim.ActiveView.ViewInfo.CalcHitInfo(e.Location, false).HitTest;
            if (yer == SchedulerHitTest.Cell) SecimiBildir(); // Zaten seçili saate tıklanınca SelectionChanged oluşmaz
            else if (_takvim.SelectedAppointments.Count > 0 && _kayitlar.TryGetValue(_takvim.SelectedAppointments[0], out var r))
            {
                _secimGorunur = false;
                _takvim.Invalidate();
                RezervasyonSecildi?.Invoke(r);
            }
        };
        Controls.Add(_takvim);
    }

    public void Goster(DateTime tarih, List<Saha> sahalar, IEnumerable<Rezervasyon> rezervasyonlar)
    {
        _yukleniyor = true;
        _secimGorunur = false;
        _takvim.BeginUpdate();
        try
        {
            _sahalar = sahalar;
            _depo.Appointments.Clear();
            _depo.Resources.Clear();
            _kayitlar.Clear();
            foreach (var saha in sahalar)
            {
                var kaynak = _depo.CreateResource(saha.Id, saha.Ad);
                kaynak.SetColor(Tema.SurfaceCard);
                _depo.Resources.Add(kaynak);
            }

            foreach (var r in rezervasyonlar.Where(x => x.Durum != RezervasyonDurumu.Iptal))
            {
                var kayit = _depo.CreateAppointment(AppointmentType.Normal, r.BaslangicDateTime, r.BitisDateTime,
                    r.Musteri.AdSoyad);
                kayit.ResourceId = r.SahaId;
                _depo.Appointments.Add(kayit);
                _kayitlar[kayit] = r;
            }

            if (sahalar.Count > 0)
                _takvim.DayView.VisibleTime = new TimeOfDayInterval(
                    sahalar.Min(x => x.AcilisSaati), sahalar.Max(x => x.KapanisSaati));

            _takvim.LimitInterval = new TimeInterval(tarih.Date, tarih.Date.AddDays(1));
            _takvim.Start = tarih.Date;
        }
        finally
        {
            _takvim.EndUpdate();
            _yukleniyor = false;
        }
    }

    /// <summary>Formda yazılan saat aralığını takvimde işaretler; olay tetiklemez.</summary>
    public void Sec(int sahaId, DateTime tarih, TimeSpan bas, TimeSpan bit)
    {
        if (_yukleniyor || bit <= bas) return;
        var kaynak = _depo.Resources.Items.FirstOrDefault(x => x.Id is int id && id == sahaId);
        if (kaynak is null) return;
        _yukleniyor = _secimGorunur = true;
        _takvim.ActiveView.SetSelection(new TimeInterval(tarih.Date + bas, bit - bas), kaynak);
        _yukleniyor = false;
    }

    private void SecimiBildir()
    {
        if (_yukleniyor || _takvim.SelectedAppointments.Count > 0) return;
        if (_takvim.SelectedResource?.Id is not int sahaId) return;
        var saha = _sahalar.FirstOrDefault(x => x.Id == sahaId);
        if (saha is null) return;
        _secimGorunur = true;

        var aralik = _takvim.SelectedInterval;
        var gun = _takvim.Start.Date;
        AralikSecildi?.Invoke(saha, aralik.Start - gun, aralik.End - gun);
    }

    /// <summary>Saha başlıklarını varsayılan pastel renkler yerine tema renginde çizer.</summary>
    private static void BaslikCiz(object sender, CustomDrawObjectEventArgs e)
    {
        if (e.ObjectInfo is not SchedulerHeader baslik) return;
        e.Cache.FillRectangle(Tema.SurfaceCard, e.Bounds);
        using var bicim = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        e.Cache.DrawString(baslik.Caption, Tema.FontKalin(11f), e.Cache.GetSolidBrush(Tema.OnCard),
            e.Bounds, bicim);
        e.Handled = true;
    }

    private void CizgileriSil(CustomDrawObjectEventArgs e)
    {
        if (_takvim.DayView.ViewInfo is not DayViewInfo gorunum || gorunum.Columns.Count == 0) return;
        foreach (DayViewColumn sutun in gorunum.Columns)
        {
            var r = sutun.Bounds;
            foreach (var kenar in new[] { new Rectangle(r.X - 1, r.Y - 1, 2, r.Height + 1), new Rectangle(r.Right - 1, r.Y - 1, 2, r.Height + 1), new Rectangle(r.X, r.Y - 1, r.Width, 2) })
                e.Cache.FillRectangle(Tema.SurfaceCard, kenar);
        }
        var ilk = gorunum.Columns[0];
        foreach (SchedulerViewCellBase hucre in ilk.Cells)
            e.Cache.FillRectangle(Tema.SurfaceCard, new Rectangle(e.Bounds.X, hucre.Bounds.Y - 2, ilk.Bounds.X - e.Bounds.X, 3));
    }

    /// <summary>Boş, geçmiş ve seçili saatleri tema renkleriyle çizer.</summary>
    private void HucreCiz(object sender, CustomDrawObjectEventArgs e)
    {
        if (e.ObjectInfo is not SelectableIntervalViewInfo hucre) return;
        var secili = hucre.Selected && _secimGorunur && !_kayitlar.Values.Any(r =>
            hucre.Resource.Id is int saha && r.SahaId == saha && r.BaslangicDateTime < hucre.Interval.End && r.BitisDateTime > hucre.Interval.Start);
        e.Cache.FillRectangle(hucre.Interval.End <= DateTime.Now ? Color.FromArgb(0xFA, 0xFB, 0xFB) : Tema.SurfaceCardSubtle, e.Bounds);
        e.Cache.FillRectangle(Tema.SurfaceCard, new Rectangle(e.Bounds.X, e.Bounds.Bottom - 2.Px(), e.Bounds.Width, 2.Px()));
        if (secili)
        {
            // Seçim birkaç saat sürebilir: yalnızca ilk ve son hücrenin dış köşeleri yuvarlanır.
            var (ilk, son) = (hucre.Interval.Start == _takvim.SelectedInterval.Start, hucre.Interval.End == _takvim.SelectedInterval.End);
            var tasma = 30.Px();
            Blok(e, Tema.Primary, new Rectangle(1, ilk ? 1 : -tasma, e.Bounds.Width - 3, e.Bounds.Height + (ilk ? -1 : tasma) + (son ? -3 : tasma)), true);
        }
        if (secili && hucre.Interval.Start == _takvim.SelectedInterval.Start) // Yazı aralığın ilk saatinde bir kez
        {
            using var bicim = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            e.Cache.DrawString(Metin.SaatAraligi(_takvim.SelectedInterval.Start.TimeOfDay, _takvim.SelectedInterval.End - _takvim.SelectedInterval.Start.Date), Tema.FontKalin(10.5f), Brushes.White, e.Bounds, bicim);
        }
        e.Handled = true;
    }

    /// <summary>Kaydı yumuşak köşeli ve durum renginde çizer; yazıyı takvim kendisi yazar.</summary>
    private void KayitZeminiCiz(object sender, CustomDrawObjectEventArgs e)
    {
        if (e.ObjectInfo is not AppointmentViewInfo bilgi || !_kayitlar.TryGetValue(bilgi.Appointment, out var r) || e.Bounds.Width < 20) return;
        var (zemin, _) = Rozet.BlokRengi(Metin.DurumRengi(Metin.Durum(r)));
        Blok(e, zemin, new Rectangle(1, 1, e.Bounds.Width - 3, e.Bounds.Height - 4));
        e.Handled = true;
    }

    /// <summary>Hücrenin içine yuvarlak köşeli blok çizer; hücreden taşan kısım görünmez.</summary>
    private static void Blok(CustomDrawObjectEventArgs e, Color renk, Rectangle blok, bool saydam = false)
    {
        using var resim = new Bitmap(e.Bounds.Width, e.Bounds.Height);
        using (var g = Graphics.FromImage(resim))
        {
            g.Clear(saydam ? Color.Transparent : Tema.SurfaceCard);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var yol = Simge.Yuvarlak(blok, 11.Px());
            using var firca = new SolidBrush(renk);
            g.FillPath(firca, yol);
        }
        e.Cache.DrawImage(resim, e.Bounds.Location);
    }

    private void Renklendir(object sender, AppointmentViewInfoCustomizingEventArgs e)
    {
        if (!_kayitlar.TryGetValue(e.ViewInfo.Appointment, out var r)) return;
        var (zemin, yazi) = Rozet.BlokRengi(Metin.DurumRengi(Metin.Durum(r)));
        e.ViewInfo.Appearance.BackColor = zemin;
        e.ViewInfo.Appearance.ForeColor = yazi;
        e.ViewInfo.Appearance.Font = Tema.FontKalin(9.5f);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _depo.Dispose();
        base.Dispose(disposing);
    }
}
