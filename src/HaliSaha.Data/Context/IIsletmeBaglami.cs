namespace HaliSaha.Data.Context;

/// <summary>Oturumun hangi halı sahaya ait olduğunu bildirir.</summary>
public interface IIsletmeBaglami
{
    /// <summary>Halı saha sahibinde kendi işletmesi; süper admin ve müşteride null (bütün halı sahalar).</summary>
    int? IsletmeId { get; }
}
