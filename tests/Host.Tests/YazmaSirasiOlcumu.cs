using System.Net;
using System.Text;
using System.Text.Json.Nodes;

namespace CarGallery.Host.Tests;

/// <summary>
/// `0036` **D5** (şart (b)) — yazma ucu sıra ölçüsünün ortak parçaları. `0035`'in <c>AracYazmaSirasiTests</c>'inde
/// <c>private</c> olan bariyerli gönderim (<c>SayarakBekleAsync</c>), yanıt doğrulaması (<c>DogrulaAsync</c>) ve
/// <c>Json</c> buraya <b>kopyalandı</b>; o dosya değişmez (AC-21). Doğrudan çağrılanlar: <see cref="SemaSayaci.IkiKatman"/>,
/// <see cref="NpgsqlGunlugu.Kur"/>, <see cref="BaglamaOrtami.Izli"/>.
///
/// <para><b>Bedel (D5):</b> bariyerli ölçüm akışı iki yerde yaşar; biri değişirse öbürü kendiliğinden değişmez.
/// `0035`'in dosyasını bu yardımcıya bağlamak o dosyaya ilk dokunan kartın işidir.</para>
/// </summary>
internal static class YazmaSirasiOlcumu
{
    /// <summary>AC-13: sıfırın arandığı şemalar — <see cref="SemaSayaci.Semalar"/> eksi <c>identity</c> (oturum okuması).</summary>
    internal static readonly string[] SifirSemalari = [.. SemaSayaci.Semalar.Where(sema => sema != "identity")];

    /// <summary>
    /// Problem gövdesinin alan olmayan üyeleri; geri kalan her üye bir alan (ya da tek hatalı uçta <c>field</c>).
    /// <c>fields</c> liste biçimli gövdenin özet üyesidir (alan adlarının virgüllü dizisi); alan kümesinden
    /// türediği için ayrıca sınanmaz, AC-10'un bayt karşılaştırması onu da kapsar.
    /// </summary>
    private static readonly string[] Ust = ["type", "status", "errorCode", "traceId", "title", "detail", "instance", "fields"];

    /// <summary>
    /// Ölçülen isteği, aynı şemayı okuyan başka TraceId'li bir gürültü isteğiyle AYNI ANDA gönderir (bariyer gönderim
    /// anında; `paralel-test-bariyer`). Sürücü günlüğü yalnız iki iz için kurulur (`0035` kurulu ölçüm). Gürültü
    /// isteği kendi şemasında iki katmanda &gt; 0 sayılmalıdır; zaman penceresiyle sayan bir sayaç onu da sayardı (S20).
    /// </summary>
    internal static async Task<(HttpResponseMessage Yanit, SemaSayaci.Sayim Sayim)> OlcAsync(
        HttpClient istemci,
        BaglamaOrtami.Gunluk gunluk,
        HttpRequestMessage istek,
        string iz,
        string gurultuAdresi,
        string gurultuSemasi)
    {
        (HttpRequestMessage gurultu, string gurultuIzi) = BaglamaOrtami.Izli(HttpMethod.Get, gurultuAdresi);
        using NpgsqlGunlugu.Olcum surucu = NpgsqlGunlugu.Kur(iz, gurultuIzi);

        using Barrier bariyer = new(2);
        Task<HttpResponseMessage> olculen = Task.Run(async () =>
        {
            bariyer.SignalAndWait();
            return await istemci.SendAsync(istek);
        });
        Task<HttpResponseMessage> gurultuYaniti = Task.Run(async () =>
        {
            bariyer.SignalAndWait();
            return await istemci.SendAsync(gurultu);
        });
        await Task.WhenAll(olculen, gurultuYaniti);

        Assert.Equal(HttpStatusCode.OK, (await gurultuYaniti).StatusCode);
        Assert.True(
            SemaSayaci.IkiKatman(gunluk.Kuyruk, surucu.Kuyruk, gurultuIzi).Pozitif(gurultuSemasi),
            $"Gürültü isteği {gurultuSemasi}'yı bir katmanda okumadı.");

        return (await olculen, SemaSayaci.IkiKatman(gunluk.Kuyruk, surucu.Kuyruk, iz));
    }

    internal static StringContent Json(JsonNode govde) => new(govde.ToJsonString(), Encoding.UTF8, "application/json");

    /// <summary>
    /// Yanıtın durumu ve <c>errorCode</c>'u satırınkiyle aynı mı; <paramref name="alanlar"/> verilmişse problem gövdesinin
    /// alan üyeleri tam o kümedir (değeri <c>null</c> olan alanın kodu serbest). <paramref name="alanlar"/> <c>null</c>
    /// ise alanlar burada sınanmaz: kapalı/tanınmayan anahtarı yansıtan satırlarda alan yalnız VAR eşiyle bayt
    /// karşılaştırmasından gelir (PM şartı 1; `0037` yansıtmayı değiştirince bu testler değişmez). Gövdeyi döner.
    /// </summary>
    internal static async Task<string> DogrulaAsync(
        string ozetOneki,
        HttpResponseMessage yanit,
        int durum,
        string? kod,
        IReadOnlyDictionary<string, string?>? alanlar,
        YansimaKisiti? kisit = null)
    {
        string metin = await yanit.Content.ReadAsStringAsync();
        string ozet = $"{ozetOneki}: {(int)yanit.StatusCode} {metin}";

        Assert.True((int)yanit.StatusCode == durum, ozet);

        if (kod is null)
        {
            return metin;
        }

        JsonObject kok = JsonNode.Parse(metin)!.AsObject();
        Assert.True(kok["errorCode"]?.GetValue<string>() == kod, ozet);

        if (alanlar is not null)
        {
            Dictionary<string, string?> gelen = kok
                .Where(uye => !Ust.Contains(uye.Key, StringComparer.Ordinal))
                .ToDictionary(uye => uye.Key, uye => uye.Value?.ToString(), StringComparer.Ordinal);

            Assert.True(
                gelen.Keys.Order(StringComparer.Ordinal).SequenceEqual(alanlar.Keys.Order(StringComparer.Ordinal)),
                $"{ozet} — beklenen alanlar: {string.Join(", ", alanlar.Keys)}");

            foreach ((string alan, string? beklenen) in alanlar.Where(cift => cift.Value is not null))
            {
                Assert.True(gelen[alan] == beklenen, $"{ozet} — {alan} beklenen {beklenen}");
            }
        }

        if (kisit is not null)
        {
            Dictionary<string, string?> gelen = kok
                .Where(uye => !Ust.Contains(uye.Key, StringComparer.Ordinal))
                .ToDictionary(uye => uye.Key, uye => uye.Value?.ToString(), StringComparer.Ordinal);

            Assert.True(gelen.Count == kisit.Sayi, $"{ozet} — alan sayısı {kisit.Sayi} bekleniyordu");

            foreach ((string alan, string beklenen) in kisit.Icerir)
            {
                Assert.True(gelen.TryGetValue(alan, out string? deger) && deger == beklenen, $"{ozet} — {alan}={beklenen} bekleniyordu");
            }

            foreach (string alan in kisit.Icermez)
            {
                Assert.False(gelen.ContainsKey(alan), $"{ozet} — {alan} beklenmiyordu");
            }
        }

        return metin;
    }

    /// <summary>
    /// Yansıtmadan bağımsız satırın alan kısıtı (AC-17 "yalnız dil alanı", "iki alan birlikte"): alan sayısı, yansıtma
    /// taşımayan alanların içerilip içerilmediği. Yansıtılan anahtarın kendisi sınanmaz (PM şartı 1).
    /// </summary>
    internal sealed record YansimaKisiti(int Sayi, IReadOnlyDictionary<string, string> Icerir, IReadOnlyList<string> Icermez);

    /// <summary>AC-10 — gövdenin <c>traceId</c> dışındaki bayt dizisi.</summary>
    internal static string IzsizGovde(string metin)
    {
        JsonObject kok = JsonNode.Parse(metin)!.AsObject();
        kok.Remove("traceId");
        return kok.ToJsonString();
    }
}
