using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CarGallery.Architecture.Tests;

/// <summary>
/// `0030` **D3** · AC-67 (QA 2 BULGU-4) — "alanın vitrin kanalı var mı" kararı TEK yerde:
/// `VehicleFieldDefinitions.HasShowcaseChannel`. Kararı yeniden kuran bir desen — `LocalizedText` ve `PartMap`
/// tiplerini birlikte sayan bir `or` örüntüsü ya da `||` ifadesi — başka bir dosyada ikinci bir karar yeri
/// doğurur; biri genişleyip öbürü kalınca yazma ucu "Görünür"e izin verir, vitrin hiçbir şey göstermez.
///
/// <para>`IsLocaleSafeAtRest` (projektör) bu kapının konusu DEĞİL: o yalnız `LocalizedText`'in metin kanalını
/// söyler; `PartMap`'in tipli kanalı ayrıdır (`PaintChangeRowsOf`). İkisinin ayrışma riski yorumlarda yazılı.</para>
/// </summary>
public sealed class VitrinKanaliKapisiTests
{
    private const string KararYeri = "src/Modules/VehicleCatalog/VehicleCatalog/Domain/VehicleFieldDefinitions.cs";

    [Fact(DisplayName = "0030/AC-67 (QA 2 BULGU-4): LocalizedText ile PartMap'i birlikte sayan desen yalnız VehicleFieldDefinitions.HasShowcaseChannel'da; VitrinTipKapisiTests'te 'FieldValueKind.LocalizedText or' yok")]
    public void TekYerde_VitrinKanaliKarari()
    {
        string[] ihlaller =
        [
            .. SolutionLayout.SourceFiles().Concat(SolutionLayout.TestFiles())
                .Select(dosya => (Yol: SolutionLayout.Relative(dosya), Dosya: dosya))
                .Where(dosya => dosya.Yol != KararYeri && !dosya.Yol.StartsWith("tests/Architecture.Tests/", StringComparison.Ordinal))
                .SelectMany(dosya => Ihlaller(dosya.Yol, File.ReadAllText(dosya.Dosya)))
        ];

        Assert.True(ihlaller.Length == 0, $"Vitrin kanalı kararı ikinci bir yerde kuruluyor (`0030` D3):\n  {string.Join("\n  ", ihlaller)}");
    }

    [Fact(DisplayName = "0030/AC-67: kararın tek yeri gerçekten LocalizedText ve PartMap desenini taşıyor (kapı boş geçmiyor)")]
    public void Tasir_KararYeri()
    {
        string metin = File.ReadAllText(Path.Combine(SolutionLayout.Root, KararYeri));

        Assert.NotEmpty(Ihlaller(KararYeri, metin));
    }

    /// <summary>
    /// Bir `or` örüntüsü ya da `||` ifadesi: içinde hem `FieldValueKind.LocalizedText` hem
    /// `FieldValueKind.PartMap` geçiyorsa karar yeniden kuruluyor demektir. Yorumlar sayılmaz (Roslyn).
    /// </summary>
    internal static IEnumerable<string> Ihlaller(string yol, string metin)
    {
        SyntaxNode kok = OkumaModeliKapisiTests.Ayristir(metin).GetRoot();

        IEnumerable<SyntaxNode> adaylar = kok.DescendantNodes().Where(dugum =>
            (dugum is BinaryPatternSyntax desen && desen.OperatorToken.IsKind(SyntaxKind.OrKeyword))
            || (dugum is BinaryExpressionSyntax ifade && ifade.IsKind(SyntaxKind.LogicalOrExpression)));

        foreach (SyntaxNode aday in adaylar.Where(aday => aday.Parent is not (BinaryPatternSyntax or BinaryExpressionSyntax)))
        {
            string[] uyeler = [.. aday.DescendantNodes().OfType<MemberAccessExpressionSyntax>().Select(erisim => erisim.ToString())];
            if (uyeler.Contains("FieldValueKind.LocalizedText") && uyeler.Contains("FieldValueKind.PartMap"))
            {
                yield return $"{yol}:{aday.GetLocation().GetLineSpan().StartLinePosition.Line + 1} {aday}";
            }
        }
    }
}
