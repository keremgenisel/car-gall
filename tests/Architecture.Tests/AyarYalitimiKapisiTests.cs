using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CarGallery.Architecture.Tests;

/// <summary>
/// `0030` **D15** şart (d) ve **D17** — ortak alan ayarını değiştiren testlerin yalıtımı. Ayar tüm
/// koleksiyonun (Host'ta tüm sınıfın, e2e'de tüm yığının) paylaştığı durumdur; tohuma dönmeyen bir test
/// başka bir testte kırmızı doğurur ve kaynağı bulunamaz.
/// </summary>
public sealed partial class AyarYalitimiKapisiTests
{
    /// <summary>Tohum kümesine eşitleyen yardımcının kendisi; başka bir testin finally'sine bağlı değil.</summary>
    private const string Muaf = "tests/VehicleCatalog.Tests/Integration/ShowcaseDatabase.cs";

    private const string OrtakAyarKlasoru = "frontend/e2e/ortak-ayar/";

    // ------------------------------------------------------------------ AC-76: tests/ (C#)

    [Fact(DisplayName = "0030/AC-76: tests/ altında alan ayarına yazan her dosya tohuma dönüşü bir finally bloğunda çağırır (ResetSettingsAsync) ya da kendi veritabanını kurar")]
    public void TohumaDoner_AyarYazanTestDosyasi()
    {
        string[] ihlaller =
        [
            .. SolutionLayout.TestFiles()
                .Select(dosya => (Yol: SolutionLayout.Relative(dosya), Metin: File.ReadAllText(dosya)))
                .Where(dosya => dosya.Yol != Muaf)
                .Where(dosya => !Uygun(OkumaModeliKapisiTests.Ayristir(dosya.Metin).GetRoot()))
                .Select(dosya => dosya.Yol)
        ];

        Assert.True(
            ihlaller.Length == 0,
            $"""
             Alan ayarına yazan ama tohuma dönmeyen test dosyası (`0030` D15 şart d):
               {string.Join("\n  ", ihlaller)}
             Ayarı değiştiren test kendi `finally` bloğunda `ResetSettingsAsync`'i çağırır; assert patlasa
             da sonraki test tohumu görür.
             """);
    }

    /// <summary>
    /// Dosya ayara yazmıyorsa ya da yazıp tohuma dönüyorsa (ya da kendi veritabanını kuruyorsa) uygun.
    /// "Yazmak": <c>new VehicleFieldSetting</c>, bir ayar nesnesinin <c>FormState</c>/<c>PublicVisibility</c>
    /// üyesine atama, <c>VehicleFieldSettings</c> üzerinde <c>Add</c>/<c>Remove</c>/<c>ExecuteUpdate</c>/<c>ExecuteDelete</c>
    /// ya da <c>vehicle_field_settings</c>'e <c>INSERT</c>/<c>UPDATE</c>/<c>DELETE</c> taşıyan bir dize.
    /// </summary>
    internal static bool Uygun(SyntaxNode kok) => !AyaraYazar(kok) || TohumaDoner(kok) || KendiVeritabani(kok);

    private static bool AyaraYazar(SyntaxNode kok) =>
        kok.DescendantNodes().OfType<ObjectCreationExpressionSyntax>().Any(yeni => yeni.Type.ToString() == "VehicleFieldSetting")
        || kok.DescendantNodes().OfType<AssignmentExpressionSyntax>().Any(atama =>
            atama.Left is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "FormState" or "PublicVisibility" })
        || kok.DescendantNodes().OfType<MemberAccessExpressionSyntax>().Any(erisim =>
            erisim.Name.Identifier.ValueText is "Add" or "Remove" or "ExecuteUpdate" or "ExecuteUpdateAsync" or "ExecuteDelete" or "ExecuteDeleteAsync"
            && erisim.Expression.ToString().EndsWith("VehicleFieldSettings", StringComparison.Ordinal))
        // Dize İFADESİ düzeyinde: interpolasyonlu SQL'de (`UPDATE {Schema}.vehicle_field_settings`) tablo
        // adı birden çok belirtece bölünür.
        || kok.DescendantNodes().Where(DizeIfadesiMi).Any(dize => SqlYazar().IsMatch(dize.ToString()));

    private static bool TohumaDoner(SyntaxNode kok) =>
        kok.DescendantNodes().OfType<FinallyClauseSyntax>().Any(son =>
            son.Block.DescendantNodes().OfType<InvocationExpressionSyntax>().Any(cagri =>
                cagri.Expression switch
                {
                    MemberAccessExpressionSyntax erisim => erisim.Name.Identifier.ValueText == "ResetSettingsAsync",
                    IdentifierNameSyntax ad => ad.Identifier.ValueText == "ResetSettingsAsync",
                    _ => false,
                }));

    /// <summary>Boş bir veritabanı kuran dosya (`CREATE DATABASE`): ortak durumu hiç paylaşmaz.</summary>
    private static bool KendiVeritabani(SyntaxNode kok) =>
        kok.DescendantNodes().Where(DizeIfadesiMi).Any(dize => dize.ToString().Contains("CREATE DATABASE", StringComparison.Ordinal));

    // ------------------------------------------------------------------ AC-83: frontend/e2e

    [Fact(DisplayName = "0030/AC-83: frontend/e2e altında alan ayarı yazan her dosya D17'nin ortak-ayar projesinin klasöründedir")]
    public void OrtakAyarProjesinde_AyarYazanE2e()
    {
        string kok = Path.Combine(SolutionLayout.Root, "frontend", "e2e");
        string[] ihlaller =
        [
            .. Directory.EnumerateFiles(kok, "*.ts", SearchOption.AllDirectories)
                .Select(dosya => (Yol: SolutionLayout.Relative(dosya), Metin: File.ReadAllText(dosya)))
                .Where(dosya => E2eAyarYazar(dosya.Metin))
                .Where(dosya => !dosya.Yol.StartsWith(OrtakAyarKlasoru, StringComparison.Ordinal))
                .Select(dosya => dosya.Yol)
        ];

        Assert.True(
            ihlaller.Length == 0,
            $"""
             Alan ayarı yazan e2e dosyası `ortak-ayar` projesinin dışında (`0030` D17):
               {string.Join("\n  ", ihlaller)}
             Ortak ayarı değiştiren e2e öbür e2e'lerle paralel koşarsa onların gördüğü vitrini değiştirir.
             Dosyayı `{OrtakAyarKlasoru}` altına taşı.
             """);
    }

    /// <summary>`field-settings` ile birlikte bir PUT, ya da `vehicle_field_settings`'e yazan SQL.</summary>
    internal static bool E2eAyarYazar(string metin) =>
        (metin.Contains("field-settings", StringComparison.Ordinal) && E2ePut().IsMatch(metin))
        || (metin.Contains("vehicle_field_settings", StringComparison.Ordinal) && SqlFiil().IsMatch(metin));

    [Fact(DisplayName = "0030/AC-79: playwright.config.ts'te ortak-ayar projesi — masaüstü cihaz, workers 1, dependencies öbür projelerin hepsi; öbür projeler klasörü testIgnore'da")]
    public void Kurulu_OrtakAyarProjesi()
    {
        string ayar = File.ReadAllText(Path.Combine(SolutionLayout.Root, "frontend", "playwright.config.ts"));
        string[] projeler = [.. ProjeAdi().Matches(ayar).Select(eslesme => eslesme.Groups[1].Value)];
        Assert.Contains("ortak-ayar", projeler);

        string ortak = ProjeGovdesi(ayar, "ortak-ayar");
        Assert.Contains("devices['Desktop Chrome']", ortak, StringComparison.Ordinal);
        Assert.Matches(@"workers:\s*1\b", ortak);
        Assert.Contains("testMatch: OrtakAyar", ortak, StringComparison.Ordinal);
        Assert.Matches(@"const OrtakAyar = /ortak-ayar\\/", ayar);

        Match bagimlilik = Regex.Match(ortak, @"dependencies:\s*\[([^\]]*)\]");
        Assert.True(bagimlilik.Success, "ortak-ayar projesinde dependencies yok");
        foreach (string proje in projeler.Where(proje => proje != "ortak-ayar"))
        {
            Assert.Contains($"'{proje}'", bagimlilik.Groups[1].Value, StringComparison.Ordinal);
            Assert.Contains("OrtakAyar", ProjeGovdesi(ayar, proje).Split("testIgnore", 2) is [_, string ignore] ? ignore : string.Empty, StringComparison.Ordinal);
        }
    }

    private static string ProjeGovdesi(string ayar, string ad)
    {
        int bas = ayar.IndexOf($"name: '{ad}'", StringComparison.Ordinal);
        Assert.True(bas >= 0, $"{ad} projesi yok");
        int son = ayar.IndexOf("\n    {", bas, StringComparison.Ordinal);
        return son < 0 ? ayar[bas..] : ayar[bas..son];
    }

    private static bool DizeIfadesiMi(SyntaxNode dugum) =>
        dugum is InterpolatedStringExpressionSyntax
        || (dugum is LiteralExpressionSyntax dize && dize.IsKind(SyntaxKind.StringLiteralExpression));

    [GeneratedRegex(@"\b(INSERT\s+INTO|UPDATE|DELETE\s+FROM)\s+[\w{}.]*vehicle_field_settings\b", RegexOptions.IgnoreCase)]
    private static partial Regex SqlYazar();

    [GeneratedRegex(@"'PUT'|""PUT""|\.put\(", RegexOptions.None)]
    private static partial Regex E2ePut();

    [GeneratedRegex(@"\b(INSERT|UPDATE|DELETE)\b", RegexOptions.IgnoreCase)]
    private static partial Regex SqlFiil();

    [GeneratedRegex(@"name:\s*'([^']+)'")]
    private static partial Regex ProjeAdi();
}
