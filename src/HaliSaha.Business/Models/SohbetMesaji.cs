namespace HaliSaha.Business.Models;

/// <param name="Hata">Cevap yerine gösterilen uyarı; yapay zekâya geri gönderilmez.</param>
public sealed record SohbetMesaji(bool Kullanicidan, string Metin, bool Hata = false);
