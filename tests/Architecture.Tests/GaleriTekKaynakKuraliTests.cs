namespace CarGallery.Architecture.Tests;

/// <summary>
/// `0036` **AC-20** (D7, CLARIFY B3) — <see cref="GaleriTekKaynakKurali"/>'nın iki sabit dosyaya uygulanması, var eşi
/// (<c>Gallery.cs</c>'te sabitler ve dizeler bulunur) ve tarayıcının kendi biçim kataloğu (Q1–Q5 ve temiz eşleri).
/// </summary>
public sealed class GaleriTekKaynakKuraliTests
{
    private const string Komut = "src/Modules/Dealership/Dealership/Application/GalleryCommands.cs";
    private const string Agregat = "src/Modules/Dealership/Dealership/Domain/Gallery.cs";

    /// <summary>Sabit dosya listesi (D7); yol değişirse test sessizce yeşil kalmaz, dosya yok diye kırmızı verir.</summary>
    public static TheoryData<string> Dosyalar => [Komut, Agregat];

    [Theory(DisplayName = "0036/AC-20: sabit listedeki dosya var (yol değişikliğinde sessiz yeşil yok)")]
    [MemberData(nameof(Dosyalar))]
    public void Dosya_Var(string goreli) => Assert.True(File.Exists(Yol(goreli)), $"{goreli} yok — tarama boş koşamaz.");

    [Fact(DisplayName = "0036/AC-20 (i): GalleryCommands.cs'te Gallery'ye nitelikli ValidateProfile( çağrısı var ve ValidateProfile adlı yöntem/yerel işlev bildirimi yok")]
    public void Komut_NitelikliCagri()
    {
        string metin = Oku(Komut);

        Assert.True(GaleriTekKaynakKurali.NitelikliCagriVar(metin), "Gallery.ValidateProfile çağrısı yok.");
        Assert.False(GaleriTekKaynakKurali.AyniAdliBildirimVar(metin), "Komutta ValidateProfile adlı bir bildirim var (kopya kural).");
    }

    [Fact(DisplayName = "0036/AC-20 (ii): Gallery.cs'te ValidateProfile( çağrısı UpdateProfile'ın gövdesinde")]
    public void Agregat_UpdateProfileCagiriyor() =>
        Assert.True(GaleriTekKaynakKurali.UpdateProfileCagiriyor(Oku(Agregat)), "UpdateProfile ValidateProfile'ı çağırmıyor.");

    [Fact(DisplayName = "0036/AC-20 (iii), (iv): GalleryCommands.cs'te altı profil hata sabiti IdentifierName olarak ve D7'nin dize sabitleri geçmez")]
    public void Komut_KopyaYok()
    {
        string metin = Oku(Komut);

        Assert.Empty(GaleriTekKaynakKurali.GecenSabitler(metin));
        Assert.Empty(GaleriTekKaynakKurali.GecenDizeler(metin));
    }

    [Fact(DisplayName = "0036/AC-20 var eşi: aynı tarayıcı Gallery.cs'te altı sabiti ve üç alan adı dizesini bulur")]
    public void Agregat_VarEsi()
    {
        string metin = Oku(Agregat);

        Assert.Equal(GaleriTekKaynakKurali.Sabitler.Order(StringComparer.Ordinal), GaleriTekKaynakKurali.GecenSabitler(metin).Order(StringComparer.Ordinal));
        Assert.Superset(GaleriTekKaynakKurali.AlanDizeleri.ToHashSet(StringComparer.Ordinal), GaleriTekKaynakKurali.GecenDizeler(metin).ToHashSet(StringComparer.Ordinal));
    }

    [Fact(DisplayName = "0036/AC-20 kontrol satırı: tam nitelikli Gallery.ValidateProfile( çağrısı (i)'yi geçirir")]
    public void TamNitelikliCagri_Gecer() =>
        Assert.True(GaleriTekKaynakKurali.NitelikliCagriVar(Sinif("var r = CarGallery.Modules.Dealership.Domain.Gallery.ValidateProfile(a, b, c, d, e, f);")));

    /// <summary>Biçim no, gövde, beklenen bulgu (i: çağrı/bildirim, iii: sabit, iv: dize, yok: temiz).</summary>
    public static TheoryData<string, string, string, string> Bicimler => new()
    {
        { "Q1 using static + çıplak sabit", "using static CarGallery.Modules.Dealership.Domain.Gallery;", "errors.Add(\"x\", CommercialNameRequired);", "iii" },
        { "Q2 takma ad", "using G = CarGallery.Modules.Dealership.Domain.Gallery;", "errors.Add(\"x\", G.TaxNumberTooLong);", "iii" },
        { "Q3 tam nitelikli sabit", "", "errors.Add(\"x\", CarGallery.Modules.Dealership.Domain.Gallery.CommercialNameRequired);", "iii" },
        { "Q4 yerel ValidateProfile ve niteliksiz çağrı", "", "static bool ValidateProfile(string? u) => string.IsNullOrWhiteSpace(u); if (ValidateProfile(input)) { }", "i" },
        { "Q5 kodu dize sabitiyle kopyalama", "", "errors.Add(\"commercialName\", \"gallery.commercial_name_required\");", "iv" },
        { "S12 kural komuta kopyalanır", "", "if (string.IsNullOrWhiteSpace(input)) { errors.Add(\"commercialName\", Gallery.CommercialNameRequired); }", "iii" },
        { "temiz: nitelikli çağrı", "", "var r = Gallery.ValidateProfile(a, b, c, d, e, f);", "yok" },
        { "temiz: takma adla çağrı (QA 2 BULGU-2)", "using G = CarGallery.Modules.Dealership.Domain.Gallery;", "var r = G.ValidateProfile(a, b, c, d, e, f);", "yok" },
        { "temiz: using static ile niteliksiz çağrı (QA 2 BULGU-2)", "using static CarGallery.Modules.Dealership.Domain.Gallery;", "var r = ValidateProfile(a, b, c, d, e, f);", "yok" },
        { "kırmızı: using static varken aynı adlı yerel işlev", "using static CarGallery.Modules.Dealership.Domain.Gallery;", "static bool ValidateProfile(string? u) => u is null; if (ValidateProfile(input)) { }", "i" },
        { "temiz: ilgisiz sabit ve dize", "", "errors.Add(\"displayName\", Gallery.NotFound);", "yok" },
    };

    [Theory(DisplayName = "0036/AC-20 tarayıcı kataloğu (CLARIFY B3): Q1–Q5 ve kopya kural kırmızı; temiz eşleri yeşil")]
    [MemberData(nameof(Bicimler))]
    public void Tarayici_Katalogu(string no, string usingSatiri, string govde, string beklenen)
    {
        string metin = $$"""
            {{usingSatiri}}
            internal sealed class GalleryCommands
            {
                internal void Yap(string? input, FieldErrors errors)
                {
                    {{govde}}
                }
            }
            """;

        bool i = !GaleriTekKaynakKurali.NitelikliCagriVar(metin) || GaleriTekKaynakKurali.AyniAdliBildirimVar(metin);
        bool iii = GaleriTekKaynakKurali.GecenSabitler(metin).Count > 0;
        bool iv = GaleriTekKaynakKurali.GecenDizeler(metin).Count > 0;

        switch (beklenen)
        {
            case "i":
                Assert.True(i, no);
                break;
            case "iii":
                Assert.True(iii, no);
                break;
            case "iv":
                Assert.True(iv, no);
                break;
            default:
                Assert.False(iii || iv, $"{no}: yanlış alarm");
                Assert.False(GaleriTekKaynakKurali.AyniAdliBildirimVar(metin), $"{no}: yanlış alarm");
                Assert.True(i == !govde.Contains("ValidateProfile(", StringComparison.Ordinal), no);
                break;
        }
    }

    private static string Sinif(string govde) => $$"""
        internal sealed class GalleryCommands
        {
            internal void Yap() { {{govde}} }
        }
        """;

    private static string Yol(string goreli) => Path.Combine(SolutionLayout.Root, goreli);

    private static string Oku(string goreli)
    {
        string yol = Yol(goreli);
        Assert.True(File.Exists(yol), $"{goreli} yok — tarama boş koşamaz.");
        return File.ReadAllText(yol);
    }
}
