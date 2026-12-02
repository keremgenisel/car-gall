using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;
using CarGallery.BuildingBlocks;
using CarGallery.BuildingBlocks.Errors;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CarGallery.Host.Tests;

/// <summary>
/// `0037` **AC-17** (PM şartı (a), D1a) — düşen ayrılmış adlı parametrenin Warning satırı, GERÇEK istekle ve
/// ÜRETİM günlük filtreleriyle (yakalayıcıya özgü Trace kuralı yok; kategori kuralları uygulamanın).
///
/// <para><b>Boru hattına giriş (B5 ii):</b> yalnız bu testin Host'una bir <see cref="IStartupFilter"/> eklenir;
/// <c>next(app)</c>'i ÖNCE çağırır, ucu SONRA ekler (<c>app.Run</c>). <c>Program</c>'ın boru hattında eşleşmeyen
/// istek aşağı düşer; uç böylece <c>UseExceptionHandler</c>'ın ve düşme ara katmanının İÇİNDE koşar. Pozitif
/// kontrol: yanıt <c>422</c>'dir (<c>404</c> değil).</para>
///
/// <para><b>Kök etkinlik ölçüsü (PM: yoksa dur):</b> uç, isteğin <see cref="IHttpActivityFeature"/> etkinliğinin
/// varlığını yanıt başlığına yazar. Host'a hiçbir <c>ActivityListener</c> eklenmez.</para>
///
/// <para>Host test başına kurulur ve atılır (inotify dersi); veritabanı <see cref="BaglamaOrtami"/>'nindir.</para>
/// </summary>
public sealed class DusmeGunluguTests(BaglamaOrtami ortam) : IClassFixture<BaglamaOrtami>
{
    private const string Yol = "/api/__test/0037/problem-drop";
    private const string Deger = "ISARET0037DEGER";
    private const string EtkinlikBasligi = "X-0037-Activity";

    [Fact(DisplayName = "0037/AC-17: ayrılmış `status` düşer — 422 (sayı), isteğin TraceId'li günlüğünde tam bir Warning (kategori, test.code, status), değer hiçbir satırda yok; kök etkinlik dinleyicisiz var")]
    public async Task Status_Duser_WarningYazilir()
    {
        (HttpResponseMessage yanit, string[] kayitlar, string[] tumu) = await GonderAsync("status");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, yanit.StatusCode);
        Assert.Equal("True", yanit.Headers.GetValues(EtkinlikBasligi).Single());
        JsonElement govde = JsonDocument.Parse(await yanit.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(422, govde.GetProperty("status").GetInt32());

        string satir = Assert.Single(kayitlar, kayit => kayit.StartsWith($"Warning {ProblemParameterDropKategorisi} ", StringComparison.Ordinal));
        Assert.Contains("test.code", satir, StringComparison.Ordinal);
        Assert.Contains("Problem parametresi düştü: test.code status", satir, StringComparison.Ordinal);
        Assert.NotEmpty(kayitlar);
        Assert.DoesNotContain(tumu, kayit => AracYazmaSirasiTests.IsaretVar(kayit, Deger));
    }

    [Fact(DisplayName = "0037/AC-17 (var eşi): ayrılmış ad taşımayan hata (`field`) — 422, o kategoride satır yok")]
    public async Task AyrilmisAdYok_SatirYok()
    {
        (HttpResponseMessage yanit, string[] kayitlar, _) = await GonderAsync("alan");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, yanit.StatusCode);
        Assert.Equal("True", yanit.Headers.GetValues(EtkinlikBasligi).Single());

        // Üretim filtreleriyle bu istek HİÇ kayıt üretmeyebilir (istek günlüğü Warning'e sabit): "satır yok"un
        // pozitif kontrolü aynı Host kurulumunda satırın ÇIKTIĞI `status` testidir.
        Assert.DoesNotContain(kayitlar, kayit => kayit.Contains(ProblemParameterDropKategorisi, StringComparison.Ordinal));
    }

    [Fact(DisplayName = "0037/AC-17 (B5 i): Create sonra istisna — 500, Warning satırı yine var (okuma finally'de), değer yok")]
    public async Task Istisna_WarningYineVar()
    {
        (HttpResponseMessage yanit, string[] kayitlar, string[] tumu) = await GonderAsync("istisna");

        Assert.Equal(HttpStatusCode.InternalServerError, yanit.StatusCode);
        Assert.Single(kayitlar, kayit => kayit.StartsWith($"Warning {ProblemParameterDropKategorisi} ", StringComparison.Ordinal)
            && kayit.Contains("Problem parametresi düştü: test.code status", StringComparison.Ordinal));
        Assert.DoesNotContain(tumu, kayit => AracYazmaSirasiTests.IsaretVar(kayit, Deger));
    }

    [Fact(DisplayName = "0037/AC-17 (pozitif kontrol): işaret araması günlükte değeri bulur")]
    public void IsaretAramasi_Bulur() =>
        Assert.True(AracYazmaSirasiTests.IsaretVar($"Warning x {Deger} | TraceId:0af7651916cd43dd8448eb211c80319c", Deger));

    private const string ProblemParameterDropKategorisi = "CarGallery.Host.Errors.ProblemParameterDrop";

    /// <summary>Uç biçimiyle tek istek; yanıt, isteğin TraceId'li kayıtları ve Host'un bütün kayıtları.</summary>
    private async Task<(HttpResponseMessage Yanit, string[] Kayitlar, string[] Tumu)> GonderAsync(string bicim)
    {
        Yakalayici yakalayici = new();
        await using WebApplicationFactory<Program> fabrika = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseWebRoot(Path.Combine(AppContext.BaseDirectory, "TestWebRoot"));
            builder.UseSetting("ConnectionStrings:VehicleCatalog", ortam.Baglanti);
            IdentityTestSettings.Apply(builder);
            NotificationsTestSettings.Apply(builder);
            MediaTestSettings.Apply(builder);
            builder.ConfigureLogging(logging => logging.AddProvider(yakalayici));
            builder.ConfigureTestServices(services => services.AddSingleton<IStartupFilter>(new TestUcu()));
        });

        HttpClient istemci = fabrika.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        (HttpRequestMessage istek, string iz) = BaglamaOrtami.Izli(HttpMethod.Get, $"{Yol}?bicim={bicim}");
        HttpResponseMessage yanit = await istemci.SendAsync(istek);
        await yanit.Content.LoadIntoBufferAsync();

        string[] tumu = [.. yakalayici.Kuyruk];
        return (yanit, [.. tumu.Where(kayit => BaglamaOrtami.IstegeAit(kayit, iz))], tumu);
    }

    /// <summary>B5 ii — boru hattının SONUNA eklenen test ucu: ürün yolunda yok.</summary>
    private sealed class TestUcu : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            next(app);
            app.Map(Yol, uc => uc.Run(async context =>
            {
                context.Response.Headers[EtkinlikBasligi] = (context.Features.Get<IHttpActivityFeature>()?.Activity is not null).ToString();
                string bicim = context.Request.Query["bicim"].ToString();
                Error hata = Error.With("test.code", bicim == "alan" ? "field" : "status", Deger);
                Dictionary<string, object?> govde = ProblemBody.Create(StatusCodes.Status422UnprocessableEntity, hata);

                if (bicim == "istisna")
                {
                    throw new InvalidOperationException("0037 AC-17 istisna yolu");
                }

                context.Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
                await context.Response.WriteAsJsonAsync(govde);
            }));
        };
    }

    /// <summary>Düzey, kategori, ileti ve kapsamlar (TraceId); filtre KURMAZ: uygulamanın kuralları geçerli.</summary>
    private sealed class Yakalayici : ILoggerProvider, ISupportExternalScope
    {
        private IExternalScopeProvider kapsamlar = new LoggerExternalScopeProvider();

        internal ConcurrentQueue<string> Kuyruk { get; } = new();

        public ILogger CreateLogger(string categoryName) => new Yazici(this, categoryName);

        public void SetScopeProvider(IExternalScopeProvider scopeProvider) => kapsamlar = scopeProvider;

        public void Dispose()
        {
        }

        private sealed class Yazici(Yakalayici yakalayici, string kategori) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull => yakalayici.kapsamlar.Push(state);

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                StringBuilder metin = new($"{logLevel} {kategori} {formatter(state, exception)} {state} {exception}");
                yakalayici.kapsamlar.ForEachScope((kapsam, yazilan) => yazilan.Append(" | ").Append(kapsam), metin);
                yakalayici.Kuyruk.Enqueue(metin.ToString());
            }
        }
    }
}
