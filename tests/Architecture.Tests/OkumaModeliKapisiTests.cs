using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CarGallery.Architecture.Tests;

/// <summary>
/// `0030` **D8.4** — vitrin okuma modeli SÜZÜLMEMİŞTİR (gizli alanın değeri de oradadır); görünürlük
/// detay sorgusunda uygulanır. Yeni bir okuyucu o kapıyı atlayıp değeri public bir yüzeye taşıyabilir.
/// Bu kapı okuyucuları izin listesine bağlar (AC-35; negatif kanıtı AC-70).
///
/// <para><b>Yöntem (plan P5).</b> Kaynak Roslyn'le ayrıştırılır; yorumlar trivia olduğu için
/// kendiliğinden sayılmaz.</para>
/// <list type="bullet">
/// <item><b>Ad:</b> `UnfilteredOptionalValues` ve `UnfilteredPaintChangeMap` tanımlayıcı belirteçleri.
/// Tanımlayan `Infrastructure/ReadModel/ShowcaseListing.cs`'te yalnız ÜYE TANIMI serbest; aynı
/// dosyada adı okuyan bir ifade ihlaldir (AC-35 AP-08 notu).</item>
/// <item><b>Ham SQL:</b> her dize belirteci (düz, `@`, ham `"""`, interpolasyonun metin parçaları).
/// `showcase_listing_optional_values` geçen her dize ihlaldir. `paint_change_map` hem okuma modeli
/// kolonunun hem ALAN ANAHTARININ adıdır (`VehicleFieldKeys.PaintChangeMap`); düz arama alan anahtarını
/// yakalar. Bu yüzden yalnız TABLO BAĞLAMINDA sayılır: dizeyi kapsayan en yakın deyimde (alan
/// başlatıcısında üye bildiriminde) `showcase_listings` geçen bir dize de varsa ihlaldir.</item>
/// </list>
///
/// <para><b>Bilinen sınır:</b> SQL iki AYRI deyimde parça parça kurulursa (tablo bir değişkende, kolon
/// başka bir deyimde) kapı görmez. Okuma modelinin ham SQL okuyucusu bugün yok; birisi yazarsa adı
/// tablo bağlamıyla aynı deyimde yazmalıdır.</para>
///
/// <para>Migration dosyaları muaf (`/Migrations/`): şema ve anlık görüntü bu adları taşır.</para>
/// </summary>
public sealed partial class OkumaModeliKapisiTests
{
    private static readonly string[] Adlar = ["UnfilteredOptionalValues", "UnfilteredPaintChangeMap"];

    private const string Modul = "src/Modules/VehicleCatalog/VehicleCatalog/";
    private const string Tanimlayan = Modul + "Infrastructure/ReadModel/ShowcaseListing.cs";

    [Fact(DisplayName = "0030/AC-35: süzülmemiş okuma modeli üyeleri yalnız D8.4'ün yerlerinde okunur; tanımlayan dosyada yalnız üye tanımı")]
    public void Okunur_YalnizIzinliYerlerde()
    {
        string[] ihlaller = [.. KaynakAgaclari().SelectMany(agac => AdIhlalleri(agac.Yol, agac.Kok))];

        Assert.True(ihlaller.Length == 0, Mesaj("Süzülmemiş okuma modeli üyesi izin listesi dışında okunuyor", ihlaller));
    }

    [Fact(DisplayName = "0030/AC-35: ham SQL'de showcase_listing_optional_values ve tablo bağlamındaki paint_change_map yalnız D8.4'ün yerlerinde ve migration'larda")]
    public void HamSql_YalnizIzinliYerlerde()
    {
        string[] ihlaller = [.. KaynakAgaclari().SelectMany(agac => SqlIhlalleri(agac.Yol, agac.Kok))];

        Assert.True(ihlaller.Length == 0, Mesaj("Okuma modelinin süzülmemiş kolonu ham SQL'de izin listesi dışında", ihlaller));
    }

    /// <summary>
    /// Kapının ön koşulu: paketin derleyicisi kaynağın dilini ayrıştırabiliyor. Ayrıştırılamayan bir
    /// dosyada belirteçler eksik çıkar ve kapı SESSİZCE yeşil kalırdı.
    /// </summary>
    [Fact(DisplayName = "0030/P5: src/ altındaki her kaynak dosya kapının ayrıştırıcısıyla hatasız ayrıştırılır")]
    public void Ayristirilir_Hatasiz()
    {
        string[] hatalar =
        [
            .. KaynakAgaclari()
                .SelectMany(agac => agac.Agac.GetDiagnostics()
                    .Where(tani => tani.Severity == DiagnosticSeverity.Error)
                    .Select(tani => $"{agac.Yol}: {tani.GetMessage()}"))
        ];

        Assert.True(hatalar.Length == 0, Mesaj("Ayrıştırılamayan kaynak (paketin dil sürümü geride kalmış olabilir)", hatalar));
    }

    internal static IEnumerable<string> AdIhlalleri(string yol, SyntaxNode kok)
    {
        if (IzinliOkuyucu(yol))
        {
            yield break;
        }

        foreach (SyntaxToken belirtec in kok.DescendantTokens())
        {
            // QA 2 BULGU-3: ad dize içinde de aranır — `Include("UnfilteredOptionalValues")`,
            // `EF.Property<T>(x, "UnfilteredPaintChangeMap")` üyeyi tanımlayıcısız okur.
            if (DizeMi(belirtec) && Adlar.FirstOrDefault(ad => belirtec.ValueText.Contains(ad, StringComparison.Ordinal)) is string dizedeki)
            {
                yield return $"{yol}:{Satir(belirtec)} {dizedeki} (dizede)";
                continue;
            }

            if (!belirtec.IsKind(SyntaxKind.IdentifierToken) || !Adlar.Contains(belirtec.ValueText))
            {
                continue;
            }

            // Tanımlayan dosyada yalnız `internal ... UnfilteredX { get; set; }` serbest.
            if (yol == Tanimlayan
                && belirtec.Parent is PropertyDeclarationSyntax ozellik
                && ozellik.Identifier == belirtec)
            {
                continue;
            }

            yield return $"{yol}:{Satir(belirtec)} {belirtec.ValueText}";
        }
    }

    internal static IEnumerable<string> SqlIhlalleri(string yol, SyntaxNode kok)
    {
        if (IzinliOkuyucu(yol))
        {
            yield break;
        }

        // QA 2 BULGU-3: SQL harfe duyarsızdır; arama da öyle.
        const StringComparison Sql = StringComparison.OrdinalIgnoreCase;

        foreach (SyntaxToken belirtec in kok.DescendantTokens().Where(DizeMi))
        {
            string metin = belirtec.ValueText;

            if (metin.Contains("showcase_listing_optional_values", Sql))
            {
                yield return $"{yol}:{Satir(belirtec)} showcase_listing_optional_values";
                continue;
            }

            SyntaxNode? deyim = belirtec.Parent?.AncestorsAndSelf()
                .FirstOrDefault(dugum => dugum is StatementSyntax or MemberDeclarationSyntax);
            bool tabloBaglami = deyim is not null
                && deyim.DescendantTokens().Where(DizeMi).Any(diger => diger.ValueText.Contains("showcase_listings", Sql));

            if (!tabloBaglami)
            {
                continue;
            }

            if (metin.Contains("paint_change_map", Sql))
            {
                yield return $"{yol}:{Satir(belirtec)} paint_change_map (showcase_listings ile aynı deyimde)";
            }
            else if (YildizSecimi().IsMatch(metin))
            {
                // QA 2 BULGU-3: `SELECT *` / `SELECT l.*` süzülmemiş kolonu adını yazmadan okur. İzin listesi
                // dışında bugün `showcase_listings`'e ham SQL yok; kuralın maliyeti yok.
                yield return $"{yol}:{Satir(belirtec)} * (showcase_listings ile aynı deyimde)";
            }
        }
    }

    internal static SyntaxTree Ayristir(string metin) =>
        CSharpSyntaxTree.ParseText(metin, new CSharpParseOptions(LanguageVersion.Latest));

    /// <summary>D8.4'ün üç yeri. Tanımlayan dosya burada DEĞİL: orada yalnız üye tanımı serbest.</summary>
    private static bool IzinliOkuyucu(string yol) =>
        yol.StartsWith(Modul + "Application/Projection/", StringComparison.Ordinal)
        || yol == Modul + "Application/Detail/ShowcaseListingDetailQueries.cs"
        || yol == Modul + "Infrastructure/Configurations/ShowcaseListingConfiguration.cs";

    private static bool DizeMi(SyntaxToken belirtec) =>
        belirtec.Kind() is SyntaxKind.StringLiteralToken
            or SyntaxKind.Utf8StringLiteralToken
            or SyntaxKind.SingleLineRawStringLiteralToken
            or SyntaxKind.MultiLineRawStringLiteralToken
            or SyntaxKind.Utf8SingleLineRawStringLiteralToken
            or SyntaxKind.Utf8MultiLineRawStringLiteralToken
            or SyntaxKind.InterpolatedStringTextToken;

    private static int Satir(SyntaxToken belirtec) => belirtec.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

    private static IEnumerable<(string Yol, SyntaxTree Agac, SyntaxNode Kok)> KaynakAgaclari() =>
        SolutionLayout.SourceFiles()
            .Select(dosya => (Yol: SolutionLayout.Relative(dosya), Dosya: dosya))
            .Where(dosya => !dosya.Yol.Contains("/Migrations/", StringComparison.Ordinal))
            .Select(dosya =>
            {
                SyntaxTree agac = Ayristir(File.ReadAllText(dosya.Dosya));
                return (dosya.Yol, agac, agac.GetRoot());
            });

    private static string Mesaj(string baslik, string[] satirlar) =>
        $"{baslik} (`0030` D8.4):\n  {string.Join("\n  ", satirlar)}";

    [System.Text.RegularExpressions.GeneratedRegex(@"\bSELECT\s+(DISTINCT\s+)?(\w+\.)?\*", System.Text.RegularExpressions.RegexOptions.IgnoreCase)]
    private static partial System.Text.RegularExpressions.Regex YildizSecimi();
}
