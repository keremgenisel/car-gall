namespace CarGallery.Modules.VehicleCatalog.Contracts.Admin;

/// <summary>
/// `0030` **D4** — panelin "Araç alanları" ekranının satırı. Kodlar küçük harf ve harfe duyarlı
/// (`closed|optional|required`, `hidden|visible`); çevirisi uçta (Yasak Listesi 22).
/// `vehiclesWithValue` arşivdeki araçları da sayar: kapatma onların verisini de gizler.
/// </summary>
public sealed record FieldSettingAdminDto(
    string FieldKey,
    string Kind,
    string FormState,
    string PublicVisibility,
    bool CanBePublic,
    int VehiclesWithValue,
    int Version);

public sealed record FieldSettingsAdminDto(IReadOnlyList<FieldSettingAdminDto> Fields);
