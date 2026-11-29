namespace CarGallery.Modules.VehicleCatalog.Domain;

internal enum FieldFormState
{
    Closed = 0,
    Optional = 1,
    Required = 2,
}

internal enum FieldPublicVisibility
{
    Hidden = 0,
    Visible = 1,
}

/// <summary>
/// Alan başına İKİ eksen: form durumu ve public görünürlük (docs/architecture.md § 4).
/// İkinci eksen gereklidir — galeri bir bilgiyi kayıt altına alıp vitrinde göstermek
/// istemeyebilir; tek eksenli toggle galeriye alanı tamamen kapattırır ve veri kaybı doğurur.
/// </summary>
internal sealed class VehicleFieldSetting
{
    internal required string FieldKey { get; init; }

    internal required FieldFormState FormState { get; set; }

    internal required FieldPublicVisibility PublicVisibility { get; set; }

    /// <summary>Çekirdek alanlar kapatılamaz (F4, Yasak Listesi 42).</summary>
    internal required bool IsCore { get; init; }

    /// <summary>
    /// `0030` **D7** — satır başına sürüm; iyimser eşzamanlılık belirteci (Dealership/Content
    /// deseni). Gerçek değişiklik 1 artırır; değişiklik yoksa artmaz.
    /// </summary>
    internal int Version { get; set; } = 1;

    internal bool IsOpen => FormState is not FieldFormState.Closed;

    internal bool IsPublic => PublicVisibility is FieldPublicVisibility.Visible;

    /// <summary>
    /// Bir alan filtrede görünür ⇔ açık VE public VE doğası gereği filtrelenebilir.
    /// Filtre üçüncü eksen değildir, türetilir (docs/architecture.md § 4).
    ///
    /// <para>"Doğası gereği filtrelenebilir" bugün **yalnız çekirdek alanlar** demektir
    /// (`0015` R8 · D12: bu sürümde opsiyonel alan ekseni yoktur, X9). Kod bu üçüncü koşulu
    /// `0016a`'ya kadar uygulamıyordu; ilk public opsiyonel alan (parça haritası) herkese açık
    /// alan ayarları ucunda eksen olarak ilan edildi ve `0001` AC-11 kırmızı verdi.</para>
    /// </summary>
    internal bool IsFilterable => IsCore && IsOpen && IsPublic;
}

internal static class VehicleFieldKeys
{
    internal const string BodyType = "body_type";

    /// <summary>Tramer — hasar kayıt tutarı (docs/domain.md sözlüğü).</summary>
    internal const string DamageRecordAmount = "damage_record_amount";

    /// <summary>`0016a` R8 — parça haritası: TEK alan, tek form durumu, tek görünürlük ekseni.</summary>
    internal const string PaintChangeMap = "paint_change_map";
}
