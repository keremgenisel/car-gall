using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CarGallery.BuildingBlocks;
using CarGallery.Modules.Identity.Contracts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Testcontainers.PostgreSql;

namespace CarGallery.Host.Tests;

/// <summary>
/// `0029` **D8** · **D9** — bağlama hatalarının tek çevirisi, GERÇEK zincirde ve İKİ ortamda: aynı
/// veritabanına bağlı bir Production ve bir Development Host'u. Testler kendi <c>ThrowOnBadRequest</c>
/// değerini KURMAZ (D9): değer Host'tan gelir. Günlükler her Host'ta bütün kategorilerde <c>Trace</c>'ten
/// yakalanır (AC-54).
/// </summary>
public sealed class BaglamaHatasiTests(BaglamaOrtami ortam) : IClassFixture<BaglamaOrtami>
{
    private const string Isaret = "ISARET-7f3a9c";

    public static TheoryData<string> Ortamlar => ["Production", "Development"];

    private static StringContent Json(string metin) => new(metin, Encoding.UTF8, "application/json");

    private static async Task<JsonElement> HataAsync(HttpResponseMessage yanit)
    {
        string metin = await yanit.Content.ReadAsStringAsync();
        Assert.True(yanit.StatusCode == HttpStatusCode.UnprocessableEntity, $"{(int)yanit.StatusCode}: {metin}");
        Assert.Equal("application/problem+json", yanit.Content.Headers.ContentType?.MediaType);
        JsonElement govde = JsonDocument.Parse(metin).RootElement;
        Assert.Equal("request.invalid_body", govde.GetProperty("errorCode").GetString());
        Assert.Equal(422, govde.GetProperty("status").GetInt32());
        // AC-36 — istisna metni, tip adları ve JSON yolu yanıtta yok.
        foreach (string yasak in new[] { "JsonException", "BadHttpRequestException", "System.", "$.", "Failed to read", "Implicit body" })
        {
            Assert.DoesNotContain(yasak, metin, StringComparison.Ordinal);
        }

        return govde;
    }

    private static string[] Anahtarlar(JsonElement govde) => [.. govde.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal)];

    private async Task<HttpResponseMessage> SubeKaydetAsync(string ortamAdi, Action<JsonObject> degistir)
    {
        HttpClient yonetici = ortam.Yonetici(ortamAdi);
        JsonObject govde = JsonNode.Parse(await yonetici.GetStringAsync($"{BaglamaOrtami.Subeler}/{ortam.SubeId}"))!.AsObject();
        degistir(govde);
        return await yonetici.PutAsync(new Uri($"{BaglamaOrtami.Subeler}/{ortam.SubeId}", UriKind.Relative), Json(govde.ToJsonString()));
    }

    [Theory(DisplayName = "0029/AC-30, 0027/D14: specialHours.0.from sayı iken 422 request.invalid_body; gövde tam {type, status, errorCode, field, traceId}, field specialHours.0.from; şube değişmez")]
    [MemberData(nameof(Ortamlar))]
    public async Task OzelGunTipi(string ortamAdi)
    {
        string once = await ortam.Yonetici(ortamAdi).GetStringAsync($"{BaglamaOrtami.Subeler}/{ortam.SubeId}");

        JsonElement govde = await HataAsync(await SubeKaydetAsync(ortamAdi, g => g["specialHours"] = JsonNode.Parse("""[{"from":123,"intervals":[]}]""")));

        Assert.Equal(["errorCode", "field", "status", "traceId", "type"], Anahtarlar(govde));
        Assert.Equal("about:blank", govde.GetProperty("type").GetString());
        Assert.Equal("specialHours.0.from", govde.GetProperty("field").GetString());
        Assert.False(string.IsNullOrEmpty(govde.GetProperty("traceId").GetString()));
        Assert.Equal(once, await ortam.Yonetici(ortamAdi).GetStringAsync($"{BaglamaOrtami.Subeler}/{ortam.SubeId}"));
    }

    [Theory(DisplayName = "0029/AC-31, AC-32 (AP-08, QA 2 BULGU-2): openingHours sözlük — gün adı istemciden gelen anahtardır; monday metin iken ve start sayı iken field openingHours")]
    [MemberData(nameof(Ortamlar))]
    public async Task HaftalikTipi(string ortamAdi)
    {
        Assert.Equal("openingHours", (await HataAsync(await SubeKaydetAsync(ortamAdi, g => g["openingHours"] = JsonNode.Parse("""{"monday":"x"}""")))).GetProperty("field").GetString());
        Assert.Equal(
            "openingHours",
            (await HataAsync(await SubeKaydetAsync(ortamAdi, g => g["openingHours"] = JsonNode.Parse("""{"monday":[{"start":9,"end":"18:00"}]}""")))).GetProperty("field").GetString());
    }

    /// <summary>
    /// QA 2 BULGU-2 — sözlüğün anahtarı istemcidendir: yol ilk sözlük segmentinde kesilir; anahtar yanıtın
    /// <c>field</c>'ine ve uç kaydına (2901) girmez. Şube adı, haftalık saat, araç rengi ve alt metin.
    /// </summary>
    [Theory(DisplayName = "0029/AC-61 (B3, AP-08; QA 2 BULGU-2): sözlük anahtarı (ISARET7f3a9c, AyseYilmaz05321234567, GIZLI4242) field'a ve 2901 kaydına girmez; field ilk sözlük segmentinde kesilir (openingHours, names, color, altText)")]
    [MemberData(nameof(Ortamlar))]
    public async Task SozlukAnahtariSizmaz(string ortamAdi)
    {
        HttpClient yonetici = ortam.Yonetici(ortamAdi);
        BaglamaOrtami.Gunluk gunluk = ortam.Gunlugu(ortamAdi);
        string api = AdminSurface.RoutePrefix;

        (string Anahtar, Func<Task<HttpResponseMessage>> Istek, string Alan)[] vakalar =
        [
            ("ISARET7f3a9c", () => SubeKaydetAsync(ortamAdi, g => g["openingHours"] = JsonNode.Parse("""{"ISARET7f3a9c":"x"}""")), "openingHours"),
            ("AyseYilmaz05321234567", () => SubeKaydetAsync(ortamAdi, g => g["names"] = JsonNode.Parse("""{"tr":"Şube","AyseYilmaz05321234567":5}""")), "names"),
            ("GIZLI4242", () => yonetici.PutAsync(new Uri($"{api}/vehicles/{Guid.CreateVersion7()}", UriKind.Relative), Json("""{"color":{"GIZLI4242":5}}""")), "color"),
            ("GIZLI4242", () => yonetici.PutAsync(new Uri($"{api}/media/assets/{Guid.CreateVersion7()}/alt-text", UriKind.Relative), Json("""{"altText":{"GIZLI4242":5}}""")), "altText"),
        ];

        foreach ((string anahtar, Func<Task<HttpResponseMessage>> istek, string alan) in vakalar)
        {
            int onceki = gunluk.Kuyruk.Count;
            HttpResponseMessage yanit = await istek();
            string metin = await yanit.Content.ReadAsStringAsync();
            JsonElement govde = await HataAsync(yanit);

            Assert.Equal(alan, govde.GetProperty("field").GetString());
            Assert.DoesNotContain(anahtar, metin, StringComparison.Ordinal);
            string[] kayitlar = [.. gunluk.Kuyruk.Skip(onceki)];
            Assert.Contains(kayitlar, kayit => kayit.Contains("Okunamayan gövde", StringComparison.Ordinal) && kayit.Contains($"alan {alan}", StringComparison.Ordinal));
            Assert.DoesNotContain(kayitlar, kayit => kayit.Contains(anahtar, StringComparison.Ordinal));
        }
    }

    [Theory(DisplayName = "0029/AC-33: boş gövde ve yarım JSON 422 request.invalid_body, field yok")]
    [MemberData(nameof(Ortamlar))]
    public async Task BosVeYarimGovde(string ortamAdi)
    {
        HttpClient yonetici = ortam.Yonetici(ortamAdi);
        foreach (string metin in new[] { string.Empty, """{"version":""" })
        {
            JsonElement govde = await HataAsync(await yonetici.PutAsync(new Uri($"{BaglamaOrtami.Subeler}/{ortam.SubeId}", UriKind.Relative), Json(metin)));
            Assert.False(govde.TryGetProperty("field", out _), metin);
        }
    }

    [Theory(DisplayName = "0029/AC-35, AC-60: DELETE içerik sayfası ?version=abc ve version'sız 422 request.invalid_body, field yok; sayfa silinmez")]
    [MemberData(nameof(Ortamlar))]
    public async Task SorguParametresi(string ortamAdi)
    {
        HttpClient yonetici = ortam.Yonetici(ortamAdi);
        foreach (string adres in new[] { $"/api/admin/content/pages/{ortam.SayfaId}?version=abc", $"/api/admin/content/pages/{ortam.SayfaId}" })
        {
            JsonElement govde = await HataAsync(await yonetici.DeleteAsync(new Uri(adres, UriKind.Relative)));
            Assert.False(govde.TryGetProperty("field", out _), adres);
        }

        Assert.Equal(HttpStatusCode.OK, (await yonetici.GetAsync(new Uri($"/api/admin/content/pages/{ortam.SayfaId}", UriKind.Relative))).StatusCode);
    }

    /// <summary>
    /// AC-54 (AP-08; QA 2 BULGU-1) — operatörün ÖNEKLE yazdığı kural (sağlayıcısız, Console'a ya da
    /// yakalayıcıya özgü) istek günlüğünü açamaz. Ölçü iki yerden: Host'un gerçek <see cref="ILoggerFactory"/>'si
    /// (bütün sağlayıcılar, Console dahil) kategoriyi Information'da kapalı görür ve yakalayıcı kaydı görmez.
    /// </summary>
    [Theory(DisplayName = "0029/AC-54 (AP-08, QA 2 BULGU-1): operatör Microsoft.AspNetCore ya da Microsoft önekini (sağlayıcısız, Console'a ya da yakalayıcıya özgü) Information/Trace'e çekse de istek günlüğü yazılmaz ve sorgudaki işaret hiçbir kayda girmez")]
    [InlineData("Logging:LogLevel:Microsoft.AspNetCore", "Information")]
    [InlineData("Logging:Console:LogLevel:Microsoft.AspNetCore", "Information")]
    [InlineData("Logging:Console:LogLevel:Microsoft", "Trace")]
    [InlineData("Logging:Gunluk:LogLevel:Microsoft.AspNetCore", "Information")]
    [InlineData("Logging:Gunluk:LogLevel:Microsoft", "Trace")]
    public async Task IstekGunlugu_OnekleAcilamaz(string anahtar, string duzey)
    {
        (HttpClient istemci, BaglamaOrtami.Gunluk gunluk, IServiceProvider hizmetler) = ortam.OperatorHostu(anahtar, duzey);

        Assert.False(hizmetler.GetRequiredService<ILoggerFactory>().CreateLogger(IstekKategorisi).IsEnabled(LogLevel.Information));

        HttpResponseMessage yanit = await istemci.GetAsync(new Uri($"/api/catalog/showcase-listings?locale=tr&bodyType={Isaret}", UriKind.Relative));

        Assert.True(yanit.IsSuccessStatusCode || (int)yanit.StatusCode == 422, ((int)yanit.StatusCode).ToString(System.Globalization.CultureInfo.InvariantCulture));
        // Yakalama çalışıyor: aynı istek boyunca başka Information kayıtları var (ölçü boş bir kümede değil).
        Assert.Contains(gunluk.Kuyruk, kayit => kayit.StartsWith("Information", StringComparison.Ordinal));
        Assert.DoesNotContain(gunluk.Kuyruk, BaglamaOrtami.IstekGunluguMu);
        Assert.DoesNotContain(gunluk.Kuyruk, kayit => kayit.Contains(Isaret, StringComparison.Ordinal));
    }

    /// <summary>AC-54 (AP-08) — TAM kategori adıyla yazılan kural bilinçli açmadır: kayıt yazılır ve sorgu dizesini taşır (`docs/deploy.md`).</summary>
    [Theory(DisplayName = "0029/AC-54 (AP-08, QA 2 BULGU-1): tam kategori adı (Microsoft.AspNetCore.Hosting.Diagnostics) sağlayıcısız, Console'a ya da yakalayıcıya özgü Information'a çekilirse istek günlüğü bilinçli olarak açılır")]
    [InlineData("Logging:LogLevel:Microsoft.AspNetCore.Hosting.Diagnostics", false)]
    [InlineData("Logging:Console:LogLevel:Microsoft.AspNetCore.Hosting.Diagnostics", false)]
    [InlineData("Logging:Gunluk:LogLevel:Microsoft.AspNetCore.Hosting.Diagnostics", true)]
    public async Task IstekGunlugu_TamAdlaBilincliAcilir(string anahtar, bool yakalayiciyaOzgu)
    {
        (HttpClient istemci, BaglamaOrtami.Gunluk gunluk, IServiceProvider hizmetler) = ortam.OperatorHostu(anahtar, "Information");

        Assert.True(hizmetler.GetRequiredService<ILoggerFactory>().CreateLogger(IstekKategorisi).IsEnabled(LogLevel.Information));

        if (yakalayiciyaOzgu)
        {
            await istemci.GetAsync(new Uri($"/api/catalog/showcase-listings?locale=tr&bodyType={Isaret}", UriKind.Relative));
            Assert.Contains(gunluk.Kuyruk, BaglamaOrtami.IstekGunluguMu);
        }
    }

    private const string IstekKategorisi = "Microsoft.AspNetCore.Hosting.Diagnostics";

    [Theory(DisplayName = "0029/AC-37 (415, 404): text/plain şube kaydetmesi 415, /api/admin/branches/abc 404; ikisi de request.invalid_body taşımaz")]
    [MemberData(nameof(Ortamlar))]
    public async Task DegismeyenKodlar(string ortamAdi)
    {
        HttpClient yonetici = ortam.Yonetici(ortamAdi);
        HttpResponseMessage duz = await yonetici.PutAsync(new Uri($"{BaglamaOrtami.Subeler}/{ortam.SubeId}", UriKind.Relative), new StringContent("{}", Encoding.UTF8, "text/plain"));
        Assert.Equal(HttpStatusCode.UnsupportedMediaType, duz.StatusCode);
        Assert.DoesNotContain("request.invalid_body", await duz.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        HttpResponseMessage yok = await yonetici.PutAsync(new Uri($"{BaglamaOrtami.Subeler}/abc", UriKind.Relative), Json("{}"));
        Assert.Equal(HttpStatusCode.NotFound, yok.StatusCode);
        Assert.DoesNotContain("request.invalid_body", await yok.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    /// <summary>
    /// P0 — `413` yalnız Kestrel'de oluşur (TestServer gövde sınırı uygulamaz). Kestrel'li Host düz HTTP'dedir
    /// ve panelin oturum çerezi orada taşınmaz; bu yüzden ölçü anonim JSON ucu `POST /api/leads`'tedir.
    /// Mekanizma aynıdır: çerçevenin gövde sınırı, uçtan ve modülden bağımsız.
    /// </summary>
    [Fact(DisplayName = "0029/AC-37 (413, P0): Kestrel'li Host'ta gövde sınırını aşan JSON gövdesi 413, request.invalid_body taşımaz")]
    public async Task GovdeSiniri()
    {
        HttpClient kestrel = ortam.KestrelZiyaretci();
        string buyuk = """{"fullName":"__"}""".Replace("__", new string('a', 10_000), StringComparison.Ordinal);

        HttpResponseMessage yanit = await kestrel.PostAsync(new Uri("/api/leads", UriKind.Relative), Json(buyuk));

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, yanit.StatusCode);
        Assert.DoesNotContain("request.invalid_body", await yanit.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Theory(DisplayName = "0029/AC-38: POST /api/leads locale sayı iken 422 request.invalid_body, field locale")]
    [MemberData(nameof(Ortamlar))]
    public async Task TalepFormu(string ortamAdi)
    {
        HttpResponseMessage yanit = await ortam.Ziyaretci(ortamAdi).PostAsync(new Uri("/api/leads", UriKind.Relative), Json("""{"locale":5}"""));

        Assert.Equal("locale", (await HataAsync(yanit)).GetProperty("field").GetString());
    }

    [Theory(DisplayName = "0029/AC-39, D9: RouteHandlerOptions.ThrowOnBadRequest Host'un hizmet sağlayıcısında true (Production'da da)")]
    [MemberData(nameof(Ortamlar))]
    public void SecenekHosttan(string ortamAdi)
    {
        Assert.True(ortam.Hizmetler(ortamAdi).GetRequiredService<IOptions<RouteHandlerOptions>>().Value.ThrowOnBadRequest);
    }

    [Theory(DisplayName = "0029/AC-53, AC-54, AC-61: işaretli dört istek ve anahtar yolu — 422 request.invalid_body; gövde tam {type, status, errorCode, field?, traceId}, işaret/title/detail yok; Trace düzeyinde hiçbir günlük kaydı (ileti, kapsam, istisna mesajı) işareti taşımaz; her istek için uç ve alanı taşıyan bir kayıt var")]
    [MemberData(nameof(Ortamlar))]
    public async Task DegerSizmaz(string ortamAdi)
    {
        HttpClient yonetici = ortam.Yonetici(ortamAdi);
        HttpClient ziyaretci = ortam.Ziyaretci(ortamAdi);
        BaglamaOrtami.Gunluk gunluk = ortam.Gunlugu(ortamAdi);
        gunluk.Kuyruk.Clear();

        (string Ad, Func<Task<HttpResponseMessage>> Istek, string? Alan, string Uc)[] istekler =
        [
            ("specialHours metin", () => SubeKaydetAsync(ortamAdi, g => g["specialHours"] = Isaret), "specialHours", "PUT /api/admin/branches/{id:guid}"),
            ("fullName nesne", () => ziyaretci.PostAsync(new Uri("/api/leads", UriKind.Relative), Json("{\"fullName\":{\"x\":\"" + Isaret + "\"}}")), "fullName", "POST /api/leads"),
            ("bozuk JSON", () => ziyaretci.PostAsync(new Uri("/api/leads", UriKind.Relative), Json("{\"fullName\":\"" + Isaret)), null, "POST /api/leads"),
            ("sorgu", () => yonetici.DeleteAsync(new Uri($"/api/admin/content/pages/{ortam.SayfaId}?version={Isaret}", UriKind.Relative)), null, "DELETE /api/admin/content/pages/{id:guid}"),
            ("anahtar yolu (AC-61; QA 2 BULGU-2: sözlükte kesilir)", () => SubeKaydetAsync(ortamAdi, g => g["openingHours"] = JsonNode.Parse("{\"" + Isaret + "\":\"x\"}")), "openingHours", "PUT /api/admin/branches/{id:guid}"),
        ];

        foreach ((string ad, Func<Task<HttpResponseMessage>> istek, string? alan, string uc) in istekler)
        {
            int onceki = gunluk.Kuyruk.Count;
            HttpResponseMessage yanit = await istek();
            string metin = await yanit.Content.ReadAsStringAsync();
            JsonElement govde = await HataAsync(yanit);

            Assert.DoesNotContain(Isaret, metin, StringComparison.Ordinal);
            Assert.False(govde.TryGetProperty("title", out _), ad);
            Assert.False(govde.TryGetProperty("detail", out _), ad);
            Assert.Equal(alan is null ? ["errorCode", "status", "traceId", "type"] : ["errorCode", "field", "status", "traceId", "type"], Anahtarlar(govde));
            Assert.Equal(alan, govde.TryGetProperty("field", out JsonElement f) ? f.GetString() : null);

            string[] yeni = [.. gunluk.Kuyruk.Skip(onceki)];
            Assert.True(
                yeni.Any(kayit => kayit.Contains(uc, StringComparison.Ordinal) && kayit.Contains($"alan {alan ?? "-"}", StringComparison.Ordinal)),
                $"{ad}: {string.Join(" || ", yeni.Where(kayit => kayit.Contains("Okunamayan", StringComparison.Ordinal)))}");
        }

        Assert.True(gunluk.Kuyruk.Count > 0);
        Assert.Contains(gunluk.Kuyruk, kayit => kayit.StartsWith("Debug", StringComparison.Ordinal) || kayit.StartsWith("Trace", StringComparison.Ordinal));
        // AP-08 (PM kararı): Trace, bütün kategoriler; `Microsoft.AspNetCore.Hosting.Diagnostics` yalnız
        // uygulamanın kendi filtresiyle ölçülür (`IstekGunlugu_UygulamaFiltresi`).
        string[] sizan = [.. gunluk.Kuyruk.Where(kayit => kayit.Contains(Isaret, StringComparison.Ordinal) && !BaglamaOrtami.IstekGunluguMu(kayit))];
        Assert.True(sizan.Length == 0, string.Join("\n####\n", sizan.Select(k => k.Length > 500 ? k[..500] : k)));
    }
}

/// <summary>
/// `0029` — iki ortamın ortak kurulumu: bir PostgreSQL, aynı veritabanına bağlı Production ve Development
/// Host'u, paylaşılan sabit saat (ikinci adım kodu her girişte ileri giden bir anda; `0027` dersi) ve
/// her Host'ta bir Yönetici istemcisi. Bir şube ve bir içerik sayfası açılır.
/// </summary>
public class BaglamaOrtami : IAsyncLifetime
{
    internal const string Subeler = $"{AdminSurface.RoutePrefix}/branches";
    private const string CalisanParola = "calisan-parolasi-1";

    private readonly PostgreSqlContainer container = new PostgreSqlBuilder("postgres:17-alpine").WithDatabase("cargallery").Build();
    private readonly AyarliSaat saat = new();
    private readonly Dictionary<string, (WebApplicationFactory<Program> Fabrika, Gunluk Gunluk, HttpClient Yonetici)> hostlar = new(StringComparer.Ordinal);
    private readonly List<IDisposable> atilacak = [];
    private string sir = string.Empty;
    private DateTimeOffset girisAni = new(2031, 1, 1, 0, 0, 0, TimeSpan.Zero);

    internal Guid SubeId { get; private set; }

    internal Guid SayfaId { get; private set; }

    public async Task InitializeAsync()
    {
        await container.StartAsync();
        await TestSchema.ApplyAsync(container.GetConnectionString());

        WebApplicationFactory<Program> uretim = Fabrika("Production");
        HttpClient kurulum = Istemci(uretim);
        saat.Simdi = Ileri();
        Assert.Equal(HttpStatusCode.OK, (await kurulum.PostAsJsonAsync("/api/identity/sessions", new { loginId = IdentityTestSettings.SeedAdminLoginId, password = IdentityTestSettings.SeedAdminPassword })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await kurulum.PostAsJsonAsync($"{AdminSurface.RoutePrefix}/me/password", new { currentPassword = IdentityTestSettings.SeedAdminPassword, newPassword = CalisanParola })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await kurulum.PostAsJsonAsync("/api/identity/sessions", new { loginId = IdentityTestSettings.SeedAdminLoginId, password = CalisanParola })).StatusCode);
        sir = await IkinciAdim.KurAsync(kurulum, saat.UtcNow);

        foreach (string ortam in new[] { "Production", "Development" })
        {
            WebApplicationFactory<Program> fabrika = ortam == "Production" ? uretim : Fabrika(ortam);
            hostlar[ortam] = (fabrika, Gunlukler[fabrika], await GirAsync(fabrika));
        }

        HttpClient yonetici = Yonetici("Production");
        HttpResponseMessage sube = await yonetici.PostAsJsonAsync(Subeler, new JsonObject
        {
            ["names"] = new JsonObject { ["tr"] = "Bağlama Şubesi" },
            ["addresses"] = new JsonObject { ["tr"] = "Bağdat Caddesi 1" },
            ["phone"] = "+902165554433",
            ["timeZone"] = "Europe/Istanbul",
            ["slug"] = "baglama-subesi",
        });
        Assert.Equal(HttpStatusCode.Created, sube.StatusCode);
        SubeId = JsonDocument.Parse(await sube.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();

        HttpResponseMessage sayfa = await yonetici.PostAsJsonAsync("/api/admin/content/pages", new { locales = new[] { new { locale = "tr", title = "Bağlama", body = "x", slug = "baglama" } } });
        Assert.True(sayfa.IsSuccessStatusCode, await sayfa.Content.ReadAsStringAsync());
        SayfaId = JsonDocument.Parse(await sayfa.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();
    }

    public async Task DisposeAsync()
    {
        foreach (IDisposable nesne in atilacak)
        {
            nesne.Dispose();
        }

        await container.DisposeAsync();
    }

    internal HttpClient Yonetici(string ortam) => hostlar[ortam].Yonetici;

    internal HttpClient Ziyaretci(string ortam) => Istemci(hostlar[ortam].Fabrika);

    internal Gunluk Gunlugu(string ortam) => hostlar[ortam].Gunluk;

    internal IServiceProvider Hizmetler(string ortam) => hostlar[ortam].Fabrika.Services;

    /// <summary>
    /// `0029` AC-67 aralıklı kırmızısı (#153) — "bu istekte EF komutu yok" ölçüsü bir ZAMAN PENCERESİNE değil
    /// İSTEĞİN KENDİSİNE bakar. İstek bilinen bir TraceId ile (`traceparent`) gönderilir; Host'un istek kapsamı
    /// her kayda `TraceId:` yazar ve yalnız o kayıtlar sayılır. Pencere ölçüsü aynı anda koşan arka plan
    /// servisinin (outbox dağıtıcısı gibi) sorgusunu isteğe ait sanıyordu (CI run `46269881760`, deneme 1).
    /// </summary>
    internal static (HttpRequestMessage Istek, string Iz) Izli(HttpMethod metot, string adres, HttpContent? govde = null)
    {
        string iz = System.Diagnostics.ActivityTraceId.CreateRandom().ToHexString();
        HttpRequestMessage istek = new(metot, new Uri(adres, UriKind.Relative)) { Content = govde };
        istek.Headers.Add("traceparent", $"00-{iz}-{System.Diagnostics.ActivitySpanId.CreateRandom().ToHexString()}-01");
        return (istek, iz);
    }

    /// <summary>Kayıt verilen isteğin kapsamında mı (<see cref="Izli"/>).</summary>
    internal static bool IstegeAit(string kayit, string iz) => kayit.Contains($"TraceId:{iz}", StringComparison.Ordinal);

    /// <summary>`Microsoft.AspNetCore.Hosting.Diagnostics` kaydı (istek başlangıcı/bitişi): URL'yi sorgu dizesiyle yazar.</summary>
    internal static bool IstekGunluguMu(string kayit) =>
        kayit.Split(' ', 3) is [_, "Microsoft.AspNetCore.Hosting.Diagnostics", _];

    /// <summary>
    /// AC-54 (AP-08) — operatörün yapılandırması: verilen kategori Information'a çekilir ve günlük UYGULAMANIN
    /// kendi filtreleriyle yakalanır (yakalayıcıya özgü kural yok). Ziyaretçi istemcisi döner.
    /// </summary>
    internal (HttpClient Istemci, Gunluk Gunluk, IServiceProvider Hizmetler) OperatorHostu(string anahtar, string duzey)
    {
        WebApplicationFactory<Program> fabrika = Fabrika("Production", ek: builder => builder.UseSetting(anahtar, duzey), tumKategoriler: false);
        return (Istemci(fabrika), Gunlukler[fabrika], fabrika.Services);
    }

    /// <summary>Ek ayarlı bir Host (ör. giriş sınırı 1): ziyaretçi istemcisi ve günlüğü; Trace, bütün kategoriler.</summary>
    internal (HttpClient Ziyaretci, Gunluk Gunluk) EkHost(string ortam, Action<IWebHostBuilder> ek)
    {
        WebApplicationFactory<Program> fabrika = Fabrika(ortam, ek: ek);
        return (Istemci(fabrika), Gunlukler[fabrika]);
    }

    internal string Baglanti => container.GetConnectionString();

    /// <summary>
    /// `0032` D11 (S17) — ortamın BÜTÜN Host'larının kayıtları. Host'lar aynı veritabanını paylaşır ve her birinin
    /// outbox dağıtıcısı koşar: arka plan işi (bildirim işleyicisi) hangisinde çalışacağı belli olmayan bir Host'ta
    /// koşabilir. Yokluk ölçüsü hepsine bakar.
    /// </summary>
    internal IEnumerable<string> TumKayitlar() => Gunlukler.Values.Distinct().SelectMany(gunluk => gunluk.Kuyruk);

    /// <summary>`0032` — Host'ların paylaştığı sabit saatin şimdisi (bülten özetinin "süresi geçerli" ölçüsü).</summary>
    internal DateTimeOffset Simdi => saat.UtcNow;

    /// <summary>`0032` AC-101 — ek ayarlı bir Production Host'ta Yönetici oturumu ve günlüğü.</summary>
    internal async Task<(HttpClient Yonetici, Gunluk Gunluk)> EkYoneticiAsync(Action<IWebHostBuilder> ek)
    {
        WebApplicationFactory<Program> fabrika = Fabrika("Production", ek: ek);
        return (await GirAsync(fabrika), Gunlukler[fabrika]);
    }

    /// <summary>
    /// `0032` D11 — üretim filtre kurallarını KORUYAN Host (yakalayıcıya özgü Trace kuralı yok) ve verilen yakalayıcı.
    /// Üstüne yalnız yapılandırmayla: <c>CarGallery</c> ve <c>Microsoft.EntityFrameworkCore</c> <c>Trace</c>,
    /// <c>Microsoft.AspNetCore</c> <c>Information</c> (QA 1 B2). Yönetici ve ziyaretçi istemcisi döner.
    /// </summary>
    internal async Task<(HttpClient Yonetici, HttpClient Ziyaretci, IServiceProvider Hizmetler)> GizlilikHostuAsync(
        Microsoft.Extensions.Logging.ILoggerProvider yakalayici,
        Action<IWebHostBuilder>? ek = null)
    {
        WebApplicationFactory<Program> fabrika = Fabrika(
            "Production",
            ek: builder =>
            {
                builder.UseSetting("Logging:LogLevel:CarGallery", "Trace");
                builder.UseSetting("Logging:LogLevel:Microsoft.EntityFrameworkCore", "Trace");
                builder.UseSetting("Logging:LogLevel:Microsoft.AspNetCore", "Information");
                builder.ConfigureLogging(logging => logging.AddProvider(yakalayici));
                ek?.Invoke(builder);
            },
            tumKategoriler: false);
        return (await GirAsync(fabrika), Istemci(fabrika), fabrika.Services);
    }

    /// <summary>AC-37 (P0) — `413` yalnız Kestrel'de: gövde sınırı küçük, gerçek bir sunucu (düz HTTP).</summary>
    internal HttpClient KestrelZiyaretci() => Fabrika("Production", kestrel: true).CreateClient();

    /// <summary>
    /// `0030` AC-78 — Kestrel'li Host'ta Yönetici oturumu ve o Host'un günlüğü. Oturum çerezi `Secure`
    /// olduğu için düz HTTP'li Kestrel istemcisi onu kendiliğinden göndermez: giriş aynı veritabanına
    /// bağlı Production TestServer'ında yapılır ve çerez istemciye başlık olarak konur (oturum
    /// veritabanında, iki Host'ta da geçerli).
    /// </summary>
    internal async Task<(HttpClient Istemci, Gunluk Gunluk)> KestrelYoneticiAsync()
    {
        CerezKabi kap = new();
        HttpClient giris = hostlar["Production"].Fabrika.CreateDefaultClient(new Uri("https://localhost"), kap);
        DateTimeOffset an = Ileri();
        saat.Simdi = an;
        await IkinciAdim.GirAsync(giris, IdentityTestSettings.SeedAdminLoginId, CalisanParola, sir, an);
        string cerez = kap.Cerezler.GetCookieHeader(new Uri("https://localhost"));
        Assert.Contains(AdminSurface.SessionCookieName, cerez, StringComparison.Ordinal);

        WebApplicationFactory<Program> fabrika = Fabrika("Production", kestrel: true);
        HttpClient kestrel = fabrika.CreateClient();
        kestrel.DefaultRequestHeaders.Add("Cookie", cerez);
        return (kestrel, Gunlukler[fabrika]);
    }

    /// <summary>`0030` AC-5, AC-6 — rolü verilen bir personelin TestServer oturumu (Production Host).</summary>
    internal async Task<HttpClient> PersonelAsync(string loginId, string rol)
    {
        const string Ilk = "ilk-parola-1234";
        HttpResponseMessage acildi = await Yonetici("Production").PostAsJsonAsync($"{AdminSurface.RoutePrefix}/staff", new
        {
            displayName = "Galeri Personeli",
            loginId,
            initialPassword = Ilk,
            role = rol,
            preferredLocale = "tr",
            branchId = (Guid?)null,
        });
        Assert.True(acildi.StatusCode == HttpStatusCode.Created, await acildi.Content.ReadAsStringAsync());

        HttpClient istemci = Ziyaretci("Production");
        Assert.Equal(HttpStatusCode.OK, (await istemci.PostAsJsonAsync("/api/identity/sessions", new { loginId, password = Ilk })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await istemci.PostAsJsonAsync($"{AdminSurface.RoutePrefix}/me/password", new { currentPassword = Ilk, newPassword = CalisanParola })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await istemci.PostAsJsonAsync("/api/identity/sessions", new { loginId, password = CalisanParola })).StatusCode);
        return istemci;
    }

    /// <summary>
    /// `0030` AC-62 (sunucu yarısı) — tercih ettiği dil verilen GERÇEK bir Yönetici: açılış, parola değişimi,
    /// ikinci adım kurulumu ve iki fazlı giriş. Saat her girişte ileri gider (`0027` dersi).
    /// </summary>
    internal async Task<HttpClient> YoneticiAsync(string loginId, string dil)
    {
        const string Ilk = "ilk-parola-1234";
        HttpResponseMessage acildi = await Yonetici("Production").PostAsJsonAsync($"{AdminSurface.RoutePrefix}/staff", new
        {
            displayName = "Galeri Yöneticisi",
            loginId,
            initialPassword = Ilk,
            role = "manager",
            preferredLocale = dil,
            branchId = (Guid?)null,
        });
        Assert.True(acildi.StatusCode == HttpStatusCode.Created, await acildi.Content.ReadAsStringAsync());

        HttpClient istemci = Ziyaretci("Production");
        saat.Simdi = Ileri();
        Assert.Equal(HttpStatusCode.OK, (await istemci.PostAsJsonAsync("/api/identity/sessions", new { loginId, password = Ilk })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await istemci.PostAsJsonAsync($"{AdminSurface.RoutePrefix}/me/password", new { currentPassword = Ilk, newPassword = CalisanParola })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await istemci.PostAsJsonAsync("/api/identity/sessions", new { loginId, password = CalisanParola })).StatusCode);
        string kisiselSir = await IkinciAdim.KurAsync(istemci, saat.UtcNow);

        DateTimeOffset giris = Ileri();
        saat.Simdi = giris;
        HttpClient oturum = Ziyaretci("Production");
        await IkinciAdim.GirAsync(oturum, loginId, CalisanParola, kisiselSir, giris);
        return oturum;
    }

    /// <summary>Çerezleri tutan ve geri gönderen en küçük işleyici (`CreateDefaultClient` çerez tutmaz).</summary>
    private sealed class CerezKabi : DelegatingHandler
    {
        internal CookieContainer Cerezler { get; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string baslik = Cerezler.GetCookieHeader(request.RequestUri!);
            if (baslik.Length > 0)
            {
                request.Headers.Remove("Cookie");
                request.Headers.Add("Cookie", baslik);
            }

            HttpResponseMessage yanit = await base.SendAsync(request, cancellationToken);
            if (yanit.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? degerler))
            {
                foreach (string deger in degerler)
                {
                    Cerezler.SetCookies(request.RequestUri!, deger);
                }
            }

            return yanit;
        }
    }

    private readonly Dictionary<WebApplicationFactory<Program>, Gunluk> Gunlukler = [];

    /// <summary>
    /// `0033` P5 — her Host'un arka plan hizmetlerine son söz. Temel ortam dokunmaz; <see cref="SessizKuyrukOrtami"/>
    /// Leads'in outbox dağıtıcısını ve bildirim kuyruğunu kaldırır. <paramref name="acik"/> o Host'ta açık kalacakları
    /// söyler (<see cref="ArkaPlanliHost"/>).
    /// </summary>
    private protected virtual void HostuYapilandir(IWebHostBuilder builder, ArkaPlan acik)
    {
    }

    /// <summary>`0033` P5 — bir Host'ta açık kalacak arka plan hizmetleri.</summary>
    [Flags]
    internal enum ArkaPlan
    {
        Yok = 0,
        LeadsOutbox = 1,
        BildirimKuyrugu = 2,
    }

    /// <summary>
    /// `0033` P5 — verilen arka plan hizmetleri AÇIK bir Production Host; yakalayıcı ve ek ayarla. Host hemen başlar
    /// (hizmetler koşmaya başlar). Çağıran onu kendi testinin sonunda bırakır: açık kalan bir dağıtıcı sınıftaki başka
    /// bir testin kuyruğunu işletirdi.
    /// </summary>
    internal WebApplicationFactory<Program> ArkaPlanliHost(
        ArkaPlan acik,
        Microsoft.Extensions.Logging.ILoggerProvider? yakalayici = null,
        Action<IWebHostBuilder>? ek = null)
    {
        WebApplicationFactory<Program> fabrika = Fabrika(
            "Production",
            ek: builder =>
            {
                if (yakalayici is not null)
                {
                    builder.UseSetting("Logging:LogLevel:CarGallery", "Trace");
                    builder.UseSetting("Logging:LogLevel:Microsoft.EntityFrameworkCore", "Trace");
                    builder.UseSetting("Logging:LogLevel:Microsoft.AspNetCore", "Information");
                    builder.ConfigureLogging(logging => logging.AddProvider(yakalayici));
                }

                ek?.Invoke(builder);
            },
            tumKategoriler: yakalayici is null,
            arkaPlan: acik);
        _ = fabrika.Services;
        return fabrika;
    }

    private WebApplicationFactory<Program> Fabrika(string ortam, bool kestrel = false, Action<IWebHostBuilder>? ek = null, bool tumKategoriler = true, ArkaPlan arkaPlan = ArkaPlan.Yok)
    {
        Gunluk gunluk = new();
        WebApplicationFactory<Program> fabrika = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(ortam);
            builder.UseWebRoot(Path.Combine(AppContext.BaseDirectory, "TestWebRoot"));
            builder.UseSetting("ConnectionStrings:VehicleCatalog", container.GetConnectionString());
            IdentityTestSettings.Apply(builder);
            NotificationsTestSettings.Apply(builder);
            MediaTestSettings.Apply(builder);
            ek?.Invoke(builder);
            HostuYapilandir(builder, arkaPlan);

            // AC-54 — yakalayıcıya özgü Trace kuralı uygulamanın kategori kurallarını ezer (bütün kategoriler).
            // Operatör senaryosunda bu kural YOK: uygulamanın kendi filtreleri ölçülür.
            builder.ConfigureLogging(logging =>
            {
                logging.AddProvider(gunluk);
                if (tumKategoriler)
                {
                    logging.SetMinimumLevel(LogLevel.Trace).AddFilter<Gunluk>(null, LogLevel.Trace);
                }
            });
            if (kestrel)
            {
                builder.ConfigureKestrel(options =>
                {
                    options.Limits.MaxRequestBodySize = 2_000;
                    // Rastgele port AÇIKÇA: `UseKestrel(0)` paralel kurulumda uygulanmayıp varsayılan 5000'e
                    // düşebiliyordu ve macOS'ta 5000'i AirPlay tutuyor (ölçüldü: "address already in use").
                    options.Listen(System.Net.IPAddress.Loopback, 0);
                });
            }

            builder.ConfigureTestServices(services => services.AddSingleton<IClock>(saat));
        });

        if (kestrel)
        {
            fabrika.UseKestrel(0);
            fabrika.StartServer();
        }

        Gunlukler[fabrika] = gunluk;
        atilacak.Add(fabrika);
        return fabrika;
    }

    private async Task<HttpClient> GirAsync(WebApplicationFactory<Program> fabrika)
    {
        DateTimeOffset giris = Ileri();
        saat.Simdi = giris;
        HttpClient yonetici = Istemci(fabrika);
        await IkinciAdim.GirAsync(yonetici, IdentityTestSettings.SeedAdminLoginId, CalisanParola, sir, giris);
        return yonetici;
    }

    private DateTimeOffset Ileri()
    {
        DateTimeOffset an = girisAni;
        girisAni = girisAni.AddSeconds(90);
        return an;
    }

    private static HttpClient Istemci(WebApplicationFactory<Program> fabrika) => fabrika.CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        BaseAddress = new Uri("https://localhost"),
    });

    private sealed class AyarliSaat : IClock
    {
        internal DateTimeOffset Simdi { get; set; } = DateTimeOffset.UtcNow;

        public DateTimeOffset UtcNow => Simdi;
    }

    /// <summary>AC-54 — her kaydın düzeyi, kategorisi, iletisi, kapsamları ve iliştirilmiş istisnanın mesajı.</summary>
    [ProviderAlias("Gunluk")]
    internal sealed class Gunluk : ILoggerProvider, ISupportExternalScope
    {
        private IExternalScopeProvider kapsamlar = new LoggerExternalScopeProvider();

        internal ConcurrentQueue<string> Kuyruk { get; } = new();

        public ILogger CreateLogger(string categoryName) => new Yazici(this, categoryName);

        public void SetScopeProvider(IExternalScopeProvider scopeProvider) => kapsamlar = scopeProvider;

        public void Dispose()
        {
        }

        private sealed class Yazici(Gunluk gunluk, string kategori) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull => gunluk.kapsamlar.Push(state);

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                StringBuilder metin = new($"{logLevel} {kategori} {formatter(state, exception)} {state} {exception}");
                gunluk.kapsamlar.ForEachScope((kapsam, yazilan) => yazilan.Append(" | ").Append(kapsam), metin);
                gunluk.Kuyruk.Enqueue(metin.ToString());
            }
        }
    }
}

/// <summary>
/// `0033` P5 — Leads'in outbox dağıtıcısı ve bildirim kuyruğu BÜTÜN Host'larda kapalı ortam (ayrı konteyner).
/// `0032` S17 dersi: aynı veritabanını paylaşan her Host dağıtır, "kuyruk işletilmeden sil" sırası başka türlü yarışa
/// açıktır. Kuyruğu test, hizmetleri açık bir Host başlatarak işletir (<see cref="BaglamaOrtami.ArkaPlanliHost"/>).
///
/// <para>Kaldırma yalnız test Host'unda, <c>ConfigureTestServices</c> ile; <c>src</c> değişmez. Her hizmet tam bir kez
/// bulunup kaldırılmalı: bulunamazsa (kayıt biçimi değişti) Host kurulumu düşer, kapalı sanılan hizmet sessizce açık
/// kalmaz.</para>
/// </summary>
public sealed class SessizKuyrukOrtami : BaglamaOrtami
{
    private protected override void HostuYapilandir(IWebHostBuilder builder, ArkaPlan acik) =>
        builder.ConfigureTestServices(services =>
        {
            if (!acik.HasFlag(ArkaPlan.LeadsOutbox))
            {
                Kaldir(services, tur => tur.IsGenericType
                    && tur.Name == "OutboxDispatcherHostedService`1"
                    && tur.GetGenericArguments()[0].Name == "LeadsDbContext");
            }

            if (!acik.HasFlag(ArkaPlan.BildirimKuyrugu))
            {
                Kaldir(services, tur => tur.Name == "NotificationQueueHostedService");
            }
        });

    private static void Kaldir(IServiceCollection services, Func<Type, bool> secici)
    {
        ServiceDescriptor[] bulunan =
        [
            .. services.Where(tanim => tanim.ServiceType == typeof(Microsoft.Extensions.Hosting.IHostedService)
                && tanim.ImplementationFactory?.Method.ReturnType is { } tur && secici(tur)),
        ];
        if (bulunan.Length != 1)
        {
            throw new InvalidOperationException($"Arka plan hizmeti tam bir kez bulunmalıydı; bulunan: {bulunan.Length}.");
        }

        services.Remove(bulunan[0]);
    }
}
