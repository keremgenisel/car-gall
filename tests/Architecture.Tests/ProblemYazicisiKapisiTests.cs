namespace CarGallery.Architecture.Tests;

/// <summary>
/// `0037` **AC-4** (D2, AP-08 Q4) — <see cref="ProblemYazicisiKapisi"/>'nın depoya uygulanması, var eşi (bugünkü
/// <c>main</c>'in yazıcı metni, testin kendi sabiti) ve tarayıcının biçim kataloğu (B3 i–iv, S11f–S13 ve temiz eşleri).
/// </summary>
public sealed class ProblemYazicisiKapisiTests
{
    public static TheoryData<string> ListeDosyalari => [.. ProblemYazicisiKapisi.Liste];

    public static TheoryData<string, string> YaziciSatirlari()
    {
        TheoryData<string, string> satirlar = [];
        foreach ((string yol, string sinif) in ProblemYazicisiKapisi.Yazicilar)
        {
            satirlar.Add(yol, sinif);
        }

        return satirlar;
    }

    public static TheoryData<string> SabitGovdeDosyalari => [.. ProblemYazicisiKapisi.SabitGovdeler];

    [Fact(DisplayName = "0037/AC-4 seçici (alt küme): \"errorCode\" dizesi ya da errorCode anonim üyesi taşıyan her src dosyası 16'lık listede")]
    public void Secici_AltKume()
    {
        HashSet<string> liste = [.. ProblemYazicisiKapisi.Liste];
        string[] fazla =
        [
            .. SolutionLayout.SourceFiles()
                .Select(yol => Path.GetRelativePath(SolutionLayout.Root, yol).Replace('\\', '/'))
                .Where(goreli => ProblemYazicisiKapisi.Secilir(File.ReadAllText(Yol(goreli))) && !liste.Contains(goreli)),
        ];

        Assert.True(fazla.Length == 0, $"Listede olmayan problem gövdesi yazan dosya (yeni yazıcı listeye eklenir): {string.Join(", ", fazla)}");
    }

    [Theory(DisplayName = "0037/AC-4: listedeki dosya var (yol değişikliğinde sessiz yeşil yok)")]
    [MemberData(nameof(ListeDosyalari))]
    public void Dosya_Var(string goreli) => Assert.True(File.Exists(Yol(goreli)), $"{goreli} yok.");

    [Theory(DisplayName = "0037/AC-4: yazıcı dosyası ProblemBody.Create( çağırır")]
    [MemberData(nameof(YaziciSatirlari))]
    public void Yazici_CreateCagirir(string goreli, string sinif)
    {
        _ = sinif;
        Assert.True(ProblemYazicisiKapisi.CreateCagrisiVar(Oku(goreli)), $"{goreli}: ProblemBody.Create( yok.");
    }

    [Theory(DisplayName = "0037/AC-4 (ii), (iii): yazıcı sınıfında Parameters erişimi ve sabit olmayan dizinli öğe ataması yok")]
    [MemberData(nameof(YaziciSatirlari))]
    public void Yazici_SinifTemiz(string goreli, string sinif) =>
        Assert.Empty(ProblemYazicisiKapisi.SinifIhlalleri(Oku(goreli), sinif, ProblemYazicisiKapisi.KapsamDizini(goreli), goreli));

    [Theory(DisplayName = "0037/AC-4 (iii): sabit gövdede yalnız sabit dizinli öğe ataması (iki biçim)")]
    [MemberData(nameof(SabitGovdeDosyalari))]
    public void SabitGovde_Temiz(string goreli) =>
        Assert.Empty(ProblemYazicisiKapisi.DosyaDizinIhlalleri(Oku(goreli), ProblemYazicisiKapisi.KapsamDizini(goreli), goreli));

    [Fact(DisplayName = "0037/AC-4 (iv): src/Modules'te TypedResults/Results .Problem ve .ValidationProblem çağrısı yok")]
    public void Moduller_ProblemCagrisiYok()
    {
        string[] bulunan =
        [
            .. SolutionLayout.SourceFiles()
                .Where(yol => yol.Contains($"{Path.DirectorySeparatorChar}Modules{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
                .SelectMany(yol => ProblemYazicisiKapisi.ProblemCagrilari(File.ReadAllText(yol)).Select(ihlal => $"{Path.GetFileName(yol)} {ihlal}")),
        ];

        Assert.Empty(bulunan);
    }

    [Fact(DisplayName = "0037/AC-4 (i): ProblemBody'de about:blank değerli genel üye yok")]
    public void ProblemBody_GenelSabitYok() => Assert.Empty(ProblemYazicisiKapisi.AboutBlankUyeleri(Oku(ProblemYazicisiKapisi.ProblemBodyYolu)));

    [Fact(DisplayName = "0037/AC-4 var eşi: bugünkü main'in ContentProblems metninde (ii) ve (iii) bulunur, Create yok, seçilir")]
    public void EskiYazici_Bulunur()
    {
        Assert.True(ProblemYazicisiKapisi.Secilir(EskiContentProblems));
        Assert.False(ProblemYazicisiKapisi.CreateCagrisiVar(EskiContentProblems));
        IReadOnlyList<string> ihlaller = ProblemYazicisiKapisi.SinifIhlalleri(EskiContentProblems, "ContentProblems");
        Assert.Contains(ihlaller, ihlal => ihlal.StartsWith("(ii)", StringComparison.Ordinal));
        Assert.Contains(ihlaller, ihlal => ihlal.StartsWith("(iii) sabit olmayan dizin (atama) [parameter.Key]", StringComparison.Ordinal));
    }

    [Fact(DisplayName = "0037/AC-4 temiz eş: VehicleAdminEndpoints'te Parameters yazıcı sınıfının DIŞINDA görülür ve serbesttir (satir.Parameters, kayıt üyesi)")]
    public void TemizEs_SinifDisiParameters()
    {
        const string Dosya = "src/Modules/VehicleCatalog/VehicleCatalog/Endpoints/VehicleAdminEndpoints.cs";
        string metin = Oku(Dosya);

        // Yalnız sınıf dışı satırlar sorulur: aynı dosyadaki yazıcı sabotajı (S8) bu eşi kırmızıya çekmesin.
        string[] satirlar = metin.Split('\n');
        int[] disSatirlar = [.. Enumerable.Range(1, satirlar.Length).Where(no => satirlar[no - 1].Contains("satir.Parameters", StringComparison.Ordinal) || satirlar[no - 1].Contains("? Parameters,", StringComparison.Ordinal))];
        Assert.Equal(2, disSatirlar.Length);
        IReadOnlyList<string> ihlaller = ProblemYazicisiKapisi.SinifIhlalleri(metin, "CatalogProblems", ProblemYazicisiKapisi.KapsamDizini(Dosya), Dosya);
        Assert.DoesNotContain(ihlaller, ihlal => disSatirlar.Any(no => ihlal.EndsWith($": satır {no}", StringComparison.Ordinal)));
    }

    [Fact(DisplayName = "0037/AC-4 pozitif kontrol: anlamsal model const üye dizinini sabit görür (ContentEndpoints [HomeTextField.IntroTitleKey])")]
    public void PozitifKontrol_ConstDizin()
    {
        const string Dosya = "src/Modules/Content/Content/Endpoints/ContentEndpoints.cs";
        string metin = Oku(Dosya);

        Assert.True(ProblemYazicisiKapisi.SabitMi(metin, "HomeTextField.IntroTitleKey", ProblemYazicisiKapisi.KapsamDizini(Dosya), Dosya));
        // Yalnız const üye dizini sorulur: aynı dosyadaki yazıcı sabotajı (S6, S11g) bu kontrolü kırmızıya çekmesin.
        Assert.Contains("[HomeTextField.IntroTitleKey]", metin, StringComparison.Ordinal);
        Assert.DoesNotContain(
            ProblemYazicisiKapisi.DosyaDizinIhlalleri(metin, ProblemYazicisiKapisi.KapsamDizini(Dosya), Dosya),
            ihlal => ihlal.Contains("[HomeTextField.", StringComparison.Ordinal));
    }

    [Fact(DisplayName = "0037/AC-4 temiz eş: Program.cs'te AddProblemDetails() var ama tarama yalnız src/Modules")]
    public void TemizEs_ProgramAddProblemDetails() =>
        Assert.Contains("AddProblemDetails()", Oku("src/Host/Program.cs"), StringComparison.Ordinal);

    /// <summary>Biçim, metin, beklenen: <c>secilir</c>/<c>secilmez</c> (seçici), <c>sinif</c> (ii/iii), <c>dosya</c> (iii sabit gövde), <c>iv</c>, <c>i</c>, <c>temiz</c>.</summary>
    public static TheoryData<string, string, string> Bicimler => new()
    {
        { "S11f döngüsüz Parameters", Yazici("int n = error.Parameters!.Count; return n;"), "sinif" },
        { "S11g başlatıcıda değişken dizin", Yazici("string anahtar = \"x\"; var b = new Dictionary<string, object?> { [anahtar] = 1 }; return b.Count;"), "sinif" },
        { "S11g temiz eş: başlatıcıda dize dizin", Yazici("var b = new Dictionary<string, object?> { [\"status\"] = 429 }; return b.Count;"), "temiz" },
        { "S11g temiz eş: yerel const dizin", Yazici("const string A = \"field\"; var b = new Dictionary<string, object?> { [A] = 1 }; return b.Count;"), "temiz" },
        { "S11h TypedResults.Problem", Dosya("object Uc() => TypedResults.Problem(statusCode: 422);"), "iv" },
        { "S11h Results.ValidationProblem", Dosya("object Uc() => Results.ValidationProblem(null!);"), "iv" },
        { "S11i public const AboutBlank", "public static class ProblemBody { public const string AboutBlank = \"about:blank\"; }", "i" },
        { "S11i internal static readonly", "public static class ProblemBody { internal static readonly string Tip = \"about:blank\"; }", "i" },
        { "S11i temiz eş: yöntem içi literal", "public static class ProblemBody { public static object Create() { var t = \"about:blank\"; return t; } }", "temiz" },
        { "S12 listede olmayan dosya \"errorCode\" yazar", Dosya("object G() => new Dictionary<string, object?> { [\"errorCode\"] = \"x\" };"), "secilir" },
        { "S12b anonim nesne, açık ad", Dosya("object G(string kod) => new { type = \"about:blank\", status = 422, errorCode = kod };"), "secilir" },
        { "S12b anonim nesne, addan türeyen", Dosya("object G(string errorCode) => new { type = \"about:blank\", errorCode };"), "secilir" },
        { "S12b anonim nesne, üye erişiminden türeyen", Dosya("object G(Kayit k) => new { k.errorCode }; record Kayit(string errorCode);"), "secilir" },
        { "S12b temiz eş: errorCode üyesiz anonim nesne", Dosya("object G(string kod) => new { type = \"x\", code = kod };"), "secilmez" },
        { "S12b temiz eş: kayıt özelliği ErrorCode (anonim değil)", Dosya("record Satir(System.Guid Id, string? ErrorCode);"), "secilmez" },
        { "S13 sabit gövdede değişken dizinli atama", Dosya("void Yaz(Dictionary<string, object?> body, string key, object value) { body[key] = value; }"), "dosya" },
        { "S13 temiz eş: body[\"field\"] = field", Dosya("void Yaz(Dictionary<string, object?> body, string field) { body[\"field\"] = field; }"), "temiz" },
        { "S13 temiz eş: { [\"status\"] = 429 }", Dosya("object Yaz() => new Dictionary<string, object?> { [\"status\"] = 429 };"), "temiz" },
    };

    [Theory(DisplayName = "0037/AC-4 biçim kataloğu: her biçim beklenen kuralda bulgu verir, temiz eşler hiçbirinde vermez")]
    [MemberData(nameof(Bicimler))]
    public void Bicim(string ad, string metin, string beklenen)
    {
        bool secilir = ProblemYazicisiKapisi.Secilir(metin);
        bool sinif = ProblemYazicisiKapisi.SinifIhlalleri(metin, "XProblems").Any(ihlal => !ihlal.Contains("sınıfı yok", StringComparison.Ordinal));
        bool dosya = ProblemYazicisiKapisi.DosyaDizinIhlalleri(metin).Count > 0;
        bool iv = ProblemYazicisiKapisi.ProblemCagrilari(metin).Count > 0;
        bool i = ProblemYazicisiKapisi.AboutBlankUyeleri(metin).Count > 0;

        Assert.True(beklenen switch
        {
            "secilir" => secilir,
            "secilmez" => !secilir,
            "sinif" => sinif,
            "dosya" => dosya,
            "iv" => iv,
            "i" => i,
            _ => !sinif && !dosya && !iv && !i,
        }, $"{ad}: seçilir={secilir} sınıf={sinif} dosya={dosya} iv={iv} i={i}");
    }

    /// <summary>`19ce47c`'nin <c>ContentProblems</c>'ı (var eşi; kaynak metin sabiti).</summary>
    private const string EskiContentProblems = """
        using System.Collections.Generic;
        internal static class ContentProblems
        {
            internal static object From(Error error)
            {
                int status = 422;
                Dictionary<string, object?> body = new(System.StringComparer.Ordinal)
                {
                    ["type"] = "about:blank",
                    ["status"] = status,
                    ["errorCode"] = error.Code,
                };

                foreach (KeyValuePair<string, string> parameter in error.Parameters ?? new Dictionary<string, string>())
                {
                    body[parameter.Key] = parameter.Value;
                }

                return body;
            }
        }

        internal sealed record Error(string Code, IReadOnlyDictionary<string, string>? Parameters = null);
        """;

    private static string Yazici(string govde) => $$"""
        using System.Collections.Generic;
        internal static class XProblems
        {
            internal static object From(Error error)
            {
                {{govde}}
            }
        }

        internal sealed record Error(string Code, IReadOnlyDictionary<string, string>? Parameters = null);
        """;

    private static string Dosya(string uyeler) => $$"""
        using System.Collections.Generic;
        internal static class Gecici
        {
            {{uyeler}}
        }
        """;

    private static string Yol(string goreli) => Path.Combine(SolutionLayout.Root, goreli);

    private static string Oku(string goreli)
    {
        Assert.True(File.Exists(Yol(goreli)), $"{goreli} yok.");
        return File.ReadAllText(Yol(goreli));
    }
}
