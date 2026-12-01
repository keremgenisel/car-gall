using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CarGallery.Architecture.Tests;

/// <summary>
/// `0034` D9 (B) — değişiklik kuralı: eklenmiş bir satır bloğu, tabanda bir üyeye BİTİŞİK yorumu (`///` ya da `//`)
/// o üyeden ayırıyorsa ve blok bir üye bildirimi taşıyorsa kusurdur. Eklenen üyenin yorumu olsa da olmasa da.
///
/// <para>Yorumun üyeye bitişik olduğunu ve bloktaki üye bildirimlerini Roslyn söyler (taban ve baş sürümler ayrı
/// ayrıştırılır). Git bir eklemeyi kaydırarak (slider) gösterebilir; blok hizalanabildiği her konumda denenir ve
/// kusursuz bir hizalama varsa hata verilmez.</para>
///
/// <para>Karışık parça (QA 2 BULGU-2): silinen satırların HEPSİ yorum satırıysa eklenen kısım da denetlenir; yorum
/// düzenlenmiş ve araya üye eklenmiştir. Blok bir üye taşıyor ve yorum satırıyla BİTMİYORSA, sahibin başta kalan
/// yorumu (varsa) yalnız tabandan artan satırlardır ve düzenlenen kısım yeni üyenin üstünde kalmıştır: kusur. Blok
/// yorumla bitse de son yorum dizisinin üstünde bir üye varsa ve sahibin `///` yorumu yerine yalnız `//` kalmışsa
/// kusurdur (BULGU-7, K1). Sahip yeni bir `///` yorumu almışsa git'in <c>/// &lt;summary&gt;</c> gibi ortak
/// satırları yeni üyeye eşlemesi kusur sayılmaz (V7; 4f8edb4'te ölçüldü). Silinen satırlar arasında boş satır olabilir (BULGU-7, K2/K8). Yeniden adlandırılan dosyanın tabanı eski yoludur (BULGU-3,
/// <c>--find-renames</c>).</para>
/// </summary>
internal static partial class YorumEklemeKurali
{
    internal sealed record Parca(int EskiBas, int EskiSay, int YeniBas, int YeniSay);

    internal sealed record Dosya(string Yol, IReadOnlyList<Parca> Parcalar)
    {
        /// <summary>Tabandaki yol: yeniden adlandırmada eski yol, aksi hâlde <see cref="Yol"/>.</summary>
        public string TabanYol { get; init; } = Yol;
    }

    /// <summary>
    /// Git'in hizalamasını etkileyen her ayar açıkça verilir: koşucunun ya da kullanıcının `diff.*` yapılandırması
    /// sonucu değiştiremez (PM şartı).
    /// </summary>
    internal static readonly string[] FarkAyarlari =
    [
        "-c", "diff.noprefix=false", "-c", "diff.mnemonicPrefix=false", "-c", "core.quotePath=false",
        "diff", "--no-ext-diff", "--no-color", "--find-renames=50%", "--no-relative", "--no-textconv",
        "--indent-heuristic", "--diff-algorithm=myers", "--src-prefix=a/", "--dst-prefix=b/", "-U0",
    ];

    internal static IReadOnlyList<string> Denetle(string yol, string taban, string bas, IEnumerable<Parca> parcalar)
    {
        string[] basSatir = Satirlar(bas);
        string[] tabanSatir = Satirlar(taban);
        IReadOnlyList<Baslik> basliklar = BitisikYorumluUyeler(taban);
        Dictionary<int, string> basUyeleri = UyeSatirlari(bas);
        List<string> bulgular = [];

        // Tabanda değişen (silinen ya da değiştirilen) satırlar: "altı değişmemiş üye" şartı bunlara bakar.
        HashSet<int> degisen = [.. parcalar.Where(p => p.EskiSay > 0).SelectMany(p => Enumerable.Range(p.EskiBas, p.EskiSay))];

        foreach (Parca parca in parcalar.Where(p => p.YeniSay > 0 && (p.EskiSay == 0 || YalnizYorumSilinmis(tabanSatir, p))))
        {
            // `-U0` saf eklemede EskiBas, eklemenin ARDINDAN geldiği taban satırıdır (1 tabanlı; 0 = dosya başı).
            // Karışık parçada EskiBas silinen ilk satırdır; blok tabanda EskiBas-1 ile EskiBas+EskiSay arasına oturur.
            bool karisik = parca.EskiSay > 0;
            int n = parca.YeniSay;
            bool kusursuzVar = false;
            string? kusur = null;

            foreach (int kayma in karisik ? Enumerable.Repeat(0, 1) : Kaymalar(basSatir, parca.YeniBas, n))
            {
                int ust = (karisik ? parca.EskiBas - 1 : parca.EskiBas) + kayma;  // tabanda bloğun üstünde KALAN satır
                int alt = karisik ? parca.EskiBas + parca.EskiSay : ust + 1;      // tabanda bloğun altında kalan ilk satır
                int blokBas = parca.YeniBas + kayma;                              // başta bloğun ilk satırı

                // Blok bir üyenin başlığını (bitişik yorumunun ilk satırından bildiriminin başladığı satıra) bölüyor mu?
                // Yalnız altı (bildirim satırına kadar) DEĞİŞMEMİŞ başlık: üye de değiştiyse git eşleştirmesi eski üyeyi
                // yeni satırla eşlemiştir ve yorum kendi üyesinden ayrılmamıştır.
                string? uye = basliklar.FirstOrDefault(b =>
                    alt > b.Ilk && alt <= b.Son && ust < b.Son
                    && !Enumerable.Range(karisik ? alt : ust, b.Son - (karisik ? alt : ust) + 1).Any(degisen.Contains)
                    && (karisik ? SonuKusurlu(basSatir, blokBas, n, basUyeleri, tabanSatir, b) : ust >= b.Ilk))?.Ad;
                string[] bloktakiler = [.. Enumerable.Range(blokBas, n).Where(basUyeleri.ContainsKey).Select(s => basUyeleri[s])];

                if (uye is not null && bloktakiler.Length > 0)
                {
                    kusur ??= $"{yol}:{blokBas}  B '{uye}' üyesinin yorumu ile kendisinin arasına {string.Join(", ", bloktakiler)} eklenmiş";
                }
                else
                {
                    kusursuzVar = true;
                    break;
                }
            }

            if (!kusursuzVar && kusur is not null)
            {
                bulgular.Add(kusur);
            }
        }

        return bulgular;
    }

    /// <summary>
    /// Parçanın tabanda sildiği satırların hepsi yorum (`//` ya da `///`) ya da boş satır mı. Boş satır: yorumun
    /// üstündeki ayraç da silinebilir (QA 2 BULGU-7, K2/K8).
    /// </summary>
    private static bool YalnizYorumSilinmis(string[] taban, Parca parca) =>
        Enumerable.Range(parca.EskiBas, parca.EskiSay).All(s =>
        {
            string satir = Satir(taban, s).TrimStart();
            return satir.Length == 0 || satir.StartsWith("//", StringComparison.Ordinal);
        });

    /// <summary>
    /// Karışık parçada bloğun sonu. Blok yorumla bitmiyor ve bir üye taşıyorsa kusur. Bitiyorsa sahibin yeni yorumu
    /// bloğun SON yorum dizisi ile altındaki değişmemiş yorum satırlarıdır; dizinin üstünde bir üye bildirimi varsa
    /// ve sahibin tabandaki yorumu doküman yorumu (`///`) iken yeni yorumunda hiç `///` yoksa kusur: düzenlenen
    /// doküman yorumu yeni üyeye geçmiş, sahibe yalnız `//` notu kalmış (QA 2 BULGU-7, K1). Yeni yorum `///`
    /// taşıyorsa değişiklik V7/4f8edb4'ten (yeni üye kendi özetiyle, sahip düzenlenmiş özetiyle) ayırt edilemez.
    /// </summary>
    private static bool SonuKusurlu(string[] bas, int blokBas, int n, Dictionary<int, string> basUyeleri, string[] taban, Baslik sahip)
    {
        static bool Yorum(string satir) => satir.TrimStart().StartsWith("//", StringComparison.Ordinal);
        static bool Belge(string satir) => satir.TrimStart().StartsWith("///", StringComparison.Ordinal);

        int blokSon = blokBas + n - 1;
        int diziBas = blokSon + 1;
        while (diziBas - 1 >= blokBas && Yorum(Satir(bas, diziBas - 1)))
        {
            diziBas--;
        }

        bool ustteUye = Enumerable.Range(blokBas, diziBas - blokBas).Any(basUyeleri.ContainsKey);
        if (diziBas > blokSon || !ustteUye)
        {
            return ustteUye;
        }

        int yorumSon = blokSon;
        while (yorumSon + 1 <= bas.Length && Yorum(Satir(bas, yorumSon + 1)))
        {
            yorumSon++;
        }

        bool tabandaBelge = Enumerable.Range(sahip.Ilk, sahip.Son - sahip.Ilk + 1).Any(s => Belge(Satir(taban, s)));
        bool yenideBelge = Enumerable.Range(diziBas, yorumSon - diziBas + 1).Any(s => Belge(Satir(bas, s)));
        return tabandaBelge && !yenideBelge;
    }

    /// <summary>Bloğun git'in gösterdiği konumdan kaydırılabildiği her konum (0 dahil): satırlar dönerek eşleşirse.</summary>
    private static IEnumerable<int> Kaymalar(string[] bas, int yeniBas, int n)
    {
        yield return 0;
        for (int k = 1; yeniBas - k >= 1 && Satir(bas, yeniBas - k) == Satir(bas, yeniBas + n - k); k++)
        {
            yield return -k;
        }

        for (int k = 1; yeniBas + n - 1 + k <= bas.Length && Satir(bas, yeniBas - 1 + k) == Satir(bas, yeniBas + n - 1 + k); k++)
        {
            yield return k;
        }
    }

    /// <summary>Bir üyenin başlığı: bitişik yorumunun ilk satırı → bildiriminin (özniteliklerden sonraki) satırı.</summary>
    private sealed record Baslik(int Ilk, int Son, string Ad);

    /// <summary>
    /// Tabanda yorumu kendisine BİTİŞİK olan üyelerin başlıkları. Bitişik: yorumun son satırı üyenin ilk satırının
    /// (öznitelik dahil) hemen üstünde. Arkasında boş satır olan bölüm başlığı (`// Okumalar`) üyeye bağlı değildir.
    /// </summary>
    private static List<Baslik> BitisikYorumluUyeler(string metin)
    {
        SyntaxTree agac = CSharpSyntaxTree.ParseText(metin, Ayristirma);
        string[] satirlar = Satirlar(metin);
        List<Baslik> sonuc = [];
        foreach (SyntaxNode uye in Uyeler(agac.GetRoot()))
        {
            int ilkSatir = agac.GetLineSpan(uye.GetFirstToken().Span).StartLinePosition.Line + 1;
            int yorumIlk = ilkSatir;
            while (yorumIlk - 1 >= 1 && Satir(satirlar, yorumIlk - 1).TrimStart().StartsWith("//", StringComparison.Ordinal))
            {
                yorumIlk--;
            }

            if (yorumIlk == ilkSatir)
            {
                continue;
            }

            int son = agac.GetLineSpan(Bildirim(uye).Span).StartLinePosition.Line + 1;
            sonuc.Add(new(yorumIlk, son, Ad(uye)));
        }

        return sonuc;
    }

    /// <summary>Başta bir üye bildiriminin başladığı satırlar (öznitelik dahil) → adı.</summary>
    private static Dictionary<int, string> UyeSatirlari(string metin)
    {
        SyntaxTree agac = CSharpSyntaxTree.ParseText(metin, Ayristirma);
        Dictionary<int, string> sonuc = [];
        foreach (SyntaxNode uye in Uyeler(agac.GetRoot()))
        {
            // Hem ilk belirtecin (öznitelik) hem bildirimin satırı: öznitelik ile üye arasına eklenen üye, var olan
            // özniteliği kendine alır ve yalnız bildirim satırı eklenmiş bloktadır.
            sonuc.TryAdd(agac.GetLineSpan(uye.GetFirstToken().Span).StartLinePosition.Line + 1, Ad(uye));
            sonuc.TryAdd(agac.GetLineSpan(Bildirim(uye).Span).StartLinePosition.Line + 1, Ad(uye));
        }

        return sonuc;
    }

    /// <summary>Üyenin özniteliklerden sonraki ilk belirteci (değiştirici ya da tür).</summary>
    private static SyntaxToken Bildirim(SyntaxNode uye)
    {
        SyntaxList<AttributeListSyntax> oznitelikler = uye switch
        {
            MemberDeclarationSyntax m => m.AttributeLists,
            ParameterSyntax p => p.AttributeLists,
            _ => default,
        };
        return oznitelikler.Count > 0 ? oznitelikler[^1].GetLastToken().GetNextToken() : uye.GetFirstToken();
    }

    private static IEnumerable<SyntaxNode> Uyeler(SyntaxNode kok) =>
        kok.DescendantNodes().Where(d =>
            d is MemberDeclarationSyntax and not BaseNamespaceDeclarationSyntax and not GlobalStatementSyntax
            || d is ParameterSyntax { Parent: ParameterListSyntax { Parent: TypeDeclarationSyntax } });

    private static string Ad(SyntaxNode uye) => uye switch
    {
        BaseTypeDeclarationSyntax t => t.Identifier.ValueText,
        DelegateDeclarationSyntax d => d.Identifier.ValueText,
        MethodDeclarationSyntax m => m.Identifier.ValueText,
        ConstructorDeclarationSyntax c => c.Identifier.ValueText,
        PropertyDeclarationSyntax p => p.Identifier.ValueText,
        EventDeclarationSyntax e => e.Identifier.ValueText,
        BaseFieldDeclarationSyntax f => string.Join(", ", f.Declaration.Variables.Select(v => v.Identifier.ValueText)),
        EnumMemberDeclarationSyntax e => e.Identifier.ValueText,
        ParameterSyntax p => p.Identifier.ValueText,
        _ => uye.Kind().ToString(),
    };

    private static readonly CSharpParseOptions Ayristirma = CSharpParseOptions.Default
        .WithDocumentationMode(DocumentationMode.Parse)
        .WithLanguageVersion(LanguageVersion.Preview);

    private static string[] Satirlar(string metin) => metin.ReplaceLineEndings("\n").Split('\n');

    private static string Satir(string[] satirlar, int satir) =>
        satir >= 1 && satir <= satirlar.Length ? satirlar[satir - 1].TrimEnd('\r') : "\u0000yok";

    // ---------------------------------------------------------------- git

    /// <summary>Birleşik farkı (`-U0`) dosya ve parça listesine çevirir; yalnız `.cs` dosyaları.</summary>
    internal static IReadOnlyList<Dosya> FarkiCoz(string fark)
    {
        List<Dosya> dosyalar = [];
        string? yol = null;
        string? tabanYol = null;
        List<Parca> parcalar = [];
        foreach (string satir in fark.ReplaceLineEndings("\n").Split('\n'))
        {
            if (satir.StartsWith("diff --git ", StringComparison.Ordinal))
            {
                Ekle();
                yol = null;
                tabanYol = null;
                parcalar = [];
            }
            else if (satir.StartsWith("--- ", StringComparison.Ordinal))
            {
                tabanYol = satir == "--- /dev/null" ? null : satir[6..];
            }
            else if (satir.StartsWith("+++ ", StringComparison.Ordinal))
            {
                yol = satir == "+++ /dev/null" ? null : satir[6..];
            }
            else if (satir.StartsWith("@@ ", StringComparison.Ordinal))
            {
                Match m = ParcaBasligi().Match(satir);
                parcalar.Add(new(
                    int.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture),
                    m.Groups[2].Success ? int.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture) : 1,
                    int.Parse(m.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture),
                    m.Groups[4].Success ? int.Parse(m.Groups[4].Value, System.Globalization.CultureInfo.InvariantCulture) : 1));
            }
        }

        Ekle();
        return dosyalar;

        void Ekle()
        {
            if (yol is not null && yol.EndsWith(".cs", StringComparison.Ordinal) && parcalar.Count > 0)
            {
                dosyalar.Add(new(yol, parcalar) { TabanYol = tabanYol ?? yol });
            }
        }
    }

    [GeneratedRegex(@"^@@ -(\d+)(?:,(\d+))? \+(\d+)(?:,(\d+))? @@")]
    private static partial Regex ParcaBasligi();

    internal static (int Kod, string Cikti, string Hata) Git(string dizin, params string[] arguman)
    {
        ProcessStartInfo bilgi = new("git") { RedirectStandardOutput = true, RedirectStandardError = true };
        bilgi.ArgumentList.Add("-C");
        bilgi.ArgumentList.Add(dizin);
        foreach (string a in arguman)
        {
            bilgi.ArgumentList.Add(a);
        }

        // Kullanıcının ve sistemin git yapılandırması okunmaz: sonuç koşucudan bağımsız.
        bilgi.Environment["GIT_CONFIG_NOSYSTEM"] = "1";
        bilgi.Environment["GIT_CONFIG_GLOBAL"] = "/dev/null";
        using Process git = Process.Start(bilgi)!;
        Task<string> hata = git.StandardError.ReadToEndAsync();
        string cikti = git.StandardOutput.ReadToEnd();
        git.WaitForExit();
        return (git.ExitCode, cikti, hata.Result);
    }

    /// <summary>Bir commit aralığının (taban...baş) farkını kurala sokar. Taban ya da baş okunamazsa istisna.</summary>
    internal static IReadOnlyList<string> AraligiDenetle(string depo, string taban, string bas)
    {
        (int kod, string ortak, string hata) = Git(depo, "merge-base", taban, bas);
        if (kod != 0)
        {
            throw new InvalidOperationException($"git merge-base {taban} {bas} okunamadı (taban getirildi mi?): {hata}");
        }

        string tabanSurum = ortak.Trim();
        (kod, string fark, hata) = Git(depo, [.. FarkAyarlari, tabanSurum, bas, "--", "*.cs"]);
        if (kod != 0)
        {
            throw new InvalidOperationException($"git diff okunamadı: {hata}");
        }

        List<string> bulgular = [];
        foreach (Dosya dosya in FarkiCoz(fark))
        {
            (int tk, string tabanMetin, _) = Git(depo, "show", $"{tabanSurum}:{dosya.TabanYol}");
            if (tk != 0)
            {
                continue; // yeni dosya: baştan yazılan dosya tek bir eklenmiş bloktur (D9 Bedel)
            }

            (int bk, string basMetin, string bh) = Git(depo, "show", $"{bas}:{dosya.Yol}");
            if (bk != 0)
            {
                throw new InvalidOperationException($"git show {bas}:{dosya.Yol} okunamadı: {bh}");
            }

            bulgular.AddRange(Denetle(dosya.Yol, tabanMetin, basMetin, dosya.Parcalar));
        }

        return bulgular;
    }
}
