using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CarGallery.Architecture.Tests;

/// <summary>
/// `0032` **D11 katman 2** (QA 2 BULGU-1) — kişisel verinin günlüğe giden YOLU kaynakta yasak. Katman 1 (çalışma anı,
/// `Host.Tests` `TalepGizlilikTests`) değeri arar; dönüştürülmüş değeri (Base64, karakter dizisi…) göremeyebilir. Bu
/// kapı dönüşüm ne olursa olsun kaynağa bakar.
///
/// <para><b>Kural</b> (`Leads` ve `Notifications` kaynağı): bir günlük, konsol (<c>Console.Out</c>/<c>Console.Error</c>
/// dâhil), `Debug`/`Trace` ya da `Activity` çağrısının argümanlarında, bir <c>[LoggerMessage]</c> yönteminin çağrısında
/// (yöntem başka dosyada ya da başka sınıfta olsa ve çağrı <c>Sinif.Yontem(…)</c> biçiminde nitelikli olsa da), bir
/// <c>LoggerMessage.Define</c> temsilcisinin (doğrudan ya da atandığı alan üzerinden) çağrısında ve bir
/// <c>throw new …(…)</c> ifadesinde şunlardan biri ihlaldir:</para>
/// <list type="bullet">
///   <item><c>FullName</c>, <c>Phone</c>, <c>Email</c>, <c>Message</c> ya da <c>Contact</c> üyesine erişim (dönüştürülmüş hâli dâhil);</item>
///   <item>adı <c>email</c>, <c>phone</c>, <c>fullName</c>, <c>contact</c> içeren bir tanımlayıcı;</item>
///   <item>yukarıdakilerden kurulmuş bir yerel değişken (takma ad);</item>
///   <item><c>PhoneNumber</c>, <c>EmailAddress</c>, <c>ContactDetails</c> türleri.</item>
/// </list>
/// <para>Ayrıca <c>EnableSensitiveDataLogging</c> çağrısı her yerde ihlaldir (S14).</para>
///
/// <para><b>Bilinçli sınır</b> (QA 2 BULGU-5b, AP-08): kural ada bakar; takma adı yalnız yerel değişken bildirimi ve
/// atama üzerinden izler. Değeri lambda parametresi, ayrıştırma (<c>var (a, b) = …</c>), özellik deseni
/// (<c>is { Email: var x }</c>), <c>foreach</c> değişkeni, <c>out var</c> ya da <c>StringBuilder.Append</c> üzerinden
/// taşıyan yol bu kapıda yeşildir. Bu yollarda değerin kendisi yazılır ve katman 1 onu yakalar (katalog Y4–Y7, Y11,
/// Y12). Değerin kendisi Base64 ya da karakter dizisi olarak yazılırsa katman 1 göremeyebilir; bu kapı onu ad
/// üzerinden görür (D11 notu).</para>
/// </summary>
public sealed partial class GunlukKisiselVeriKapisiTests
{
    private static readonly HashSet<string> KisiselUyeler = new(StringComparer.Ordinal) { "FullName", "Phone", "Email", "Message", "Contact" };
    private static readonly HashSet<string> KisiselTurler = new(StringComparer.Ordinal) { "PhoneNumber", "EmailAddress", "ContactDetails" };
    private static readonly HashSet<string> SinkYontemleri = new(StringComparer.Ordinal)
    {
        "Log", "LogTrace", "LogDebug", "LogInformation", "LogWarning", "LogError", "LogCritical", "BeginScope",
        "SetTag", "AddTag", "AddBaggage", "SetBaggage", "AddEvent",
    };
    private static readonly HashSet<string> SinkAlicilari = new(StringComparer.Ordinal)
    {
        "Console", "System.Console", "Debug", "System.Diagnostics.Debug", "Trace", "System.Diagnostics.Trace",
        "Console.Out", "Console.Error", "System.Console.Out", "System.Console.Error",
    };

    internal static string[] Ihlaller(string yol, string kaynak) => Ihlaller([(yol, kaynak)]);

    /// <summary>
    /// Dosyaların hepsi birlikte taranır (QA 2 BULGU-5a): <c>[LoggerMessage]</c> yöntemleri ve
    /// <c>LoggerMessage.Define</c>'dan kurulan alanlar BÜTÜN dosyalardan toplanır, çağrı başka dosyada olsa da sink sayılır.
    /// </summary>
    internal static string[] Ihlaller(IReadOnlyList<(string Yol, string Kaynak)> dosyalar)
    {
        CompilationUnitSyntax[] kokler = [.. dosyalar.Select(d => CSharpSyntaxTree.ParseText(d.Kaynak, path: d.Yol).GetCompilationUnitRoot())];

        HashSet<string> loggerMessage =
        [
            .. kokler.SelectMany(kok => kok.DescendantNodes().OfType<MethodDeclarationSyntax>())
                .Where(yontem => yontem.AttributeLists.SelectMany(liste => liste.Attributes).Any(a => a.Name.ToString().EndsWith("LoggerMessage", StringComparison.Ordinal)))
                .Select(yontem => yontem.Identifier.Text),
        ];

        static bool DefineIcerir(SyntaxNode d) =>
            d.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>().Any(c => c.Expression.ToString().Contains("LoggerMessage.Define", StringComparison.Ordinal));

        HashSet<string> defineAlanlari =
        [
            .. kokler.SelectMany(kok => kok.DescendantNodes().OfType<VariableDeclaratorSyntax>())
                .Where(degisken => degisken.Initializer is not null && DefineIcerir(degisken.Initializer.Value))
                .Select(degisken => degisken.Identifier.Text),
            .. kokler.SelectMany(kok => kok.DescendantNodes().OfType<AssignmentExpressionSyntax>())
                .Where(atama => DefineIcerir(atama.Right))
                .Select(atama => atama.Left is MemberAccessExpressionSyntax uye ? uye.Name.Identifier.Text : atama.Left.ToString()),
        ];

        return [.. kokler.SelectMany(kok => DosyaIhlalleri(kok, loggerMessage, defineAlanlari))];
    }

    private static List<string> DosyaIhlalleri(CompilationUnitSyntax kok, HashSet<string> loggerMessage, HashSet<string> defineAlanlari)
    {
        List<string> ihlaller = [];
        string yol = kok.SyntaxTree.FilePath;
        string Satir(SyntaxNode d) => $"{yol}:{d.GetLocation().GetLineSpan().StartLinePosition.Line + 1}";

        foreach (InvocationExpressionSyntax cagri in kok.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            string ad = cagri.Expression switch
            {
                MemberAccessExpressionSyntax uye => uye.Name.Identifier.Text,
                MemberBindingExpressionSyntax baglama => baglama.Name.Identifier.Text,
                IdentifierNameSyntax tanim => tanim.Identifier.Text,
                GenericNameSyntax genel => genel.Identifier.Text,
                _ => string.Empty,
            };

            if (ad == "EnableSensitiveDataLogging")
            {
                ihlaller.Add($"{Satir(cagri)}: EnableSensitiveDataLogging");
                continue;
            }

            bool sink =
                SinkYontemleri.Contains(ad)
                || (cagri.Expression is MemberAccessExpressionSyntax alici && SinkAlicilari.Contains(alici.Expression.ToString()))
                || (cagri.Expression is IdentifierNameSyntax or MemberAccessExpressionSyntax && (loggerMessage.Contains(ad) || defineAlanlari.Contains(ad)))
                || (cagri.Expression is InvocationExpressionSyntax ic && ic.Expression.ToString().StartsWith("LoggerMessage.Define", StringComparison.Ordinal));

            if (sink && Kisisel(cagri.ArgumentList, cagri) is { } neden)
            {
                ihlaller.Add($"{Satir(cagri)}: {ad}(…) argümanında {neden}");
            }
        }

        foreach (ThrowExpressionSyntax at in kok.DescendantNodes().OfType<ThrowExpressionSyntax>())
        {
            if (Kisisel(at.Expression, at) is { } neden)
            {
                ihlaller.Add($"{Satir(at)}: throw ifadesinde {neden}");
            }
        }

        foreach (ThrowStatementSyntax at in kok.DescendantNodes().OfType<ThrowStatementSyntax>())
        {
            if (at.Expression is not null && Kisisel(at.Expression, at) is { } neden)
            {
                ihlaller.Add($"{Satir(at)}: throw deyiminde {neden}");
            }
        }

        return ihlaller;
    }

    /// <summary>Düğümün alt ağacında kişisel bir erişim, ad, tür ya da takma ad var mı; varsa nedeni.</summary>
    private static string? Kisisel(SyntaxNode dugum, SyntaxNode cagri)
    {
        HashSet<string> takmaAdlar = TakmaAdlar(cagri);

        foreach (SyntaxNode d in dugum.DescendantNodesAndSelf())
        {
            switch (d)
            {
                case MemberAccessExpressionSyntax uye when KisiselUyeler.Contains(uye.Name.Identifier.Text):
                    return $"kişisel üye .{uye.Name.Identifier.Text}";
                case MemberBindingExpressionSyntax baglama when KisiselUyeler.Contains(baglama.Name.Identifier.Text):
                    return $"kişisel üye ?.{baglama.Name.Identifier.Text}";
                case AnonymousObjectMemberDeclaratorSyntax anonim when anonim.NameEquals is null && anonim.Expression is IdentifierNameSyntax ad && KisiselUyeler.Contains(ad.Identifier.Text):
                    return $"kişisel üye {ad.Identifier.Text}";
                case IdentifierNameSyntax ad when KisiselAd().IsMatch(ad.Identifier.Text):
                    return $"kişisel ad {ad.Identifier.Text}";
                case IdentifierNameSyntax ad when KisiselTurler.Contains(ad.Identifier.Text):
                    return $"kişisel tür {ad.Identifier.Text}";
                case IdentifierNameSyntax ad when takmaAdlar.Contains(ad.Identifier.Text):
                    return $"kişisel değerin takma adı {ad.Identifier.Text}";
            }
        }

        return null;
    }

    /// <summary>Çağrıyı kapsayan yöntemde kişisel bir değerden kurulmuş yerel değişkenler (S10 takma ad).</summary>
    private static HashSet<string> TakmaAdlar(SyntaxNode cagri)
    {
        SyntaxNode? govde = cagri.Ancestors().FirstOrDefault(a => a is BaseMethodDeclarationSyntax or LocalFunctionStatementSyntax or AccessorDeclarationSyntax);
        HashSet<string> adlar = new(StringComparer.Ordinal);
        if (govde is null)
        {
            return adlar;
        }

        bool degisti = true;
        while (degisti)
        {
            degisti = false;
            foreach (VariableDeclaratorSyntax degisken in govde.DescendantNodes().OfType<VariableDeclaratorSyntax>())
            {
                if (degisken.Initializer is null || adlar.Contains(degisken.Identifier.Text))
                {
                    continue;
                }

                bool kisisel = degisken.Initializer.Value.DescendantNodesAndSelf().Any(d =>
                    (d is MemberAccessExpressionSyntax uye && KisiselUyeler.Contains(uye.Name.Identifier.Text))
                    || (d is IdentifierNameSyntax ad && (KisiselAd().IsMatch(ad.Identifier.Text) || adlar.Contains(ad.Identifier.Text) || KisiselTurler.Contains(ad.Identifier.Text))));
                if (kisisel)
                {
                    adlar.Add(degisken.Identifier.Text);
                    degisti = true;
                }
            }

            // D7 — sonradan atama: `ex.Data["e"] = Email` ya da `x = Email` kökteki değişkeni de kirletir.
            foreach (AssignmentExpressionSyntax atama in govde.DescendantNodes().OfType<AssignmentExpressionSyntax>())
            {
                string? kokAd = atama.Left.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().FirstOrDefault()?.Identifier.Text;
                if (kokAd is null || adlar.Contains(kokAd))
                {
                    continue;
                }

                bool kisisel = atama.Right.DescendantNodesAndSelf().Any(d =>
                    (d is MemberAccessExpressionSyntax uye && KisiselUyeler.Contains(uye.Name.Identifier.Text))
                    || (d is IdentifierNameSyntax ad && (KisiselAd().IsMatch(ad.Identifier.Text) || adlar.Contains(ad.Identifier.Text))));
                if (kisisel)
                {
                    adlar.Add(kokAd);
                    degisti = true;
                }
            }
        }

        return adlar;
    }

    [GeneratedRegex("(email|phone|fullname|contact)", RegexOptions.IgnoreCase)]
    private static partial Regex KisiselAd();

    // ---------------------------------------------------------------- kaynak

    private static IEnumerable<string> Dosyalar() =>
        new[] { "Leads", "Notifications" }
            .SelectMany(modul => Directory.GetFiles(Path.Combine(SolutionLayout.Root, "src", "Modules", modul), "*.cs", SearchOption.AllDirectories))
            .Where(yol => !yol.Contains($"{Path.DirectorySeparatorChar}Migrations{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !yol.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !yol.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal));

    [Fact(DisplayName = "0032/D11 katman 2: Leads ve Notifications kaynağında kişisel verinin günlüğe, konsola, Activity'ye ya da istisna metnine giden yolu yok; EnableSensitiveDataLogging yok")]
    public void Kaynak_Temiz()
    {
        string[] dosyalar = [.. Dosyalar()];
        // Pozitif kontrol: tarama iki modülü de görüyor ve günlük çağrısı olan dosyalar arasında.
        Assert.Contains(dosyalar, yol => yol.EndsWith("LeadAdminEndpoints.cs", StringComparison.Ordinal));
        Assert.Contains(dosyalar, yol => yol.EndsWith("LeadCapturedNotificationHandler.cs", StringComparison.Ordinal));

        string[] bulgular = Ihlaller([.. dosyalar.Select(yol => (Path.GetRelativePath(SolutionLayout.Root, yol), File.ReadAllText(yol)))]);
        Assert.True(bulgular.Length == 0, string.Join('\n', bulgular));
    }

    private const string Ust = """
        using System; using System.Text; using System.Text.Json; using System.Diagnostics;
        using System.Threading.Tasks; using System.Collections.Generic; using System.Linq;
        using Microsoft.Extensions.Logging;
        namespace CarGallery.Modules.Leads.Endpoints;
        internal sealed partial class Ornek
        {
        """;

    private static string Govde(string kod) =>
        $"{Ust}\n    private static void M(ILogger logger, LeadAdminDetailDto detail, CaptureLeadRequest request, Microsoft.AspNetCore.Http.HttpContext httpContext, string phoneInput)\n    {{\n{kod}\n    }}\n}}\n";

    private static string Sinif(string uyeler, string kod) =>
        $"{Ust}\n{uyeler}\n    private static void M(ILogger logger, LeadAdminDetailDto detail)\n    {{\n{kod}\n    }}\n}}\n";

    private const string Dosya = "src/Modules/Leads/Leads/Endpoints/Ornek.cs";
    private const string C = "detail.Contact";

    /// <summary>Katalog kaynağında ikinci dosyanın başı: ayraçtan sonraki ilk satır yol, gerisi içerik.</summary>
    private const string DosyaAyraci = "\n// ---- DOSYA ";

    /// <summary>Y2, R3 — ayrı dosyada, ayrı statik sınıfta <c>[LoggerMessage]</c> yöntemleri.</summary>
    private const string AyriGunlukSinifi = DosyaAyraci + "src/Modules/Leads/Leads/Application/LeadGunlukleri.cs\n"
        + "using Microsoft.Extensions.Logging;\nnamespace CarGallery.Modules.Leads.Application;\ninternal static partial class LeadGunlukleri\n{\n"
        + "    [LoggerMessage(EventId = 3294, Level = LogLevel.Information, Message = \"eposta {Email}\")]\n    internal static partial void Eposta(ILogger logger, string email);\n"
        + "    [LoggerMessage(EventId = 3295, Level = LogLevel.Information, Message = \"tel {Tel}\")]\n    internal static partial void Telefon(ILogger logger, string tel);\n}\n";

    private static (string Yol, string Kaynak)[] Dosyalari(string kaynak)
    {
        string[] parcalar = kaynak.Split(DosyaAyraci);
        return
        [
            (Dosya, parcalar[0]),
            .. parcalar.Skip(1).Select(parca => (parca[..parca.IndexOf('\n', StringComparison.Ordinal)], parca[(parca.IndexOf('\n', StringComparison.Ordinal) + 1)..])),
        ];
    }

    /// <summary>
    /// QA 2'nin Q1–Q20'si, spec'in S1–S20'si ve DEV'in D satırları, kaynak biçimiyle. Beklenen sonuç satırda yazılı:
    /// <c>true</c> bu katmanda kırmızı. S6, S12 ve S19 DTO'nun BÜTÜNÜNÜ yazar; ad üzerinden görünmez, D25'in ezmesi ve
    /// katman 1 yakalar (PR tablosu). Q15 (yanıt gövdesi), S16 (Host ara katmanı) ve S20 (yapılandırma) bir günlük
    /// çağrısının kaynak biçimi değil; katman 1 ve Host testleri ölçer, burada satırları yok.
    /// </summary>
    public static TheoryData<string, bool, string> Katalog() => new()
    {
        { "Q1", true, Govde($"logger.LogInformation(\"{{E}}\", Uri.EscapeDataString({C}.Email!));") },
        { "Q2", true, Govde($"logger.LogInformation(\"{{P}}\", {C}.Phone!.TrimStart('+'));") },
        { "Q3", true, Govde($"logger.LogInformation(\"{{A}}\", {C}.FullName!.ToUpperInvariant());") },
        { "Q4", true, Govde($"logger.LogInformation(\"{{L}}\", {C}.Email!.Split('@')[0]);") },
        { "Q5", true, Govde($"logger.LogInformation(\"{{J}}\", JsonSerializer.Serialize(new {{ {C}.Phone }}));") },
        { "Q6", true, Govde($"Console.WriteLine({C}.Email);") },
        { "Q7", true, Govde($"using var fabrika = LoggerFactory.Create(b => b.AddConsole()); fabrika.CreateLogger(\"x\").LogInformation(\"{{E}}\", {C}.Email);") },
        { "Q8", true, Govde($"httpContext.Response.OnCompleted(() => {{ logger.LogInformation(\"{{E}}\", {C}.Email); return Task.CompletedTask; }});") },
        { "Q9", true, Govde($"_ = Task.Run(async () => {{ await Task.Delay(3000); logger.LogInformation(\"{{E}}\", {C}.Email); }});") },
        { "Q10", true, Govde($"if (detail.Vehicle.VehicleId is null) {{ logger.LogWarning(\"{{A}}\", {C}.FullName); }}") },
        { "Q11", true, Govde("logger.LogWarning(\"{E}\", request.Email);") },
        { "Q12", true, Govde($"logger.LogInformation(\"{{S}}\", {C}.FullName!.Split(' ').Last());") },
        { "Q13", true, Govde($"logger.LogInformation(\"{{B}}\", Convert.ToBase64String(Encoding.UTF8.GetBytes({C}.Email!)));") },
        { "Q14", true, Govde($"Activity.Current?.SetTag(\"e\", {C}.Email); Activity.Current?.AddBaggage(\"e\", {C}.Email);") },
        { "Q16", true, Govde($"if (httpContext.User.IsInRole(\"sales_advisor\")) {{ logger.LogInformation(\"{{E}}\", {C}.Email); }}") },
        { "Q17", true, Govde($"logger.LogInformation(\"{{P}}\", string.Join(' ', {C}.Phone!.Chunk(3).Select(p => new string(p))));") },
        { "Q18", true, Govde($"logger.LogInformation(\"{{C}}\", string.Join(\", \", {C}.Email!.ToCharArray()));") },
        { "Q19", true, Govde("logger.LogInformation(\"{P}\", PhoneNumber.Create(phoneInput).Value);") },
        { "Q20", true, Govde($"logger.LogInformation(\"{{M}}\", {C}.Message!.Substring(0, 14));") },
        { "S1", true, Govde($"logger.LogInformation(\"tel {{Phone}}\", {C}.Phone);") },
        { "S2", true, Govde($"logger.LogWarning(new InvalidOperationException(\"e \" + {C}.Email), \"uyarı\");") },
        { "S3", true, Govde($"logger.Log(LogLevel.Debug, \"ad {{Name}}\", {C}.FullName);") },
        { "S4", true, Govde($"logger.LogTrace(\"mesaj {{Message}}\", {C}.Message);") },
        { "S5", true, Sinif("    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = \"{Email}\")]\n    private static partial void LogEposta(ILogger logger, string email);", $"LogEposta(logger, {C}.Email!);") },
        { "S6", false, Sinif("    [LoggerMessage(EventId = 2, Level = LogLevel.Information, Message = \"{Detail}\")]\n    private static partial void LogDetay(ILogger logger, LeadAdminDetailDto detail);", "LogDetay(logger, detail);") },
        { "S7", true, Govde($"using (logger.BeginScope(new Dictionary<string, object> {{ [\"phone\"] = {C}.Phone! }})) {{ }}") },
        { "S8", true, Govde($"using (logger.BeginScope(\"{{Email}}\", {C}.Email)) {{ }}") },
        { "S9", true, Govde($"logger.LogInformation($\"e {{{C}.Email}}\");") },
        { "S10", true, Govde($"var e = {C}.Email; logger.LogInformation(\"{{E}}\", e);") },
        { "S11", true, Govde($"logger.LogInformation(\"{{Contact}}\", {C});") },
        { "S12", false, Govde("logger.LogInformation(\"{@Detail}\", detail);") },
        { "S13", true, Govde($"logger.LogInformation(\"{{Anon}}\", new {{ {C}.Message }});") },
        { "S14", true, Govde("new Microsoft.EntityFrameworkCore.DbContextOptionsBuilder().EnableSensitiveDataLogging();") },
        { "S15", true, Govde($"throw new InvalidOperationException(\"ad \" + {C}.FullName);") },
        { "S17", true, Govde("logger.LogInformation(\"bildirim {E}\", talep.Email);") },
        { "S18", true, Govde($"logger.Log(LogLevel.Information, new EventId(1, {C}.Email), \"olay\");") },
        { "S19", false, Govde("logger.LogInformation(\"{Body}\", JsonSerializer.Serialize(detail));") },
        { "D1", true, Govde($"logger.LogError(\"x {{X}}\", {C}.Phone);") },
        { "D2", true, Govde($"logger.LogCritical(\"kritik\", {C}.Email);") },
        { "D5", true, Govde($"logger.LogInformation(\"{{L}}\", new[] {{ {C}.Email }});") },
        { "D6", true, Govde($"logger.Log(LogLevel.Information, new EventId(7), new List<KeyValuePair<string, object?>> {{ new(\"e\", {C}.Email) }}, null, (s, x) => \"durum\");") },
        { "D10", true, Govde($"LoggerFactory.Create(b => {{ }}).CreateLogger(\"Diger\").LogInformation(\"{{A}}\", {C}.FullName);") },
        { "D12", true, Govde($"logger.LogInformation(\"{{E}}\", $\"{{{C}.Email}}\");") },
        { "D14", true, Govde($"logger.LogInformation(\"{{J}}\", string.Join(\"|\", detail.Vehicle.ModelName, {C}.FullName));") },
        { "D15", true, Govde($"using (logger.BeginScope(new List<KeyValuePair<string, object>> {{ new(\"ad\", {C}.FullName!) }})) {{ }}") },
        { "D16", true, Govde($"logger.LogTrace(\"{{T}}\", {C}.Phone!.ToString());") },
        { "D3", true, Govde($"logger.LogInformation(string.Format(\"{{0}}\", {C}.Email));") },
        { "D4", true, Govde($"logger.LogInformation(\"e \" + {C}.Email);") },
        { "D7", true, Govde($"var ex7 = new InvalidOperationException(\"x\"); ex7.Data[\"e\"] = {C}.Email; logger.LogWarning(ex7, \"data\");") },
        { "D8", true, Govde($"logger.LogWarning(new InvalidOperationException(\"dis\", new ArgumentException({C}.Phone)), \"ic\");") },
        { "D9", true, Govde($"using (logger.BeginScope(new {{ {C}.Phone }})) {{ }}") },
        { "D11", true, Govde($"LoggerMessage.Define<string?>(LogLevel.Information, new EventId(8), \"tanim {{E}}\")(logger, {C}.Email, null);") },
        { "D13", true, Govde($"try {{ throw new InvalidOperationException({C}.Message); }} catch (InvalidOperationException ex13) {{ logger.LogDebug(ex13, \"yakalandi\"); }}") },
        { "D17", true, Govde($"logger.LogInformation(\"{{Tup}}\", ({C}.Email, {C}.Phone));") },
        // QA 2 son tur BULGU-5a — kırmızı.
        { "Y2", true, Govde($"CarGallery.Modules.Leads.Application.LeadGunlukleri.Eposta(logger, {C}.Email!);") + AyriGunlukSinifi },
        { "Y3", true, Sinif("    private static readonly Action<ILogger, string?, Exception?> TanimE = LoggerMessage.Define<string?>(LogLevel.Information, new EventId(3293), \"tanim {E}\");", $"TanimE(logger, {C}.Email, null);") },
        { "Y8", true, Govde($"Console.Out.WriteLine({C}.Email); Console.Error.Write({C}.Phone);") },
        { "R1", true, Govde($"logger.LogInformation(\"{{P}}\", \"0\" + {C}.Phone![3..]);") },
        { "R2", true, Govde($"var u2 = \"0\" + {C}.Phone![3..]; logger.LogInformation(\"{{P}}\", $\"{{u2[..4]}} {{u2[4..7]}} {{u2[7..9]}} {{u2[9..]}}\");") },
        { "R3", true, Govde($"LeadGunlukleri.Telefon(logger, \"0\" + {C}.Phone![3..]);") + AyriGunlukSinifi },
        // QA 2 son tur BULGU-5b — bilinçli sınır: bu katmanda YEŞİL, katman 1 kırmızı (PR tablosu).
        { "Y4", false, Govde($"new[] {{ detail }}.Select(d => d.Contact.Email).ToList().ForEach(e => logger.LogInformation(\"{{E}}\", e));") },
        { "Y5", false, Govde($"var (ad5, tel) = ({C}.FullName, {C}.Phone); logger.LogInformation(\"{{T}}\", tel);") },
        { "Y6", false, Govde($"if ({C} is {{ Email: var adres }}) {{ logger.LogInformation(\"{{A}}\", adres); }}") },
        { "Y7", false, Govde($"var sb = new StringBuilder(); sb.Append({C}.Email); logger.LogInformation(\"{{S}}\", sb.ToString());") },
        { "Y11", false, Govde($"foreach (var e in new[] {{ {C}.Email }}) {{ logger.LogInformation(\"{{E}}\", e); }}") },
        { "Y12", false, Sinif("    private static void Ayikla(LeadAdminDetailDto d, out string? e) => e = d.Contact.Email;", "Ayikla(detail, out var eposta); logger.LogInformation(\"{E}\", eposta);") },
    };

    [Theory(DisplayName = "0032/D11 katman 2: kaçak biçim beklenen sonucu verir; kırmızı olan dosyayı adıyla söyler")]
    [MemberData(nameof(Katalog))]
    public void Katalog_Kirmizi(string ad, bool kirmizi, string kaynak)
    {
        string[] ihlaller = Ihlaller(Dosyalari(kaynak));
        Assert.True(kirmizi == ihlaller.Length > 0, $"{ad}: beklenen {(kirmizi ? "kırmızı" : "yeşil")}, bulunan {ihlaller.Length}\n{string.Join('\n', ihlaller)}\n{kaynak}");
        Assert.All(ihlaller, ihlal => Assert.StartsWith($"{Dosya}:", ihlal, StringComparison.Ordinal));
    }

    /// <summary>"Var" eşinin "yok" eşi: olağan, kişisel olmayan günlük biçimleri yeşil.</summary>
    public static TheoryData<string, string> Temiz() => new()
    {
        { "kimlik", Govde("logger.LogInformation(\"talep {LeadId}\", detail.Id);") },
        { "bildirim mesajı kaydı", Govde("var message = new { Id = 1, TemplateKey = \"x\" }; logger.LogError(\"{MessageId} {TemplateKey}\", message.Id, message.TemplateKey);") },
        { "istisna ve konum", Govde("var exception = new FormatException(); logger.LogWarning(exception, \"Adres ayrıştırılamadı: {Offset}\", exception.HResult);") },
        { "kişisel olmayan konsol", Govde("Console.WriteLine(\"başladı\");") },
        { "yorumda geçmesi", Govde($"// logger.LogInformation(\"{{E}}\", {C}.Email);\nlogger.LogInformation(\"sessiz\");") },
        { "günlük dışında kişisel erişim", Govde($"var model = new {{ Ad = {C}.FullName }}; _ = model;") },
        { "kişisel olmayan Console.Out", Govde("Console.Out.WriteLine(\"başladı\"); Console.Error.WriteLine(detail.Id);") },
        { "ayrı sınıfta [LoggerMessage], kimlikle", Govde("CarGallery.Modules.Leads.Application.LeadGunlukleri.Eposta(logger, detail.Id.ToString());") + AyriGunlukSinifi },
        { "Define alanı, kimlikle", Sinif("    private static readonly Action<ILogger, string?, Exception?> TanimE = LoggerMessage.Define<string?>(LogLevel.Information, new EventId(3293), \"tanim {E}\");", "TanimE(logger, detail.Id.ToString(), null);") },
    };

    [Theory(DisplayName = "0032/D11 katman 2: olağan günlük biçimleri yeşil")]
    [MemberData(nameof(Temiz))]
    public void Temiz_Yesil(string ad, string kaynak)
    {
        string[] ihlaller = Ihlaller(Dosyalari(kaynak));
        Assert.True(ihlaller.Length == 0, $"{ad}: {string.Join('\n', ihlaller)}");
    }
}
