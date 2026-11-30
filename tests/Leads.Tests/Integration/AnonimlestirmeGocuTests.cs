using CarGallery.Modules.Leads.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace CarGallery.Modules.Leads.Tests.Integration;

/// <summary>
/// `0033` D22, şart (b) — migration MAIN'İN ŞEMASINDAN migrate edilmiş veritabanında ölçülür (`0030` AC-65 deseni):
/// sıfırdan kurulan veritabanında eski satır yoktur. Ham <c>UPDATE</c> ölçüsü EF'ten değil Npgsql'in doğrudan
/// bağlantısından yapılır; <c>Down</c> → <c>Up</c> aynı veritabanında denenir.
/// </summary>
[Collection(LeadsDatabaseCollection.Name)]
public sealed class AnonimlestirmeGocuTests(LeadsDatabase database)
{
    /// <summary>`main` @ `4abfa21`'in son Leads migration'ı.</summary>
    private const string MainSonMigration = "20261119115756_LeadPrivacyNotice";

    private static readonly Guid Normal = Guid.Parse("0192c000-0000-7000-8000-0000000033a1");
    private static readonly Guid ElleBos = Guid.Parse("0192c000-0000-7000-8000-0000000033a2");

    [Fact(DisplayName = "0033/AC-62, AC-63, AC-64: main şemasından migrate edilen veritabanında iki satır korunur, yeni kolonlar NULL, iki kısıt ve tetikleyici var; ham UPDATE silinmiş satırın dört iletişim kolonunu yazamaz; Down hepsini kaldırır (iletişim NULL kalır), Up yeniden yeşil")]
    public async Task Goc_MainSemasindan()
    {
        string ad = $"goc_{Guid.NewGuid():N}";
        await using (NpgsqlConnection ana = new(database.ConnectionString))
        {
            await ana.OpenAsync();
            await using NpgsqlCommand olustur = new($"CREATE DATABASE {ad}", ana);
            await olustur.ExecuteNonQueryAsync();
        }

        string baglanti = new NpgsqlConnectionStringBuilder(database.ConnectionString) { Database = ad }.ConnectionString;
        await using LeadsDbContext context = Baglam(baglanti);
        IMigrator gocmen = context.GetService<IMigrator>();
        await gocmen.MigrateAsync(MainSonMigration);

        await using NpgsqlConnection db = new(baglanti);
        await db.OpenAsync();
        Assert.Equal(0L, await SayAsync(db, "SELECT count(*) FROM information_schema.columns WHERE table_schema = 'leads' AND table_name = 'leads' AND column_name LIKE 'anonymized%'"));

        // Normal ve elle boşaltılmış (`0032` testlerinin yaptığı gibi) iki satır, main'in şemasıyla.
        await SqlAsync(db, Ekle(Normal, "goc-normal", "'Ayşe Yılmaz'", "'+905321112233'", "'ayse@ornek.com'", "'Merhaba'"));
        await SqlAsync(db, Ekle(ElleBos, "goc-bos", "NULL", "NULL", "NULL", "NULL"));

        await context.Database.MigrateAsync();

        // AC-62 — satırlar değerlerini korur, yeni kolonlar NULL; kısıtlar ve tetikleyici var.
        Assert.Equal(
            ("Ayşe Yılmaz", "+905321112233", "ayse@ornek.com", "Merhaba", true),
            await IletisimAsync(db, Normal));
        Assert.Equal((null, null, null, null, true), await IletisimAsync(db, ElleBos));
        Assert.Equal(2L, await SayAsync(db, "SELECT count(*) FROM pg_constraint WHERE conname IN ('ck_leads_anonymization_pair', 'ck_leads_anonymized_contact_empty')"));
        Assert.Equal(1L, await SayAsync(db, "SELECT count(*) FROM pg_trigger WHERE tgname = 'trg_leads_contact_guard' AND NOT tgisinternal"));

        // AC-63 — ham UPDATE: önce satır silinir (boşaltma + kim/ne zaman serbest), sonra dört kolonun her biri reddedilir.
        await SqlAsync(db, $"UPDATE leads.leads SET full_name = NULL, phone = NULL, email = NULL, message = NULL, anonymized_at = now(), anonymized_by_staff_id = '{Guid.NewGuid()}' WHERE id = '{Normal}'");
        foreach (string atama in new[] { "full_name = 'Geri Ad'", "phone = '+905320000000'", "email = 'geri@ornek.com'", "message = 'geri'" })
        {
            PostgresException hata = await Assert.ThrowsAsync<PostgresException>(() => SqlAsync(db, $"UPDATE leads.leads SET {atama} WHERE id = '{Normal}'"));
            Assert.Equal("leads.contact_immutable", hata.MessageText);
        }

        // AC-64 — Down: tetikleyici, işlevi, iki kısıt ve iki kolon gider; silinen bilgi geri gelmez.
        await gocmen.MigrateAsync(MainSonMigration);
        Assert.Equal(0L, await SayAsync(db, "SELECT count(*) FROM pg_trigger WHERE tgname = 'trg_leads_contact_guard'"));
        Assert.Equal(0L, await SayAsync(db, "SELECT count(*) FROM pg_proc WHERE proname = 'guard_lead_contact'"));
        Assert.Equal(0L, await SayAsync(db, "SELECT count(*) FROM pg_constraint WHERE conname IN ('ck_leads_anonymization_pair', 'ck_leads_anonymized_contact_empty')"));
        Assert.Equal(0L, await SayAsync(db, "SELECT count(*) FROM information_schema.columns WHERE table_schema = 'leads' AND table_name = 'leads' AND column_name LIKE 'anonymized%'"));
        Assert.Equal(1L, await SayAsync(db, $"SELECT count(*) FROM leads.leads WHERE id = '{Normal}' AND full_name IS NULL AND phone IS NULL AND email IS NULL AND message IS NULL"));

        // Up yeniden: yeşil; kısıtlar ve tetikleyici geri gelir.
        await context.Database.MigrateAsync();
        Assert.Equal(2L, await SayAsync(db, "SELECT count(*) FROM pg_constraint WHERE conname IN ('ck_leads_anonymization_pair', 'ck_leads_anonymized_contact_empty')"));
        Assert.Equal(1L, await SayAsync(db, "SELECT count(*) FROM pg_trigger WHERE tgname = 'trg_leads_contact_guard' AND NOT tgisinternal"));
    }

    private static string Ekle(Guid id, string anahtar, string ad, string telefon, string eposta, string mesaj) =>
        $"""
        INSERT INTO leads.leads (id, type, status, branch_id, submitted_locale, consent_given, captured_at,
            privacy_notice_status, privacy_notice_version_id, idempotency_key, full_name, phone, email, message,
            listing_id, vehicle_canonical_model_name, vehicle_price_on_request, vehicle_price_amount,
            vehicle_price_currency_code, vehicle_price_minor_unit_exponent)
        VALUES ('{id}', 0, 0, '0192c000-0000-7000-8000-000000000001', 'tr', true, now(), 'not_recorded', NULL,
            '{anahtar}', {ad}, {telefon}, {eposta}, {mesaj}, gen_random_uuid(), 'Toyota Corolla', false, 1250000, 'TRY', 2)
        """;

    private static async Task<(string?, string?, string?, string?, bool)> IletisimAsync(NpgsqlConnection db, Guid id)
    {
        await using NpgsqlCommand komut = new(
            $"SELECT full_name, phone, email, message, anonymized_at IS NULL AND anonymized_by_staff_id IS NULL FROM leads.leads WHERE id = '{id}'",
            db);
        await using NpgsqlDataReader okuyucu = await komut.ExecuteReaderAsync();
        Assert.True(await okuyucu.ReadAsync());
        string? Oku(int i) => okuyucu.IsDBNull(i) ? null : okuyucu.GetString(i);
        return (Oku(0), Oku(1), Oku(2), Oku(3), okuyucu.GetBoolean(4));
    }

    private static async Task<long> SayAsync(NpgsqlConnection db, string sql)
    {
        await using NpgsqlCommand komut = new(sql, db);
        return (long)(await komut.ExecuteScalarAsync())!;
    }

    private static async Task SqlAsync(NpgsqlConnection db, string sql)
    {
        await using NpgsqlCommand komut = new(sql, db);
        await komut.ExecuteNonQueryAsync();
    }

    private static LeadsDbContext Baglam(string baglanti)
    {
        DbContextOptionsBuilder<LeadsDbContext> builder = new();
        builder.UseNpgsql(
            baglanti,
            npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", LeadsDbContext.Schema));

        return new LeadsDbContext(builder.Options);
    }
}
