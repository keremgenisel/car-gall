using CarGallery.BuildingBlocks;
using CarGallery.Modules.Dealership.Domain;

namespace CarGallery.Modules.Dealership.Tests.Domain;

/// <summary>
/// `0036` **AC-19** (D4) — <see cref="Gallery.ValidateProfile"/> profilin alan kurallarının tek yeridir: bugünkü
/// <see cref="Gallery.UpdateProfile"/>'ın her kod/alan çifti onda vardır ve ikisi aynı girdide aynı hatayı döner.
/// </summary>
public sealed class GaleriProfilDogrulamaTests
{
    private static readonly Locale Tr = Locale.Create("tr").Value;
    private static readonly Locale En = Locale.Create("en").Value;

    /// <summary>Durum adı, girdi, beklenen alan ve kod.</summary>
    public static TheoryData<string, string?, string?, string?, string, string?, string, string> Durumlar => new()
    {
        { "unvan boş", "", null, null, "Oto", null, "commercialName", Gallery.CommercialNameRequired },
        { "unvan uzun", new string('u', DealershipLimits.CommercialName + 1), null, null, "Oto", null, "commercialName", Gallery.CommercialNameTooLong },
        { "vergi uzun", "Oto Galeri", new string('1', DealershipLimits.RegistryNumber + 1), null, "Oto", null, "taxNumber", Gallery.TaxNumberTooLong },
        { "sicil uzun", "Oto Galeri", null, new string('2', DealershipLimits.RegistryNumber + 1), "Oto", null, "tradeRegistryNumber", Gallery.TradeRegistryNumberTooLong },
        { "görünen ad uzun", "Oto Galeri", null, null, new string('a', DealershipLimits.DisplayName + 1), null, "displayName.tr", Gallery.DisplayNameTooLong },
        { "varsayılan dilde ad yok", "Oto Galeri", null, null, "", null, "displayName.tr", Gallery.DefaultLocaleDisplayNameRequired },
        { "bilinmeyen sosyal platform", "Oto Galeri", null, null, "Oto", "myspace", "socialLinks", SocialLink.PlatformUnknown }, // `0037` T11 (D3, K3)
    };

    [Theory(DisplayName = "0036/AC-19: Gallery.ValidateProfile bugünkü UpdateProfile kod/alan çiftlerinin her birini verir ve UpdateProfile aynı girdide aynı hatayı döner")]
    [MemberData(nameof(Durumlar))]
    public void AyniHata_ValidateProfileVeUpdateProfile(
        string durum,
        string? unvan,
        string? vergi,
        string? sicil,
        string trAdi,
        string? sosyal,
        string alan,
        string kod)
    {
        Dictionary<Locale, string?> adlar = new() { [Tr] = trAdi, [En] = "Oto Gallery" };
        Dictionary<string, string?>? hesaplar = sosyal is null ? null : new() { [sosyal] = "https://example.com/oto" };

        (FieldErrors hatalar, Gallery.ProfileValues? degerler) = Gallery.ValidateProfile(unvan, vergi, sicil, adlar, Tr, hesaplar);
        Gallery galeri = Gallery.Create("Oto Galeri").Value;
        Result guncelleme = galeri.UpdateProfile(unvan, vergi, sicil, adlar, Tr, hesaplar);

        Assert.True(hatalar.Any, durum);
        Assert.Null(degerler);
        Error dogrulama = hatalar.ToError();
        Assert.Equal(kod, dogrulama.Parameters![alan]);
        Assert.True(guncelleme.IsFailure, durum);
        Assert.Equal(dogrulama.Code, guncelleme.Error.Code);
        Assert.Equal(dogrulama.Parameters.OrderBy(cift => cift.Key), guncelleme.Error.Parameters!.OrderBy(cift => cift.Key));
        Assert.Equal(1, galeri.Version);
    }

    [Fact(DisplayName = "0036/AC-19: geçerli girdide ValidateProfile hata vermez ve UpdateProfile'ın yazdığı değerleri ayrıştırır")]
    public void Gecerli_AyristirilmisDegerler()
    {
        Dictionary<Locale, string?> adlar = new() { [Tr] = "  Oto  ", [En] = "" };

        (FieldErrors hatalar, Gallery.ProfileValues? degerler) = Gallery.ValidateProfile(" Oto Galeri ", "", null, adlar, Tr, null);

        Assert.False(hatalar.Any);
        Assert.Equal("Oto Galeri", degerler!.CommercialName);
        Assert.Null(degerler.TaxNumber);
        Assert.Equal([new KeyValuePair<Locale, string>(Tr, "Oto")], degerler.DisplayNames);
        Assert.Null(degerler.SocialLinks);
    }
}
