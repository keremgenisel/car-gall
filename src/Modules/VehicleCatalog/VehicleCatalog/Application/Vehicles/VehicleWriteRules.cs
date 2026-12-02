using CarGallery.BuildingBlocks.Text;
using CarGallery.BuildingBlocks;
using CarGallery.Modules.Dealership.Contracts.Events;
using CarGallery.Modules.VehicleCatalog.Application.Showcase;
using CarGallery.Modules.VehicleCatalog.Domain;
using CarGallery.Modules.VehicleReference.Contracts;

namespace CarGallery.Modules.VehicleCatalog.Application.Vehicles;

/// <summary>
/// Kayıt ve düzenlemenin ORTAK kuralları.
///
/// <para><b>Neden tek yerde.</b> `0010b`'nin bilinen tuzaklarından biri: "düzenlemede
/// çekirdek alanı gevşetmek — aynı invariant iki yerde iki farklı şey olur". İki komut aynı
/// kuralları iki kez yazsaydı, birinin düzeltilmesi diğerini bayatlatırdı ve fark sessiz
/// olurdu: iki yol da yeşil test verir, ikisi farklı şeyi kabul ederdi.</para>
///
/// <para><b>Doğrulama sırası bilinçli:</b> önce BİÇİM (ucuz, ağ yok), sonra VARLIK
/// (referans ve şube sorguları). Tersi olsaydı biçimsiz bir istek için altı referans
/// sorgusu atılırdı.</para>
/// </summary>
internal sealed class VehicleWriteRules(
    IBranchQueries branches,
    IBodyTypeQueries bodyTypes,
    IVehicleModelQueries models,
    IReferenceTermQueries terms,
    CatalogCurrencyOptions currency,
    ShowcaseLocaleOptions locales)
{
    /// <summary>R11 — renk serbest metindir ve üst sınırı vardır.</summary>
    internal const int MaximumColorLength = 60;

    internal CatalogCurrency Currency => new(currency.Code, currency.MinorUnitExponent);

    internal IReadOnlyList<Locale> EnabledLocales => locales.Enabled;

    /// <summary>
    /// Renk: etkin locale, dil başına metin kuralı ve uzunluk, sonra "en az bir dilde dolu" (R2, AC-6).
    /// Etkin olmayan locale SESSİZCE elenmez — personelin girdiği değeri hiçbir uyarı
    /// vermeden atmak bu depoda tekrar eden ders.
    ///
    /// <para>`0037` **D4** (R4) — ilan metniyle TEK doğrulayıcı (<see cref="ValidateLocalizedText"/>): önce bütün
    /// anahtarların dili, sonra gövde sırasıyla girdi başına kural → uzunluk. Ham anahtar <c>locale</c>'e ulaşamaz
    /// (K10): parametreye yalnız etkin dil yazılır. Uzunluk hatası bugünkü gibi <c>locale</c>'siz (X1).</para>
    /// </summary>
    internal Result ValidateColor(IReadOnlyDictionary<string, string> color)
    {
        Result<List<KeyValuePair<Locale, string>>> metin =
            ValidateLocalizedText(color, VehicleFieldNames.Color, TextKind.SingleLine, MaximumColorLength, uzunlukDilli: false);

        if (metin.IsFailure)
        {
            return Result.Failure(metin.Error);
        }

        return metin.Value.Count > 0
            ? Result.Success()
            : Failure(VehicleErrors.CoreFieldMissing, VehicleFieldNames.Color);
    }

    /// <summary>Anahtarların hepsi bu noktada etkin; elenen tek şey BOŞ değer (D4: görünmez de boş).</summary>
    internal static LocalizedText BuildColor(IReadOnlyDictionary<string, string> color) =>
        LocalizedText.From(
            color
                .Select(pair => (pair.Key, Check: TextRule.Check(pair.Value, TextKind.SingleLine)))
                .Where(pair => !pair.Check.IsEmpty)
                .Select(pair => new KeyValuePair<Locale, string>(
                    Locale.Create(pair.Key).Value,
                    pair.Check.Trimmed)));

    /// <summary>
    /// Çekirdek slug'ların BİÇİM denetimi; varlık denetimi ayrı (C6).
    ///
    /// <para><b>Dört slug tek tek denetleniyor ve bu bilinçli.</b>
    /// `VehicleSpecification.Create` dördünü bir döngüde geziyor ve tek bir `InvalidSlug`
    /// dönüyor — hangisinin düştüğünü söylemiyor. Önceki hâli o hatayı koşulsuz
    /// `fuelType`'a eşliyordu: vitesi boş bırakan personele YAKIT alanı kırmızı
    /// gösteriliyordu. Yanlış alan işaretlemesi personeli yanlış düzeltmeye yöneltir
    /// (`0010a` AC-42).</para>
    ///
    /// <para>Buradaki denetim `Domain`'in yerine GEÇMEZ: `Create` yine çağrılıyor ve
    /// kuralın sahibi o. Bu geçiş yalnız alanı adlandırmak için; ikisi bir gün ayrışırsa
    /// `Create` yine reddeder, sadece alan adı genel kalır.</para>
    /// </summary>
    internal static Result<VehicleSpecification> BuildSpecification(
        string bodyType,
        string fuelType,
        string transmissionType,
        string drivetrainType,
        string trimLevel)
    {
        Result<BodyTypeSlug> slug = BodyTypeSlug.Create(bodyType);

        if (slug.IsFailure)
        {
            return Result.Failure<VehicleSpecification>(
                Error.With(VehicleErrors.CoreFieldMissing, "field", VehicleFieldNames.BodyType));
        }

        (string Slug, string Field)[] slugs =
        [
            (fuelType, VehicleFieldNames.FuelType),
            (transmissionType, VehicleFieldNames.TransmissionType),
            (drivetrainType, VehicleFieldNames.DrivetrainType),
            (trimLevel, VehicleFieldNames.TrimLevel),
        ];

        foreach ((string deger, string alan) in slugs)
        {
            if (!BodyTypeSlug.TryParse(deger, out _))
            {
                return Result.Failure<VehicleSpecification>(
                    Error.With(VehicleErrors.CoreFieldMissing, "field", alan));
            }
        }

        Result<VehicleSpecification> specification = VehicleSpecification.Create(
            slug.Value,
            fuelType,
            transmissionType,
            drivetrainType,
            trimLevel);

        return specification.IsFailure
            ? Result.Failure<VehicleSpecification>(
                Error.With(VehicleErrors.CoreFieldMissing, "field", VehicleFieldNames.FuelType))
            : specification;
    }

    /// <summary>
    /// P4 — "fiyat sorunuz" AYRI bir durumdur, `0` değildir. İkisi birlikte verilirse
    /// istek reddedilir: hangisinin kazandığını sessizce seçmek, veri bozulmasının en
    /// sessiz biçimi olurdu.
    /// </summary>
    internal Result<ListingPrice> BuildPrice(decimal? amount, bool onRequest)
    {
        if (onRequest)
        {
            return amount is null
                ? Result.Success(ListingPrice.OnRequest())
                : Result.Failure<ListingPrice>(Error.With(VehicleErrors.InvalidPrice, "field", VehicleFieldNames.Price));
        }

        if (amount is null)
        {
            return Result.Failure<ListingPrice>(
                Error.With(VehicleErrors.CoreFieldMissing, "field", VehicleFieldNames.Price));
        }

        Result<Money> money = currency.Money(amount.Value);

        return money.IsSuccess
            ? Result.Success(ListingPrice.Of(money.Value))
            : Result.Failure<ListingPrice>(Error.With(VehicleErrors.InvalidPrice, "field", VehicleFieldNames.Price));
    }

    /// <summary>
    /// AC-5 — altı küme. Terimler TEK sorguda, model ve kasa tipi ayrı: üçü farklı
    /// tablolarda ve tek bir sorguya sığmıyor. Terim sorgusu eksik olanları döndüğü için
    /// hangi alanın düştüğü doğrudan okunuyor.
    ///
    /// <para>`0021` **D23** — pasif model (ya da pasif markanın modeli) YENİ seçim olarak
    /// reddedilir (AC-27). <paramref name="currentModelId"/> aracın KAYITLI modelidir: istek onu
    /// değiştirmiyorsa kural uygulanmaz ve araç pasif modeliyle kaydedilebilir (AC-26) —
    /// kapatılmış şubenin `0020` D14 deseni.</para>
    /// </summary>
    internal async Task<Result> ValidateReferencesAsync(
        Guid vehicleModelId,
        string bodyType,
        string fuelType,
        string transmissionType,
        string drivetrainType,
        string trimLevel,
        CancellationToken cancellationToken,
        Guid? currentModelId = null)
    {
        bool? selectable = await models.FindSelectableAsync(vehicleModelId, cancellationToken);

        if (selectable is null)
        {
            return Failure(VehicleErrors.ReferenceNotFound, VehicleFieldNames.VehicleModelId);
        }

        if (selectable is false && currentModelId != vehicleModelId)
        {
            return Failure(VehicleErrors.ModelInactive, VehicleFieldNames.VehicleModelId);
        }

        if (!await bodyTypes.ExistsAsync(bodyType, cancellationToken))
        {
            return Failure(VehicleErrors.ReferenceNotFound, VehicleFieldNames.BodyType);
        }

        (string Kind, string Slug)[] istenen =
        [
            (ReferenceTermKinds.FuelType, fuelType),
            (ReferenceTermKinds.TransmissionType, transmissionType),
            (ReferenceTermKinds.DrivetrainType, drivetrainType),
            (ReferenceTermKinds.TrimLevel, trimLevel),
        ];

        IReadOnlyList<(string Kind, string Slug)> eksikler =
            await terms.FindMissingAsync(istenen, cancellationToken);

        return eksikler.Count == 0
            ? Result.Success()
            : Failure(VehicleErrors.ReferenceNotFound, FieldNameOf(eksikler[0].Kind));
    }

    /// <summary>
    /// C6 — şube kimliğinin geçerliliği `Dealership.Contracts` üzerinden, TEK ATLAMA ve
    /// salt okuma. Şube adı burada saklanmıyor (Yasak Listesi 33).
    ///
    /// <para>`0020` **D14** — kapatılmış şube reddedilir (AC-55, AC-56). <paramref name="currentBranchId"/>
    /// aracın KAYITLI şubesidir: istek onu değiştirmiyorsa kural uygulanmaz (AC-57). O araç A8
    /// ile zaten "şube ataması bekliyor"dadır ve yöneticinin onu başka alanlarıyla birlikte
    /// kaydedebilmesi gerekir.</para>
    /// </summary>
    internal async Task<Result> ValidateBranchAsync(
        Guid branchId,
        Guid? currentBranchId,
        CancellationToken cancellationToken)
    {
        if (branchId == Guid.Empty)
        {
            return Failure(VehicleErrors.BranchRequired, VehicleFieldNames.BranchId);
        }

        BranchSummaryDto? branch = await branches.FindAsync(branchId, locales.Default.Code, cancellationToken);

        if (branch is null)
        {
            return Failure(VehicleErrors.BranchNotFound, VehicleFieldNames.BranchId);
        }

        bool degisiyor = currentBranchId != branchId;

        return degisiyor && string.Equals(branch.Status, BranchStatusCodes.Closed, StringComparison.Ordinal)
            ? Failure(VehicleErrors.BranchClosed, VehicleFieldNames.BranchId)
            : Result.Success();
    }

    /// <summary>
    /// İlan metni: etkin locale ve locale BAŞINA uzunluk (R10, R11, AC-20).
    ///
    /// <para>`0029` **D5** · **D10** — metin kuralı (sınıf <paramref name="kind"/>) ve, verildiyse, uzunluk
    /// burada DİL BAŞINA denetlenir; hata `field`'ı değiştirmez ve `locale` parametresini taşır (önceden
    /// var olan kusur: form tr'deki hatayı üç dilin alanında birden gösteriyordu). `Listing`'in kendi
    /// sınırı yerinde kalır (ikinci savunma).</para>
    /// </summary>
    internal Result<LocalizedText> BuildListingText(
        IReadOnlyDictionary<string, string> values,
        string field,
        TextKind kind = TextKind.SingleLine,
        int? maximumLength = null)
    {
        Result<List<KeyValuePair<Locale, string>>> metin = ValidateLocalizedText(values, field, kind, maximumLength, uzunlukDilli: true);

        return metin.IsFailure
            ? Result.Failure<LocalizedText>(metin.Error)
            : Result.Success(LocalizedText.From(metin.Value));
    }

    /// <summary>
    /// `0037` **D4** — yerelleştirilmiş metnin TEK doğrulayıcısı (renk ve ilan metni; düzenleme ve kayıt ortak):
    /// <list type="number">
    /// <item>önce BÜTÜN anahtarlar: dil etkin değil → <c>vehicle.locale_not_enabled</c>, <c>field</c>, <c>locale</c> yok;</item>
    /// <item>sonra girdi başına, gövde sırasıyla: metin kuralı → <c>field</c> + <c>locale</c>;</item>
    /// <item>uzunluk → <paramref name="uzunlukDilli"/> ise <c>locale</c>'li (ilan metni), değilse yalnız <c>field</c> (renk, X1).</item>
    /// </list>
    /// Boş olmayan değerler kırpılmış olarak döner.
    /// </summary>
    private Result<List<KeyValuePair<Locale, string>>> ValidateLocalizedText(
        IReadOnlyDictionary<string, string> values,
        string field,
        TextKind kind,
        int? maximumLength,
        bool uzunlukDilli)
    {
        if (values.Keys.Any(code => !locales.IsEnabled(code)))
        {
            return Result.Failure<List<KeyValuePair<Locale, string>>>(Error.With(VehicleErrors.LocaleNotEnabled, "field", field));
        }

        List<KeyValuePair<Locale, string>> kept = [];

        foreach ((string code, string value) in values)
        {
            TextCheck check = TextRule.Check(value, kind);

            if (!check.IsValid)
            {
                return Result.Failure<List<KeyValuePair<Locale, string>>>(LocalizedError(check.Error!, field, code));
            }

            if (maximumLength is int limit && check.Trimmed.Length > limit)
            {
                return Result.Failure<List<KeyValuePair<Locale, string>>>(uzunlukDilli
                    ? LocalizedError(VehicleErrors.TextTooLong, field, code)
                    : Error.With(VehicleErrors.TextTooLong, "field", field));
            }

            if (!check.IsEmpty)
            {
                kept.Add(new KeyValuePair<Locale, string>(Locale.Create(code).Value, check.Trimmed));
            }
        }

        return Result.Success(kept);
    }

    /// <summary>`0029` D10 — dil başına alanın hatası: <c>field</c> bugünkü gibi, ek olarak <c>locale</c>.</summary>
    internal static Error LocalizedError(string code, string field, string locale) =>
        new(code, new Dictionary<string, string>(StringComparer.Ordinal) { ["field"] = field, ["locale"] = locale });

    /// <summary>
    /// `0035` **D2** — <see cref="Vehicle.ValidateCoreValues"/>'in hatasının alanı. Agregatın hatası alan adı
    /// taşımaz (`Domain` panelin alan adlarını bilmez); eşleme düzenleme ve kayıt komutlarının TEK ortak yeridir.
    /// </summary>
    internal static Error CoreFailure(Error error) =>
        Error.With(error.Code, "field", error.Code == Vehicle.NegativeMileage ? VehicleFieldNames.Mileage : VehicleFieldNames.ModelYear);

    /// <summary>
    /// `0035` **D1-b,c** — boş şube ve boş model kimliği BELLEK İÇİ, araç ve referanslar okunmadan önce (önce şube,
    /// sonra model; R9). Kodlar bugünküyle aynı. <see cref="ValidateBranchAsync"/> kendi boş şube denetimini savunma
    /// olarak tutar; boş model kimliği bugün de sonra da yalnız burada erken yakalanır, geç yolda veritabanına
    /// sorulur (<see cref="ValidateReferencesAsync"/>, değişmedi).
    /// </summary>
    internal static Result ValidateIds(Guid branchId, Guid vehicleModelId)
    {
        if (branchId == Guid.Empty)
        {
            return Failure(VehicleErrors.BranchRequired, VehicleFieldNames.BranchId);
        }

        return vehicleModelId == Guid.Empty
            ? Failure(VehicleErrors.ReferenceNotFound, VehicleFieldNames.VehicleModelId)
            : Result.Success();
    }

    internal static Result Failure(string code, string field) =>
        Result.Failure(Error.With(code, "field", field));

    private static string FieldNameOf(string kind) => kind switch
    {
        ReferenceTermKinds.FuelType => VehicleFieldNames.FuelType,
        ReferenceTermKinds.TransmissionType => VehicleFieldNames.TransmissionType,
        ReferenceTermKinds.DrivetrainType => VehicleFieldNames.DrivetrainType,
        _ => VehicleFieldNames.TrimLevel,
    };
}
