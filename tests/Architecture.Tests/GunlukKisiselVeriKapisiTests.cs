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
/// <para><b>Kural</b> (`Leads` ve `Notifications` kaynağı): bir günlük, konsol, `Debug`/`Trace` ya da `Activity`
/// çağrısının argümanlarında, bir <c>[LoggerMessage]</c> yönteminin ya da <c>LoggerMessage.Define</c> temsilcisinin
/// çağrısında ve bir <c>throw new …(…)</c> ifadesinde şunlardan biri ihlaldir:</para>
/// <list type="bullet">
///   <item><c>FullName</c>, <c>Phone</c>, <c>Email</c>, <c>Message</c> ya da <c>Contact</c> üyesine erişim (dönüştürülmüş hâli dâhil);</item>
///   <item>adı <c>email</c>, <c>phone</c>, <c>fullName</c>, <c>contact</c> içeren bir tanımlayıcı;</item>
///   <item>yukarıdakilerden kurulmuş bir yerel değişken (takma ad);</item>
///   <item><c>PhoneNumber</c>, <c>EmailAddress</c>, <c>ContactDetails</c> türleri.</item>
/// </list>
/// <para>Ayrıca <c>EnableSensitiveDataLogging</c> çağrısı her yerde ihlaldir (S14).</para>
///
/// <para><b>Bilinçli sınır:</b> kural ada bakar. Kişisel değeri başka adlı bir alana taşıyıp oradan yazan yol katman
/// 1'in işidir. Değerin kendisi Base64 ya da karakter dizisi olarak yazılırsa katman 1 göremeyebilir; bu kapı da yalnız
/// ad üzerinden görür (D11 notu).</para>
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
    };

    internal static string[] Ihlaller(string yol, string kaynak)
    {
        SyntaxTree agac = CSharpSyntaxTree.ParseText(kaynak, path: yol);
        CompilationUnitSyntax kok = agac.GetCompilationUnitRoot();
        List<string> ihlaller = [];
        string Satir(SyntaxNode d) => $"{yol}:{d.GetLocation().GetLineSpan().StartLinePosition.Line + 1}";

        HashSet<string> loggerMessage =
        [
            .. kok.DescendantNodes().OfType<MethodDeclarationSyntax>()
                .Where(yontem => yontem.AttributeLists.SelectMany(liste => liste.Attributes).Any(a => a.Name.ToString().EndsWith("LoggerMessage", StringComparison.Ordinal)))
                .Select(yontem => yontem.Identifier.Text),
        ];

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
                || (cagri.Expression is IdentifierNameSyntax && loggerMessage.Contains(ad))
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

        return [.. ihlaller];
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

        string[] bulgular = [.. dosyalar.SelectMany(yol => Ihlaller(Path.GetRelativePath(SolutionLayout.Root, yol), File.ReadAllText(yol)))];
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
    };

    [Theory(DisplayName = "0032/D11 katman 2: kaçak biçim beklenen sonucu verir; kırmızı olan dosyayı adıyla söyler")]
    [MemberData(nameof(Katalog))]
    public void Katalog_Kirmizi(string ad, bool kirmizi, string kaynak)
    {
        string[] ihlaller = Ihlaller(Dosya, kaynak);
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
    };

    [Theory(DisplayName = "0032/D11 katman 2: olağan günlük biçimleri yeşil")]
    [MemberData(nameof(Temiz))]
    public void Temiz_Yesil(string ad, string kaynak)
    {
        string[] ihlaller = Ihlaller(Dosya, kaynak);
        Assert.True(ihlaller.Length == 0, $"{ad}: {string.Join('\n', ihlaller)}");
    }
}
