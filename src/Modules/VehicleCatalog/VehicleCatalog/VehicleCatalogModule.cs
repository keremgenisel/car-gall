using CarGallery.BuildingBlocks;
using CarGallery.BuildingBlocks.Concurrency;
using CarGallery.BuildingBlocks.Schema;
using CarGallery.BuildingBlocks.Outbox;
using CarGallery.Modules.Dealership.Contracts.Events;
using CarGallery.Modules.VehicleCatalog.Application;
using CarGallery.Modules.VehicleCatalog.Application.Detail;
using CarGallery.Modules.VehicleCatalog.Application.Development;
using CarGallery.Modules.VehicleCatalog.Application.EventHandlers;
using CarGallery.Modules.VehicleCatalog.Application.FieldSettings;
using CarGallery.Modules.VehicleCatalog.Application.Listings;
using CarGallery.Modules.VehicleCatalog.Application.Projection;
using CarGallery.Modules.VehicleCatalog.Application.Showcase;
using CarGallery.Modules.VehicleCatalog.Application.Vehicles;
using CarGallery.Modules.VehicleCatalog.Contracts.Admin;
using CarGallery.Modules.VehicleCatalog.Domain;
using CarGallery.Modules.VehicleCatalog.Contracts.Detail;
using CarGallery.Modules.VehicleCatalog.Contracts.FieldSettings;
using CarGallery.Modules.VehicleCatalog.Contracts.Listings;
using CarGallery.Modules.VehicleCatalog.Contracts.Showcase;
using CarGallery.Modules.VehicleCatalog.Endpoints;
using CarGallery.Modules.VehicleCatalog.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Routing;

namespace CarGallery.Modules.VehicleCatalog;

/// <summary>
/// Modülün tek giriş noktası: DI kaydı ve endpoint kaydı. Host yalnızca bunu çağırır
/// (docs/conventions.md § 3).
/// </summary>
public static class VehicleCatalogModule
{
    public static IServiceCollection AddVehicleCatalog(
        this IServiceCollection services,
        string connectionString,
        string defaultLocale,
        IReadOnlyList<string> enabledLocales,
        string currencyCode,
        int currencyMinorUnitExponent,
        // C26 — panel sayfa boyutu dağıtım yapılandırmasından. Vitrin tarafının 24'ü
        // AYRI bir eksen: biri ziyaretçinin ızgarası, diğeri personelin tablosu.
        int adminPageSize,
        int adminMaxPageSize)
    {
        services.AddDbContext<VehicleCatalogDbContext>(options =>
            options.UseNpgsql(
                connectionString,
                npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", VehicleCatalogDbContext.Schema)));

        services.AddSingleton(BuildLocaleOptions(defaultLocale, enabledLocales));
        services.AddSingleton<IClock, SystemClock>();

        // 0003 C1 — dinleyiciler ilk kez DI'a bağlanıyor. 0001 X10'da kapsam dışı bırakılan
        // bu adım 0003'e devredildi; bugüne kadar "dinleyen var, konuşan yok"tu.
        // Yayıncı bu kayıtları GÖRMEZ: dağıtıcı alıcıları DI'dan çözer (C7, Yasak Listesi 18).
        services.AddScoped<IIntegrationEventDispatchTarget, BranchDetailsChangedHandler>();
        services.AddScoped<IIntegrationEventDispatchTarget, BranchDeactivatedHandler>();

        // 0011/AC-36 — medya duyurusunun alıcısı. Bu kayıt olmadan handler yazılmış ama
        // KABLOLANMAMIŞ kalıyordu: dağıtıcı alıcıları DI'dan çözer ve kayıtsız bir alıcı
        // hiçbir zaman çağrılmaz. `0003`'ün kaçan hatası birebir buydu.
        services.AddScoped<IIntegrationEventDispatchTarget, MediaAssetReadyHandler>();
        services.AddScoped<IIntegrationEventDispatchTarget, MediaAssetFailedHandler>();
        services.AddScoped<IIntegrationEventHandler<BranchDetailsChanged>, BranchDetailsChangedHandler>();
        services.AddScoped<IIntegrationEventHandler<BranchDeactivated>, BranchDeactivatedHandler>();
        services.AddScoped<IVehicleModelNameResolver, VehicleModelNameResolver>();
        services.AddScoped<IBodyTypeCatalog, BodyTypeCatalog>();
        // 0015 R16 — yakıt ve vitesin kanonik kümesi (D17: mevcut public uçların kaynağı).
        services.AddScoped<IReferenceTermCatalog, ReferenceTermCatalog>();
        services.AddScoped<IReferenceLabelResolver, ReferenceLabelResolver>();
        // Şema Host'a ENJEKSİYONLA görünür; elle tutulan bir liste yok. Yeni bir
        // modül eklendiğinde kurulum ve doğrulama yollarına kendiliğinden katılır.
        services.AddScoped<IModuleSchema>(provider => new ModuleSchema<VehicleCatalogDbContext>(
            provider.GetRequiredService<VehicleCatalogDbContext>(),
            "VehicleCatalog"));

        services.AddScoped<IShowcaseListingQueries, ShowcaseListingQueries>();
        // 0014 D3 — ana sayfanın öne çıkan bölümü.
        services.AddScoped<IFeaturedListingQueries, FeaturedListingQueries>();
        services.AddScoped<IShowcaseBrandQueries, ShowcaseBrandQueries>();
        services.AddScoped<IShowcaseListingDetailQueries, ShowcaseListingDetailQueries>();

        // `0004` P9 — sitemap'in görünür ilan adresleri; aynı okuma modeli.
        services.AddScoped<IShowcaseSitemapQueries, ShowcaseSitemapQueries>();
        services.AddScoped<IFieldSettingsQueries, FieldSettingsQueries>();
        services.AddScoped<FieldSettingAdminCommands>();

        // 0005 R7/R8 — talep anlık görüntüsünün kaynağı. Locale almaz, çeviri çözmez.
        services.AddScoped<IListingSnapshotQueries, ListingSnapshotQueries>();

        // 0009 D5 — bildirimdeki detay bağlantısının slug'ı.
        services.AddScoped<IListingSlugQueries, ListingSlugQueries>();

        // 0018 D11 — bülten satırının değişken verisi; model ADI değil KİMLİĞİ döner (C12).
        services.AddScoped<IListingSummaryQueries, ListingSummaryQueries>();
        // `0032` D6 — talep detayının araç bağlantısı (ilan → araç kimliği).
        services.AddScoped<IListingVehicleQueries, ListingVehicleQueries>();

        // 0010a — yazma yüzeyi. Para birimi KURULUM BAŞINA SABİTTİR ve panelden
        // değiştirilemez (C3, P3): personel yalnız tutar girer.
        services.AddSingleton(new CatalogCurrencyOptions(currencyCode, currencyMinorUnitExponent));
        // Kayıt ve düzenlemenin ORTAK kuralları tek yerde: aynı invariant iki komutta
        // iki farklı şey olmasın (0010b, bilinen tuzak 3).
        services.AddSingleton(new CatalogAdminPagingOptions(adminPageSize, adminMaxPageSize));
        services.AddScoped<VehicleWriteRules>();
        services.AddScoped<CreateVehicleCommand>();
        services.AddScoped<UpdateVehicleCommand>();
        services.AddScoped<UpdateVehicleMediaCommand>();
        services.AddScoped<IVehicleMediaQueries, VehicleMediaQueries>();
        services.AddScoped<IVehicleAdminQueries, VehicleAdminQueries>();

        // 0012b D14 — modülün outbox'ı. KONKRET tiple kaydediliyor (C11): paylaşılan
        // non-generic bir soyutlama 2026-10-11'de silindi (`7e8bdef`, #52) çünkü DI'da
        // son kayıt kazanıyordu ve bir modülün duyurusu HİÇ kalıcı olmuyordu. Konkret
        // tip hangi şemaya yazdığını imzasında taşıyor.
        services.AddScoped<OutboxWriter<VehicleCatalogDbContext>>();
        services.AddScoped<VehicleCatalogUnitOfWork>();
        services.AddScoped<ShowcaseProjectionWriter>();

        // 0012c C9/D55 — `0012b`'nin KAÇAN HATASI. `ListingTransitionCommands` bu seçeneği
        // kurucusunda istiyor ama modül onu kaydetmiyordu; uygulama yalnızca `Identity` ve
        // `Dealership` aynı tipi singleton olarak kaydettiği için ayakta kalıyordu. O iki
        // satırdan biri kalksaydı katalogun BÜTÜN durum geçişleri çalışma zamanında
        // düşerdi ve hiçbir test bunu yakalamazdı: entegrasyon testleri komutu elle
        // kuruyor. Aynı aile #52'nin bedeli ödenen tuzağıydı — DI'da kimin neyi
        // kaydettiği sessizce yanlış olabiliyor.
        //
        // Tip parametresi D57 ile geldi ve D55'in yarım bıraktığı yeri kapatıyor: kayıt
        // eklendikten sonra ÜÇ modül aynı non-generic tipi kaydediyordu, kap tek ve son
        // kayıt kazanıyordu. Üçü de `.Default` olduğu için fark görünmüyordu; bir modül
        // kendi kilit süresini ayarladığı gün diğer ikisinin süresi onunla değişirdi.
        services.AddSingleton(InvariantGuardOptions<VehicleCatalogDbContext>.Default);

        services.AddScoped<ListingTransitionCommands>();
        services.AddScoped<ListingFeatureCommands>();
        services.AddScoped<ListingBulkCommands>();
        // 0023 — satışı geri alma: değerlendirme TEK yerde, komut ve önizleme onu paylaşıyor.
        services.AddScoped<SaleRevertAssessor>();
        services.AddScoped<ListingSaleReversalCommand>();
        services.AddScoped<ListingSaleReversalQueries>();

        services.AddScoped(provider => new OutboxDispatcher<VehicleCatalogDbContext>(
            provider.GetRequiredService<VehicleCatalogDbContext>(),
            provider,
            provider.GetRequiredService<IClock>(),
            new OutboxDispatchOptions(),
            provider.GetRequiredService<ILogger<OutboxDispatcher<VehicleCatalogDbContext>>>()));

        // Arka plan dağıtıcısı modülün KENDİ kaydıdır: outbox tablosu bu modülün
        // şemasındadır ve onu okuyan da bu modülün `DbContext`'idir (Yasak Listesi 16).
        services.AddHostedService(provider => new OutboxDispatcherHostedService<VehicleCatalogDbContext>(
            provider.GetRequiredService<IServiceScopeFactory>(),
            provider.GetRequiredService<ILogger<OutboxDispatcherHostedService<VehicleCatalogDbContext>>>()));

        return services;
    }

    /// <summary>
    /// Migration'ı uygular ve vitrini örnek veriyle doldurur. YALNIZCA geliştirme ve
    /// kanıt üretimi içindir; üretim yolunda çağrılmaz.
    /// </summary>
    public static async Task SeedVehicleCatalogForDevelopmentAsync(
        this IServiceProvider services,
        int listingCount,
        IReadOnlyList<Guid> vehicleModelIds,
        CancellationToken cancellationToken = default)
    {
        using IServiceScope scope = services.CreateScope();

        // `0021` D24 — ilanlar birden çok markaya yayılır. İlan adresi kanonik TAM addan
        // üretildiği için (marka + model, D17) adlar sözleşmeden okunur.
        IReadOnlyDictionary<Guid, string> canonicalNames = await scope.ServiceProvider
            .GetRequiredService<IVehicleModelNameResolver>()
            .ResolveCanonicalNamesAsync(vehicleModelIds, cancellationToken);
        List<(Guid Id, string CanonicalName)> models =
        [
            .. vehicleModelIds
                .Where(canonicalNames.ContainsKey)
                .Select(id => (id, canonicalNames[id]))
        ];

        VehicleCatalogDbContext context = scope.ServiceProvider.GetRequiredService<VehicleCatalogDbContext>();
        CatalogCurrencyOptions currency = scope.ServiceProvider.GetRequiredService<CatalogCurrencyOptions>();
        ShowcaseSeeder seeder = new(
            context,
            scope.ServiceProvider.GetRequiredService<IClock>(),
            new CatalogCurrency(currency.Code, currency.MinorUnitExponent));
        await seeder.SeedAsync(listingCount, models, cancellationToken);
    }

    /// <summary>
    /// `0016b` (triyaj BULGU-3) — tohum varlıklarını `Media`'da "var" kılar: kayıtlı
    /// <c>IMediaAssetQueries</c>'i, tohum kimliklerini kendisi cevaplayan bir sorguyla sarar.
    /// YALNIZ <c>Development:SeedShowcase</c> açıkken ve <c>AddMedia</c>'dan SONRA çağrılır.
    /// </summary>
    public static IServiceCollection AddVehicleCatalogSeedMedia(this IServiceCollection services) =>
        SeedAwareMediaAssetQueries.Register(services);

    /// <summary>
    /// `0026` P9 — perf koşusunun logosunun tohum kimliği; yalnız tohum medyası kayıtlıyken
    /// (<see cref="AddVehicleCatalogSeedMedia"/>) çözülür. Host galeri profili tohumuna verir.
    /// </summary>
    public static Guid SeedLogoMediaAssetId => SeedMediaAssets.LogoId;

    public static void MapVehicleCatalog(this IEndpointRouteBuilder builder)
    {
        builder.MapShowcaseEndpoints();
        builder.MapFieldSettingsEndpoints();

        // 0010a — panelin araç yüzeyi. `AdminSurface` kökü altında ve oturum politikasıyla;
        // C18'in rota tarayan testi onu kendiliğinden kapsar.
        builder.MapVehicleAdminEndpoints();
    }

    /// <summary>
    /// Eksik veya geçersiz yapılandırmayla uygulama AYAĞA KALKMAZ, çalışma anında patlamaz
    /// (docs/conventions.md § 11).
    /// </summary>
    private static ShowcaseLocaleOptions BuildLocaleOptions(string defaultLocale, IReadOnlyList<string> enabledLocales)
    {
        Result<Locale> parsedDefault = Locale.Create(defaultLocale);
        if (parsedDefault.IsFailure)
        {
            throw new InvalidOperationException($"Varsayılan locale geçersiz: '{defaultLocale}'.");
        }

        List<Locale> enabled = [];
        foreach (string code in enabledLocales)
        {
            Result<Locale> parsed = Locale.Create(code);
            if (parsed.IsFailure)
            {
                throw new InvalidOperationException($"Etkin locale listesinde geçersiz kod: '{code}'.");
            }

            enabled.Add(parsed.Value);
        }

        if (enabled.Count == 0 || !enabled.Any(locale => locale.Code == parsedDefault.Value.Code))
        {
            throw new InvalidOperationException("Etkin locale listesi boş olamaz ve varsayılan locale'i içermelidir.");
        }

        return new ShowcaseLocaleOptions(parsedDefault.Value, enabled);
    }
}
