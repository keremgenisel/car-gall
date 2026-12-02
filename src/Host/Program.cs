using CarGallery.BuildingBlocks;
using CarGallery.Host;
using CarGallery.Host.Localization;
using CarGallery.Host.Seo;
using CarGallery.Host.Schema;
using CarGallery.Host.Theme;
using CarGallery.Modules.Content;
using CarGallery.Modules.Dealership;
using CarGallery.Modules.Identity;
using CarGallery.Modules.Identity.Contracts.Setup;
using CarGallery.Modules.Leads;
using CarGallery.Modules.Media;
using CarGallery.Modules.Media.Contracts.Setup;
using CarGallery.Modules.Notifications;
using CarGallery.Modules.Notifications.Contracts.Setup;
using CarGallery.Modules.VehicleCatalog;
using CarGallery.Modules.VehicleReference;

using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.ResponseCompression;
using System.IO.Compression;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Statik varlıklar sıkıştırılmadan gidiyordu: 261 KB'lık JS paketi ham hâliyle transfer
// ediliyor ve yavaş bağlantıda ilk boyamayı geciktiriyordu (AC-35). Kestrel varsayılan
// olarak sıkıştırmaz; bu bir yapılandırma eksiğidir, uç kodunun sorunu değil.
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
    options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(
    [
        "application/javascript",
        "text/javascript",
        "image/svg+xml",
        "application/json",
    ]);
});

builder.Services.Configure<BrotliCompressionProviderOptions>(options =>
    options.Level = CompressionLevel.Optimal);
builder.Services.Configure<GzipCompressionProviderOptions>(options =>
    options.Level = CompressionLevel.Optimal);

builder.Services
    .AddOptions<LocalizationOptions>()
    .Bind(builder.Configuration.GetSection(LocalizationOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

string connectionString = builder.Configuration.GetConnectionString("VehicleCatalog")
    ?? throw new InvalidOperationException("ConnectionStrings:VehicleCatalog yapılandırılmamış.");

LocalizationOptions localization = builder.Configuration
    .GetSection(LocalizationOptions.SectionName)
    .Get<LocalizationOptions>()
    ?? throw new InvalidOperationException($"{LocalizationOptions.SectionName} bölümü yapılandırılmamış.");

// Host yalnızca modülü kaydeder ve endpoint'lerini toplar; iş mantığı burada yaşamaz
// (docs/architecture.md § 2.F, Yasak Listesi 20).
// 0010a — para birimi KURULUM BAŞINA SABİTTİR ve panelden değiştirilemez (C3, P3).
// Üs ayrı veriliyor: KWD/BHD/JOD/OMR üç ondalıklıdır ve üs kaybolursa `1250,500`
// sessizce `1250,50` gibi okunur.
builder.Services.AddVehicleCatalog(
    connectionString,
    localization.DefaultLocale,
    localization.EnabledLocales,
    builder.Configuration["Currency:Code"] ?? "TRY",
    builder.Configuration.GetValue<int?>("Currency:MinorUnitExponent") ?? 2,
    // 0010b/C26 — panel sayfa boyutu: varsayılan 25, üst sınır 100.
    builder.Configuration.GetValue<int?>("AdminPaging:PageSize") ?? 25,
    builder.Configuration.GetValue<int?>("AdminPaging:MaxPageSize") ?? 100);

// Model adı ve kasa tipi etiketleri referans veridir ve VehicleReference'a aittir
// (docs/architecture.md § 3). Catalog onlara yalnız Contracts üzerinden ulaşır.
builder.Services.AddVehicleReference(connectionString, localization.EnabledLocales);
// Modül kendi arka plan dağıtıcısını da kaydeder: DealershipDbContext internal'dır ve
// host onu göremez — sınırın doğru yerde durduğunun işareti.
// `0028` D7 — Maps Embed API anahtarı (`docs/deploy.md`); yoksa harita yalnız bağlantıdır.
builder.Services.AddDealership(
    connectionString,
    localization.DefaultLocale,
    localization.EnabledLocales,
    builder.Configuration["GoogleMaps:EmbedApiKey"]);

// `0017` — içerik sayfaları ve SSS. Etkin diller yapılandırmadan: eksik dil yalnız etkin
// dillerde sayılır (R9).
builder.Services.AddContent(connectionString, localization.DefaultLocale, localization.EnabledLocales);

// 0006 — personel kimliği. Süreler ve eşikler DAĞITIM YAPILANDIRMASINDAN gelir (C20);
// kabul kriterleri yapılandırılan değeri doğrular, koda gömülü bir sabiti değil.
//
// Başlangıç Yönetici parolası appsettings'te DEĞİL, ortam değişkenindedir: sır repoda
// durmaz (docs/conventions.md § 11). Yoksa uygulama başlamaz (D2, AC-53) — üretilmiş bir
// varsayılan, bilinen parolalı bir Yönetici hesabı demektir.
builder.Services.AddIdentity(new IdentitySetup(
    connectionString,
    localization.DefaultLocale,
    localization.EnabledLocales,
    builder.Configuration["Identity:SeedAdmin:LoginId"] ?? "yonetici@cargallery.local",
    builder.Configuration["Identity:SeedAdmin:Password"] ?? string.Empty,
    builder.Configuration["Identity:SeedAdmin:DisplayName"] ?? "Kurulum Yöneticisi",
    builder.Configuration.GetValue<int?>("Identity:AccessLifetimeMinutes") ?? 30,
    builder.Configuration.GetValue<int?>("Identity:RefreshLifetimeDays") ?? 14,
    builder.Configuration.GetValue<int?>("Identity:FailedAttemptThreshold") ?? 5,
    builder.Configuration.GetValue<int?>("Identity:LockoutMinutes") ?? 15,
    builder.Configuration.GetValue<int?>("Identity:MinimumPasswordLength") ?? 12,
    builder.Configuration.GetValue<int?>("Identity:PasswordIterations") ?? 210_000,
    builder.Configuration.GetValue<int?>("Identity:LoginRequestLimit") ?? 20,
    builder.Configuration.GetValue<int?>("Identity:LoginRequestWindowMinutes") ?? 10,
    builder.Configuration["Identity:TwoFactor:Issuer"] ?? "CarGallery",

    // 0013 D3 — SIRDIR: `appsettings.json`'da durmaz, ortam değişkeninden gelir
    // (docs/conventions.md § 11). Boş geçmek bilinçli: doğrulamayı modül yapıyor ve
    // eksik anahtarla uygulama ayağa kalkmıyor (AC-49).
    builder.Configuration["Identity:TwoFactor:EncryptionKey"] ?? string.Empty,
    builder.Configuration.GetValue<int?>("Identity:TwoFactor:RecoveryCodeCount") ?? 10,
    builder.Configuration.GetValue<int?>("Identity:TwoFactor:RecoveryCodeIterations") ?? 10_000,
    builder.Configuration.GetValue<int?>("Identity:TwoFactor:PendingEnrollmentMinutes") ?? 10,
    builder.Configuration.GetValue<int?>("Identity:TwoFactor:PendingLoginMinutes") ?? 5));

// 0005 — talep modülü. İKİ eşik var: `CapturedLeadLimit` C17'nin sayısıdır (10 dakikada
// 5) ve yalnız KAYIT OLUŞAN isteği sayar; `RequestLimit` kaba tekrarı kesen daha gevşek
// istek sınırıdır. İkisi ayrı, çünkü C17'yi boru hattına koymak formu birkaç kez yanlış
// dolduran dürüst ziyaretçiyi kilitlerdi. Yapılandırılabilir olmalarının tek nedeni
// kanıt üretimidir.
builder.Services.AddLeads(
    connectionString,
    localization.EnabledLocales,
    builder.Configuration.GetValue<int?>("Leads:RateLimit:CapturedLeadLimit") ?? 5,
    builder.Configuration.GetValue<int?>("Leads:RateLimit:RequestLimit") ?? 30,
    builder.Configuration.GetValue<int?>("Leads:RateLimit:WindowMinutes") ?? 10);

// 0009 — talep bildirimi. Sistemden dışarı posta gönderen TEK modül (C1, Yasak Listesi 17).
//
// Hiçbir alan için `??` ile üretilmiş bir varsayılan YOK (AC-26, AC-27, AC-28). Eksik
// yapılandırma burada patlar ve uygulama hiç ayağa kalkmaz; bu bilinçli: üretilmiş bir
// bildirim adresi, her talebin sessizce kimseye gitmemesi demektir ve o sessizlik tam
// olarak bu spec'in varlık nedeni. Kurulum parolasında (0006 D2) verilen karar aynısıdır.
//
// SMTP kullanıcı adı ve parolası appsettings'te DEĞİL, ortam değişkenindedir — sır repoda
// durmaz (docs/conventions.md § 11). Geliştirmede user-secrets.
//
// `0004` D2 · P1 — `Notifications:PublicBaseUrl` artık SİTENİN köküdür: e-posta bağlantıları,
// kanonik, sitemap ve robots.txt aynı değeri kullanır. Doğrulama burada, D2'nin kuralıyla
// (yol yok, yalnız http/https); geçersizse uygulama başlamaz ve mesaj anahtarı söyler.
SiteRoot siteRoot = SiteRoot.Parse(builder.Configuration[SiteRoot.ConfigurationKey]);
builder.Services.AddSingleton(siteRoot);

// `0004` D12 · P2 — belge metinleri (vitrin kataloğu + SEO kümesi); eksik anahtarla başlamaz.
builder.Services.AddSingleton(SeoCatalog.Load(AppContext.BaseDirectory, localization.EnabledLocales));

builder.Services.AddNotifications(new NotificationsSetup(
    connectionString,
    localization.DefaultLocale,
    builder.Configuration["Notifications:SetupNotificationAddress"] ?? string.Empty,
    siteRoot.Value,
    builder.Configuration["Notifications:SenderAddress"] ?? string.Empty,
    builder.Configuration["Notifications:Smtp:Host"] ?? string.Empty,
    builder.Configuration.GetValue<int?>("Notifications:Smtp:Port") ?? 0,
    builder.Configuration["Notifications:Smtp:User"] ?? string.Empty,
    builder.Configuration["Notifications:Smtp:Password"] ?? string.Empty,
    builder.Configuration.GetValue<bool?>("Notifications:Smtp:UseStartTls") ?? true,
    builder.Configuration.GetValue<int?>("Notifications:MaximumAttempts") ?? 0,
    builder.Configuration.GetValue<int?>("Notifications:RetryBaseSeconds") ?? 0,
    builder.Configuration.GetValue<int?>("Notifications:SendTimeoutSeconds") ?? 0),
    // `0018` — bülten aboneliği. Yine hiçbir alanın `??` ile üretilmiş varsayılanı YOK
    // (C14, AC-97): dönem anı, bağlantı süresi, üç sınır ya da imza sırrı eksikse uygulama
    // ayağa kalkmaz. İmza sırrı appsettings'te DEĞİL, ortam değişkenindedir (D25) —
    // değişirse eski bütün çıkış bağlantıları geçersiz olur (`docs/deploy.md`).
    new NewsletterSetup(
        localization.EnabledLocales,
        builder.Configuration["Notifications:Newsletter:SendDayOfWeek"] ?? string.Empty,
        builder.Configuration["Notifications:Newsletter:SendTimeUtc"] ?? string.Empty,
        builder.Configuration.GetValue<int?>("Notifications:Newsletter:ConfirmationLinkHours") ?? 0,
        builder.Configuration.GetValue<int?>("Notifications:Newsletter:RequestLimit") ?? 0,
        builder.Configuration.GetValue<int?>("Notifications:Newsletter:RequestWindowMinutes") ?? 0,
        builder.Configuration.GetValue<int?>("Notifications:Newsletter:ValidRequestLimit") ?? 0,
        builder.Configuration.GetValue<int?>("Notifications:Newsletter:ValidRequestWindowMinutes") ?? 0,
        builder.Configuration.GetValue<int?>("Notifications:Newsletter:AddressConfirmationLimit") ?? 0,
        builder.Configuration.GetValue<int?>("Notifications:Newsletter:AddressWindowHours") ?? 0,
        builder.Configuration["Notifications:Newsletter:UnsubscribeSigningKey"] ?? string.Empty));

// 0011 — medya hattı. R2 kovası ve CDN taban adresi DAĞITIM YAPILANDIRMASINDAN gelir
// (C6) ve hiçbirinin `??` ile üretilmiş varsayılanı YOK: filigran kaynağı
// yapılandırılmamışsa her fotoğraf filigransız çıkar ve galeri sahibinin satın aldığı tek
// garanti sessizce kaybolur. Sessizliği fotoğraflar rakip sitede göründüğünde fark edilir
// ve o noktada bütün türevlerin yeniden üretilmesi gerekir.
//
// Depolama anahtarı ve parolası appsettings'te DEĞİL, ortam değişkenindedir — sır repoda
// durmaz (docs/conventions.md § 11). Geliştirmede user-secrets.
//
// Sınırlar (bayt, piksel, deneme) appsettings'te durabilir: sır değil, operasyon ayarı.
builder.Services.AddMedia(new MediaSetup(
    connectionString,
    builder.Configuration["Media:Storage:ServiceUrl"] ?? string.Empty,
    builder.Configuration["Media:Storage:Bucket"] ?? string.Empty,
    builder.Configuration["Media:Storage:AccessKey"] ?? string.Empty,
    builder.Configuration["Media:Storage:SecretKey"] ?? string.Empty,
    builder.Configuration["Media:Storage:Region"] ?? string.Empty,
    builder.Configuration.GetValue<bool?>("Media:Storage:ForcePathStyle") ?? true,
    builder.Configuration["Media:PublicBaseUrl"] ?? string.Empty,
    builder.Configuration["Media:WatermarkObjectKey"] ?? string.Empty,
    builder.Configuration.GetValue<long?>("Media:MaximumByteSize") ?? 0,
    builder.Configuration.GetValue<long?>("Media:MaximumPixelCount") ?? 0,
    // AC-9 — kabul edilen tür kümesi de yapılandırmadan. `??` ile üretilmiş varsayılan
    // YOK: boş küme kuruluşta reddediliyor (AC-5'in aynı kapısı).
    builder.Configuration.GetSection("Media:AllowedImageFormats").Get<string[]>() ?? [],
    // 0012a/AC-14 — `alt` metni yalnız ETKİN bir locale için yazılabilir. Liste
    // `Localization` bölümünden geliyor: etkin dil kümesi kurulum genelindedir ve
    // modül başına ikinci bir kopyası olsaydı ikisi ayrışırdı (Yasak Listesi 21'in
    // aynı mantığı).
    localization.EnabledLocales));

// İlk yazma uçları ilk hata sözleşmesini getirdi. `500` yanıtı ASLA iç detay taşımaz:
// stack trace, SQL, dosya yolu, tip adı yok — yalnız `traceId`
// (docs/conventions.md § 5, 0005/AC-39, 0006/AC-59). Bu olmadan geliştirme ortamında
// istisna metni ziyaretçiye giderdi.
builder.Services.AddProblemDetails();

// `0029` **D8** · **D9** — bağlama hataları her ortamda istisna olarak fırlar ve TEK yerde `422`'ye çevrilir:
// Development'ta `500`, üretimde boş gövdeli `400` farkı kalkar. Çerçevenin "unhandled exception" kaydı bu
// çeviriyle işlenen istisna için açıkça bastırılır (P0-3: .NET 10 varsayılanına güvenilmez); kayıt yalnız
// uç ve alanı taşır (PM şartı (a)).
builder.Services.Configure<Microsoft.AspNetCore.Routing.RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
builder.Services.AddExceptionHandler<CarGallery.Host.Errors.BindingErrorHandler>();
// `0029` AC-54 (AP-08; QA 2 BULGU-1) — çerçevenin istek günlüğü URL'yi SORGU DİZESİYLE yazar; talep formu
// anonimdir. Kategori HER sağlayıcı için Warning'e sabitlenir: sağlayıcısız bir `AddFilter`, sağlayıcıya özgü
// bir yapılandırma kuralı (`Logging:Console:LogLevel:Microsoft.AspNetCore`) karşısında değerlendirilmiyordu.
// Önekle açılamaz; yalnız tam kategori adıyla bilerek açılır (sonucu `docs/deploy.md`'de).
builder.Services.AddSingleton<Microsoft.Extensions.Options.IPostConfigureOptions<Microsoft.Extensions.Logging.LoggerFilterOptions>, CarGallery.Host.Errors.RequestLogSuppression>();
builder.Services.Configure<ExceptionHandlerOptions>(options => options.SuppressDiagnosticsCallback = context =>
    CarGallery.Host.Errors.BindingErrorHandler.Handles(context.HttpContext, context.Exception));

// frontend-002 — kuruluma özel tema. Dört durum AYRIDIR (C5) ve yalnız birincisi sessiz:
// tema hiç verilmezse varsayılan palet çalışır; kısmi tema, tanınmayan anahtar, biçime
// uymayan değer ve kontrastı yetersiz tema uygulamayı HİÇ ayağa kaldırmaz.
//
// Erişilebilirlik tabanının bir yapılandırma hatasıyla sessizce kırılması, kırıldığının
// fark edilmemesi demektir — ve renk hatası gözle yıllarca fark edilmez (D3). Açılan ama
// okunamayan bir vitrin, açılmayan bir vitrinden kötüdür.
Result<ThemeOptions> theme = ThemeOptions.Create(builder.Configuration);

if (theme.IsFailure)
{
    throw new InvalidOperationException(ThemeErrorText.Describe(theme.Error));
}

builder.Services.AddSingleton(theme.Value);

builder.Services.AddSingleton(new LocalePrefixResolver(localization.DefaultLocale, localization.EnabledLocales));
builder.Services.AddSingleton<IndexHtmlRenderer>();
builder.Services.AddSingleton<SeoHeadBuilder>();
builder.Services.AddSingleton<AdminShellRenderer>();

// `0016b` (triyaj BULGU-3) — tohumun medya varlıkları `Media`'da kayıtlı değil; tohum
// bayrağı açıkken onları tohumun kendisi cevaplar ki tohum ilanı yeniden yansıtılınca
// galerisini kaybetmesin. `AddMedia`'dan SONRA: sardığı kayıt onunki.
if (builder.Configuration.GetValue<bool>("Development:SeedShowcase"))
{
    builder.Services.AddVehicleCatalogSeedMedia();
}

WebApplication app = builder.Build();

app.UseExceptionHandler();

// `0037` D1a — ProblemBody'nin düşürdüğü ayrılmış adlı parametre için Warning (ad, değer asla). UseExceptionHandler'ın
// HEMEN arkası: okuma `next()` sonrası `finally`'de, aşağıda fırlayan istisnada da yazılır (CLARIFY B5).
app.UseMiddleware<CarGallery.Host.Errors.ProblemParameterDropLogging>();

// KURULUM ADIMI. Migration'ı çalışan uygulama değil, bu tek seferlik koşu uygular
// (docs/decisions/0002). Süreç uygular ve biter; sunucu hiç açılmaz.
if (args.Contains(ModuleSchemaOperations.MigrateArgument, StringComparer.Ordinal))
{
    return await app.Services.ApplyModuleSchemasAsync(
        app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("CarGallery.Schema"));
}

// Çalışan uygulama migration UYGULAMAZ, yalnız uygulanmış mı diye bakar. Eksikse
// açıkça reddeder: sessizce devam etmek hatayı ilk ziyaretçiye ertelerdi ve o hata
// "tablo yok" diye okunurdu, "kurulum adımı atlandı" diye değil.
await app.Services.EnsureModuleSchemasAreCurrentAsync();

// Ters proxy arkasında ziyaretçinin gerçek adresi — 0005'in hız sınırı doğru bölünsün
// diye. Proxy AÇIKÇA listelenmemişse ara katman hiç eklenmez ve X-Forwarded-For yok
// sayılır: güvenilmeyen başlığa güvenmek, sınırı istemcinin kapatabilmesi demektir.
ForwardedHeadersOptions? forwardedHeaders = ForwardedHeadersSetup.Build(builder.Configuration);

if (forwardedHeaders is not null)
{
    app.UseForwardedHeaders(forwardedHeaders);
}

// Sıkıştırma statik dosya servisinden ÖNCE gelmeli, yoksa dosyalar ham geçer.
app.UseResponseCompression();
app.UseStaticFiles();

// Yönlendirme, locale katmanından ÖNCE çalışır ki eşleşen endpoint'ler bilinsin.
app.UseRouting();

// Hız sınırı BORU HATTINDA yaşar; modül yalnız politikayı tanımlar. Bu satır silinirse
// 0005/C17'nin sınırı sessizce kaybolur — Host.Tests bunu gerçek boru hattında sınıyor.
app.UseRateLimiter();

// Kimlik doğrulama da BORU HATTINDA yaşar; modül yalnız şemayı ve politikaları tanımlar.
// Bu üç satır silinirse yönetim yüzeyinin koruması SESSİZCE kaybolur — `Host.Tests`
// bunu gerçek boru hattında sınıyor.
app.UseAuthentication();
app.UseAuthorization();
app.UseIdentity();


app.UseMiddleware<LocalePrefixMiddleware>();

app.MapVehicleCatalog();
app.MapDealership();
app.MapContent();
app.MapVehicleReference();
app.MapIdentity();
app.MapLeads();
app.MapMedia();
app.MapNotifications();

// `0004` R7 · R8 — sitemap dizini, dil başına sitemap ve robots.txt (D3–D5).
app.MapSeo();

// Geliştirme ve görsel kanıt üretimi yolu. Bayrak kapalıyken hiçbir şey kaydedilmez
// ve bu uç noktalar hiç tanımlanmaz; üretimde erişilebilir bir yüzeyi yoktur.
if (builder.Configuration.GetValue<bool>("Development:SeedShowcase"))
{
    // Rota parametresi SVG gövdesine giriyor; serbest metin kabul etmek aynı origin'de
    // yansıtılmış XSS demektir (image/svg+xml içinde script çalışır). Seed yalnızca
    // cover-0..5 üretiyor, bu yüzden parametre int kısıtına bağlandı ve aralık dışı
    // değer 404 döner — kaçışa güvenmek yerine yüzey kapatıldı.
    app.MapGet("/seed-media/cover-{index:int}.svg", (int index) =>
        index is < 0 or > 5
            ? Results.NotFound()
            : Results.Content(
                $"""
                <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 480 360" width="480" height="360">
                  <rect width="480" height="360" fill="#3b4a63"/>
                  <path d="M70 230 L110 160 H370 L410 230 V270 H70 Z" fill="#8fa3c4"/>
                  <circle cx="140" cy="270" r="26" fill="#1f2a3d"/>
                  <circle cx="340" cy="270" r="26" fill="#1f2a3d"/>
                  <rect x="130" y="170" width="100" height="50" fill="#cfd9ea"/>
                  <rect x="250" y="170" width="100" height="50" fill="#cfd9ea"/>
                  <text x="240" y="330" text-anchor="middle" font-family="sans-serif" font-size="22" fill="#cfd9ea">cover-{index}</text>
                </svg>
                """,
                "image/svg+xml"));

    // `0016b` — galeri türevlerinin geliştirme karşılığı. Yine YALNIZ tam sayı parametre
    // (yukarıdaki XSS gerekçesi) ve aralık dışı her değer 404: tohumun 99 numaralı karesi
    // bilerek o yoldan geçer ve kırık yuvanın yer tutucusunu kanıtlatır (AC-69).
    //
    // SVG DEĞİL, JPEG: Chrome bayt başına bilgisi düşük görselleri LCP adayı saymıyor ve
    // düz renkli bir SVG kare hiçbir zaman LCP olmuyordu — ölçüldü, detayın LCP öğesi
    // fiyat paragrafı çıktı. `0016b` AC-83 ilk görselin LCP'sini ölçmek istiyor; kare bu
    // yüzden gerçek bir fotoğraf gibi sıkıştırılmış raster (degrade + ızgara).
    app.MapGet("/seed-media/frame-{index:int}-{width:int}x{height:int}.jpg", (int index, int width, int height) =>
        index is < 0 or > 29 || width is < 1 or > 1600 || height is < 1 or > 1600
            ? Results.NotFound()
            : Results.File(SeedFrames.Jpeg(index, width, height), "image/jpeg"));

    // Demo VERİSİ; şema değil. Şemayı kurulum adımı uygular ve yukarıdaki doğrulama
    // buraya gelinmeden önce eksikse zaten reddetmiştir.
    // `0021` D24 — tohum ilanları kurulumun on iki modeline, dolayısıyla dokuz markaya yayılır.
    IReadOnlyList<Guid> seedModelIds = await app.Services.SeedVehicleReferenceForDevelopmentAsync();
    int seedCount = builder.Configuration.GetValue<int?>("Development:SeedListingCount") ?? 200;
    await app.Services.SeedVehicleCatalogForDevelopmentAsync(seedCount, seedModelIds);
}

// `0022` D11 — performans ortamının en kötü hâli: ana sayfa metinleri her dilde, her alan
// sınırında. İlan tohumundan BAĞIMSIZ bayrak; `perf.yml` açar, e2e ortamı açmaz (e2e
// varsayılan metinleri bekleyen kriterleri de koşuyor).
if (builder.Configuration.GetValue<bool>("Development:SeedHomeTexts"))
{
    await app.Services.SeedHomeTextsForDevelopmentAsync();
}

// `0024` D9(c) · P9 — galeri profilinin en kötü hâli (bugün altı sınır uzunlukta sosyal hesap;
// `0025` program, `0026` logo aynı bayrağa eklenir). `perf.yml` açar, e2e ortamı açmaz.
if (builder.Configuration.GetValue<bool>("Development:SeedGalleryProfile"))
{
    // `0026` P9 — logo yalnız tohum medyası kayıtlıyken verilir; aksi hâlde kimlik çözülemezdi.
    await app.Services.SeedGalleryProfileForDevelopmentAsync(
        builder.Configuration.GetValue<bool>("Development:SeedShowcase") ? VehicleCatalogModule.SeedLogoMediaAssetId : null);
}

// Kurulum Yönetici hesabı olmadan hiç kimse giriş yapamaz ve sistem kalıcı olarak
// kapalı kalır (0006/D2, Tuzak 1). İdempotenttir: hesap varsa dokunulmaz.
//
// Bu bir DDL DEĞİL, tek satırlık DML'dir; ADR 0002'nin "çalışan uygulama migration
// uygulamaz" kuralını delmez. `identity` şemasının kendisi artık diğer üç modül gibi
// IModuleSchema üzerinden kurulum adımında uygulanıyor ve yukarıda doğrulanıyor.
await app.Services.EnsureSeedAdministratorAsync();

await app.RunAsync();

return 0;

/// <summary>Entegrasyon testlerinin giriş noktası olarak görebilmesi için.</summary>
public partial class Program;
