using CarGallery.BuildingBlocks;
using CarGallery.Modules.VehicleCatalog.Application.Showcase;
using CarGallery.Modules.VehicleCatalog.Contracts.Detail;
using CarGallery.Modules.VehicleCatalog.Contracts.Showcase;
using CarGallery.Modules.VehicleCatalog.Domain;
using CarGallery.Modules.VehicleCatalog.Infrastructure;
using CarGallery.Modules.VehicleCatalog.Infrastructure.ReadModel;
using Microsoft.EntityFrameworkCore;

namespace CarGallery.Modules.VehicleCatalog.Application.Detail;

internal sealed class ShowcaseListingDetailQueries(
    VehicleCatalogDbContext context,
    IVehicleModelNameResolver modelNameResolver,
    IReferenceLabelResolver labelResolver,
    ShowcaseLocaleOptions localeOptions) : IShowcaseListingDetailQueries
{
    public async Task<ShowcaseListingDetailDto?> FindAsync(
        string slug,
        string locale,
        CancellationToken cancellationToken)
    {
        // E7 — TEK SORGU. Vitrin okuma modeli zaten yalnız görünür ilanları taşıyor
        // (0001'de böyle kuruldu): gizli ilanın satırı yok. Böylece "gizli" ile "hiç yok"
        // aynı kod yolundan geçer ve aralarında ölçülebilir bir süre farkı doğmaz (C13).
        // Önce bul–sonra görünür mü bak biçimindeki iki adımlı bir uygulama, var olan
        // gizli ilanı ölçülebilir biçimde yavaşlatır ve varlığını sızdırırdı.
        if (!ListingSlug.TryParse(slug, out ListingSlug parsed))
        {
            return null;
        }

        ShowcaseListing? row = await context.ShowcaseListings
            .AsNoTracking()
            .Include(listing => listing.UnfilteredOptionalValues)
            .SingleOrDefaultAsync(listing => listing.Slug == parsed.Value, cancellationToken);

        if (row is null)
        {
            return null;
        }

        Locale resolved = localeOptions.ResolveOrDefault(locale);

        // `0030` **D8.2** — alan görünürlüğünün kapısı: ayar tablosu her istekte BİR kez okunur ve
        // yalnız açık + görünür alanların değeri yanıta girer. Okuma modeli süzülmemiştir; kapı
        // burasıdır. Satırı olmayan anahtar kümede yoktur, yani gizli sayılır (AC-34).
        IReadOnlySet<string> gorunurAlanlar = await GorunurAlanlarAsync(cancellationToken);

        IReadOnlyDictionary<Guid, string> modelNames =
            await modelNameResolver.ResolveAsync([row.VehicleModelId], resolved, cancellationToken);

        // `0016b` D14/D25 — galeri okuma modelinin kendi tablosundan; `Media`'ya gidilmez.
        List<ShowcaseListingMedia> yuvalar = await context.ShowcaseListingMedia
            .AsNoTracking()
            .Where(item => item.ListingId == row.ListingId && item.Status == ShowcaseMediaStatus.Ready)
            .OrderBy(item => item.Position)
            .ToListAsync(cancellationToken);

        return new ShowcaseListingDetailDto(
            row.Slug,
            row.IsReserved,
            [.. yuvalar.Select(ToImage).OfType<ShowcaseImageDto>()],
            modelNames.TryGetValue(row.VehicleModelId, out string? name) ? name : string.Empty,
            row.ModelYear,
            row.MileageKilometers,
            ToPrice(row),
            ResolveLocalized(row.BranchNames, resolved),
            await BuildAttributesAsync(row, resolved, gorunurAlanlar, cancellationToken),
            PaintChangeMapOf(row, gorunurAlanlar));
    }

    /// <inheritdoc />
    public async Task<ShowcaseImageDto?> FindFirstImageAsync(string slug, CancellationToken cancellationToken)
    {
        if (!ListingSlug.TryParse(slug, out ListingSlug parsed))
        {
            return null;
        }

        // Galeriyle AYNI kural: yalnız hazır yuvalar, medya sırasıyla (D14); ilk görsel R7'nin
        // "ilk hazır görseli"dir. Görünmeyen ilanın satırı yoktur, yani yuvası da yoktur.
        List<ShowcaseListingMedia> yuvalar = await context.ShowcaseListingMedia
            .AsNoTracking()
            .Where(item => item.Status == ShowcaseMediaStatus.Ready)
            .Where(item => context.ShowcaseListings.Any(row => row.ListingId == item.ListingId && row.Slug == parsed.Value))
            .OrderBy(item => item.Position)
            .ToListAsync(cancellationToken);

        // `display`'i olmayan bozuk küme detayda da düşer; aynı eleme burada da.
        return yuvalar.Select(ToImage).OfType<ShowcaseImageDto>().FirstOrDefault();
    }

    /// <summary>
    /// `0030` D8.2 — o an AÇIK ve GÖRÜNÜR opsiyonel alanlar; tek sorgu. Detayın iki kanalı
    /// (`attributes` ve `paintChangeMap`) aynı kümeden geçer.
    /// </summary>
    private async Task<IReadOnlySet<string>> GorunurAlanlarAsync(CancellationToken cancellationToken) =>
        new HashSet<string>(
            await context.VehicleFieldSettings
                .AsNoTracking()
                .Where(setting => !setting.IsCore
                    && setting.FormState != FieldFormState.Closed
                    && setting.PublicVisibility == FieldPublicVisibility.Visible)
                .Select(setting => setting.FieldKey)
                .ToListAsync(cancellationToken),
            StringComparer.Ordinal);

    /// <summary>
    /// `0016b` C1 → `0030` D8.2 — harita yalnız alan ŞU AN açık ve görünür iken döner. Okuma
    /// modeli gizli haritayı da taşır; açma ve kapama bir sonraki istekte görünür, yeniden
    /// yansıtma gerekmez. Değersizse <c>null</c> ve anahtar yazılmaz (D9).
    /// </summary>
    private static IReadOnlyList<ShowcasePaintChangeDto>? PaintChangeMapOf(
        ShowcaseListing row,
        IReadOnlySet<string> gorunurAlanlar) =>
        row.UnfilteredPaintChangeMap is { Count: > 0 } harita && gorunurAlanlar.Contains(VehicleFieldKeys.PaintChangeMap)
            ? [.. harita.Select(item => new ShowcasePaintChangeDto(item.Part, item.State))]
            : null;

    /// <summary>
    /// Hazır yuvanın üç türevi (D18). `display` yoksa görsel gösterilemez ve düşer; diğer
    /// iki türevden biri eksikse yerine `display` geçer — küçük kaynakta `Media` üç türevi de
    /// üretir, bu yalnız bozuk bir kümeye karşı korumadır.
    /// </summary>
    private static ShowcaseImageDto? ToImage(ShowcaseListingMedia yuva)
    {
        ShowcaseImageVariantDto? Turev(string ad) => yuva.Variants
            .Where(item => item.Variant == ad)
            .Select(item => new ShowcaseImageVariantDto(item.Url, item.Width, item.Height))
            .FirstOrDefault();

        ShowcaseImageVariantDto? display = Turev("display");

        return display is null
            ? null
            : new ShowcaseImageDto(Turev("thumbnail") ?? display, display, Turev("large") ?? display);
    }

    private async Task<IReadOnlyList<ShowcaseAttributeDto>> BuildAttributesAsync(
        ShowcaseListing row,
        Locale locale,
        IReadOnlySet<string> gorunurAlanlar,
        CancellationToken cancellationToken)
    {
        (string Kind, string Slug)[] terms =
        [
            ("BodyType", row.BodyTypeSlug),
            ("FuelType", row.FuelTypeSlug),
            ("TransmissionType", row.TransmissionTypeSlug),
            ("DrivetrainType", row.DrivetrainTypeSlug),
            ("TrimLevel", row.TrimLevelSlug),
        ];

        IReadOnlyDictionary<(string, string), string> labels =
            await labelResolver.ResolveAsync(terms, locale, cancellationToken);

        List<ShowcaseAttributeDto> attributes = [];

        foreach ((string kind, string slug) in terms)
        {
            if (labels.TryGetValue((kind, slug), out string? label))
            {
                attributes.Add(new ShowcaseAttributeDto(ToKey(kind), label, label));
            }
        }

        // Renk taksonomi değil, serbest metin: değeri veriden. `Label` her satırda DEĞERİN
        // etiketidir, alanın adı değil — alanın adı vitrinin çeviri kataloğundadır
        // (`ListingDetailPage.attributeName`). Bu ikisini karıştırmak 0002'nin kaçan hatasıydı.
        string color = ResolveLocalized(row.ColorNames, locale);
        if (color.Length > 0)
        {
            attributes.Add(new ShowcaseAttributeDto("color", color, color));
        }

        // `0030` D8.2 — okuma modeli süzülmemiş; yalnız o an açık + görünür alanlar yanıta girer.
        foreach (ShowcaseListingOptionalValue value in row.UnfilteredOptionalValues
            .Where(item => gorunurAlanlar.Contains(item.FieldKey))
            .OrderBy(item => item.FieldKey))
        {
            string text = ResolveLocalized(value.Values, locale);
            if (text.Length > 0)
            {
                attributes.Add(new ShowcaseAttributeDto(value.FieldKey, text, text));
            }
        }

        return attributes;
    }

    private static string ToKey(string kind) => kind switch
    {
        "BodyType" => "body_type",
        "FuelType" => "fuel_type",
        "TransmissionType" => "transmission_type",
        "DrivetrainType" => "drivetrain_type",
        "TrimLevel" => "trim_level",
        _ => kind,
    };

    private static ShowcasePriceDto ToPrice(ShowcaseListing row) => row.PriceOnRequest
        ? ShowcasePriceDto.OnRequestPrice()
        : new ShowcasePriceDto(false, row.PriceAmount, row.PriceCurrencyCode, row.PriceMinorUnitExponent);

    private string ResolveLocalized(Dictionary<string, string> values, Locale locale)
    {
        if (values.TryGetValue(locale.Code, out string? value))
        {
            return value;
        }

        return values.TryGetValue(localeOptions.Default.Code, out string? fallback) ? fallback : string.Empty;
    }
}
