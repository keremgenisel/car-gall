namespace CarGallery.Modules.VehicleCatalog.Contracts.Listings;

/// <summary>
/// `0032` **D6** — talep detayından aracın düzenleme ekranına giden bağlantı için DAR okuma: ilan kimliği → araç
/// kimliği. Yalnız `vehicle_catalog` şemasını okur (tek atlama, Yasak Listesi 13). Arşivli araç da döner; kimliği
/// değişmez.
/// </summary>
public interface IListingVehicleQueries
{
    /// <summary>İlan bulunamazsa <c>null</c>.</summary>
    Task<Guid?> FindVehicleIdAsync(Guid listingId, CancellationToken cancellationToken);
}
