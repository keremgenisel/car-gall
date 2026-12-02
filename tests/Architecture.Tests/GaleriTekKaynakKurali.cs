using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CarGallery.Architecture.Tests;

/// <summary>
/// `0036` **AC-20** (D7, CLARIFY B3) — galeri profilinin alan kuralları yalnız <c>Gallery</c>'de yaşar: komut onları
/// <c>Gallery.ValidateProfile</c> ile erken çağırır, kopyalamaz. Sözdizim taraması (Roslyn), sabit iki dosya.
///
/// <para><b>Bilinen sınırlar (D7 Bedel, baştan):</b> (i)/(ii) çağrının VARLIĞINI ölçer, sonucunun kullanıldığını değil
/// (`0035` N4). Başka dosyaya taşınmış kopya görülmez. Dize taraması yalnız tam sabitleri görür: dizeyi parçalayan
/// (<c>"gallery" + ".…"</c>) ya da başka bir sabitten okuyan kopya görülmez. Bu tek genişletme turuydu; bundan sonra
/// kaçan biçim bilinen sınırdır, yalnız yanlış kırmızı düzeltilir (PM, 2026-12-02).</para>
/// </summary>
internal static class GaleriTekKaynakKurali
{
    internal const string Yontem = "ValidateProfile";

    /// <summary>Profilin altı alan hata sabiti (<c>Gallery</c>'deki adlarıyla).</summary>
    internal static readonly string[] Sabitler =
    [
        "CommercialNameRequired",
        "CommercialNameTooLong",
        "TaxNumberTooLong",
        "TradeRegistryNumberTooLong",
        "DisplayNameTooLong",
        "DefaultLocaleDisplayNameRequired",
    ];

    /// <summary>Komutta geçmemesi gereken alan adı dizeleri.</summary>
    internal static readonly string[] AlanDizeleri = ["commercialName", "taxNumber", "tradeRegistryNumber"];

    private const string KodOneki = "gallery.";

    /// <summary>(i) <c>Gallery</c>'ye nitelikli <c>ValidateProfile(</c> çağrısı var (<c>Gallery.</c> ya da tam nitelikli <c>….Domain.Gallery.</c>).</summary>
    internal static bool NitelikliCagriVar(string metin) =>
        Kok(metin).DescendantNodes().OfType<InvocationExpressionSyntax>().Any(cagri =>
            cagri.Expression is MemberAccessExpressionSyntax erisim
            && erisim.Name.Identifier.Text == Yontem
            && SonAd(erisim.Expression) == "Gallery");

    /// <summary>(i) dosyada <c>ValidateProfile</c> adlı yöntem ya da yerel işlev bildirilmiş mi.</summary>
    internal static bool AyniAdliBildirimVar(string metin) =>
        Kok(metin).DescendantNodes().Any(dugum => dugum switch
        {
            MethodDeclarationSyntax yontem => yontem.Identifier.Text == Yontem,
            LocalFunctionStatementSyntax islev => islev.Identifier.Text == Yontem,
            _ => false,
        });

    /// <summary>(ii) <c>ValidateProfile(</c> çağrısı <c>UpdateProfile</c> yönteminin gövdesinde mi.</summary>
    internal static bool UpdateProfileCagiriyor(string metin) =>
        Kok(metin).DescendantNodes().OfType<MethodDeclarationSyntax>()
            .Where(yontem => yontem.Identifier.Text == "UpdateProfile")
            .Any(yontem => yontem.DescendantNodes().OfType<InvocationExpressionSyntax>().Any(cagri => CagrilanAd(cagri) == Yontem));

    /// <summary>(iii) altı sabitten <c>IdentifierName</c> olarak geçenler (çıplak, takma adlı ya da tam nitelikli).</summary>
    internal static IReadOnlyList<string> GecenSabitler(string metin) =>
        [.. Kok(metin).DescendantNodes().OfType<IdentifierNameSyntax>()
            .Select(isim => isim.Identifier.Text)
            .Where(ad => Sabitler.Contains(ad, StringComparer.Ordinal))
            .Distinct(StringComparer.Ordinal)];

    /// <summary>(iv) <c>"gallery.</c> ile başlayan ya da alan adı dizesine eşit dize sabitleri.</summary>
    internal static IReadOnlyList<string> GecenDizeler(string metin) =>
        [.. Kok(metin).DescendantNodes().OfType<LiteralExpressionSyntax>()
            .Where(sabit => sabit.IsKind(SyntaxKind.StringLiteralExpression))
            .Select(sabit => sabit.Token.ValueText)
            .Where(deger => deger.StartsWith(KodOneki, StringComparison.Ordinal) || AlanDizeleri.Contains(deger, StringComparer.Ordinal))
            .Distinct(StringComparer.Ordinal)];

    private static SyntaxNode Kok(string metin) => CSharpSyntaxTree.ParseText(metin).GetRoot();

    private static string? CagrilanAd(InvocationExpressionSyntax cagri) => cagri.Expression switch
    {
        IdentifierNameSyntax isim => isim.Identifier.Text,
        MemberAccessExpressionSyntax erisim => erisim.Name.Identifier.Text,
        _ => null,
    };

    private static string? SonAd(ExpressionSyntax ifade) => ifade switch
    {
        IdentifierNameSyntax isim => isim.Identifier.Text,
        MemberAccessExpressionSyntax erisim => erisim.Name.Identifier.Text,
        AliasQualifiedNameSyntax takma => takma.Name.Identifier.Text,
        _ => null,
    };
}
