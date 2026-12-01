using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CarGallery.Architecture.Tests;

/// <summary>
/// `0035` **AC-18 (i)** (CLARIFY B5, PM kararı (a)) — model yılı/kilometre kuralının kopyasını arar: değeri bu iki
/// addan ya da onlardan türeyen bir addan gelen bir <b>karşılaştırma</b>.
///
/// <para><b>Kirlenme (dosya içinde, sabit noktaya kadar):</b> tohum, adı <c>ModelYear</c> ya da
/// <c>MileageKilometers</c> olan (büyük/küçük harf duyarsız) her ad. Kirli bir ifadeden değer alan yerel değişken,
/// atama hedefi, ayrıştırma (deconstruction) hedefi, desen tanımı ve <c>foreach</c> değişkeni kirlenir. Aynı dosyada
/// tanımlı bir yönteme ya da yerel işleve kirli bir argüman geçirilirse karşılık gelen parametre kirlenir (yardımcı
/// yöntem: <c>bool Gecersiz(int y) =&gt; y &lt; 1900</c>).</para>
///
/// <para><b>Karşılaştırma:</b> <c>&lt;</c>, <c>&lt;=</c>, <c>&gt;</c>, <c>&gt;=</c> (bir işleneni kirli);
/// ilişkisel desen (<c>is &lt; 1900</c>, <c>or</c>, <c>switch</c> kolu, özellik deseni <c>{ ModelYear: &lt; 1900 }</c>):
/// yönettiği ifade ya da özellik adı kirli; <c>Math.Clamp/Max/Min</c>: bir argümanı kirli. <c>is null</c> karşılaştırma
/// değildir.</para>
///
/// <para><b>Sınır (Bedel):</b> akış dosyayı aşmaz; başka tipin alanı ya da özelliği üzerinden geçen değer, ad tabanlı
/// olduğu için aynı adı taşıyan ilgisiz bir yerel de kirlenir (kırmızıya eğilimli).</para>
/// </summary>
internal static class KomutKarsilastirmaKurali
{
    private static readonly string[] Tohumlar = ["ModelYear", "MileageKilometers"];

    private static readonly string[] MathYontemleri = ["Clamp", "Max", "Min"];

    /// <summary>Metindeki kopya karşılaştırmaların satırları ("satır: düğüm").</summary>
    internal static IReadOnlyList<string> Tara(string metin)
    {
        SyntaxNode kok = CSharpSyntaxTree.ParseText(metin).GetRoot();
        HashSet<string> kirli = new(Tohumlar, StringComparer.OrdinalIgnoreCase);

        bool degisti;
        do
        {
            int once = kirli.Count;
            Yay(kok, kirli);
            degisti = kirli.Count != once;
        }
        while (degisti);

        List<string> bulgular = [];
        foreach (SyntaxNode dugum in kok.DescendantNodes())
        {
            bool kopya = dugum switch
            {
                BinaryExpressionSyntax ikili when IliskiselMi(ikili) => Kirli(ikili.Left, kirli) || Kirli(ikili.Right, kirli),
                RelationalPatternSyntax desen => DesenKirli(desen, kirli),
                InvocationExpressionSyntax cagri when MathCagrisi(cagri) => cagri.ArgumentList.Arguments.Any(arguman => Kirli(arguman.Expression, kirli)),
                _ => false,
            };

            if (kopya)
            {
                bulgular.Add($"{dugum.GetLocation().GetLineSpan().StartLinePosition.Line + 1}: {dugum}");
            }
        }

        return bulgular;
    }

    /// <summary>Metinde <c>Vehicle.ValidateCoreValues(…)</c> çağrısı var mı (AC-18 (ii), sözdizim ağacında).</summary>
    internal static bool AgregatCagrisiVar(string metin) =>
        CSharpSyntaxTree.ParseText(metin).GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>().Any(cagri =>
            cagri.Expression is MemberAccessExpressionSyntax
            {
                Expression: IdentifierNameSyntax { Identifier.Text: "Vehicle" },
                Name.Identifier.Text: "ValidateCoreValues",
            });

    private static void Yay(SyntaxNode kok, HashSet<string> kirli)
    {
        foreach (SyntaxNode dugum in kok.DescendantNodes())
        {
            switch (dugum)
            {
                case VariableDeclaratorSyntax { Initializer: { } baslangic } bildirim when Kirli(baslangic.Value, kirli):
                    kirli.Add(bildirim.Identifier.Text);
                    break;
                case AssignmentExpressionSyntax atama when Kirli(atama.Right, kirli):
                    foreach (string ad in Hedefler(atama.Left))
                    {
                        kirli.Add(ad);
                    }

                    break;
                case IsPatternExpressionSyntax desen when Kirli(desen.Expression, kirli):
                    foreach (SingleVariableDesignationSyntax tanim in desen.Pattern.DescendantNodesAndSelf().OfType<SingleVariableDesignationSyntax>())
                    {
                        kirli.Add(tanim.Identifier.Text);
                    }

                    break;
                case ForEachStatementSyntax dongu when Kirli(dongu.Expression, kirli):
                    kirli.Add(dongu.Identifier.Text);
                    break;
                case ForEachVariableStatementSyntax dongu when Kirli(dongu.Expression, kirli):
                    foreach (string ad in Hedefler(dongu.Variable))
                    {
                        kirli.Add(ad);
                    }

                    break;
                case InvocationExpressionSyntax cagri:
                    ParametreleriKirlet(kok, cagri, kirli);
                    break;
            }
        }
    }

    /// <summary>Aynı dosyada adı ve argüman sayısı tutan yöntem/yerel işlevlerin, kirli argümana karşılık gelen parametreleri.</summary>
    private static void ParametreleriKirlet(SyntaxNode kok, InvocationExpressionSyntax cagri, HashSet<string> kirli)
    {
        string? ad = cagri.Expression switch
        {
            IdentifierNameSyntax isim => isim.Identifier.Text,
            MemberAccessExpressionSyntax erisim => erisim.Name.Identifier.Text,
            _ => null,
        };

        if (ad is null)
        {
            return;
        }

        SeparatedSyntaxList<ArgumentSyntax> argumanlar = cagri.ArgumentList.Arguments;
        IEnumerable<ParameterListSyntax> listeler = kok.DescendantNodes().Select(dugum => dugum switch
        {
            MethodDeclarationSyntax yontem when yontem.Identifier.Text == ad => yontem.ParameterList,
            LocalFunctionStatementSyntax islev when islev.Identifier.Text == ad => islev.ParameterList,
            _ => null,
        }).OfType<ParameterListSyntax>();

        foreach (ParameterListSyntax liste in listeler)
        {
            for (int sira = 0; sira < argumanlar.Count && sira < liste.Parameters.Count; sira++)
            {
                ArgumentSyntax arguman = argumanlar[sira];
                ParameterSyntax parametre = arguman.NameColon is { } adli
                    ? liste.Parameters.FirstOrDefault(aday => aday.Identifier.Text == adli.Name.Identifier.Text) ?? liste.Parameters[sira]
                    : liste.Parameters[sira];

                if (Kirli(arguman.Expression, kirli))
                {
                    kirli.Add(parametre.Identifier.Text);
                }
            }
        }
    }

    /// <summary>Atama ya da ayrıştırma hedefindeki adlar (<c>x</c>, <c>this.x</c>, <c>(a, b)</c>, <c>var (a, b)</c>).</summary>
    private static IEnumerable<string> Hedefler(SyntaxNode hedef) =>
        hedef.DescendantNodesAndSelf().Select(dugum => dugum switch
        {
            IdentifierNameSyntax isim when isim.Parent is not MemberAccessExpressionSyntax { Expression: var sol } || sol != isim => isim.Identifier.Text,
            SingleVariableDesignationSyntax tanim => tanim.Identifier.Text,
            _ => null,
        }).OfType<string>();

    private static bool Kirli(SyntaxNode ifade, HashSet<string> kirli) =>
        ifade.DescendantNodesAndSelf().Any(dugum => dugum switch
        {
            IdentifierNameSyntax isim => kirli.Contains(isim.Identifier.Text),
            _ => false,
        });

    private static bool IliskiselMi(BinaryExpressionSyntax ikili) =>
        ikili.Kind() is SyntaxKind.LessThanExpression or SyntaxKind.LessThanOrEqualExpression
            or SyntaxKind.GreaterThanExpression or SyntaxKind.GreaterThanOrEqualExpression;

    private static bool MathCagrisi(InvocationExpressionSyntax cagri) =>
        cagri.Expression is MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.Text: "Math" } } erisim
        && MathYontemleri.Contains(erisim.Name.Identifier.Text);

    /// <summary>İlişkisel desenin yönettiği ifade ya da bağlı olduğu özellik adı kirli mi.</summary>
    private static bool DesenKirli(RelationalPatternSyntax desen, HashSet<string> kirli)
    {
        foreach (SyntaxNode ata in desen.Ancestors())
        {
            switch (ata)
            {
                case SubpatternSyntax alt when alt.ExpressionColon is { } ad && Kirli(ad.Expression, kirli):
                    return true;
                case IsPatternExpressionSyntax ise:
                    return Kirli(ise.Expression, kirli);
                case SwitchExpressionSyntax anahtar:
                    return Kirli(anahtar.GoverningExpression, kirli);
                case SwitchStatementSyntax deyim:
                    return Kirli(deyim.Expression, kirli);
                case StatementSyntax or MemberDeclarationSyntax:
                    return false;
            }
        }

        return false;
    }
}
