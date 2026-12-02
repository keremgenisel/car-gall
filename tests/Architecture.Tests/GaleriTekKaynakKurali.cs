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
/// (<c>"gallery" + ".…"</c>) ya da başka bir sabitten okuyan kopya görülmez; ara değerli dize (<c>$"commercialName"</c>)
/// görülmez; <c>"gallery.</c> önek yasağı ilgisiz bir dizeyi (ör. günlük iletisi) de işaretler (QA 2, PM kararı
/// 2026-12-02: ikisi de düzeltilmez). Bu tek genişletme turuydu; bundan sonra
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

    /// <summary>
    /// (i) <c>Gallery</c>'ye çözülen bir <c>ValidateProfile(</c> çağrısı var: <c>Gallery.</c>, tam nitelikli
    /// <c>….Domain.Gallery.</c>, dosyanın <c>using X = …Gallery;</c> takma adıyla <c>X.</c>, ya da dosyada
    /// <c>using static …Gallery;</c> varken niteliksiz çağrı (QA 2 BULGU-2, yanlış kırmızıydı). Aynı adlı yerel bildirim
    /// <see cref="AyniAdliBildirimVar"/> ile ayrıca kırmızıdır; niteliksiz çağrı o zaman yereli çağırır.
    /// </summary>
    internal static bool NitelikliCagriVar(string metin)
    {
        SyntaxNode kok = Kok(metin);
        UsingDirectiveSyntax[] usinglar = [.. kok.DescendantNodes().OfType<UsingDirectiveSyntax>()];
        HashSet<string> galeriAdlari = new(StringComparer.Ordinal) { "Gallery" };

        foreach (UsingDirectiveSyntax kullanim in usinglar.Where(kullanim => kullanim.Alias is not null && GaleriTipi(kullanim.Name)))
        {
            galeriAdlari.Add(kullanim.Alias!.Name.Identifier.Text);
        }

        bool statikGaleri = usinglar.Any(kullanim => kullanim.StaticKeyword.IsKind(SyntaxKind.StaticKeyword) && GaleriTipi(kullanim.Name));

        return kok.DescendantNodes().OfType<InvocationExpressionSyntax>().Any(cagri => cagri.Expression switch
        {
            MemberAccessExpressionSyntax erisim => erisim.Name.Identifier.Text == Yontem && SonAd(erisim.Expression) is { } ad && galeriAdlari.Contains(ad),
            IdentifierNameSyntax isim => statikGaleri && isim.Identifier.Text == Yontem,
            _ => false,
        });
    }

    /// <summary>Using'deki ad <c>Gallery</c> tipine mi işaret ediyor (son parçası <c>Gallery</c>).</summary>
    private static bool GaleriTipi(NameSyntax? ad) => ad switch
    {
        IdentifierNameSyntax isim => isim.Identifier.Text == "Gallery",
        QualifiedNameSyntax nitelikli => nitelikli.Right.Identifier.Text == "Gallery",
        AliasQualifiedNameSyntax takma => takma.Name.Identifier.Text == "Gallery",
        _ => false,
    };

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
