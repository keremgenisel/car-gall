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
/// <para><b>Lambda ve <c>out</c> (QA 2 BULGU-4):</b> kirli alıcılı ya da kirli argümanlı çağrıya geçen lambdanın
/// parametreleri (LINQ dahil), yerel lambda değişkeni çağrısında karşılık gelen parametre ve kirli argümanlı çağrının
/// <c>out</c> argümanı kirlenir. QA 2 N1/N2: <c>ref</c> argümanı <c>out</c> gibi; kirli çağrıya geçen yöntem grubu
/// (<c>Any(Gecersiz)</c>) lambda gibi.</para>
///
/// <para><b>Karşılaştırma:</b> <c>&lt;</c>, <c>&lt;=</c>, <c>&gt;</c>, <c>&gt;=</c>, <c>==</c>, <c>!=</c> (bir işleneni kirli);
/// ilişkisel desen (<c>is &lt; 1900</c>, <c>or</c>, <c>switch</c> kolu, özellik deseni <c>{ ModelYear: &lt; 1900 }</c>):
/// yönettiği ifade ya da özellik adı kirli; <c>Math.Clamp/Max/Min</c>: bir argümanı kirli. <c>is null</c>,
/// <c>== null</c> ve <c>!= null</c> karşılaştırma değildir (QA 2 N3; <c>== 0</c> karşılaştırmadır).</para>
///
/// <para><b>Sınır (Bedel):</b> akış dosyayı aşmaz; başka tipin alanı ya da özelliği üzerinden geçen değer görülmez.
/// Karşılaştırma olmayan biçimler de görülmez: daraltan dönüşüm (<c>checked((uint)km)</c> eksi km'de istisna atar) ve
/// küme üyeliği (<c>Enumerable.Range(1900, 301).Contains(yil)</c>). Ad tabanlı olduğu için aynı adı taşıyan ilgisiz bir
/// yerel de kirlenir (kırmızıya eğilimli).</para>
/// </summary>
internal static class KomutKarsilastirmaKurali
{
    private static readonly string[] Tohumlar = ["ModelYear", "MileageKilometers"];

    private static readonly string[] MathYontemleri = ["Clamp", "Max", "Min"];

    /// <summary>Metindeki kopya karşılaştırmaların satırları ("satır: düğüm").</summary>
    internal static IReadOnlyList<string> Tara(string metin)
    {
        SyntaxNode kok = CSharpSyntaxTree.ParseText(metin).GetRoot();
        HashSet<string> kirli = new(StringComparer.Ordinal);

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
                BinaryExpressionSyntax ikili when IliskiselMi(ikili) && !NullKarsilastirmasi(ikili) => Kirli(ikili.Left, kirli) || Kirli(ikili.Right, kirli),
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

    /// <summary>Metinde <c>Vehicle.{yontem}(…)</c> çağrısı var mı (AC-18 (ii), sözdizim ağacında).</summary>
    internal static bool AgregatCagrisiVar(string metin, string yontem) =>
        CSharpSyntaxTree.ParseText(metin).GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>().Any(cagri =>
            cagri.Expression is MemberAccessExpressionSyntax
            {
                Expression: IdentifierNameSyntax { Identifier.Text: "Vehicle" },
            } erisim
            && erisim.Name.Identifier.Text == yontem);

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
                    LambdalariKirlet(kok, cagri, kirli);
                    OutArgumanlariKirlet(cagri, kirli);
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

        foreach (ParameterListSyntax liste in ParametreListeleri(kok, ad))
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

    /// <summary>Aynı dosyada bu adı taşıyan yöntem ve yerel işlevlerin parametre listeleri.</summary>
    private static IEnumerable<ParameterListSyntax> ParametreListeleri(SyntaxNode kok, string ad) =>
        kok.DescendantNodes().Select(dugum => dugum switch
        {
            MethodDeclarationSyntax yontem when yontem.Identifier.Text == ad => yontem.ParameterList,
            LocalFunctionStatementSyntax islev when islev.Identifier.Text == ad => islev.ParameterList,
            _ => null,
        }).OfType<ParameterListSyntax>();

    /// <summary>
    /// QA 2 BULGU-4 — lambda akışı: çağrının alıcısı ya da bir argümanı kirliyse argüman olarak geçen her lambdanın
    /// parametreleri kirlenir (LINQ: <c>new[] { yil }.Any(y =&gt; y &lt; 1900)</c>). Adı bir yerel lambdaya bağlı çağrıda
    /// (<c>Func&lt;int, bool&gt; f = y =&gt; …; f(yil)</c>) kirli argümana karşılık gelen lambda parametresi kirlenir.
    /// </summary>
    private static void LambdalariKirlet(SyntaxNode kok, InvocationExpressionSyntax cagri, HashSet<string> kirli)
    {
        bool aliciKirli = cagri.Expression is MemberAccessExpressionSyntax erisim && Kirli(erisim.Expression, kirli);
        bool argumanKirli = cagri.ArgumentList.Arguments.Any(arguman => arguman.Expression is not LambdaExpressionSyntax && Kirli(arguman.Expression, kirli));

        if (aliciKirli || argumanKirli)
        {
            foreach (LambdaExpressionSyntax lambda in cagri.ArgumentList.Arguments.Select(arguman => arguman.Expression).OfType<LambdaExpressionSyntax>())
            {
                foreach (string ad in LambdaParametreleri(lambda))
                {
                    kirli.Add(ad);
                }
            }

            // QA 2 N2 — yöntem grubu argümanı lambda gibi: aynı dosyadaki yöntemin/yerel işlevin parametreleri kirlenir
            // (new[] { yil }.Any(Gecersiz)).
            foreach (string grup in cagri.ArgumentList.Arguments.Select(arguman => arguman.Expression).OfType<IdentifierNameSyntax>().Select(isim => isim.Identifier.Text))
            {
                foreach (ParameterListSyntax liste in ParametreListeleri(kok, grup))
                {
                    foreach (ParameterSyntax parametre in liste.Parameters)
                    {
                        kirli.Add(parametre.Identifier.Text);
                    }
                }
            }
        }

        if (cagri.Expression is not IdentifierNameSyntax isim)
        {
            return;
        }

        foreach (LambdaExpressionSyntax lambda in kok.DescendantNodes().OfType<VariableDeclaratorSyntax>()
            .Where(bildirim => bildirim.Identifier.Text == isim.Identifier.Text)
            .Select(bildirim => bildirim.Initializer?.Value).OfType<LambdaExpressionSyntax>())
        {
            string[] parametreler = [.. LambdaParametreleri(lambda)];
            for (int sira = 0; sira < cagri.ArgumentList.Arguments.Count && sira < parametreler.Length; sira++)
            {
                if (Kirli(cagri.ArgumentList.Arguments[sira].Expression, kirli))
                {
                    kirli.Add(parametreler[sira]);
                }
            }
        }
    }

    private static IEnumerable<string> LambdaParametreleri(LambdaExpressionSyntax lambda) => lambda switch
    {
        SimpleLambdaExpressionSyntax tek => [tek.Parameter.Identifier.Text],
        ParenthesizedLambdaExpressionSyntax cok => cok.ParameterList.Parameters.Select(parametre => parametre.Identifier.Text),
        _ => [],
    };

    /// <summary>
    /// QA 2 BULGU-4 — <c>out</c> akışı: kirli argümanlı bir çağrının <c>out</c> argümanı (değişken ya da bildirim) kirlenir.
    /// QA 2 N1: <c>ref</c> argümanı da yazılabilir olduğu için aynı biçimde kirlenir.
    /// </summary>
    private static void OutArgumanlariKirlet(InvocationExpressionSyntax cagri, HashSet<string> kirli)
    {
        SeparatedSyntaxList<ArgumentSyntax> argumanlar = cagri.ArgumentList.Arguments;
        if (!argumanlar.Any(arguman => !Yazilabilir(arguman) && Kirli(arguman.Expression, kirli)))
        {
            return;
        }

        foreach (ArgumentSyntax cikti in argumanlar.Where(Yazilabilir))
        {
            foreach (string ad in Hedefler(cikti.Expression))
            {
                kirli.Add(ad);
            }
        }
    }

    private static bool Yazilabilir(ArgumentSyntax arguman) =>
        arguman.RefKindKeyword.IsKind(SyntaxKind.OutKeyword) || arguman.RefKindKeyword.IsKind(SyntaxKind.RefKeyword);

    /// <summary>Atama ya da ayrıştırma hedefindeki adlar (<c>x</c>, <c>this.x</c>, <c>(a, b)</c>, <c>var (a, b)</c>).</summary>
    private static IEnumerable<string> Hedefler(SyntaxNode hedef) =>
        hedef.DescendantNodesAndSelf().Select(dugum => dugum switch
        {
            IdentifierNameSyntax isim when isim.Parent is not MemberAccessExpressionSyntax { Expression: var sol } || sol != isim => isim.Identifier.Text,
            SingleVariableDesignationSyntax tanim => tanim.Identifier.Text,
            _ => null,
        }).OfType<string>();

    /// <summary>
    /// İfade kirli mi: tohum adı her yerde (büyük/küçük harf duyarsız; <c>request.ModelYear</c>, <c>modelYear</c>) ya da
    /// türemiş bir ad DEĞİŞKEN olarak (sıra duyarlı; üye erişiminin adı değil: <c>vin.Error.Code</c>'daki <c>Code</c>,
    /// <c>code</c> parametresi değildir).
    /// </summary>
    private static bool Kirli(SyntaxNode ifade, HashSet<string> kirli) =>
        ifade.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().Any(isim =>
            Tohumlar.Contains(isim.Identifier.Text, StringComparer.OrdinalIgnoreCase)
            || (kirli.Contains(isim.Identifier.Text) && !UyeAdi(isim)));

    private static bool UyeAdi(IdentifierNameSyntax isim) =>
        isim.Parent is MemberAccessExpressionSyntax erisim && erisim.Name == isim;

    private static bool IliskiselMi(BinaryExpressionSyntax ikili) =>
        ikili.Kind() is SyntaxKind.LessThanExpression or SyntaxKind.LessThanOrEqualExpression
            or SyntaxKind.GreaterThanExpression or SyntaxKind.GreaterThanOrEqualExpression
            or SyntaxKind.EqualsExpression or SyntaxKind.NotEqualsExpression;

    /// <summary>QA 2 N3 — <c>x == null</c> / <c>x != null</c> eksik alan denetimidir (<c>is null</c> gibi), kural kopyası değil.</summary>
    private static bool NullKarsilastirmasi(BinaryExpressionSyntax ikili) =>
        ikili.Kind() is SyntaxKind.EqualsExpression or SyntaxKind.NotEqualsExpression
        && (NullMu(ikili.Left) || NullMu(ikili.Right));

    private static bool NullMu(ExpressionSyntax ifade)
    {
        while (ifade is ParenthesizedExpressionSyntax ayrac)
        {
            ifade = ayrac.Expression;
        }

        return ifade.IsKind(SyntaxKind.NullLiteralExpression);
    }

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
