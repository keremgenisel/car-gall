using CarGallery.BuildingBlocks;
using CarGallery.Modules.Leads.Domain;
using CarGallery.Modules.Leads.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CarGallery.Modules.Leads.Tests.Integration;

/// <summary>
/// `0033` D2, D3 — silme kalıcıdır ve "geri alınamaz" veritabanına dayanır: iletişim kolonu yalnız boşaltılabilir,
/// silme kaydı değişmez, iki kısıt satırın tutarlılığını dayatır. Ham SQL ölçüleri Npgsql'in doğrudan bağlantısından
/// yapılır: EF'in değişiklik izleyicisi olmayan bir yazıcı da durdurulmalı (D22).
/// </summary>
[Collection(LeadsDatabaseCollection.Name)]
public sealed class AnonimlestirmeSemaTests(LeadsDatabase database)
{
    private static readonly Guid Silen = Guid.Parse("0192c000-0000-7000-8000-0000000000bb");

    [Fact(DisplayName = "0033/AC-5: D3'ten önce elle boşaltılmış (anonymized_at NULL, dört alan NULL) talepte Anonymize lead.already_anonymized döner")]
    public async Task ElleBosaltilmis_ZatenSilinmis()
    {
        await database.ResetAsync();
        Guid id = await KaydetAsync(Dolu("ac5"));
        await SqlAsync($"UPDATE leads.leads SET full_name = NULL, phone = NULL, email = NULL, message = NULL WHERE id = '{id}'");

        await using LeadsDbContext context = database.CreateContext();
        Lead talep = await context.Leads.SingleAsync(lead => lead.Id == new LeadId(id));
        Result sonuc = talep.Anonymize(Silen, DateTimeOffset.UtcNow);

        Assert.Equal("lead.already_anonymized", sonuc.Error.Code);
        Assert.Null(talep.AnonymizedAt);
    }

    [Fact(DisplayName = "0033/AC-6: silme kalıcıdır — yeni bir bağlamdan okunan satırda iki kolon dolu, dört alan NULL")]
    public async Task Silme_Kalicidir()
    {
        await database.ResetAsync();
        Guid id = await SilinmisAsync("ac6");

        (DateTimeOffset? an, Guid? silen, string? ad, string? tel, string? eposta, string? mesaj) = await SatirAsync(id);

        Assert.NotNull(an);
        Assert.Equal(Silen, silen);
        Assert.Equal((null, null, null, null), (ad, tel, eposta, mesaj));
    }

    [Theory(DisplayName = "0033/AC-7, AC-74: doğrudan SQL ile silinmiş satırın iletişim kolonuna değer yazmak reddedilir; hata yalnız leads.contact_immutable kodunu taşır, değer taşımaz")]
    [InlineData("full_name")]
    [InlineData("phone")]
    [InlineData("email")]
    [InlineData("message")]
    public async Task SilinmisSatir_IletisimYazilamaz(string kolon)
    {
        await database.ResetAsync();
        Guid id = await SilinmisAsync($"ac7-{kolon}");
        string deger = kolon == "phone" ? "+905329998877" : $"geri{Guid.NewGuid():N}@ornek.com";

        PostgresException hata = await Assert.ThrowsAsync<PostgresException>(
            () => SqlAsync($"UPDATE leads.leads SET {kolon} = '{deger}' WHERE id = '{id}'"));

        KodYalniz(hata, "leads.contact_immutable", deger);
        Assert.Null((await SatirAsync(id)).Eposta);
    }

    [Fact(DisplayName = "0033/AC-8, AC-74: silinmemiş satırın email'ini başka değere yazmak reddedilir (hata eski ve yeni değeri taşımaz); NULL'a yazmak kabul edilir")]
    public async Task SilinmemisSatir_YalnizBosaltilabilir()
    {
        await database.ResetAsync();
        Guid id = await KaydetAsync(Dolu("ac8"));
        string yeni = $"yeni{Guid.NewGuid():N}@ornek.com";

        PostgresException hata = await Assert.ThrowsAsync<PostgresException>(
            () => SqlAsync($"UPDATE leads.leads SET email = '{yeni}' WHERE id = '{id}'"));
        KodYalniz(hata, "leads.contact_immutable", yeni, "ayse@ornek.com");

        await SqlAsync($"UPDATE leads.leads SET email = NULL WHERE id = '{id}'");
        Assert.Null((await SatirAsync(id)).Eposta);
    }

    [Fact(DisplayName = "0033/AC-9: doğrudan SQL ile privacy_notice_status güncellemesi kabul edilir; tetikleyici yalnız iletişim ve silme kolonlarına bakar")]
    public async Task DigerKolonlar_Serbest()
    {
        await database.ResetAsync();
        Guid id = await KaydetAsync(Dolu("ac9"));

        await SqlAsync($"UPDATE leads.leads SET privacy_notice_status = 'not_recorded', privacy_notice_version_id = NULL WHERE id = '{id}'");

        await using LeadsDbContext context = database.CreateContext();
        Assert.Equal(PrivacyNoticeStatus.NotRecorded, (await context.Leads.SingleAsync(lead => lead.Id == new LeadId(id))).PrivacyNoticeStatus);
    }

    [Theory(DisplayName = "0033/AC-10, AC-74: silinmiş satırda anonymized_at'i ve anonymized_by_staff_id'yi değiştirmek reddedilir; hata yalnız leads.anonymization_immutable kodunu taşır")]
    [InlineData("anonymized_at = now() - interval '1 day'")]
    [InlineData("anonymized_by_staff_id = '0192c000-0000-7000-8000-0000000000cc'")]
    [InlineData("anonymized_at = NULL, anonymized_by_staff_id = NULL")]
    public async Task SilmeKaydi_Degismez(string atama)
    {
        await database.ResetAsync();
        Guid id = await SilinmisAsync($"ac10-{atama.Length}");
        (DateTimeOffset? once, Guid? silenOnce, _, _, _, _) = await SatirAsync(id);

        PostgresException hata = await Assert.ThrowsAsync<PostgresException>(
            () => SqlAsync($"UPDATE leads.leads SET {atama} WHERE id = '{id}'"));

        KodYalniz(hata, "leads.anonymization_immutable");
        (DateTimeOffset? sonra, Guid? silenSonra, _, _, _, _) = await SatirAsync(id);
        Assert.Equal((once, silenOnce), (sonra, silenSonra));
    }

    [Fact(DisplayName = "0033/AC-11: anonymized_at dolu ve email dolu satır ck_leads_anonymized_contact_empty ile; iki kolondan yalnız biri dolu satır ck_leads_anonymization_pair ile reddedilir")]
    public async Task Kisitlar_Dayatilir()
    {
        await database.ResetAsync();
        Guid kaynak = await KaydetAsync(Dolu("ac11"));

        PostgresException doluIletisim = await Assert.ThrowsAsync<PostgresException>(() => KopyalaAsync(
            kaynak, "ac11-dolu", "anonymized_at = now(), anonymized_by_staff_id = gen_random_uuid()"));
        Assert.Equal("ck_leads_anonymized_contact_empty", doluIletisim.ConstraintName);

        PostgresException tekKolon = await Assert.ThrowsAsync<PostgresException>(() => KopyalaAsync(
            kaynak, "ac11-tek", "anonymized_at = now(), full_name = NULL, phone = NULL, email = NULL, message = NULL"));
        Assert.Equal("ck_leads_anonymization_pair", tekKolon.ConstraintName);

        PostgresException tekKimlik = await Assert.ThrowsAsync<PostgresException>(() => KopyalaAsync(
            kaynak, "ac11-kimlik", "anonymized_by_staff_id = gen_random_uuid(), full_name = NULL, phone = NULL, email = NULL, message = NULL"));
        Assert.Equal("ck_leads_anonymization_pair", tekKimlik.ConstraintName);

        // Eş: iki kolon dolu ve iletişim boş satır kabul edilir.
        await KopyalaAsync(kaynak, "ac11-gecerli", "anonymized_at = now(), anonymized_by_staff_id = gen_random_uuid(), full_name = NULL, phone = NULL, email = NULL, message = NULL");
    }

    /// <summary>AC-74 — ret yalnız kararlı kodu taşır: <c>MessageText</c>, <c>Detail</c>, <c>Hint</c> hiçbir değeri içermez.</summary>
    private static void KodYalniz(PostgresException hata, string kod, params string[] degerler)
    {
        Assert.Equal(kod, hata.MessageText);
        Assert.True(string.IsNullOrEmpty(hata.Detail), hata.Detail);
        Assert.True(string.IsNullOrEmpty(hata.Hint), hata.Hint);
        foreach (string deger in degerler.Append("Ayşe Yılmaz").Append("ayse@ornek.com").Append("+905321112233"))
        {
            Assert.DoesNotContain(deger, $"{hata.MessageText}|{hata.Detail}|{hata.Hint}|{hata.Message}", StringComparison.OrdinalIgnoreCase);
        }
    }

    private static Lead Dolu(string anahtar) =>
        new LeadBuilder()
            .Ad("Ayşe Yılmaz")
            .Telefon("+905321112233")
            .Eposta("ayse@ornek.com")
            .Mesaj("Hafta sonu görebilir miyim?")
            .IdempotentlikAnahtari(anahtar)
            .Olustur()
            .Value;

    private async Task<Guid> KaydetAsync(Lead talep)
    {
        await using LeadsDbContext context = database.CreateContext();
        context.Leads.Add(talep);
        await context.SaveChangesAsync();
        return talep.Id.Value;
    }

    private async Task<Guid> SilinmisAsync(string anahtar)
    {
        Guid id = await KaydetAsync(Dolu(anahtar));
        await using LeadsDbContext context = database.CreateContext();
        Lead talep = await context.Leads.SingleAsync(lead => lead.Id == new LeadId(id));
        Assert.True(talep.Anonymize(Silen, DateTimeOffset.UtcNow).IsSuccess);
        await context.SaveChangesAsync();
        return id;
    }

    private async Task<(DateTimeOffset? An, Guid? Silen, string? Ad, string? Tel, string? Eposta, string? Mesaj)> SatirAsync(Guid id)
    {
        await using NpgsqlConnection baglanti = new(database.ConnectionString);
        await baglanti.OpenAsync();
        await using NpgsqlCommand komut = new(
            "SELECT anonymized_at, anonymized_by_staff_id, full_name, phone, email, message FROM leads.leads WHERE id = @id",
            baglanti);
        komut.Parameters.AddWithValue("id", id);
        await using NpgsqlDataReader okuyucu = await komut.ExecuteReaderAsync();
        Assert.True(await okuyucu.ReadAsync());
        return (
            okuyucu.IsDBNull(0) ? null : okuyucu.GetFieldValue<DateTimeOffset>(0),
            okuyucu.IsDBNull(1) ? null : okuyucu.GetGuid(1),
            okuyucu.IsDBNull(2) ? null : okuyucu.GetString(2),
            okuyucu.IsDBNull(3) ? null : okuyucu.GetString(3),
            okuyucu.IsDBNull(4) ? null : okuyucu.GetString(4),
            okuyucu.IsDBNull(5) ? null : okuyucu.GetString(5));
    }

    /// <summary>Kaynak satırın kopyasını yeni kimlik ve anahtarla, verilen atamalarla ekler (tek oturum, geçici tablo).</summary>
    private Task KopyalaAsync(Guid kaynak, string anahtar, string atamalar) => SqlAsync(
        $"""
        CREATE TEMP TABLE kopya ON COMMIT DROP AS SELECT * FROM leads.leads WHERE id = '{kaynak}';
        UPDATE kopya SET id = gen_random_uuid(), idempotency_key = '{anahtar}', {atamalar};
        INSERT INTO leads.leads SELECT * FROM kopya;
        """,
        islemde: true);

    private async Task SqlAsync(string sql, bool islemde = false)
    {
        await using NpgsqlConnection baglanti = new(database.ConnectionString);
        await baglanti.OpenAsync();
        await using NpgsqlTransaction? islem = islemde ? await baglanti.BeginTransactionAsync() : null;
        await using NpgsqlCommand komut = new(sql, baglanti, islem);
        await komut.ExecuteNonQueryAsync();
        if (islem is not null)
        {
            await islem.CommitAsync();
        }
    }
}
