namespace HaliSaha.Data.Entities;

/// <summary>Bir halı sahaya ait olan kayıt. Başka halı sahanın kaydına erişim DbContext'te engellenir.</summary>
public interface IIsletmeKaydi
{
    int IsletmeId { get; set; }
}
