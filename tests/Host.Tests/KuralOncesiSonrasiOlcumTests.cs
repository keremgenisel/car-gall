using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CarGallery.BuildingBlocks;
using CarGallery.Modules.Identity.Contracts;
using CarGallery.Modules.VehicleReference;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Testcontainers.PostgreSql;

namespace CarGallery.Host.Tests;

/// <summary>
/// `0029` **AC-57** · **P10** — kural öncesi (`main`) ve sonrası (head) ölçüm tablosu. Dosya `main`'in temiz
/// worktree'sinde de AYNEN derlenir: yalnız `main`'de var olan yardımcıları kullanır. Ölçülen durum kodu
/// `OLCUM_CIKTI` verilirse oraya yazılır; `OLCUM_KIP=main` değilse her satırın `422` olduğu da doğrulanır.
/// Yarım vekil telde yalnız JSON kaçışıyla gelebildiği için gövdeler ham JSON'dur.
/// </summary>
public sealed class KuralOncesiSonrasiOlcumTests : IAsyncLifetime
{
    private const string CalisanParola = "calisan-parolasi-1";
    private const string IlanSlug = "toyota-corolla-2019-olc057";
    private static readonly Guid SeedModel = Guid.Parse("0192c000-0000-7000-8000-00000000000a");

    private readonly PostgreSqlContainer container = new PostgreSqlBuilder("postgres:17-alpine").WithDatabase("cargallery").Build();
    private readonly AyarliSaat saat = new();
    private readonly List<IDisposable> atilacak = [];
    private DateTimeOffset girisAni = new(2031, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public async Task InitializeAsync()
    {
        await container.StartAsync();
        await TestSchema.ApplyAsync(container.GetConnectionString());
    }

    public async Task DisposeAsync()
    {
        foreach (IDisposable nesne in atilacak)
        {
            nesne.Dispose();
        }

        await container.DisposeAsync();
    }

    private static readonly (string Uc, string Alan, string Girdi)[] Satirlar =
    [
        ("POST /api/admin/branches", "tr adres", "NUL"),
        ("POST /api/admin/branches", "tr adres", "yarım vekil"),
        ("POST /api/admin/content/pages", "tr başlık", "NUL"),
        ("POST /api/admin/content/pages", "tr başlık", "yarım vekil"),
        ("PUT /api/admin/vehicles/{id}", "en ilan açıklaması", "NUL"),
        ("PUT /api/admin/vehicles/{id}", "en ilan açıklaması", "yarım vekil"),
        ("POST /api/leads", "fullName", "NUL"),
        ("POST /api/leads", "fullName", "yarım vekil"),
        ("POST /api/leads", "message", "NUL"),
        ("POST /api/leads", "message", "yarım vekil"),
    ];

    [Fact(DisplayName = "0029/AC-57 (P10): kural öncesi/sonrası tablosu iki ortamda ölçülür; head'de her satır 422")]
    public async Task Olcum()
    {
        WebApplicationFactory<Program> uretim = Fabrika("Production");
        HttpClient kurulum = Istemci(uretim);
        saat.Simdi = Ileri();
        Assert.Equal(HttpStatusCode.OK, (await kurulum.PostAsJsonAsync("/api/identity/sessions", new { loginId = IdentityTestSettings.SeedAdminLoginId, password = IdentityTestSettings.SeedAdminPassword })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await kurulum.PostAsJsonAsync($"{AdminSurface.RoutePrefix}/me/password", new { currentPassword = IdentityTestSettings.SeedAdminPassword, newPassword = CalisanParola })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await kurulum.PostAsJsonAsync("/api/identity/sessions", new { loginId = IdentityTestSettings.SeedAdminLoginId, password = CalisanParola })).StatusCode);
        string sir = await IkinciAdim.KurAsync(kurulum, saat.UtcNow);
        await uretim.Services.SeedVehicleReferenceForDevelopmentAsync();

        StringBuilder tablo = new();
        tablo.AppendLine("| Ortam | Uç | Alan | Girdi | Durum | errorCode |");
        tablo.AppendLine("|---|---|---|---|---|---|");
        List<string> hatalar = [];
        int sira = 0;

        foreach (string ortam in new[] { "Production", "Development" })
        {
            WebApplicationFactory<Program> fabrika = ortam == "Production" ? uretim : Fabrika(ortam);
            DateTimeOffset giris = Ileri();
            saat.Simdi = giris;
            HttpClient yonetici = Istemci(fabrika);
            await IkinciAdim.GirAsync(yonetici, IdentityTestSettings.SeedAdminLoginId, CalisanParola, sir, giris);
            HttpClient ziyaretci = Istemci(fabrika);

            Guid sube = await SubeAcAsync(yonetici, ortam);
            Guid arac = await AracAcAsync(yonetici, sube, ortam);
            if (ortam == "Production")
            {
                await IlanEkleAsync(sube);
            }

            foreach ((string uc, string alan, string girdi) in Satirlar)
            {
                sira++;
                // JSON kaçışı: `\u0000` ya da `\ud800` — ham metin olarak gövdeye girer.
                string deger = girdi == "NUL" ? "Bağdat\\u0000Cad. 1" : "Bağdat \\ud800Cad.";
                HttpResponseMessage yanit = (uc, alan) switch
                {
                    ("POST /api/admin/branches", _) => await Gonder(yonetici, HttpMethod.Post, $"{AdminSurface.RoutePrefix}/branches",
                        $$"""{"names":{"tr":"Ölçüm {{sira}}"},"addresses":{"tr":"{{deger}}"},"phone":"+902165554433","timeZone":"Europe/Istanbul","slug":"olcum-{{sira}}"}"""),
                    ("POST /api/admin/content/pages", _) => await Gonder(yonetici, HttpMethod.Post, $"{AdminSurface.RoutePrefix}/content/pages",
                        $$"""{"locales":[{"locale":"tr","title":"{{deger}}","body":"x","slug":"olcum-{{sira}}"}]}"""),
                    ("PUT /api/admin/vehicles/{id}", _) => await Gonder(yonetici, HttpMethod.Put, $"{AdminSurface.RoutePrefix}/vehicles/{arac}",
                        AracGovdesi(sube, $"OLCUM{ortam[0]}0000000001", $$"""{"en":"{{deger}}"}""")),
                    _ => await Talep(ziyaretci, alan == "fullName" ? deger : "Ayşe Yılmaz", alan == "message" ? deger : "Merhaba"),
                };

                string metin = await yanit.Content.ReadAsStringAsync();
                string kod = "-";
                try
                {
                    kod = JsonDocument.Parse(metin).RootElement.TryGetProperty("errorCode", out JsonElement deger2) ? deger2.GetString() ?? "-" : "-";
                }
                catch (JsonException)
                {
                    kod = metin.Length == 0 ? "(boş gövde)" : "(JSON değil)";
                }

                tablo.AppendLine($"| {ortam} | `{uc}` | {alan} | {girdi} | `{(int)yanit.StatusCode}` | `{kod}` |");
                if (yanit.StatusCode != HttpStatusCode.UnprocessableEntity)
                {
                    hatalar.Add($"{ortam} {uc} {alan} {girdi}: {(int)yanit.StatusCode} {kod}");
                }
            }
        }

        if (Environment.GetEnvironmentVariable("OLCUM_CIKTI") is { Length: > 0 } cikti)
        {
            await File.WriteAllTextAsync(cikti, tablo.ToString());
        }

        if (Environment.GetEnvironmentVariable("OLCUM_KIP") != "main")
        {
            Assert.Empty(hatalar);
        }
    }

    private static string AracGovdesi(Guid sube, string vin, string aciklama) =>
        $$"""
        {"branchId":"{{sube}}","vehicleModelId":"{{SeedModel}}","bodyType":"suv","fuelType":"diesel","transmissionType":"automatic",
         "drivetrainType":"front-wheel-drive","trimLevel":"comfort","color":{"tr":"Beyaz"},"modelYear":2019,"mileageKilometers":45000,
         "priceAmount":750000,"priceOnRequest":false,"vin":"{{vin}}","listingTitle":{},"listingDescription":{{aciklama}},"optionalValues":[]}
        """;

    private static Task<HttpResponseMessage> Gonder(HttpClient client, HttpMethod yontem, string yol, string govde) =>
        client.SendAsync(new HttpRequestMessage(yontem, yol) { Content = new StringContent(govde, Encoding.UTF8, "application/json") });

    private static Task<HttpResponseMessage> Talep(HttpClient client, string ad, string mesaj)
    {
        HttpRequestMessage istek = new(HttpMethod.Post, "/api/leads")
        {
            Content = new StringContent(
                $$"""{"listingSlug":"{{IlanSlug}}","leadType":"information_request","locale":"tr","fullName":"{{ad}}","phone":"+905321112233","message":"{{mesaj}}","consentGiven":true}""",
                Encoding.UTF8,
                "application/json"),
        };
        istek.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString("N"));
        return client.SendAsync(istek);
    }

    private static async Task<Guid> SubeAcAsync(HttpClient yonetici, string ortam)
    {
        HttpResponseMessage yanit = await yonetici.PostAsJsonAsync($"{AdminSurface.RoutePrefix}/branches", new JsonObject
        {
            ["names"] = new JsonObject { ["tr"] = $"Ölçüm Şubesi {ortam}" },
            ["addresses"] = new JsonObject { ["tr"] = "Bağdat Caddesi 1" },
            ["phone"] = "+902165554433",
            ["timeZone"] = "Europe/Istanbul",
            ["slug"] = $"olcum-subesi-{ortam.ToLowerInvariant()}",
        });
        Assert.True(yanit.StatusCode == HttpStatusCode.Created, await yanit.Content.ReadAsStringAsync());
        return JsonDocument.Parse(await yanit.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();
    }

    private static async Task<Guid> AracAcAsync(HttpClient yonetici, Guid sube, string ortam)
    {
        HttpResponseMessage yanit = await Gonder(yonetici, HttpMethod.Post, $"{AdminSurface.RoutePrefix}/vehicles", AracGovdesi(sube, $"OLCUM{ortam[0]}0000000001", "{}"));
        Assert.True(yanit.StatusCode == HttpStatusCode.Created, await yanit.Content.ReadAsStringAsync());
        JsonElement govde = JsonDocument.Parse(await yanit.Content.ReadAsStringAsync()).RootElement;
        return (govde.TryGetProperty("vehicleId", out JsonElement id) ? id : govde.GetProperty("id")).GetGuid();
    }

    private async Task IlanEkleAsync(Guid sube)
    {
        await using NpgsqlConnection baglanti = new(container.GetConnectionString());
        await baglanti.OpenAsync();
        await using NpgsqlCommand komut = new(
            $$"""
            INSERT INTO vehicle_catalog.showcase_listings (
                listing_id, vehicle_id, is_reserved, showcase_sort_weight, published_at, slug,
                body_type_slug, fuel_type_slug, transmission_type_slug, drivetrain_type_slug,
                trim_level_slug, color_names, vehicle_model_id, model_year, mileage_kilometers,
                price_amount, price_currency_code, price_minor_unit_exponent, price_on_request,
                branch_id, branch_names, cover_asset_id, cover_media_url)
            VALUES (
                gen_random_uuid(), gen_random_uuid(), false, 0, now(), '{{IlanSlug}}',
                'sedan', 'diesel', 'automatic', 'front-wheel-drive',
                'comfort', '{"tr":"Beyaz"}'::jsonb, '{{SeedModel}}', 2019, 125000,
                1250000, 'TRY', 2, false,
                '{{sube}}', '{"tr":"Ölçüm Şubesi"}'::jsonb, NULL, NULL)
            """,
            baglanti);
        await komut.ExecuteNonQueryAsync();
    }

    private WebApplicationFactory<Program> Fabrika(string ortam)
    {
        WebApplicationFactory<Program> fabrika = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(ortam);
            builder.UseWebRoot(Path.Combine(AppContext.BaseDirectory, "TestWebRoot"));
            builder.UseSetting("ConnectionStrings:VehicleCatalog", container.GetConnectionString());
            IdentityTestSettings.Apply(builder);
            NotificationsTestSettings.Apply(builder);
            MediaTestSettings.Apply(builder);
            builder.ConfigureTestServices(services => services.AddSingleton<IClock>(saat));
        });
        atilacak.Add(fabrika);
        return fabrika;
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
}
