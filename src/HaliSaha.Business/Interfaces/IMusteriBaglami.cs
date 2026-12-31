namespace HaliSaha.Business.Interfaces;

/// <summary>Oturumu açan müşteriyi bildirir.</summary>
public interface IMusteriBaglami
{
    /// <summary>Süper admin ve halı saha sahibinde null.</summary>
    int? MusteriId { get; }
}
