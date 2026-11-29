using CarGallery.Modules.VehicleCatalog.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Testcontainers.PostgreSql;

namespace CarGallery.Modules.VehicleCatalog.Tests.Integration;

/// <summary>
/// Gerçek PostgreSQL. SQLite in-memory ile EF testi yapılmaz: şema davranışı, collation,
/// jsonb ve decimal hassasiyeti farklıdır ve yeşil test yanlış güven verir
/// (docs/testing.md § 1).
/// </summary>
public sealed class ShowcaseDatabase : IAsyncLifetime
{
    private readonly PostgreSqlContainer container = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("cargallery")
        .Build();

    internal string ConnectionString => container.GetConnectionString();

    public async Task InitializeAsync()
    {
        await container.StartAsync();

        await using VehicleCatalogDbContext context = CreateContext();
        await context.Database.MigrateAsync();
    }

    public Task DisposeAsync() => container.DisposeAsync().AsTask();

    internal VehicleCatalogDbContext CreateContext(IInterceptor? interceptor = null)
    {
        DbContextOptionsBuilder<VehicleCatalogDbContext> builder = new();
        builder.UseNpgsql(
            ConnectionString,
            npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", VehicleCatalogDbContext.Schema));

        // Çalıştırılan SQL'i ölçmek isteyen testler kendi dinleyicisini veriyor.
        if (interceptor is not null)
        {
            builder.AddInterceptors(interceptor);
        }

        return new VehicleCatalogDbContext(builder.Options);
    }

    /// <summary>
    /// Paylaşılan seed'e bağımlı test yazılmaz; her test kendi verisini kurar
    /// (docs/testing.md § 4). Alan ayarları da migration'ın seed ettiği hâle döndürülür:
    /// bir test onları değiştirip patlarsa koleksiyondaki sonraki testler kirli durumu
    /// devralırdı.
    /// </summary>
    internal async Task ResetAsync()
    {
        await using VehicleCatalogDbContext context = CreateContext();

        await context.Database.ExecuteSqlRawAsync(
            // CASCADE zorunlu: opsiyonel değer tablosu okuma modeline foreign key ile bağlı.
            $"TRUNCATE TABLE {VehicleCatalogDbContext.Schema}.showcase_listings CASCADE");

        await ResetSettingsAsync();
    }

    /// <summary>
    /// `0030` **D15** — alan ayarı tablosu tohum kümesine EŞİTLENİR: tohumda olmayan satırlar
    /// silinir (`KarsilastirmaAlanAyariTests`'in `frontend_003_not`'u gibi), üç tohum satırı
    /// değer ve `version = 1` ile geri kurulur. Ayarı değiştiren her test bunu kendi `finally`
    /// bloğunda çağırır (şart d, AC-76); assert patlasa da sonraki test tohumu görür.
    /// </summary>
    internal async Task ResetSettingsAsync()
    {
        await using VehicleCatalogDbContext context = CreateContext();

        await context.Database.ExecuteSqlRawAsync(
            $"""
            DELETE FROM {VehicleCatalogDbContext.Schema}.vehicle_field_settings
            WHERE field_key NOT IN ('body_type', 'damage_record_amount', 'paint_change_map');

            INSERT INTO {VehicleCatalogDbContext.Schema}.vehicle_field_settings
                (field_key, form_state, public_visibility, is_core, version)
            VALUES
                ('body_type', 2, 1, TRUE, 1),
                ('damage_record_amount', 1, 0, FALSE, 1),
                ('paint_change_map', 1, 1, FALSE, 1)
            ON CONFLICT (field_key) DO UPDATE SET
                form_state = EXCLUDED.form_state,
                public_visibility = EXCLUDED.public_visibility,
                is_core = EXCLUDED.is_core,
                version = 1;
            """);
    }
}

[CollectionDefinition(Name)]
public sealed class ShowcaseDatabaseCollection : ICollectionFixture<ShowcaseDatabase>
{
    public const string Name = "vitrin-veritabani";
}
