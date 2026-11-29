using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CarGallery.Modules.Identity.Contracts;
using Npgsql;

namespace CarGallery.Host.Tests;

/// <summary>
/// `0031` — Pano'nun araç sayıları kutusunun sunucu yarısı: yönetim özetinin durum ve arşiv sayıları
/// (D16, D17), tek gruplu komut (şart (a)), `no-store` ve `/admin/staff` panel belgesi (D15).
///
/// <para><b>Yalıtım:</b> ortam bu sınıfa ÖZEL bir veritabanı kurar. Sayılar yine farkla ölçülür
/// (`0030` CLARIFY B4); global alan ayarını değiştiren tek test <c>finally</c>'de tohuma döner
/// (`0030` AC-76 kapısı).</para>
/// </summary>
public sealed class PanoOzetiZinciriTests(BaglamaOrtami ortam) : IClassFixture<BaglamaOrtami>
{
    private const string Ozet = $"{AdminSurface.RoutePrefix}/vehicles/summary";
    private const string Ayarlar = $"{AdminSurface.RoutePrefix}/catalog/field-settings";
    private const string Tramer = "damage_record_amount";
    private static readonly Guid SeedModel = Guid.Parse("0192c000-0000-7000-8000-00000000000a");

    private HttpClient Yonetici => ortam.Yonetici("Production");

    // ---------------------------------------------------------------- yanıt biçimi

    [Fact(DisplayName = "0031/AC-45, AC-47, AC-48, AC-49: özet statusCounts ve archivedCount taşır, eski üç alan aynı adla; dört kova toplamı totalCount(false); iki bayrakta durum/arşiv sayıları aynı; Cache-Control no-store")]
    public async Task Ozet_Bicim_Tutarlilik()
    {
        await AracAsync();
        await AracAsync(arsivle: true);

        (HttpResponseMessage yanitHayir, JsonElement hayir) = await OzetYanitiAsync(arsiv: false);
        (HttpResponseMessage yanitEvet, JsonElement evet) = await OzetYanitiAsync(arsiv: true);

        Assert.Equal(
            ["totalCount", "translationIncompleteCount", "missingRequiredInfoCount", "statusCounts", "archivedCount"],
            hayir.EnumerateObject().Select(alan => alan.Name));
        Assert.Equal(["draft", "published", "reserved", "sold"], hayir.GetProperty("statusCounts").EnumerateObject().Select(alan => alan.Name));

        Assert.Equal(Toplam(hayir), hayir.GetProperty("totalCount").GetInt32());
        Assert.Equal(Toplam(hayir) + hayir.GetProperty("archivedCount").GetInt32(), evet.GetProperty("totalCount").GetInt32());
        Assert.Equal(hayir.GetProperty("statusCounts").GetRawText(), evet.GetProperty("statusCounts").GetRawText());
        Assert.Equal(hayir.GetProperty("archivedCount").GetInt32(), evet.GetProperty("archivedCount").GetInt32());
        Assert.True(hayir.GetProperty("archivedCount").GetInt32() >= 1);

        Assert.Equal("no-store", yanitHayir.Headers.CacheControl?.ToString());
        Assert.Equal("no-store", yanitEvet.Headers.CacheControl?.ToString());

        static int Toplam(JsonElement ozet) => ozet.GetProperty("statusCounts").EnumerateObject().Sum(kova => kova.Value.GetInt32());
    }

    [Fact(DisplayName = "0031/AC-46: farkla — yeni taslak draft ve totalCount(false) +1; yayın draft→published; rezerve, satış ve arşiv tek kovadan ötekine; arşiv archivedCount +1, totalCount(false) −1")]
    public async Task Ozet_Gecisler_Fark()
    {
        Sayim ilk = await SayimAsync();
        Guid arac = await AracAsync();
        Assert.Equal(ilk with { Draft = ilk.Draft + 1, Toplam = ilk.Toplam + 1, ToplamArsivli = ilk.ToplamArsivli + 1 }, await SayimAsync());

        // Araç artık hep evrende: `archived=true` toplamı geçişlerde sabit kalır.
        Sayim once = ilk with { ToplamArsivli = ilk.ToplamArsivli + 1 };

        await MedyaAsync(arac);
        await EylemAsync(arac, "publish");
        Assert.Equal(once with { Published = once.Published + 1, Toplam = once.Toplam + 1 }, await SayimAsync());

        await EylemAsync(arac, "reserve");
        Assert.Equal(once with { Reserved = once.Reserved + 1, Toplam = once.Toplam + 1 }, await SayimAsync());

        await EylemAsync(arac, "sold");
        Assert.Equal(once with { Sold = once.Sold + 1, Toplam = once.Toplam + 1 }, await SayimAsync());

        await EylemAsync(arac, "archive");
        Assert.Equal(once with { Arsiv = once.Arsiv + 1 }, await SayimAsync());
    }

    [Fact(DisplayName = "0031/AC-50: özet ucu Yönetici, Satış Danışmanı ve İçerik Editörü oturumunda 200, oturumsuz 401")]
    public async Task Ozet_Roller()
    {
        Assert.Equal(HttpStatusCode.OK, (await Yonetici.GetAsync(new Uri($"{Ozet}?archived=false", UriKind.Relative))).StatusCode);
        HttpClient danisman = await ortam.PersonelAsync("pano-danisman@ornek.com", "sales_advisor");
        HttpClient editor = await ortam.PersonelAsync("pano-editor@ornek.com", "content_editor");
        Assert.Equal(HttpStatusCode.OK, (await danisman.GetAsync(new Uri($"{Ozet}?archived=false", UriKind.Relative))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await editor.GetAsync(new Uri($"{Ozet}?archived=false", UriKind.Relative))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await ortam.Ziyaretci("Production").GetAsync(new Uri($"{Ozet}?archived=false", UriKind.Relative))).StatusCode);
    }

    // ---------------------------------------------------------------- tek gruplu komut (şart (a))

    [Fact(DisplayName = "0031/AC-68, AC-69: özet isteğinin vehicle_catalog komutları (TraceId süzgeci) zorunlu alan yokken ≤ 3, varken ≤ 4, iki bayrakta; tam biri GROUP BY'lı, ayrı listings COUNT yok; süzgeç boş değil; no-store")]
    public async Task Ozet_KomutSayisi()
    {
        await AracAsync();
        BaglamaOrtami.Gunluk gunluk = ortam.Gunlugu("Production");

        foreach (bool arsiv in new[] { false, true })
        {
            Olc(await KomutlarAsync(gunluk, arsiv), sinir: 3, arsiv);
        }

        try
        {
            HttpResponseMessage kuruldu = await Yonetici.PutAsync(
                new Uri($"{Ayarlar}/{Tramer}", UriKind.Relative),
                Json(new JsonObject { ["formState"] = "required", ["publicVisibility"] = "hidden", ["version"] = 1 }));
            Assert.True(kuruldu.StatusCode == HttpStatusCode.OK, await kuruldu.Content.ReadAsStringAsync());

            foreach (bool arsiv in new[] { false, true })
            {
                string[] komutlar = await KomutlarAsync(gunluk, arsiv);
                Olc(komutlar, sinir: 4, arsiv);
                // Zorunlu alan varken eksik bilgi taraması da süzgeçte (ölçü dördüncü komutu görüyor).
                Assert.Contains(komutlar, komut => komut.Contains("FROM vehicle_catalog.vehicles AS v", StringComparison.Ordinal) && !komut.Contains("GROUP BY", StringComparison.Ordinal));
            }
        }
        finally
        {
            await ResetSettingsAsync();
        }

        static void Olc(string[] komutlar, int sinir, bool arsiv)
        {
            // AC-69 — pozitif kontrol: süzgeç boş bir kümeyi saymıyor ve gruplu komutu görüyor.
            Assert.NotEmpty(komutlar);
            Assert.True(komutlar.Length <= sinir, $"archived={arsiv}: {komutlar.Length} komut (sınır {sinir})\n{string.Join("\n", komutlar)}");
            Assert.Single(komutlar, komut => komut.Contains("GROUP BY", StringComparison.Ordinal));
            Assert.DoesNotContain(komutlar, komut => komut.Contains("count(*)", StringComparison.OrdinalIgnoreCase) && !komut.Contains("GROUP BY", StringComparison.Ordinal));
        }
    }

    // ---------------------------------------------------------------- kova anahtarı ve tutarsız satırlar

    [Fact(DisplayName = "0031/AC-76: bayrağı arşivli, ilanı Draft araç (doğrudan veritabanı) archivedCount +1; draft ve totalCount(false) artmaz")]
    public async Task Ozet_BayrakArsivli_IlanTaslak()
    {
        Sayim once = await SayimAsync();

        Guid arac = await AracAsync();
        await SqlAsync("UPDATE vehicle_catalog.vehicles SET is_archived = true WHERE id = @id", arac);

        // Kurulum: ilan gerçekten `Draft` (0) kaldı; kova anahtarı bayraktan geliyor.
        Assert.Equal(0, await IlanDurumuAsync(arac));
        Assert.Equal(once with { Arsiv = once.Arsiv + 1, ToplamArsivli = once.ToplamArsivli + 1 }, await SayimAsync());
    }

    [Fact(DisplayName = "0031/D17 (Proje Yöneticisi kararı): bayrağı false iken ilanı Archived olan ve ilanı hiç olmayan araç draft sayılır; toplam tutar; günlükte yalnız sayı taşıyan tek Warning")]
    public async Task Ozet_TutarsizSatirlar_TaslakSayilir()
    {
        Guid ilaniArsivli = await AracAsync();
        Guid ilansiz = await AracAsync();
        Sayim once = await SayimAsync();

        await SqlAsync("UPDATE vehicle_catalog.listings SET status = 4 WHERE vehicle_id = @id", ilaniArsivli);
        await SqlAsync("DELETE FROM vehicle_catalog.listings WHERE vehicle_id = @id", ilansiz);

        BaglamaOrtami.Gunluk gunluk = ortam.Gunlugu("Production");
        (HttpRequestMessage istek, string iz) = BaglamaOrtami.Izli(HttpMethod.Get, $"{Ozet}?archived=false");
        HttpResponseMessage yanit = await Yonetici.SendAsync(istek);
        JsonElement ozet = JsonDocument.Parse(await yanit.Content.ReadAsStringAsync()).RootElement;

        // İki araç da taslaktaydı; tutarsız hâlleri yine taslak sayılıyor ve toplam değişmiyor.
        Assert.Equal(once, Sayim.Of(ozet, (await OzetAsync(arsiv: true)).GetProperty("totalCount").GetInt32()));
        Assert.Equal(
            ozet.GetProperty("statusCounts").EnumerateObject().Sum(kova => kova.Value.GetInt32()),
            ozet.GetProperty("totalCount").GetInt32());

        string uyari = Assert.Single(gunluk.Kuyruk, kayit => BaglamaOrtami.IstegeAit(kayit, iz) && kayit.Contains("Araç özeti", StringComparison.Ordinal));
        Assert.StartsWith("Warning ", uyari, StringComparison.Ordinal);
        Assert.Contains(" 2 araç taslak sayıldı", uyari, StringComparison.Ordinal);
        Assert.DoesNotContain(ilaniArsivli.ToString(), uyari, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(ilansiz.ToString(), uyari, StringComparison.OrdinalIgnoreCase);

        // Veri temizlenir: sınıfın öbür testleri tutarsız satır görmesin (uyarı ölçüsü tek kayıt sayıyor).
        await SqlAsync("UPDATE vehicle_catalog.vehicles SET is_archived = true WHERE id = @id", ilaniArsivli);
        await SqlAsync("UPDATE vehicle_catalog.vehicles SET is_archived = true WHERE id = @id", ilansiz);
    }

    // ---------------------------------------------------------------- panel belgesi (D15)

    [Fact(DisplayName = "0031/AC-41: oturumsuz GET /admin/staff, GET /admin ile aynı panel belgesini, aynı Content-Type ve aynı noindex ile döner")]
    public async Task PanelBelgesi_Staff()
    {
        HttpClient ziyaretci = ortam.Ziyaretci("Production");
        HttpResponseMessage kok = await ziyaretci.GetAsync(new Uri("/admin", UriKind.Relative));
        HttpResponseMessage personel = await ziyaretci.GetAsync(new Uri("/admin/staff", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, kok.StatusCode);
        Assert.Equal(HttpStatusCode.OK, personel.StatusCode);
        Assert.Equal(kok.Content.Headers.ContentType?.ToString(), personel.Content.Headers.ContentType?.ToString());

        string kokMetni = await kok.Content.ReadAsStringAsync();
        Assert.Equal(kokMetni, await personel.Content.ReadAsStringAsync());
        Assert.Contains("<meta name=\"robots\" content=\"noindex\" />", kokMetni, StringComparison.Ordinal);
    }

    // ---------------------------------------------------------------- yardımcılar

    private sealed record Sayim(int Draft, int Published, int Reserved, int Sold, int Arsiv, int Toplam, int ToplamArsivli)
    {
        internal static Sayim Of(JsonElement hayir, int toplamArsivli)
        {
            JsonElement kovalar = hayir.GetProperty("statusCounts");
            return new(
                kovalar.GetProperty("draft").GetInt32(),
                kovalar.GetProperty("published").GetInt32(),
                kovalar.GetProperty("reserved").GetInt32(),
                kovalar.GetProperty("sold").GetInt32(),
                hayir.GetProperty("archivedCount").GetInt32(),
                hayir.GetProperty("totalCount").GetInt32(),
                toplamArsivli);
        }
    }

    /// <summary>Durum/arşiv sayıları ve iki bayrağın toplamı. Arşivli toplam her geçişte sabit kalır (araç hep evrende).</summary>
    private async Task<Sayim> SayimAsync() =>
        Sayim.Of(await OzetAsync(arsiv: false), (await OzetAsync(arsiv: true)).GetProperty("totalCount").GetInt32());

    private async Task<int> IlanDurumuAsync(Guid arac)
    {
        await using NpgsqlConnection db = new(ortam.Baglanti);
        await db.OpenAsync();
        await using NpgsqlCommand komut = new("SELECT status FROM vehicle_catalog.listings WHERE vehicle_id = @id", db);
        komut.Parameters.AddWithValue("id", arac);
        return (int)(await komut.ExecuteScalarAsync())!;
    }

    private async Task<JsonElement> OzetAsync(bool arsiv) => (await OzetYanitiAsync(arsiv)).Ozet;

    private async Task<(HttpResponseMessage Yanit, JsonElement Ozet)> OzetYanitiAsync(bool arsiv)
    {
        HttpResponseMessage yanit = await Yonetici.GetAsync(new Uri($"{Ozet}?archived={(arsiv ? "true" : "false")}", UriKind.Relative));
        string metin = await yanit.Content.ReadAsStringAsync();
        Assert.True(yanit.StatusCode == HttpStatusCode.OK, $"{(int)yanit.StatusCode}: {metin}");
        return (yanit, JsonDocument.Parse(metin).RootElement.Clone());
    }

    /// <summary>`0029` #153 dersi: zaman penceresi değil, isteğin TraceId'si; yalnız `vehicle_catalog` şeması (B1).</summary>
    private async Task<string[]> KomutlarAsync(BaglamaOrtami.Gunluk gunluk, bool arsiv)
    {
        (HttpRequestMessage istek, string iz) = BaglamaOrtami.Izli(HttpMethod.Get, $"{Ozet}?archived={(arsiv ? "true" : "false")}");
        HttpResponseMessage yanit = await Yonetici.SendAsync(istek);
        Assert.Equal(HttpStatusCode.OK, yanit.StatusCode);
        Assert.Equal("no-store", yanit.Headers.CacheControl?.ToString());

        return [.. gunluk.Kuyruk.Where(kayit => BaglamaOrtami.IstegeAit(kayit, iz)
            && kayit.Contains("Microsoft.EntityFrameworkCore.Database.Command", StringComparison.Ordinal)
            && kayit.Contains("Executed DbCommand", StringComparison.Ordinal)
            && kayit.Contains("vehicle_catalog.", StringComparison.Ordinal))];
    }

    private async Task<Guid> AracAsync(bool arsivle = false)
    {
        JsonObject govde = new()
        {
            ["branchId"] = ortam.SubeId,
            ["vehicleModelId"] = SeedModel,
            ["bodyType"] = "sedan",
            ["fuelType"] = "diesel",
            ["transmissionType"] = "automatic",
            ["drivetrainType"] = "front-wheel-drive",
            ["trimLevel"] = "comfort",
            ["color"] = new JsonObject { ["tr"] = "Beyaz" },
            ["modelYear"] = 2019,
            ["mileageKilometers"] = 45_000,
            ["priceAmount"] = 750_000m,
            ["priceOnRequest"] = false,
            ["vin"] = Guid.NewGuid().ToString("N")[..17].ToUpperInvariant(),
        };

        HttpResponseMessage acildi = await Yonetici.PostAsync(new Uri($"{AdminSurface.RoutePrefix}/vehicles", UriKind.Relative), Json(govde));
        Assert.True(acildi.StatusCode == HttpStatusCode.Created, await acildi.Content.ReadAsStringAsync());
        Guid id = JsonDocument.Parse(await acildi.Content.ReadAsStringAsync()).RootElement.GetProperty("vehicleId").GetGuid();

        if (arsivle)
        {
            await EylemAsync(id, "archive");
        }

        return id;
    }

    private async Task EylemAsync(Guid arac, string eylem)
    {
        HttpResponseMessage yanit = await Yonetici.PostAsync(new Uri($"{AdminSurface.RoutePrefix}/vehicles/{arac}/{eylem}", UriKind.Relative), content: null);
        Assert.True(yanit.StatusCode == HttpStatusCode.NoContent, $"{eylem}: {(int)yanit.StatusCode} {await yanit.Content.ReadAsStringAsync()}");
    }

    /// <summary>Yayın kapısı için hazır medya (`AlanAyariZinciriTests.HazirMedyaAsync` deseni; işleme hattı bu testin konusu değil).</summary>
    private async Task MedyaAsync(Guid arac)
    {
        Guid varlik = Guid.CreateVersion7();
        await using (NpgsqlConnection db = new(ortam.Baglanti))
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

        HttpResponseMessage yanit = await Yonetici.PutAsync(
            new Uri($"{AdminSurface.RoutePrefix}/vehicles/{arac}/media", UriKind.Relative),
            Json(new JsonObject { ["mediaAssetIds"] = new JsonArray(varlik) }));
        Assert.Equal(HttpStatusCode.NoContent, yanit.StatusCode);
    }

    private async Task SqlAsync(string sql, Guid arac)
    {
        await using NpgsqlConnection db = new(ortam.Baglanti);
        await db.OpenAsync();
        await using NpgsqlCommand komut = new(sql, db);
        komut.Parameters.AddWithValue("id", arac);
        Assert.Equal(1, await komut.ExecuteNonQueryAsync());
    }

    /// <summary>D15 (`0030`) — ayar tablosu tohum kümesine eşitlenir (`AlanAyariZinciriTests` ile aynı SQL).</summary>
    private async Task ResetSettingsAsync()
    {
        await using NpgsqlConnection db = new(ortam.Baglanti);
        await db.OpenAsync();
        await using NpgsqlCommand komut = new(
            """
            DELETE FROM vehicle_catalog.vehicle_field_settings
            WHERE field_key NOT IN ('body_type', 'damage_record_amount', 'paint_change_map');
            UPDATE vehicle_catalog.vehicle_field_settings SET form_state = 2, public_visibility = 1, version = 1 WHERE field_key = 'body_type';
            UPDATE vehicle_catalog.vehicle_field_settings SET form_state = 1, public_visibility = 0, version = 1 WHERE field_key = 'damage_record_amount';
            UPDATE vehicle_catalog.vehicle_field_settings SET form_state = 1, public_visibility = 1, version = 1 WHERE field_key = 'paint_change_map';
            """,
            db);
        await komut.ExecuteNonQueryAsync();
    }

    private static StringContent Json(JsonNode govde) => new(govde.ToJsonString(), Encoding.UTF8, "application/json");
}
