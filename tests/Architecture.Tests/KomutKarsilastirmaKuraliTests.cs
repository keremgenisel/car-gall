namespace CarGallery.Architecture.Tests;

/// <summary>
/// `0035` **AC-18** (CLARIFY B5) — model yılı/kilometre kuralı yalnız <c>Vehicle</c>'da yaşar: iki komut dosyasında
/// karşılaştırma yok (i) ve her ikisi agregatın doğrulayıcısını çağırır (ii). Tarayıcı kendi biçim kataloğuyla
/// sınanır (S35'in iki biçimi, yardımcı yöntem ve PM kararı (a)'nın biçimleri; her birinin temiz eşi).
/// </summary>
public sealed class KomutKarsilastirmaKuraliTests
{
    private const string Komutlar = "src/Modules/VehicleCatalog/VehicleCatalog/Application/Vehicles";

    public static TheoryData<string> KomutDosyalari => ["UpdateVehicleCommand.cs", "CreateVehicleCommand.cs"];

    [Theory(DisplayName = "0035/AC-18 (i): komut dosyasında ModelYear/MileageKilometers (ya da onlardan türeyen ad) üzerinde karşılaştırma yok")]
    [MemberData(nameof(KomutDosyalari))]
    public void Komutta_KarsilastirmaYok(string dosya)
    {
        IReadOnlyList<string> bulgular = KomutKarsilastirmaKurali.Tara(Oku($"{Komutlar}/{dosya}"));

        Assert.True(bulgular.Count == 0, $"{dosya}: yıl/km kuralı komuta kopyalanmış (kural Vehicle.ValidateCoreValues'ta):\n{string.Join("\n", bulgular)}");
    }

    [Theory(DisplayName = "0035/AC-18 (ii): komut dosyası Vehicle.ValidateCoreValues(…) çağırır (sözdizim ağacında InvocationExpression)")]
    [MemberData(nameof(KomutDosyalari))]
    public void Komut_AgregatiCagirir(string dosya) =>
        Assert.True(KomutKarsilastirmaKurali.AgregatCagrisiVar(Oku($"{Komutlar}/{dosya}")), $"{dosya}: Vehicle.ValidateCoreValues çağrısı yok.");

    [Fact(DisplayName = "0035/AC-18 var eşi: aynı tarayıcı Vehicle.cs'te en az bir karşılaştırma bulur")]
    public void Agregatta_KarsilastirmaVar() =>
        Assert.NotEmpty(KomutKarsilastirmaKurali.Tara(Oku("src/Modules/VehicleCatalog/VehicleCatalog/Domain/Vehicle.cs")));

    /// <summary>Biçim no, gövde, kırmızı mı. Gövde bir komut sınıfının yöntem gövdesine konur.</summary>
    public static TheoryData<string, string, bool> Bicimler => new()
    {
        { "S35a doğrudan", "if (request.ModelYear < 1900) { }", true },
        { "S35b sabit adla ve yerel üzerinden", "const int EnKucukYil = 1900; int yil = request.ModelYear!.Value; if (yil < EnKucukYil) { }", true },
        { "yardımcı yöntem (PM kararı (a))", "if (Gecersiz(request.ModelYear!.Value)) { }", true },
        { "yerel işlev", "static bool Kotu(int k) => k < 0; if (Kotu(request.MileageKilometers!.Value)) { }", true },
        { "is < or > deseni", "if (request.ModelYear is < 1900 or > 2200) { }", true },
        { "özellik deseni", "if (request is { ModelYear: < 1900 }) { }", true },
        { "switch ifadesi", "int s = request.MileageKilometers switch { < 0 => 1, _ => 0 };", true },
        { "switch deyimi", "switch (request.MileageKilometers) { case < 0: break; }", true },
        { "Math.Max", "int k = Math.Max(request.MileageKilometers!.Value, 0);", true },
        { "Math.Clamp yerel üzerinden", "int y = request.ModelYear!.Value; int z = Math.Clamp(y, 1900, 2200);", true },
        { "ayrıştırma", "var (y, k) = (request.ModelYear, request.MileageKilometers); if (k < 0) { }", true },
        { "atama", "int k; k = request.MileageKilometers!.Value; if (k >= 0) { }", true },
        { "iki adımlı yerel zinciri", "int a = request.ModelYear!.Value; int b = a + 1; if (b <= 1901) { }", true },
        { "temiz: is null (C25 eksik alan)", "if (request.ModelYear is null) { }", false },
        { "temiz: agregatın doğrulayıcısı", "var r = Vehicle.ValidateCoreValues(request.ModelYear!.Value, request.MileageKilometers!.Value);", false },
        { "temiz: ilgisiz karşılaştırma", "if (request.OptionalValues.Count < 2) { }", false },
        { "temiz: yardımcı yalnız sabitle çağrılır", "if (Gecersiz(5)) { }", false },
    };

    [Theory(DisplayName = "0035/AC-18 tarayıcı kataloğu: S35'in iki biçimi, yardımcı yöntem, desenler, Math, ayrıştırma ve atama kırmızı; temiz eşleri yeşil")]
    [MemberData(nameof(Bicimler))]
    public void Tarayici_Katalogu(string no, string govde, bool kirmizi)
    {
        string metin = $$"""
            internal sealed class Komut
            {
                internal void Yap(Istek request)
                {
                    {{govde}}
                }

                private static bool Gecersiz(int y) => y < 1900;
            }
            """;

        IReadOnlyList<string> bulgular = KomutKarsilastirmaKurali.Tara(metin);

        Assert.True(bulgular.Count > 0 == kirmizi, $"{no}: {(kirmizi ? "kaçırıldı" : "yanlış alarm")} — {string.Join(" | ", bulgular)}");
    }

    private static string Oku(string goreli)
    {
        string yol = Path.Combine(SolutionLayout.Root, goreli);
        Assert.True(File.Exists(yol), $"{goreli} yok — tarama boş koşamaz.");
        return File.ReadAllText(yol);
    }
}
