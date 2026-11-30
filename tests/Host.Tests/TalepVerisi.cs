using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CarGallery.Modules.Identity.Contracts;
using Npgsql;

namespace CarGallery.Host.Tests;

/// <summary>`0032` D21 — talep panelinin test verisi: doğrudan veritabanına talep satırı ve yayında bir ilan.</summary>
internal static class TalepVerisi
{
    internal static readonly Guid SeedModel = Guid.Parse("0192c000-0000-7000-8000-00000000000a");

    /// <summary>Talep satırı; anonim satır dört kişisel alanı <c>NULL</c> yazar (anonimleştirme komutu yok).</summary>
    internal static async Task<Guid> YazAsync(
        string baglanti,
        Guid sube,
        DateTimeOffset? an = null,
        bool anonim = false,
        Guid? ilan = null,
        (bool OnRequest, decimal? Amount, string? Currency, int? Exponent)? fiyat = null,
        string gizlilik = "not_recorded",
        (string? Ad, string? Telefon, string? Eposta, string? Mesaj)? iletisim = null)
    {
        Guid id = Guid.CreateVersion7();
        // `0033` — iletişim parçası `null` verilebilir (telefonsuz ya da e-postasız talep, AC-21).
        (string? ad, string? telefon, string? eposta, string? mesaj) = iletisim ?? ("Ayşe Yılmaz", "+905321112233", "ayse@ornek.com", "Hafta sonu arayın");
        (bool istek, decimal? tutar, string? para, int? us) = fiyat ?? (false, 750_000m, "TRY", 2);

        await using NpgsqlConnection db = new(baglanti);
        await db.OpenAsync();
        await using NpgsqlCommand komut = new(
            """
            INSERT INTO leads.leads (
                id, type, status, branch_id, submitted_locale, consent_given, captured_at, privacy_notice_status,
                privacy_notice_version_id, idempotency_key, full_name, phone, email, message, listing_id,
                vehicle_canonical_model_name, vehicle_price_on_request, vehicle_price_amount,
                vehicle_price_currency_code, vehicle_price_minor_unit_exponent)
            VALUES (@id, 1, 1, @sube, 'tr', TRUE, @an, @gizlilik, @surum, @anahtar, @ad, @telefon, @eposta, @mesaj, @ilan,
                'Toyota Corolla', @istek, @tutar, @para, @us)
            """,
            db);
        komut.Parameters.AddWithValue("id", id);
        komut.Parameters.AddWithValue("sube", sube);
        komut.Parameters.AddWithValue("an", an ?? DateTimeOffset.UtcNow);
        komut.Parameters.AddWithValue("gizlilik", gizlilik);
        komut.Parameters.AddWithValue("surum", gizlilik == "published" ? Guid.CreateVersion7() : DBNull.Value);
        komut.Parameters.AddWithValue("anahtar", Guid.NewGuid().ToString("N"));
        komut.Parameters.AddWithValue("ad", anonim || ad is null ? DBNull.Value : ad);
        komut.Parameters.AddWithValue("telefon", anonim || telefon is null ? DBNull.Value : telefon);
        komut.Parameters.AddWithValue("eposta", anonim || eposta is null ? DBNull.Value : eposta);
        komut.Parameters.AddWithValue("mesaj", anonim || mesaj is null ? DBNull.Value : mesaj);
        komut.Parameters.AddWithValue("ilan", ilan ?? Guid.CreateVersion7());
        komut.Parameters.AddWithValue("istek", istek);
        komut.Parameters.AddWithValue("tutar", (object?)tutar ?? DBNull.Value);
        komut.Parameters.AddWithValue("para", (object?)para ?? DBNull.Value);
        komut.Parameters.AddWithValue("us", (object?)us ?? DBNull.Value);
        await komut.ExecuteNonQueryAsync();
        return id;
    }

    /// <summary>Yayında bir araç (`AlanAyariZinciriTests` deseni): kayıt, hazır medya, yayın. Araç, ilan ve slug.</summary>
    internal static async Task<(Guid Arac, Guid Ilan)> YayindaIlanAsync(BaglamaOrtami ortam) =>
        await YayindaIlanSlugAsync(ortam.Yonetici("Production"), ortam.Baglanti, ortam.SubeId) is var (arac, ilan, _) ? (arac, ilan) : default;

    internal static async Task<(Guid Arac, Guid Ilan, string Slug)> YayindaIlanSlugAsync(HttpClient yonetici, string baglanti, Guid sube)
    {
        HttpResponseMessage acildi = await yonetici.PostAsJsonAsync($"{AdminSurface.RoutePrefix}/vehicles", new
        {
            branchId = sube,
            vehicleModelId = SeedModel,
            bodyType = "sedan",
            fuelType = "diesel",
            transmissionType = "automatic",
            drivetrainType = "front-wheel-drive",
            trimLevel = "comfort",
            color = new Dictionary<string, string> { ["tr"] = "Beyaz" },
            modelYear = 2019,
            mileageKilometers = 45_000,
            priceAmount = 750_000m,
            priceOnRequest = false,
            vin = Guid.NewGuid().ToString("N")[..17].ToUpperInvariant(),
        });
        Assert.True(acildi.StatusCode == HttpStatusCode.Created, await acildi.Content.ReadAsStringAsync());
        Guid arac = JsonDocument.Parse(await acildi.Content.ReadAsStringAsync()).RootElement.GetProperty("vehicleId").GetGuid();

        Guid varlik = Guid.CreateVersion7();
        await using (NpgsqlConnection db = new(baglanti))
        {
            await db.OpenAsync();
            await using NpgsqlCommand komut = new(
                """
                INSERT INTO media.assets (
                    id, status, content_type, byte_size, source_width, source_height,
                    original_object_key, alt_text, attempt_count, uploaded_at, updated_at)
                VALUES (@id, 3, 'image/jpeg', 1024, 1200, 900, @key, '{}'::jsonb, 1, now(), now());
                INSERT INTO media.asset_derivatives (asset_id, variant_code, width, height, object_key)
                VALUES (@id, 'display', 800, 600, @derivative);
                """,
                db);
            komut.Parameters.AddWithValue("id", varlik);
            komut.Parameters.AddWithValue("key", $"private/originals/{varlik:N}.jpg");
            komut.Parameters.AddWithValue("derivative", $"public/assets/{varlik:D}/display.webp");
            await komut.ExecuteNonQueryAsync();
        }

        Assert.Equal(HttpStatusCode.NoContent, (await yonetici.PutAsJsonAsync($"{AdminSurface.RoutePrefix}/vehicles/{arac}/media", new { mediaAssetIds = new[] { varlik } })).StatusCode);
        HttpResponseMessage yayin = await yonetici.PostAsync(new Uri($"{AdminSurface.RoutePrefix}/vehicles/{arac}/publish", UriKind.Relative), content: null);
        Assert.True(yayin.StatusCode == HttpStatusCode.NoContent, await yayin.Content.ReadAsStringAsync());

        await using NpgsqlConnection oku = new(baglanti);
        await oku.OpenAsync();
        await using NpgsqlCommand sorgu = new("SELECT id, slug FROM vehicle_catalog.listings WHERE vehicle_id = @id", oku);
        sorgu.Parameters.AddWithValue("id", arac);
        await using NpgsqlDataReader satir = await sorgu.ExecuteReaderAsync();
        Assert.True(await satir.ReadAsync());
        return (arac, satir.GetGuid(0), satir.GetString(1));
    }
}
