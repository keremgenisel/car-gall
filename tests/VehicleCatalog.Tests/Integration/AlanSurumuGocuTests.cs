using CarGallery.Modules.VehicleCatalog.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace CarGallery.Modules.VehicleCatalog.Tests.Integration;

/// <summary>
/// `0030` **D7** · AC-65 — sürüm kolonunun migration'ı. Sıfırdan kurulan veritabanı yetmez: orada
/// değeri `HasData` yazar (CLARIFY B8). Veritabanı main'in son migration'ına YUKARI çıkarılır, sonra
/// kartın migration'ı uygulanır; var olan satırlar değerini kolon varsayılanından almalıdır.
/// </summary>
[Collection(ShowcaseDatabaseCollection.Name)]
public sealed class AlanSurumuGocuTests(ShowcaseDatabase database)
{
    /// <summary>`main` @ `bf94430`'ın son VehicleCatalog migration'ı.</summary>
    private const string MainSonMigration = "20261118204759_AddSaleReversal";

    [Fact(DisplayName = "0030/AC-65: main şemasından migrate edilen veritabanında version kolonu DEFAULT 1 ile eklenir ve var olan üç satır version = 1 taşır")]
    public async Task Eklenir_SurumKolonu_VarsayilanBir()
    {
        string ad = $"goc_{Guid.NewGuid():N}";
        await using (NpgsqlConnection ana = new(database.ConnectionString))
        {
            await ana.OpenAsync();
            await using NpgsqlCommand olustur = new($"CREATE DATABASE {ad}", ana);
            await olustur.ExecuteNonQueryAsync();
        }

        string baglanti = new NpgsqlConnectionStringBuilder(database.ConnectionString) { Database = ad }.ConnectionString;
        await using VehicleCatalogDbContext context = Baglam(baglanti);
        await context.GetService<IMigrator>().MigrateAsync(MainSonMigration);

        await using NpgsqlConnection db = new(baglanti);
        await db.OpenAsync();
        Assert.Equal(0L, await SayAsync(db, "SELECT count(*) FROM information_schema.columns WHERE table_schema = 'vehicle_catalog' AND table_name = 'vehicle_field_settings' AND column_name = 'version'"));
        Assert.Equal(3L, await SayAsync(db, "SELECT count(*) FROM vehicle_catalog.vehicle_field_settings"));

        await context.Database.MigrateAsync();

        await using (NpgsqlCommand kolon = new(
            "SELECT column_default, is_nullable, data_type FROM information_schema.columns WHERE table_schema = 'vehicle_catalog' AND table_name = 'vehicle_field_settings' AND column_name = 'version'",
            db))
        await using (NpgsqlDataReader okuyucu = await kolon.ExecuteReaderAsync())
        {
            Assert.True(await okuyucu.ReadAsync());
            Assert.Equal(("1", "NO", "integer"), (okuyucu.GetString(0), okuyucu.GetString(1), okuyucu.GetString(2)));
        }

        List<(string, int)> satirlar = [];
        await using (NpgsqlCommand oku = new("SELECT field_key, version FROM vehicle_catalog.vehicle_field_settings ORDER BY field_key", db))
        await using (NpgsqlDataReader okuyucu = await oku.ExecuteReaderAsync())
        {
            while (await okuyucu.ReadAsync())
            {
                satirlar.Add((okuyucu.GetString(0), okuyucu.GetInt32(1)));
            }
        }

        Assert.Equal([("body_type", 1), ("damage_record_amount", 1), ("paint_change_map", 1)], satirlar);
    }

    private static async Task<long> SayAsync(NpgsqlConnection db, string sql)
    {
        await using NpgsqlCommand komut = new(sql, db);
        return (long)(await komut.ExecuteScalarAsync())!;
    }

    private static VehicleCatalogDbContext Baglam(string baglanti)
    {
        DbContextOptionsBuilder<VehicleCatalogDbContext> builder = new();
        builder.UseNpgsql(
            baglanti,
            npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", VehicleCatalogDbContext.Schema));

        return new VehicleCatalogDbContext(builder.Options);
    }
}
