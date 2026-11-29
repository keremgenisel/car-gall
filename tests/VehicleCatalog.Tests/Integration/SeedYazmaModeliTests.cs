using CarGallery.Modules.VehicleCatalog.Application.Development;
using CarGallery.Modules.VehicleCatalog.Domain;
using CarGallery.Modules.VehicleCatalog.Infrastructure;
using CarGallery.Modules.VehicleCatalog.Infrastructure.ReadModel;
using CarGallery.Modules.Media.Contracts.Assets;
using Microsoft.EntityFrameworkCore;

namespace CarGallery.Modules.VehicleCatalog.Tests.Integration;

/// <summary>
/// 0010a/D12 — geliştirme seed'i YAZMA modelini de yazar.
///
/// <para>Bu spec'e kadar agregatlar bellekte kurulup atılıyordu. Yazma modeli gelince o
/// hâl bir yalana dönüşürdü: arkasında araç kaydı olmayan iki yüz vitrin satırı ve bomboş
/// bir panel listesi. Kanıt görüntüleri de o yalanı gösterirdi.</para>
///
/// <para>Kendi veritabanını kurar: paylaşılan fikstür başka testlerin yazdığı satırları
/// taşıyor ve "seed kaç satır yazdı" sorusu ancak boş bir şemada ölçülebilir
/// (docs/testing.md § 4).</para>
/// </summary>
public sealed class SeedYazmaModeliTests : IAsyncLifetime
{
    /// <summary>Kurulumun tek para birimi; seed tramer tutarını `Money` ile yazıyor (0010b D17).</summary>
    private static readonly CatalogCurrency Para = new("TRY", 2);

    private readonly Testcontainers.PostgreSql.PostgreSqlContainer container =
        new Testcontainers.PostgreSql.PostgreSqlBuilder("postgres:17-alpine").WithDatabase("cargallery").Build();

    public async Task InitializeAsync()
    {
        await container.StartAsync();

        await using VehicleCatalogDbContext context = CreateContext();
        await context.Database.MigrateAsync();
    }

    public Task DisposeAsync() => container.DisposeAsync().AsTask();

    [Fact(DisplayName = "0012c/AC-31: Öne çıkarma anahtarı **iki değerlidir** ve geliştirme seed'i o iki değere hizalıdır")]
    public async Task Yazar_IkiDegerli_OneCikarmaAnahtarini()
    {
        const int sayi = 20;

        await using (VehicleCatalogDbContext yazma = CreateContext())
        {
            await new ShowcaseSeeder(yazma, new FixedClock(new DateTimeOffset(2026, 10, 5, 12, 0, 0, TimeSpan.Zero)), Para)
                .SeedAsync(sayi, [(Guid.Parse("0192c000-0000-7000-8000-00000000000a"), "Toyota Corolla")], CancellationToken.None);
        }

        await using VehicleCatalogDbContext okuma = CreateContext();

        List<int> agirliklar = await okuma.Listings.AsNoTracking()
            .Select(listing => listing.ShowcaseSortWeight)
            .Distinct()
            .OrderBy(agirlik => agirlik)
            .ToListAsync();

        // Önceki hâli `listingCount - index` yazıyordu: 20 ilan, 20 ayrı ağırlık. Karar
        // VERİ tarafında deliniyordu ve "öne çıkarılmış ilan" geliştirme ortamında hiç
        // görünmüyordu — her ilan farklı bir ağırlıktaysa hiçbiri öne çıkarılmış değildir.
        Assert.Equal([Listing.NormalWeight, Listing.FeaturedWeight], agirliklar);

        // İki değer de GERÇEKTEN yazılıyor: yalnız birinin yazıldığı bir seed de "iki
        // değerli" sayılırdı ama rozetin karşılığı yine olmazdı.
        Assert.True(await okuma.Listings.AnyAsync(listing => listing.ShowcaseSortWeight == Listing.FeaturedWeight));
        Assert.True(await okuma.Listings.AnyAsync(listing => listing.ShowcaseSortWeight == Listing.NormalWeight));
    }

    [Fact]
    public async Task Yazar_AracVeIlanKayitlarini_VitrinSatirlariylaBirlikte()
    {
        const int sayi = 12;

        await using (VehicleCatalogDbContext yazma = CreateContext())
        {
            await new ShowcaseSeeder(yazma, new FixedClock(new DateTimeOffset(2026, 10, 5, 12, 0, 0, TimeSpan.Zero)), Para)
                .SeedAsync(sayi, [(Guid.Parse("0192c000-0000-7000-8000-00000000000a"), "Toyota Corolla")], CancellationToken.None);
        }

        await using VehicleCatalogDbContext okuma = CreateContext();

        Assert.Equal(sayi, await okuma.Vehicles.CountAsync());
        Assert.Equal(sayi, await okuma.Listings.CountAsync());

        // Her aracın bir ilk fiyat kaydı var (A6).
        Assert.Equal(sayi, await okuma.PriceChanges.CountAsync());

        // Vitrin satırları da duruyor ve her birinin arkasında gerçek bir araç var.
        List<Guid> vitrinAracIdleri = await okuma.ShowcaseListings
            .AsNoTracking()
            .Select(row => row.VehicleId)
            .ToListAsync();

        Assert.NotEmpty(vitrinAracIdleri);

        List<Guid> aracIdleri = await okuma.Vehicles.AsNoTracking().Select(vehicle => vehicle.Id.Value).ToListAsync();

        Assert.All(vitrinAracIdleri, id => Assert.Contains(id, aracIdleri));
    }

    [Fact(DisplayName = "0016a/AC-34: Geliştirme tohumu en az üç yayında ilan üretir: biri dört durumun hepsini içeren tam haritalı, biri 13 parçası original olan, biri haritasız")]
    public async Task Uretir_HaritaninUcHalini_YayindaIlanlarda()
    {
        await using (VehicleCatalogDbContext yazma = CreateContext())
        {
            await new ShowcaseSeeder(yazma, new FixedClock(new DateTimeOffset(2026, 11, 18, 12, 0, 0, TimeSpan.Zero)), Para)
                .SeedAsync(12, [(Guid.Parse("0192c000-0000-7000-8000-00000000000a"), "Toyota Corolla")], CancellationToken.None);
        }

        await using VehicleCatalogDbContext okuma = CreateContext();

        // Vitrinde görünen (yayında/rezerve) ilanların okuma modeli satırları — haritanın
        // vitrine giden TİPLİ kanalı (D26) üzerinden.
        List<List<CarGallery.Modules.VehicleCatalog.Infrastructure.Configurations.PaintChangeRow>?> haritalar =
            await okuma.ShowcaseListings.AsNoTracking().Select(row => row.UnfilteredPaintChangeMap).ToListAsync();

        Assert.Contains(haritalar, harita => harita is { Count: 13 }
            && new[] { "original", "local_painted", "painted", "replaced" }.All(durum => harita.Any(item => item.State == durum)));
        Assert.Contains(haritalar, harita => harita is { Count: 13 } && harita.All(item => item.State == "original"));
        Assert.Contains(haritalar, harita => harita is null);
    }

    /// <summary>
    /// Triyaj BULGU-3 — tohum ilanı yeniden yansıtıldığında (panelde kayıt, toplu eylem)
    /// galerisini KORUR: tohum varlıklarını `Media`'nın yerine tohum sorgusu cevaplar ve
    /// yansıtıcı aynı yuvaları yeniden yazar. Karşı ölçüm: sarmalayıcı olmadan aynı yansıtma
    /// galeriyi `işleniyor`a düşürür — bulgunun kendisi.
    /// </summary>
    [Fact]
    public async Task Korur_TohumGalerisini_YenidenYansitildiginda()
    {
        await using (VehicleCatalogDbContext yazma = CreateContext())
        {
            await new ShowcaseSeeder(yazma, new FixedClock(new DateTimeOffset(2026, 11, 18, 12, 0, 0, TimeSpan.Zero)), Para)
                .SeedAsync(6, [(Guid.Parse("0192c000-0000-7000-8000-00000000000a"), "Toyota Corolla")], CancellationToken.None);
        }

        Guid ilan;
        List<(int, Guid, ShowcaseMediaStatus, string)> once;

        await using (VehicleCatalogDbContext okuma = CreateContext())
        {
            ilan = await okuma.ShowcaseListingMedia.GroupBy(item => item.ListingId)
                .Where(grup => grup.Count() == 30).Select(grup => grup.Key).SingleAsync();
            once = await YuvalarAsync(okuma, ilan);
        }

        Assert.Equal(30, once.Count(item => item.Item3 == ShowcaseMediaStatus.Ready));

        // Sarmalayıcıyla: galeri birebir korunur.
        await YansitAsync(ilan, new SeedAwareMediaAssetQueries(new FakeMediaAssetQueries()));
        await using (VehicleCatalogDbContext okuma = CreateContext())
        {
            Assert.Equal(once, await YuvalarAsync(okuma, ilan));
        }

        // Sarmalayıcı olmadan: `Media` tohum varlıklarını tanımaz ve galeri kaybolur.
        await YansitAsync(ilan, new FakeMediaAssetQueries());
        await using (VehicleCatalogDbContext okuma = CreateContext())
        {
            Assert.All(await YuvalarAsync(okuma, ilan), item => Assert.Equal(ShowcaseMediaStatus.Processing, item.Item3));
        }
    }

    private static async Task<List<(int, Guid, ShowcaseMediaStatus, string)>> YuvalarAsync(VehicleCatalogDbContext context, Guid ilan) =>
        [
            .. (await context.ShowcaseListingMedia.AsNoTracking()
                .Where(item => item.ListingId == ilan)
                .OrderBy(item => item.Position)
                .ToListAsync())
                .Select(item => (item.Position, item.MediaAssetId, item.Status, string.Join('|', item.Variants.Select(v => $"{v.Variant}:{v.Url}:{v.Width}x{v.Height}")))),
        ];

    private async Task YansitAsync(Guid ilan, IMediaAssetQueries medya)
    {
        await using VehicleCatalogDbContext context = CreateContext();
        Listing listing = await context.Listings.SingleAsync(item => item.Id == new ListingId(ilan));
        Vehicle arac = await context.Vehicles.Include(item => item.OptionalFieldValues).SingleAsync(item => item.Id == listing.VehicleId);

        await KatalogYazicilari.Yansitma(context, medya).ProjectAsync(arac, listing, read: null, CancellationToken.None);
        await context.SaveChangesAsync();
    }

    /// <summary>
    /// Seed'in ürettiği şaseler TEKİL olmak zorunda: aynı şase iki kez üretilse kısmi
    /// tekil indeks ilk koşuda patlar ve geliştirme ortamı hiç kalkmaz.
    /// </summary>
    [Fact]
    public async Task Uretir_TekilSaseler()
    {
        await using (VehicleCatalogDbContext yazma = CreateContext())
        {
            await new ShowcaseSeeder(yazma, new FixedClock(DateTimeOffset.UnixEpoch), Para)
                .SeedAsync(30, [(Guid.CreateVersion7(), "Toyota Corolla")], CancellationToken.None);
        }

        await using VehicleCatalogDbContext okuma = CreateContext();

        List<string> saseler = await okuma.Vehicles.AsNoTracking().Select(vehicle => vehicle.Vin.Value).ToListAsync();

        Assert.Equal(saseler.Count, saseler.Distinct(StringComparer.Ordinal).Count());
    }

    private VehicleCatalogDbContext CreateContext()
    {
        DbContextOptionsBuilder<VehicleCatalogDbContext> builder = new();
        builder.UseNpgsql(
            container.GetConnectionString(),
            npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", VehicleCatalogDbContext.Schema));

        return new VehicleCatalogDbContext(builder.Options);
    }
}
