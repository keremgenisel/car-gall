using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CarGallery.Modules.Identity.Contracts;
using Npgsql;

namespace CarGallery.Host.Tests;

/// <summary>
/// `0037` **D5** — hata gövdesinin istemciden korunması, GERÇEK istekle: ayrılmış üyeler (AC-3), işaretli
/// yansıtma matrisi ve var eşleri (AC-5–AC-9), renk ↔ başlık sırası (AC-10/AC-11), Media <c>assetStatus</c>
/// (AC-19). Ortam <see cref="BaglamaOrtami"/>'dir (Production Host'u, sınıfa özel veritabanı).
/// </summary>
public sealed class HataGovdesiTests(BaglamaOrtami ortam) : IClassFixture<BaglamaOrtami>
{
    private const string Icerik = $"{AdminSurface.RoutePrefix}/content";

    private HttpClient Yonetici => ortam.Yonetici("Production");

    /// <summary>AC-3'ün sekiz dil kodu: yedi ayrılmış üye + <c>FieldErrors</c>'ın kendi <c>fields</c> üyesi.</summary>
    public static TheoryData<string, string> AyrilmisSatirlar()
    {
        TheoryData<string, string> satirlar = [];
        foreach (string uc in new[] { "sayfa", "sss", "yayinla", "anasayfa" })
        {
            foreach (string ad in new[] { "status", "type", "errorCode", "fields", "traceId", "title", "detail", "instance" })
            {
                satirlar.Add(uc, ad);
            }
        }

        return satirlar;
    }

    [Theory(DisplayName = "0037/AC-3: içerik yazmada dil kodu ayrılmış ad → 422, gövde yalnız type/status/errorCode/fields + temel ad")]
    [MemberData(nameof(AyrilmisSatirlar))]
    public async Task AyrilmisAd_Ezemez(string uc, string ad)
    {
        (HttpMethod metot, string adres, JsonObject govde, string temelAd) = await AyrilmisIstekAsync(uc, ad);

        HttpResponseMessage yanit = await Yonetici.SendAsync(new HttpRequestMessage(metot, adres) { Content = Json(govde) });
        string metin = await yanit.Content.ReadAsStringAsync();

        Assert.True(yanit.StatusCode == HttpStatusCode.UnprocessableEntity, $"{(int)yanit.StatusCode} {metin}");
        JsonElement kok = JsonDocument.Parse(metin).RootElement;
        Assert.Equal(JsonValueKind.Number, kok.GetProperty("status").ValueKind);
        Assert.Equal(422, kok.GetProperty("status").GetInt32());
        Assert.Equal("about:blank", kok.GetProperty("type").GetString());
        Assert.Equal("content.validation_failed", kok.GetProperty("errorCode").GetString());
        Assert.Equal(temelAd, kok.GetProperty("fields").GetString());
        Assert.Equal("content.locale_not_enabled", kok.GetProperty(temelAd).GetString());
        Assert.Equal(
            new[] { "errorCode", "fields", "status", "type", temelAd }.Order(StringComparer.Ordinal),
            kok.EnumerateObject().Select(uye => uye.Name).Order(StringComparer.Ordinal));
    }

    /// <summary>`0037` D1a'nın günlük kategorisi (ara katman Host'ta).</summary>
    private const string DusmeKategorisi = "CarGallery.Host.Errors.ProblemParameterDrop";

    [Fact(DisplayName = "0037/AC-19: hazır varlığı yeniden denemek 409, status sayı, assetStatus=ready, errorCode media.not_retryable; status dizesi yok, düşme satırı yok")]
    public async Task HazirVarlik_AssetStatus()
    {
        Guid varlik = await HazirVarlikAsync();
        (HttpRequestMessage istek, string iz) = BaglamaOrtami.Izli(HttpMethod.Post, $"{AdminSurface.RoutePrefix}/media/assets/{varlik}/retry");

        HttpResponseMessage yanit = await Yonetici.SendAsync(istek);
        string metin = await yanit.Content.ReadAsStringAsync();

        Assert.True(yanit.StatusCode == HttpStatusCode.Conflict, $"{(int)yanit.StatusCode} {metin}");
        JsonElement kok = JsonDocument.Parse(metin).RootElement;
        Assert.Equal(JsonValueKind.Number, kok.GetProperty("status").ValueKind);
        Assert.Equal(409, kok.GetProperty("status").GetInt32());
        Assert.Equal("ready", kok.GetProperty("assetStatus").GetString());
        Assert.Equal("media.not_retryable", kok.GetProperty("errorCode").GetString());
        Assert.DoesNotContain("\"ready\"", kok.GetProperty("status").GetRawText(), StringComparison.Ordinal);
        Assert.Equal(new[] { "assetStatus", "errorCode", "status", "type" }, kok.EnumerateObject().Select(uye => uye.Name).Order(StringComparer.Ordinal));

        string[] kayitlar = [.. ortam.Gunlugu("Production").Kuyruk.Where(kayit => BaglamaOrtami.IstegeAit(kayit, iz))];
        Assert.NotEmpty(kayitlar);
        Assert.DoesNotContain(kayitlar, kayit => kayit.Contains(DusmeKategorisi, StringComparison.Ordinal));
    }

    /// <summary>Hazır (3) bir medya varlığı, SQL ile (`GaleriLogosuZinciriTests` deseni); yeniden deneme depoya gitmeden reddedilir.</summary>
    private async Task<Guid> HazirVarlikAsync()
    {
        Guid varlik = Guid.CreateVersion7();
        await using NpgsqlConnection baglanti = new(ortam.Baglanti);
        await baglanti.OpenAsync();
        await using NpgsqlCommand komut = baglanti.CreateCommand();
        komut.CommandText = """
            INSERT INTO media.assets (
                id, status, content_type, byte_size, source_width, source_height,
                original_object_key, alt_text, attempt_count, uploaded_at, updated_at, kind)
            VALUES (@id, 3, 'image/png', 1024, 2000, 500, @key, '{}'::jsonb, 1, now(), now(), 1);
            """;
        komut.Parameters.AddWithValue("id", varlik);
        komut.Parameters.AddWithValue("key", $"private/originals/{varlik:N}.png");
        await komut.ExecuteNonQueryAsync();
        return varlik;
    }

    private async Task<(HttpMethod Metot, string Adres, JsonObject Govde, string TemelAd)> AyrilmisIstekAsync(string uc, string dil)
    {
        switch (uc)
        {
            case "sayfa":
                return (HttpMethod.Put, $"{Icerik}/pages/{ortam.SayfaId}", new JsonObject
                {
                    ["version"] = await SurumAsync($"{Icerik}/pages/{ortam.SayfaId}"),
                    ["locales"] = new JsonArray(new JsonObject { ["locale"] = dil, ["title"] = "Başlık", ["body"] = "Gövde", ["slug"] = "ayrilmis-ad" }),
                }, "locales");
            case "sss":
                (Guid sss, int surum) = await SssAsync();
                return (HttpMethod.Put, $"{Icerik}/faq/{sss}", new JsonObject
                {
                    ["version"] = surum,
                    ["locales"] = new JsonArray(new JsonObject { ["locale"] = dil, ["question"] = "Soru", ["answer"] = "Cevap" }),
                }, "locales");
            case "yayinla":
                return (HttpMethod.Post, $"{Icerik}/pages/{ortam.SayfaId}/publish", new JsonObject
                {
                    ["version"] = await SurumAsync($"{Icerik}/pages/{ortam.SayfaId}"),
                    ["locale"] = dil,
                }, "locale");
            default:
                return (HttpMethod.Put, $"{Icerik}/home", new JsonObject
                {
                    ["version"] = await SurumAsync($"{Icerik}/home"),
                    ["locales"] = new JsonArray(new JsonObject { ["locale"] = dil, ["introTitle"] = "Başlık" }),
                }, "locales");
        }
    }

    private Guid? sssId;

    /// <summary>Testin SSS girdisi (xUnit her test için yeni örnek kurar: test başına bir girdi); sürüm listeden okunur.</summary>
    private async Task<(Guid Id, int Surum)> SssAsync()
    {
        if (sssId is null)
        {
            HttpResponseMessage acilan = await Yonetici.PostAsync(new Uri($"{Icerik}/faq", UriKind.Relative), Json(new JsonObject
            {
                ["locales"] = new JsonArray(new JsonObject { ["locale"] = "tr", ["question"] = "Hata gövdesi sorusu", ["answer"] = "Cevap" }),
            }));
            string metin = await acilan.Content.ReadAsStringAsync();
            Assert.True(acilan.StatusCode == HttpStatusCode.Created, $"SSS kurulumu: {(int)acilan.StatusCode} {metin}");
            sssId = JsonNode.Parse(metin)!["id"]!.GetValue<Guid>();
        }

        int surum = JsonNode.Parse(await Yonetici.GetStringAsync($"{Icerik}/faq"))!.AsArray()
            .Single(girdi => girdi!["id"]!.GetValue<Guid>() == sssId)!["version"]!.GetValue<int>();
        return (sssId.Value, surum);
    }

    private async Task<int> SurumAsync(string adres) =>
        JsonNode.Parse(await Yonetici.GetStringAsync(adres))!["version"]!.GetValue<int>();

    private static StringContent Json(JsonNode govde) => new(govde.ToJsonString(), Encoding.UTF8, "application/json");
}
