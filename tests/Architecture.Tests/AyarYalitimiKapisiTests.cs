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
                // Kapıların kendisi ve örnekleri: desenleri dize olarak taşır, veritabanına dokunmaz.
                .Where(dosya => !dosya.Yol.StartsWith("tests/Architecture.Tests/", StringComparison.Ordinal))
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
    /// Kendi (boş) veritabanını kuran yardımcılar: YALNIZ bunların çağrısı dosyayı muaf tutar (plan P8'in tek
    /// listesi). Dizede `CREATE DATABASE` geçmesi muaf saymaz (QA 2 BULGU-1): ilgisiz bir dize bütün dosyayı
    /// açıyordu.
    /// </summary>
    private static readonly string[] KendiVeritabaniYardimcilari = ["TazeVeritabaniAsync"];

    /// <summary>EF'in kümeye ya da bağlama yazan çağrıları.</summary>
    private static readonly string[] YazanCagrilar =
    [
        "Add", "AddAsync", "AddRange", "AddRangeAsync", "Attach", "AttachRange", "Update", "UpdateRange",
        "Remove", "RemoveRange", "ExecuteUpdate", "ExecuteUpdateAsync", "ExecuteDelete", "ExecuteDeleteAsync",
    ];

    /// <summary>
    /// Dosya ayara yazmıyorsa ya da yazıp tohuma dönüyorsa (ya da adı listede olan bir kendi-veritabanı
    /// yardımcısını çağırıyorsa) uygun. "Yazmak" (QA 2 BULGU-1 ile genişledi):
    /// <list type="bullet">
    /// <item><c>new VehicleFieldSetting</c> ya da bir nesnenin <c>FormState</c>/<c>PublicVisibility</c>'ine atama;</item>
    /// <item>alıcı ZİNCİRİNDE <c>VehicleFieldSettings</c> geçen bir EF yazma çağrısı
    /// (<c>Where(...).ExecuteUpdateAsync(...)</c> dahil);</item>
    /// <item>ayar tipini anan dosyada bağlam düzeyi yazma (<c>Update</c>/<c>UpdateRange</c>/<c>Attach…</c>) ya da
    /// <c>Entry(...)</c> üzerinden <c>CurrentValue</c>/<c>CurrentValues</c> yazımı;</item>
    /// <item><c>field-settings</c> geçen bir dizeyle birlikte HTTP PUT (her biçim);</item>
    /// <item><c>vehicle_field_settings</c>'e <c>INSERT</c>/<c>UPDATE</c>/<c>DELETE</c> taşıyan bir dize.</item>
    /// </list>
    /// </summary>
    internal static bool Uygun(SyntaxNode kok) => !AyaraYazar(kok) || TohumaDoner(kok) || KendiVeritabani(kok);

    internal static bool AyaraYazar(SyntaxNode kok)
    {
        InvocationExpressionSyntax[] cagrilar = [.. kok.DescendantNodes().OfType<InvocationExpressionSyntax>()];
        bool ayarTipiAnilir = kok.DescendantTokens().Any(belirtec =>
            belirtec.IsKind(SyntaxKind.IdentifierToken) && belirtec.ValueText is "VehicleFieldSetting" or "VehicleFieldSettings");

        bool yeniNesne = kok.DescendantNodes().OfType<ObjectCreationExpressionSyntax>().Any(yeni => yeni.Type.ToString() == "VehicleFieldSetting");
        bool eksenAtamasi = kok.DescendantNodes().OfType<AssignmentExpressionSyntax>().Any(atama =>
            atama.Left is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "FormState" or "PublicVisibility" });
        bool kumeYazimi = cagrilar.Any(cagri =>
            cagri.Expression is MemberAccessExpressionSyntax erisim
            && YazanCagrilar.Contains(erisim.Name.Identifier.ValueText)
            && erisim.Expression.DescendantTokens().Any(belirtec =>
                belirtec.IsKind(SyntaxKind.IdentifierToken) && belirtec.ValueText is "VehicleFieldSettings" or "VehicleFieldSetting"));
        bool baglamYazimi = ayarTipiAnilir
            && (cagrilar.Any(cagri => cagri.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Update" or "UpdateRange" or "Attach" or "AttachRange" or "SetValues" })
                || kok.DescendantNodes().OfType<AssignmentExpressionSyntax>().Any(atama =>
                    atama.Left is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "CurrentValue" }));
        bool ucaPut = kok.DescendantNodes().Where(DizeIfadesiMi).Any(dize => dize.ToString().Contains("field-settings", StringComparison.OrdinalIgnoreCase))
            && (cagrilar.Any(cagri => cagri.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "PutAsync" or "PutAsJsonAsync" })
                || kok.DescendantNodes().OfType<MemberAccessExpressionSyntax>().Any(erisim => erisim.ToString() == "HttpMethod.Put")
                || kok.DescendantNodes().Where(DizeIfadesiMi).Any(dize => string.Equals(dize.ToString().Trim('"', '$', '@'), "PUT", StringComparison.OrdinalIgnoreCase)));
        // Dize İFADESİ düzeyinde: interpolasyonlu SQL'de (`UPDATE {Schema}.vehicle_field_settings`) tablo
        // adı birden çok belirtece bölünür.
        bool sqlYazimi = kok.DescendantNodes().Where(DizeIfadesiMi).Any(dize => SqlYazar().IsMatch(dize.ToString()));

        return yeniNesne || eksenAtamasi || kumeYazimi || baglamYazimi || ucaPut || sqlYazimi;
    }

    private static bool TohumaDoner(SyntaxNode kok) =>
        kok.DescendantNodes().OfType<FinallyClauseSyntax>().Any(son =>
            son.Block.DescendantNodes().OfType<InvocationExpressionSyntax>().Any(cagri => CagriAdi(cagri) == "ResetSettingsAsync"));

    /// <summary>Adı listede olan kendi-veritabanı yardımcısının ÇAĞRISI (tanımı değil).</summary>
    private static bool KendiVeritabani(SyntaxNode kok) =>
        kok.DescendantNodes().OfType<InvocationExpressionSyntax>().Any(cagri => KendiVeritabaniYardimcilari.Contains(CagriAdi(cagri)));

    private static string? CagriAdi(InvocationExpressionSyntax cagri) => cagri.Expression switch
    {
        MemberAccessExpressionSyntax erisim => erisim.Name.Identifier.ValueText,
        IdentifierNameSyntax ad => ad.Identifier.ValueText,
        GenericNameSyntax genel => genel.Identifier.ValueText,
        _ => null,
    };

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

    /// <summary>
    /// `field-settings` ile birlikte bir PUT (harfe duyarsız; tırnak, çift tırnak, şablon dizgi ya da `.put(`),
    /// `vehicle_field_settings`'e yazan SQL ya da `ortak-ayar/ayar` yardımcısını içe aktaran dosya (QA 2 BULGU-2:
    /// yardımcıyı çağıran dosya ayarı yardımcı üzerinden yazar).
    /// </summary>
    internal static bool E2eAyarYazar(string metin) =>
        (metin.Contains("field-settings", StringComparison.OrdinalIgnoreCase) && E2ePut().IsMatch(metin))
        || (metin.Contains("vehicle_field_settings", StringComparison.OrdinalIgnoreCase) && SqlFiil().IsMatch(metin))
        || AyarYardimcisi().IsMatch(metin);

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

    [GeneratedRegex(@"'PUT'|""PUT""|`PUT`|\.put\(", RegexOptions.IgnoreCase)]
    private static partial Regex E2ePut();

    [GeneratedRegex(@"from\s+['""`][^'""`]*ortak-ayar/ayar(\.ts)?['""`]")]
    private static partial Regex AyarYardimcisi();

    [GeneratedRegex(@"\b(INSERT|UPDATE|DELETE)\b", RegexOptions.IgnoreCase)]
    private static partial Regex SqlFiil();

    [GeneratedRegex(@"name:\s*'([^']+)'")]
    private static partial Regex ProjeAdi();
}
