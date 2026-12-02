using CarGallery.BuildingBlocks;
using CarGallery.BuildingBlocks.Text;

namespace CarGallery.Modules.Dealership.Domain;

/// <summary>
/// Kurulumun ait olduğu tek işletme (docs/domain.md). **Tekil agregat**: kurulumda tam
/// olarak bir galeri profili vardır (R1, AC-1).
///
/// Tekillik kimliğin sabitlenmesiyle sağlanıyor ve veritabanında bir kısıtla dayatılıyor —
/// "uygulama ikincisini yazmaz" demek yetmez, çünkü onu çiğneyeni hiçbir test yakalamaz.
/// `TenantId` benzeri bir alan YOKTUR: kurulum = galeri (C11).
/// </summary>
internal sealed class Gallery : Entity<Guid>
{
    internal const string NotFound = "gallery.not_found";
    internal const string CommercialNameRequired = "gallery.commercial_name_required";
    internal const string CommercialNameTooLong = "gallery.commercial_name_too_long";
    internal const string TaxNumberTooLong = "gallery.tax_number_too_long";
    internal const string TradeRegistryNumberTooLong = "gallery.trade_registry_number_too_long";
    internal const string DefaultLocaleDisplayNameRequired = "gallery.default_locale_display_name_required";
    internal const string DisplayNameTooLong = "gallery.display_name_too_long";

    /// <summary>`0026` D9 — logo atamasında varlık kimliği yok ya da boş.</summary>
    internal const string LogoMediaAssetRequired = "gallery.logo_media_asset_required";

    /// <summary>Tek satırın sabit kimliği; şema bu değeri bir CHECK kısıtıyla zorunlu kılar.</summary>
    internal static readonly Guid SingletonId = Guid.Parse("00000000-0000-7000-8000-00000000da01");

    private readonly List<SocialLink> socialLinks = [];

    private Gallery(string commercialName)
        : base(SingletonId) => CommercialName = commercialName;

    internal string CommercialName { get; private set; }

    /// <summary>D7 — yalnızca referans; görselin kendisi `Media` spec'ine aittir.</summary>
    internal Guid? LogoMediaAssetId { get; private set; }

    internal string? TaxNumber { get; private set; }

    internal string? TradeRegistryNumber { get; private set; }

    /// <summary>`0024` — kayıtlı sosyal hesaplar; okuma D1'in sırasını uygular (D3).</summary>
    internal IReadOnlyList<SocialLink> SocialLinks => socialLinks;

    /// <summary>
    /// `0020` R3 · D4 — ziyaretçiye gösterilen ad, dil başına. Ticari unvan yasal addır ve
    /// vitrinde gösterilmez; görünen ad çevrilebilir bir metindir. Varsayılan dildeki
    /// karşılığı zorunludur (<see cref="UpdateProfile"/>).
    /// </summary>
    internal LocalizedText DisplayNames { get; private set; } = LocalizedText.Empty;

    /// <summary>`0020` R16 · D17 — iyimser eşzamanlılık; her kaydetme bir artırır.</summary>
    internal int Version { get; private set; } = 1;

    internal static Result<Gallery> Create(string commercialName)
    {
        if (string.IsNullOrWhiteSpace(commercialName))
        {
            return Result.Failure<Gallery>(new Error(CommercialNameRequired));
        }

        return Result.Success(new Gallery(commercialName.Trim()));
    }

    /// <summary>
    /// `0020` R1–R3a — profilin dört alanı tek kaydetmede. Hatalar toplanır: yönetici bir
    /// kaydetmede bütün kural dışı alanları görür (R15'in alan başına hata ilkesi). Hata
    /// varsa HİÇBİR alan değişmez (AC-3, AC-5).
    ///
    /// Boşluktan ibaret değer boştur; vergi ve sicil numarası boşaltılabilir (AC-4).
    /// Görünen ad dil başına kırpılır ve boş dil hiç saklanmaz (AC-6) — böylece eksik dil
    /// okumada varsayılan dile düşer (AC-10).
    ///
    /// <para>`0024` **D4** — sosyal hesaplar aynı kaydetmede yazılır. <paramref name="socialLinkInput"/>
    /// <c>null</c> ise kayıtlı hesaplar DEĞİŞMEZ (alan yok ya da açık <c>null</c>, P1); harita
    /// ise kümeyi bütünüyle yerine koyar (D3), boş harita hepsini siler. Sosyal hatalar diğer
    /// alanların hatalarıyla aynı yanıtta toplanır ve hiçbir alan yazılmaz (AC-17, AC-18).</para>
    /// </summary>
    internal Result UpdateProfile(
        string? commercialName,
        string? taxNumber,
        string? tradeRegistryNumber,
        IReadOnlyDictionary<Locale, string?> displayNames,
        Locale defaultLocale,
        IReadOnlyDictionary<string, string?>? socialLinkInput = null)
    {
        // `0036` D4 — alan kuralları tek yerde (ValidateProfile); komut onu okumadan önce de çağırır (birinci geçiş),
        // burada birleştirilmiş adlarla yeniden koşar (ikinci geçiş).
        (FieldErrors errors, ProfileValues? degerler) = ValidateProfile(
            commercialName,
            taxNumber,
            tradeRegistryNumber,
            displayNames,
            defaultLocale,
            socialLinkInput);

        if (errors.Any)
        {
            return Result.Failure(errors.ToError());
        }

        if (degerler!.SocialLinks is not null)
        {
            ReplaceSocialLinks(degerler.SocialLinks);
        }

        CommercialName = degerler.CommercialName;
        TaxNumber = degerler.TaxNumber;
        TradeRegistryNumber = degerler.TradeRegistryNumber;
        DisplayNames = LocalizedText.From(degerler.DisplayNames);
        Version++;

        return Result.Success();
    }

    /// <summary>
    /// `0036` **D4** — profilin alan doğrulaması (metin, uzunluk, zorunlu unvan, varsayılan dilde görünen ad, sosyal
    /// hesaplar); kayıtlı değere bakmaz, örnek durumu değiştirmez. Hata kodları ve alan adları <see cref="UpdateProfile"/>'ın
    /// bugünküleriyle aynıdır. Hata yoksa ayrıştırılmış değerler döner.
    /// </summary>
    internal static (FieldErrors Errors, ProfileValues? Values) ValidateProfile(
        string? commercialName,
        string? taxNumber,
        string? tradeRegistryNumber,
        IReadOnlyDictionary<Locale, string?> displayNames,
        Locale defaultLocale,
        IReadOnlyDictionary<string, string?>? socialLinkInput)
    {
        FieldErrors errors = new();

        // `0029` D2–D6 — dört metin de tek satırlı; kural uzunluktan önce, görünmez değer boş.
        string? unvan = Text(commercialName, "commercialName", DealershipLimits.CommercialName, CommercialNameTooLong, errors);
        string? vergi = Text(taxNumber, "taxNumber", DealershipLimits.RegistryNumber, TaxNumberTooLong, errors);
        string? sicil = Text(tradeRegistryNumber, "tradeRegistryNumber", DealershipLimits.RegistryNumber, TradeRegistryNumberTooLong, errors);

        if (unvan is null && !errors.HasField("commercialName"))
        {
            errors.Add("commercialName", CommercialNameRequired);
        }

        List<KeyValuePair<Locale, string>> adlar = [];

        foreach ((Locale locale, string? value) in displayNames)
        {
            if (Text(value, $"displayName.{locale.Code}", DealershipLimits.DisplayName, DisplayNameTooLong, errors) is string ad)
            {
                adlar.Add(new KeyValuePair<Locale, string>(locale, ad));
            }
        }

        if (!adlar.Any(pair => pair.Key == defaultLocale) && !errors.HasField($"displayName.{defaultLocale.Code}"))
        {
            errors.Add($"displayName.{defaultLocale.Code}", DefaultLocaleDisplayNameRequired);
        }

        List<SocialLink>? hesaplar = socialLinkInput is null ? null : ValidateSocialLinks(socialLinkInput, errors);

        return errors.Any
            ? (errors, null)
            : (errors, new ProfileValues(unvan!, vergi, sicil, adlar, hesaplar));
    }

    /// <summary>`0036` D4 — <see cref="ValidateProfile"/>'ın ayrıştırdığı, yazılmaya hazır değerler.</summary>
    internal sealed record ProfileValues(
        string CommercialName,
        string? TaxNumber,
        string? TradeRegistryNumber,
        IReadOnlyList<KeyValuePair<Locale, string>> DisplayNames,
        IReadOnlyList<SocialLink>? SocialLinks);

    /// <summary>
    /// `0029` **D5** — tek satırlı metin: yasak karakter → <c>text.invalid_characters</c>, boş → <c>null</c>,
    /// sınırı aşan → <paramref name="tooLong"/>. Geçerli değer kırpılmış hâlidir (bugünkü gibi).
    /// </summary>
    private static string? Text(string? value, string field, int limit, string tooLong, FieldErrors errors)
    {
        TextCheck check = TextRule.Check(value, TextKind.SingleLine);

        if (!check.IsValid)
        {
            errors.Add(field, check.Error!);
            return null;
        }

        if (check.Trimmed.Length > limit)
        {
            errors.Add(field, tooLong);
            return null;
        }

        return check.IsEmpty ? null : check.Trimmed;
    }

    /// <summary>
    /// `0026` **D2** · **D8** — logo bağı. Kimliğin var olup olmadığı, hazırlığı ve türü burada
    /// DOĞRULANMAZ: `Dealership` `Media`'yı okumaz (C1); vitrinde Host kontrol eder (D3). Atama da
    /// kaldırma da profil sürümünü bir artırır (C9).
    /// </summary>
    internal void AssignLogo(Guid mediaAssetId)
    {
        LogoMediaAssetId = mediaAssetId;
        Version++;
    }

    /// <summary>`0026` D8 — bağı siler; `Media`'daki varlığa dokunmaz (X10).</summary>
    internal void RemoveLogo()
    {
        LogoMediaAssetId = null;
        Version++;
    }

    internal void SetRegistration(string? taxNumber, string? tradeRegistryNumber)
    {
        TaxNumber = taxNumber;
        TradeRegistryNumber = tradeRegistryNumber;
    }

    /// <summary>
    /// D2, D11 — haritanın her girdisi: D1'de olmayan kod <c>social_platform_unknown</c> (alan
    /// anahtarı gövdedeki kodu taşır, AC-16); boş ya da boşluktan ibaret değer "hesap yok"tur.
    /// </summary>
    private static List<SocialLink> ValidateSocialLinks(IReadOnlyDictionary<string, string?> input, FieldErrors errors)
    {
        List<SocialLink> gecerli = [];

        foreach ((string code, string? value) in input)
        {
            SocialPlatform? platform = SocialPlatform.Find(code);

            // `0037` D3 (K3) — bilinmeyen platform yanıta yansımaz: temel ad. Bilinen platform bugünkü gibi.
            if (platform is null)
            {
                errors.Add("socialLinks", SocialLink.PlatformUnknown);
                continue;
            }

            string field = $"socialLinks.{code}";

            string trimmed = (value ?? string.Empty).Trim();

            if (trimmed.Length == 0)
            {
                continue;
            }

            (string? url, string? error) = SocialLink.Validate(platform, trimmed);

            if (error is not null)
            {
                errors.Add(field, error);
            }
            else
            {
                gecerli.Add(new SocialLink(platform.Code, url!));
            }
        }

        return gecerli;
    }

    /// <summary>
    /// D3 · P3 — kümeyi bütünüyle yerine koyar, YERİNDE: kümede olmayan silinir, var olanın adresi
    /// güncellenir, yeni eklenir. `0004`'ten kalan "varsa yok say" yolu bu yüzden yok (tuzak 1).
    /// </summary>
    private void ReplaceSocialLinks(IReadOnlyList<SocialLink> links)
    {
        socialLinks.RemoveAll(existing => !links.Any(link => link.Platform == existing.Platform));

        foreach (SocialLink link in links)
        {
            SocialLink? existing = socialLinks.Find(item => item.Platform == link.Platform);

            if (existing is null)
            {
                socialLinks.Add(link);
            }
            else if (!string.Equals(existing.Url, link.Url, StringComparison.Ordinal))
            {
                existing.ChangeUrl(link.Url);
            }
        }
    }
}
