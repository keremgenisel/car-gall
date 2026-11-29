using CarGallery.Modules.VehicleCatalog.Infrastructure.Configurations;
namespace CarGallery.Modules.VehicleCatalog.Infrastructure.ReadModel;

/// <summary>
/// Vitrin okuma modeli (denormalize). YALNIZCA vitrinde görünen ilanları taşır: Yayında ve
/// Rezerve. Diğer durumlar satır olarak hiç bulunmaz — böylece AC-3'ün süzgeci sorgunun
/// where'inde değil, modelin kendisinde yaşar ve unutulamaz.
///
/// Şube adı burada denormalize durur; kaynağı YALNIZCA Dealership olaylarıdır ve bu kopya
/// düzenlenmez (C9, Yasak Listesi 33).
/// </summary>
internal sealed class ShowcaseListing
{
    /*
      0012b D12 — satır artık YAZILMAKLA kalmıyor, GÜNCELLENİYOR. Bu spec'e kadar okuma
      modeline yazan tek yol geliştirme seed'iydi ve her satır bir kez kuruluyordu; araçla
      birlikte değişebilen alanlar bu yüzden `init` yazılmıştı.

      `init` kalan ikisi gerçekten değişmez: ilanın kimliği ve ADRESİ (D13 — ilk yayında
      üretilir ve bir daha değişmez). Aracın kimliği de öyle: satır ilanın satırıdır ve
      ilan bir araca aittir.
    */
    internal required Guid ListingId { get; init; }

    internal required Guid VehicleId { get; init; }

    /// <summary>R6: Rezerve ilan vitrinde kalır, rozetle.</summary>
    internal required bool IsReserved { get; set; }

    internal required int ShowcaseSortWeight { get; set; }

    internal required DateTimeOffset PublishedAt { get; set; }

    /// <summary>
    /// İlanın kalıcı adresi (0002 R2, E9). Okuma modelinde SAKLANIR, yeniden hesaplanmaz —
    /// kararlılık yeniden üretmemekle sağlanır.
    /// </summary>
    internal required string Slug { get; init; }

    internal required string BodyTypeSlug { get; set; }

    internal required string FuelTypeSlug { get; set; }

    internal required string TransmissionTypeSlug { get; set; }

    internal required string DrivetrainTypeSlug { get; set; }

    internal required string TrimLevelSlug { get; set; }

    /// <summary>Renk serbest metindir ve locale başına taşınır (architecture.md § 3).</summary>
    internal Dictionary<string, string> ColorNames { get; set; } = [];

    internal required Guid VehicleModelId { get; set; }

    internal required int ModelYear { get; set; }

    internal required int MileageKilometers { get; set; }

    /// <summary>Saklama decimal(19,4); "fiyat sorunuz" hâlinde null (P4, 0 DEĞİL).</summary>
    internal decimal? PriceAmount { get; set; }

    internal string? PriceCurrencyCode { get; set; }

    internal int? PriceMinorUnitExponent { get; set; }

    internal required bool PriceOnRequest { get; set; }

    internal required Guid BranchId { get; set; }

    /// <summary>Locale → şube adı. Şube adı çevrilebilir bir alandır (docs/architecture.md § 1).</summary>
    internal Dictionary<string, string> BranchNames { get; set; } = [];

    /// <summary>
    /// `0016a` **D26** — parça haritasının TİPLİ kanalı (`0010b` D28'in beklediği kanal).
    /// Araçta değer varsa dolu; aksi hâlde <c>null</c>.
    ///
    /// <para>`0030` **D8** — <b>SÜZÜLMEMİŞ</b>: alan gizli ya da kapalıyken de değer buradadır.
    /// Görünürlük detay sorgusunda, her istekte uygulanır (`docs/architecture.md` § 4 kural 3).
    /// Ad bilerek benzersiz: yalnız D8.4'ün izinli yerleri okuyabilir (AC-35 kapısı).</para>
    /// </summary>
    internal List<PaintChangeRow>? UnfilteredPaintChangeMap { get; set; }

    /// <summary>
    /// Kapak, sıralı medya listesinin İLK elemanıdır (docs/domain.md, Kapak Görseli).
    /// Hangi varlığın kapak olduğu burada tutulur; aksi hâlde MediaAssetReady olayları
    /// sıra dışı geldiğinde en son hazır olan görsel kapak olur ve domain kuralı bozulur.
    /// Teslimat sıra garantisi vermez (docs/architecture.md § 2.C).
    /// </summary>
    internal Guid? CoverAssetId { get; set; }

    internal string? CoverMediaUrl { get; set; }

    /// <summary>
    /// Vitrine taşınabilir (`LocalizedText`) opsiyonel değerlerin <b>HEPSİ</b> (`0030` **D8**;
    /// `0010b` C4'ten ayrılış). Gizli ya da kapalı alanın değeri de buradadır; ne gösterileceği
    /// detay sorgusunda ayardan belirlenir — gizleme yine Catalog'un sorgu tarafında, frontend'de
    /// değil (Yasak Listesi 41). Taşınamaz tipler (tramer dahil) buraya inmez (D28).
    /// </summary>
    internal List<ShowcaseListingOptionalValue> UnfilteredOptionalValues { get; set; } = [];
}
