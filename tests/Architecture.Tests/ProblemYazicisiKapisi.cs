using System.Collections.Concurrent;
using CarGallery.BuildingBlocks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CarGallery.Architecture.Tests;

/// <summary>
/// `0037` **D2** · **AC-4** — problem gövdesi yazan dosyaların kapısı: Roslyn + anlamsal model, sabit dosya listesi.
///
/// <para><b>Seçici (AP-08 Q4, alt küme):</b> <c>"errorCode"</c> dize sabitini YA DA adı <c>errorCode</c> olan bir
/// anonim nesne üyesini taşıyan her <c>src/</c> dosyası {sekiz yazıcı ∪ yedi sabit gövde ∪ <c>ProblemBody.cs</c>}
/// içindedir. Listedeki 16 dosyanın her biri vardır; her yazıcı <c>ProblemBody.Create(</c> çağırır.</para>
///
/// <para><b>Kurallar:</b> yazıcı SINIFINDA (Delta N1) <c>Parameters</c> erişimi yok (B3 ii) ve sabit olmayan dizinli öğe
/// ataması yok, atama ve başlatıcı biçiminde (B3 iii); yedi sabit gövdede aynı dizin kuralı (dosya geneli);
/// <c>src/Modules</c>'te <c>(Typed)Results.Problem</c>/<c>ValidationProblem</c> yok (B3 iv); <c>ProblemBody</c>'de
/// <c>about:blank</c> değerli genel üye yok (B3 i). "Sabit" = <see cref="SemanticModel.GetConstantValue"/>: dosyanın
/// kapsam dizinindeki (modül, Host) BÜTÜN kaynaklarla kurulan derlemede.</para>
///
/// <para><b>Bilinen sınırlar (D2 Bedel'i):</b> <c>"errorCode"</c>'u sabitten okuyan, parçalayan ya da enterpolasyonla
/// kuran yazıcı ve <c>ErrorCode</c> gibi farklı harfli anonim üye (JSON adlandırma politikası) görülmez; B3 tek
/// genişletme turuydu, yalnız yanlış kırmızı düzeltilir.</para>
/// </summary>
internal static class ProblemYazicisiKapisi
{
    internal const string ProblemBodyYolu = "src/BuildingBlocks/Errors/ProblemBody.cs";

    /// <summary>Sekiz yazıcı: dosya ve sınıf (spec § Context tablosu).</summary>
    internal static readonly (string Yol, string Sinif)[] Yazicilar =
    [
        ("src/Modules/Identity/Identity/Endpoints/IdentityProblems.cs", "IdentityProblems"),
        ("src/Modules/Leads/Leads/Endpoints/LeadProblems.cs", "LeadProblems"),
        ("src/Modules/Content/Content/Endpoints/ContentEndpoints.cs", "ContentProblems"),
        ("src/Modules/VehicleReference/VehicleReference/Endpoints/ReferenceAdminEndpoints.cs", "ReferenceProblems"),
        ("src/Modules/VehicleCatalog/VehicleCatalog/Endpoints/VehicleAdminEndpoints.cs", "CatalogProblems"),
        ("src/Modules/Dealership/Dealership/Endpoints/DealershipAdminEndpoints.cs", "DealershipProblems"),
        ("src/Modules/Notifications/Notifications/Endpoints/NewsletterProblems.cs", "NewsletterProblems"),
        ("src/Modules/Media/Media/Endpoints/MediaProblems.cs", "MediaProblems"),
    ];

    /// <summary>Yedi sabit gövde (parametre yazmazlar; C4).</summary>
    internal static readonly string[] SabitGovdeler =
    [
        "src/Host/Errors/BindingErrorHandler.cs",
        "src/Modules/Identity/Identity/Endpoints/LoginRateLimitPolicy.cs",
        "src/Modules/Identity/Identity/Endpoints/Authentication/PasswordChangeGate.cs",
        "src/Modules/Identity/Identity/Endpoints/Authentication/TwoFactorSetupGate.cs",
        "src/Modules/Identity/Identity/Endpoints/Authentication/CrossOriginGuard.cs",
        "src/Modules/Leads/Leads/Endpoints/LeadRateLimitPolicy.cs",
        "src/Modules/Notifications/Notifications/Endpoints/NewsletterRateLimitPolicy.cs",
    ];

    internal static IReadOnlyList<string> Liste => [.. Yazicilar.Select(yazici => yazici.Yol), .. SabitGovdeler, ProblemBodyYolu];

    private const string Uye = "errorCode";

    private static readonly ConcurrentDictionary<string, CSharpCompilation> Derlemeler = new(StringComparer.Ordinal);

    /// <summary>Seçici: <c>"errorCode"</c> dize sabiti ya da adı <c>errorCode</c> olan anonim nesne üyesi.</summary>
    internal static bool Secilir(string metin)
    {
        SyntaxNode kok = Kok(metin);
        return kok.DescendantNodes().OfType<LiteralExpressionSyntax>()
                .Any(sabit => sabit.IsKind(SyntaxKind.StringLiteralExpression) && sabit.Token.ValueText == Uye)
            || kok.DescendantNodes().OfType<AnonymousObjectMemberDeclaratorSyntax>().Any(uye => AnonimUyeAdi(uye) == Uye);
    }

    /// <summary>Anonim üyenin adı: açık (<c>ad = …</c>) ya da addan türeyen (<c>ad</c>, <c>x.ad</c>).</summary>
    internal static string? AnonimUyeAdi(AnonymousObjectMemberDeclaratorSyntax uye) =>
        uye.NameEquals?.Name.Identifier.Text ?? uye.Expression switch
        {
            IdentifierNameSyntax isim => isim.Identifier.Text,
            MemberAccessExpressionSyntax erisim => erisim.Name.Identifier.Text,
            _ => null,
        };

    /// <summary>Dosyada <c>ProblemBody.Create(</c> çağrısı var.</summary>
    internal static bool CreateCagrisiVar(string metin) =>
        Kok(metin).DescendantNodes().OfType<InvocationExpressionSyntax>().Any(cagri =>
            cagri.Expression is MemberAccessExpressionSyntax { Name.Identifier.Text: "Create" } erisim
            && SonAd(erisim.Expression) == "ProblemBody");

    /// <summary>(ii) + (iii) yazıcı sınıfının ihlalleri; sınıf yoksa bu da bir ihlaldir.</summary>
    internal static IReadOnlyList<string> SinifIhlalleri(string metin, string sinif, string? kapsamDizini = null, string? dosya = null)
    {
        (SyntaxTree agac, SemanticModel model) = Derle(metin, kapsamDizini, dosya);
        ClassDeclarationSyntax[] siniflar = [.. agac.GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>().Where(bildirim => bildirim.Identifier.Text == sinif)];
        if (siniflar.Length == 0)
        {
            return [$"{sinif} sınıfı yok"];
        }

        List<string> ihlaller = [];
        foreach (ClassDeclarationSyntax bildirim in siniflar)
        {
            ihlaller.AddRange(bildirim.DescendantNodes().OfType<IdentifierNameSyntax>()
                .Where(isim => isim.Identifier.Text == "Parameters")
                .Select(isim => $"(ii) Parameters erişimi: satır {Satir(isim)}"));
            ihlaller.AddRange(DizinIhlalleri(bildirim, model));
        }

        return ihlaller;
    }

    /// <summary>(iii) sabit gövdenin (dosya geneli) dizin ihlalleri.</summary>
    internal static IReadOnlyList<string> DosyaDizinIhlalleri(string metin, string? kapsamDizini = null, string? dosya = null)
    {
        (SyntaxTree agac, SemanticModel model) = Derle(metin, kapsamDizini, dosya);
        return DizinIhlalleri(agac.GetRoot(), model);
    }

    /// <summary>(iv) <c>TypedResults/Results</c> <c>.Problem</c>/<c>.ValidationProblem</c> çağrıları.</summary>
    internal static IReadOnlyList<string> ProblemCagrilari(string metin) =>
        [.. Kok(metin).DescendantNodes().OfType<InvocationExpressionSyntax>()
            .Where(cagri => cagri.Expression is MemberAccessExpressionSyntax { Name.Identifier.Text: "Problem" or "ValidationProblem" } erisim
                && SonAd(erisim.Expression) is "TypedResults" or "Results")
            .Select(cagri => $"(iv) {cagri.Expression}: satır {Satir(cagri)}")];

    /// <summary>(i) <c>about:blank</c> değerini taşıyan public/internal alan ya da özellik.</summary>
    internal static IReadOnlyList<string> AboutBlankUyeleri(string metin)
    {
        List<string> ihlaller = [];
        foreach (MemberDeclarationSyntax uye in Kok(metin).DescendantNodes().OfType<MemberDeclarationSyntax>())
        {
            if (!uye.Modifiers.Any(SyntaxKind.PublicKeyword) && !uye.Modifiers.Any(SyntaxKind.InternalKeyword))
            {
                continue;
            }

            IEnumerable<ExpressionSyntax?> degerler = uye switch
            {
                FieldDeclarationSyntax alan => alan.Declaration.Variables.Select(degisken => degisken.Initializer?.Value),
                PropertyDeclarationSyntax ozellik => [ozellik.Initializer?.Value, ozellik.ExpressionBody?.Expression],
                _ => [],
            };

            if (degerler.Any(deger => deger is LiteralExpressionSyntax { Token.ValueText: "about:blank" }))
            {
                ihlaller.Add($"(i) about:blank genel üye: satır {Satir(uye)}");
            }
        }

        return ihlaller;
    }

    /// <summary>Gerçek dosyanın kapsam dizini: modülün kökü (<c>src/Modules/X</c>) ya da <c>src/Host</c>.</summary>
    internal static string KapsamDizini(string goreli)
    {
        string[] parcalar = goreli.Split('/');
        return parcalar[1] == "Modules" ? string.Join('/', parcalar[..3]) : string.Join('/', parcalar[..2]);
    }

    /// <summary>Pozitif kontrol: kapsamın derlemesinde verilen ifade metninin İLK geçişi sabit mi.</summary>
    internal static bool SabitMi(string metin, string ifade, string kapsamDizini, string dosya)
    {
        (SyntaxTree agac, SemanticModel model) = Derle(metin, kapsamDizini, dosya);
        ExpressionSyntax bulunan = agac.GetRoot().DescendantNodes().OfType<ExpressionSyntax>().First(dugum => dugum.ToString() == ifade);
        return model.GetConstantValue(bulunan).HasValue;
    }

    private static IReadOnlyList<string> DizinIhlalleri(SyntaxNode kapsam, SemanticModel model)
    {
        List<string> ihlaller = [];
        foreach (AssignmentExpressionSyntax atama in kapsam.DescendantNodes().OfType<AssignmentExpressionSyntax>())
        {
            BracketedArgumentListSyntax? dizin = atama.Left switch
            {
                ElementAccessExpressionSyntax erisim => erisim.ArgumentList,
                ImplicitElementAccessSyntax ortuk => ortuk.ArgumentList,
                _ => null,
            };

            if (dizin is null)
            {
                continue;
            }

            foreach (ArgumentSyntax arguman in dizin.Arguments.Where(arguman => !model.GetConstantValue(arguman.Expression).HasValue))
            {
                string bicim = atama.Left is ImplicitElementAccessSyntax ? "başlatıcı" : "atama";
                ihlaller.Add($"(iii) sabit olmayan dizin ({bicim}) [{arguman.Expression}]: satır {Satir(atama)}");
            }
        }

        return ihlaller;
    }

    /// <summary>
    /// Metni kapsamın derlemesine koyar. <paramref name="dosya"/> verilirse kapsamdaki o dosyanın kendi ağacı çıkarılır
    /// ve metin onun yerine geçer (gerçek dosya ya da üstüne sabotaj); verilmezse metin kapsama EK bir dosyadır.
    /// </summary>
    private static (SyntaxTree Agac, SemanticModel Model) Derle(string metin, string? kapsamDizini, string? dosya)
    {
        SyntaxTree agac = CSharpSyntaxTree.ParseText(metin);
        CSharpCompilation temel = kapsamDizini is null ? Bos() : Derlemeler.GetOrAdd(kapsamDizini, Kapsam);
        if (dosya is not null)
        {
            string tam = Path.GetFullPath(Path.Combine(SolutionLayout.Root, dosya));
            temel = temel.RemoveSyntaxTrees(temel.SyntaxTrees.Where(mevcut => mevcut.FilePath == tam));
        }

        CSharpCompilation derleme = temel.AddSyntaxTrees(agac);
        return (agac, derleme.GetSemanticModel(agac));
    }

    private static CSharpCompilation Kapsam(string kapsamDizini)
    {
        string kok = Path.Combine(SolutionLayout.Root, kapsamDizini);
        SyntaxTree[] agaclar =
        [
            .. Directory.EnumerateFiles(kok, "*.cs", SearchOption.AllDirectories)
                .Where(yol => !yol.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                    && !yol.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
                .Select(yol => CSharpSyntaxTree.ParseText(File.ReadAllText(yol), path: Path.GetFullPath(yol))),
        ];
        return Bos().AddSyntaxTrees(agaclar);
    }

    private static CSharpCompilation Bos() => CSharpCompilation.Create(
        "ProblemYazicisiKapisi",
        references: Referanslar.Value,
        options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

    private static readonly Lazy<MetadataReference[]> Referanslar = new(() =>
    [
        .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
            .Append(typeof(Error).Assembly.Location)
            .Where(yol => yol.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .Select(yol => MetadataReference.CreateFromFile(yol)),
    ]);

    private static SyntaxNode Kok(string metin) => CSharpSyntaxTree.ParseText(metin).GetRoot();

    private static int Satir(SyntaxNode dugum) => dugum.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

    private static string? SonAd(ExpressionSyntax ifade) => ifade switch
    {
        IdentifierNameSyntax isim => isim.Identifier.Text,
        MemberAccessExpressionSyntax erisim => erisim.Name.Identifier.Text,
        AliasQualifiedNameSyntax takma => takma.Name.Identifier.Text,
        _ => null,
    };
}
