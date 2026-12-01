using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CarGallery.Architecture.Tests;

/// <summary>
/// `0034` D9 (A) — doküman yorumunun SÖZDİZİMİ kuralları, Roslyn trivia'sıyla. Satır sezgisi değil: yorumun hangi
/// belirtece bağlandığını derleyicinin ayrıştırıcısı söyler.
///
/// <para>Beş kural:
/// A1 bir üyede en çok bir <c>&lt;summary&gt;</c> (<c>&lt;inheritdoc/&gt;</c> da özet sayılır);
/// A2 <c>&lt;summary&gt;</c>/<c>&lt;remarks&gt;</c> dışında üst düzey <c>&lt;para&gt;</c> yok;
/// A3 doküman yorumu yalnız üye bildiriminde ya da konumsal kayıt parametresinde;
/// A4 yorum ile üye arasında boş satır ya da önişlemci yönergesi yok;
/// A5 <c>&lt;param name&gt;</c> üyenin bir parametresini adlandırır.</para>
///
/// <para>Çekirdek dosya yolundan bağımsızdır (yol + metin): aynı kurallar bugünkü ağaçta, `git show` ile okunan
/// geçmiş bir sürümde ve sabotaj klasöründe aynı biçimde koşar.</para>
/// </summary>
internal static class YorumKurallari
{
    private static readonly CSharpParseOptions Ayristirma = CSharpParseOptions.Default
        .WithDocumentationMode(DocumentationMode.Parse)
        .WithLanguageVersion(LanguageVersion.Preview);

    internal static IReadOnlyList<string> Denetle(string yol, string metin)
    {
        SyntaxTree agac = CSharpSyntaxTree.ParseText(metin, Ayristirma, yol);
        SyntaxNode kok = agac.GetRoot();
        List<string> bulgular = [];
        HashSet<SyntaxToken> gorulen = [];

        foreach (SyntaxTrivia yorum in kok.DescendantTrivia(descendIntoTrivia: false).Where(DokumanYorumuMu))
        {
            SyntaxToken belirtec = yorum.Token;
            if (!gorulen.Add(belirtec))
            {
                continue;
            }

            int satir = agac.GetLineSpan(yorum.Span).StartLinePosition.Line + 1;
            SyntaxNode? sahip = Sahip(belirtec);
            string ad = sahip is null ? $"'{belirtec.Text}'" : Ad(sahip);
            SyntaxTrivia[] yorumlar = [.. belirtec.LeadingTrivia.Where(DokumanYorumuMu)];
            DocumentationCommentTriviaSyntax[] yapilar =
                [.. yorumlar.Select(y => y.GetStructure()).OfType<DocumentationCommentTriviaSyntax>()];

            // A3 — yorumun bağlandığı şey bir üye değil (ifade, erişimci, ad alanı, yerel işlev…).
            if (sahip is null)
            {
                bulgular.Add($"{yol}:{satir}  A3 doküman yorumu bir üye bildiriminde değil ({belirtec.Parent?.Kind()} '{belirtec.Text}')");
                continue;
            }

            // A1 — tek özet.
            int ozet = yapilar.Sum(y => UstDuzey(y).Count(ad => ad is "summary" or "inheritdoc"));
            if (ozet > 1)
            {
                bulgular.Add($"{yol}:{satir}  A1 {ad} üstünde {ozet} özet (<summary>/<inheritdoc/>): bir üyenin yorumu öksüz kalmış");
            }

            // A2 — üst düzey <para>.
            if (yapilar.Any(y => UstDuzey(y).Contains("para")))
            {
                bulgular.Add($"{yol}:{satir}  A2 {ad} yorumunda <summary>/<remarks> dışında üst düzey <para>");
            }

            // A4 — ilk doküman yorumundan üyeye kadar boş satır ya da yönerge. `///` yorumu kendi satır sonunu
            // taşır (`/** */` taşımaz); ardından gelen satır sonu (araya yalnız boşluk girmişse) boş bir satırdır. `//` yorumunun
            // kendi satır sonu boş satır sayılmaz.
            SyntaxTrivia[] ara = [.. belirtec.LeadingTrivia.SkipWhile(t => !DokumanYorumuMu(t))];
            bool satirBasi = false;
            bool bosSatir = false;
            foreach (SyntaxTrivia t in ara)
            {
                if (t.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia) || t.IsDirective)
                {
                    satirBasi = true;
                }
                else if (t.IsKind(SyntaxKind.EndOfLineTrivia))
                {
                    bosSatir |= satirBasi;
                    satirBasi = true;
                }
                else if (!t.IsKind(SyntaxKind.WhitespaceTrivia))
                {
                    satirBasi = false;
                }
            }

            if (bosSatir)
            {
                bulgular.Add($"{yol}:{satir}  A4 {ad} ile yorumu arasında boş satır");
            }

            if (ara.Any(t => t.IsDirective))
            {
                bulgular.Add($"{yol}:{satir}  A4 {ad} ile yorumu arasında önişlemci yönergesi");
            }

            // A5 — <param name> üyenin parametresi.
            HashSet<string> parametreler = [.. Parametreler(sahip)];
            foreach (string param in yapilar.SelectMany(ParamAdlari))
            {
                if (!parametreler.Contains(param))
                {
                    bulgular.Add($"{yol}:{satir}  A5 {ad} yorumundaki <param name=\"{param}\"> üyenin parametresi değil");
                }
            }
        }

        return bulgular;
    }

    private static bool DokumanYorumuMu(SyntaxTrivia trivia) =>
        trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)
        || trivia.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia);

    /// <summary>Belirteci İLK belirteci olan üye bildirimi ya da konumsal kayıt parametresi; yoksa <c>null</c>.</summary>
    private static SyntaxNode? Sahip(SyntaxToken belirtec)
    {
        for (SyntaxNode? dugum = belirtec.Parent; dugum is not null && dugum.GetFirstToken() == belirtec; dugum = dugum.Parent)
        {
            switch (dugum)
            {
                case BaseNamespaceDeclarationSyntax or GlobalStatementSyntax:
                    return null;
                case MemberDeclarationSyntax:
                    return dugum;
                case ParameterSyntax { Parent: ParameterListSyntax { Parent: TypeDeclarationSyntax } }:
                    return dugum;
            }
        }

        return null;
    }

    private static IEnumerable<string> UstDuzey(DocumentationCommentTriviaSyntax yorum) =>
        yorum.Content.Select(dugum => dugum switch
        {
            XmlElementSyntax e => e.StartTag.Name.LocalName.Text,
            XmlEmptyElementSyntax e => e.Name.LocalName.Text,
            _ => null,
        }).OfType<string>();

    private static IEnumerable<string> ParamAdlari(DocumentationCommentTriviaSyntax yorum) =>
        yorum.Content
            .Select(dugum => dugum switch
            {
                XmlElementSyntax e when e.StartTag.Name.LocalName.Text == "param" => e.StartTag.Attributes,
                XmlEmptyElementSyntax e when e.Name.LocalName.Text == "param" => e.Attributes,
                _ => default(SyntaxList<XmlAttributeSyntax>?),
            })
            .OfType<SyntaxList<XmlAttributeSyntax>>()
            .SelectMany(ozellikler => ozellikler.OfType<XmlNameAttributeSyntax>())
            .Select(ozellik => ozellik.Identifier.Identifier.ValueText);

    private static IEnumerable<string> Parametreler(SyntaxNode sahip)
    {
        BaseParameterListSyntax? liste = sahip switch
        {
            BaseMethodDeclarationSyntax m => m.ParameterList,
            DelegateDeclarationSyntax d => d.ParameterList,
            IndexerDeclarationSyntax i => i.ParameterList,
            TypeDeclarationSyntax t => t.ParameterList,
            _ => null,
        };

        // Konumsal kayıt parametresinin kendi yorumu (deponun bilinçli kalıbı): `<param name>` yalnız KENDİNİ adlandırır.
        if (sahip is ParameterSyntax parametre)
        {
            return [parametre.Identifier.ValueText];
        }

        return liste?.Parameters.Select(p => p.Identifier.ValueText) ?? [];
    }

    private static string Ad(SyntaxNode sahip) => sahip switch
    {
        BaseTypeDeclarationSyntax t => $"'{t.Identifier.ValueText}'",
        DelegateDeclarationSyntax d => $"'{d.Identifier.ValueText}'",
        MethodDeclarationSyntax m => $"'{m.Identifier.ValueText}'",
        ConstructorDeclarationSyntax c => $"'{c.Identifier.ValueText}' (kurucu)",
        PropertyDeclarationSyntax p => $"'{p.Identifier.ValueText}'",
        EventDeclarationSyntax e => $"'{e.Identifier.ValueText}'",
        BaseFieldDeclarationSyntax f => $"'{string.Join(", ", f.Declaration.Variables.Select(v => v.Identifier.ValueText))}'",
        EnumMemberDeclarationSyntax e => $"'{e.Identifier.ValueText}'",
        ParameterSyntax p => $"'{p.Identifier.ValueText}' (konumsal parametre)",
        _ => $"'{sahip.Kind()}'",
    };
}
