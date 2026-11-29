using System.Text.RegularExpressions;

namespace CarGallery.Architecture.Tests;

/// <summary>
/// `0029` **AC-34** — D2'nin karakter kümesi kodda tek yerde (`BuildingBlocks/Text/TextRule.cs`).
/// Modüllerde denetim karakterine bakan her satır ya izin listesindeki başka bir kuraldır ya da kırmızıdır;
/// metin kuralını uygulayan her kapı ortak işlevi çağırır. Yorum satırları sayılmaz
/// (<see cref="SolutionLayout.CodeLines"/>): gerekçede ifadeyi anmak serbest.
/// </summary>
public sealed partial class MetinKuraliMimariTests
{
    /// <summary>Bugünkü üç başka kural (AC-34): güvenlik, adres biçimi ve kayıtlı veri (D12). Dosya başına bir satır.</summary>
    private static readonly string[] IzinListesi =
    [
        "src/Modules/Content/Content/Domain/ContentRules.cs",
        "src/Modules/Dealership/Dealership/Domain/BranchMapAddress.cs",
        "src/Modules/Dealership/Dealership/Domain/SocialLink.cs",
    ];

    /// <summary>D5 · D6 — metin kuralını uygulayan kapılar. Yeni bir kapı buraya eklenir.</summary>
    private static readonly string[] Kapilar =
    [
        "src/Modules/Content/Content/Domain/ContentRules.cs",
        "src/Modules/Dealership/Dealership/Domain/BranchDraft.cs",
        "src/Modules/Dealership/Dealership/Domain/Gallery.cs",
        "src/Modules/Identity/Identity/Application/Login.cs",
        "src/Modules/Identity/Identity/Application/StaffCommands.cs",
        "src/Modules/Leads/Leads/Domain/ContactDetails.cs",
        "src/Modules/Media/Media/Application/SetAltTextCommand.cs",
        "src/Modules/Notifications/Notifications/Application/Newsletter/SubscriberEmail.cs",
        "src/Modules/VehicleCatalog/VehicleCatalog/Application/Vehicles/CreateVehicleCommand.cs",
        "src/Modules/VehicleCatalog/VehicleCatalog/Application/Vehicles/UpdateVehicleCommand.cs",
        "src/Modules/VehicleCatalog/VehicleCatalog/Application/Vehicles/VehicleWriteRules.cs",
        "src/Modules/VehicleCatalog/VehicleCatalog/Domain/ListingSaleReversal.cs",
        "src/Modules/VehicleReference/VehicleReference/Application/ReferenceCommands.cs",
        "src/Modules/VehicleReference/VehicleReference/Domain/ReferenceNames.cs",
    ];

    [Fact(DisplayName = "0029/AC-34: src/Modules altında char.IsControl ve UnicodeCategory.Control yalnız izin listesindeki üç dosyada, her birinde bir satır; yeni dosya testi kırar")]
    public void DenetimKarakteri_YalnizIzinListesinde()
    {
        Dictionary<string, int> bulunan = SolutionLayout.SourceFiles()
            .Select(SolutionLayout.Relative)
            .Where(yol => yol.StartsWith("src/Modules/", StringComparison.Ordinal))
            .Select(yol => (Yol: yol, Sayi: SolutionLayout.CodeLines(Path.Combine(SolutionLayout.Root, yol)).Count(satir => Denetim().IsMatch(satir))))
            .Where(dosya => dosya.Sayi > 0)
            .ToDictionary(dosya => dosya.Yol, dosya => dosya.Sayi, StringComparer.Ordinal);

        Assert.Equal(IzinListesi.ToDictionary(yol => yol, _ => 1, StringComparer.Ordinal), bulunan);
    }

    [Fact(DisplayName = "0029/AC-34: metin kuralını uygulayan her kapı BuildingBlocks'taki TextRule.Check'i çağırır")]
    public void Kapilar_OrtakIslevi_Cagirir()
    {
        List<string> eksik =
        [
            .. Kapilar.Where(yol => !SolutionLayout.CodeLines(Path.Combine(SolutionLayout.Root, yol))
                .Any(satir => satir.Contains("TextRule.Check(", StringComparison.Ordinal))),
        ];

        Assert.Empty(eksik);
    }

    [Fact(DisplayName = "0029/AC-34: karakter kümesi BuildingBlocks'ta tek dosyada — TextRule dışında BuildingBlocks'ta denetim karakteri kümesi yok")]
    public void Kume_TekYerde()
    {
        List<string> dosyalar =
        [
            .. SolutionLayout.SourceFiles()
                .Select(SolutionLayout.Relative)
                .Where(yol => yol.StartsWith("src/BuildingBlocks/", StringComparison.Ordinal))
                .Where(yol => SolutionLayout.CodeLines(Path.Combine(SolutionLayout.Root, yol)).Any(satir => Denetim().IsMatch(satir) || satir.Contains("InvalidCharacters =", StringComparison.Ordinal))),
        ];

        Assert.Equal(["src/BuildingBlocks/Text/TextRule.cs"], dosyalar);
    }

    /// <summary>Çağrı da yöntem grubu da (<c>Any(char.IsControl)</c>) yakalanır — negatif kanıt ilk biçimde kaçırdı.</summary>
    [GeneratedRegex(@"char\.IsControl\b|UnicodeCategory\.Control\b|c\s*<\s*' '", RegexOptions.None, 2000)]
    private static partial Regex Denetim();
}
