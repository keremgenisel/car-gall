using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CarGallery.Modules.Identity.Contracts;
using Microsoft.AspNetCore.Hosting;
using Npgsql;

namespace CarGallery.Host.Tests;

/// <summary>
/// `0029` **D1–D6** — ortak metin kuralı her modülün kapısında, GERÇEK zincirde. Ortam
/// <see cref="BaglamaOrtami"/>: bir PostgreSQL, Production ve Development Host'u ve her birinde
/// Yönetici. Durum değişmezliği gereken araç ve alt metin kriterleri modüllerin komut testlerinde
/// (`AracDuzenlemeTests`, `AltMetniUcuTests`); burada uçların yanıtı ve "500 yok" ölçülür.
/// </summary>
public sealed class PanelDogrulamaTests(BaglamaOrtami ortam) : IClassFixture<BaglamaOrtami>
{
    private const string Gecersiz = "text.invalid_characters";
    private const string Subeler = BaglamaOrtami.Subeler;
    private static readonly Guid SeedModel = Guid.Parse("0192c000-0000-7000-8000-00000000000a");

    public static TheoryData<string> Ortamlar => ["Production", "Development"];

    private HttpClient Yonetici => ortam.Yonetici("Production");

    private static StringContent Json(JsonNode govde) => new(govde.ToJsonString(), Encoding.UTF8, "application/json");

    private static async Task<JsonElement> Hata422Async(HttpResponseMessage yanit)
    {
        string metin = await yanit.Content.ReadAsStringAsync();
        Assert.True(yanit.StatusCode == HttpStatusCode.UnprocessableEntity, $"{(int)yanit.StatusCode}: {metin}");
        // C3 · tuzak 7 — yanıt yasak karakterin kendisini taşımaz.
        Assert.DoesNotContain("\\u0000", metin, StringComparison.Ordinal);
        return JsonDocument.Parse(metin).RootElement;
    }

    private static string Benzersiz(string onek) => $"{onek}-{Guid.NewGuid().ToString("N")[..8]}";

    private static JsonObject SubeGovdesi(string ad, string adres, string? enAdres = null) => new()
    {
        ["names"] = new JsonObject { ["tr"] = ad },
        ["addresses"] = enAdres is null ? new JsonObject { ["tr"] = adres } : new JsonObject { ["tr"] = adres, ["en"] = enAdres },
        ["phone"] = "+902165554433",
        ["timeZone"] = "Europe/Istanbul",
        ["slug"] = Benzersiz("dogrulama"),
    };

    private async Task<(Guid Id, JsonObject Govde)> SubeAcAsync(string adres = "Bağdat Caddesi 1")
    {
        HttpResponseMessage yanit = await Yonetici.PostAsJsonAsync(Subeler, SubeGovdesi(Benzersiz("Doğrulama Şubesi"), adres));
        Assert.True(yanit.StatusCode == HttpStatusCode.Created, await yanit.Content.ReadAsStringAsync());
        Guid id = JsonDocument.Parse(await yanit.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();
        return (id, await SubeOkuAsync(id));
    }

    private async Task<JsonObject> SubeOkuAsync(Guid id) => JsonNode.Parse(await Yonetici.GetStringAsync($"{Subeler}/{id}"))!.AsObject();

    private Task<HttpResponseMessage> SubeKaydetAsync(Guid id, JsonObject govde) =>
        Yonetici.PutAsync(new Uri($"{Subeler}/{id}", UriKind.Relative), Json(govde));

    // ----- Dealership: şube (AC-1–AC-12, AC-27, AC-59, AC-63, AC-68) -----

    [Theory(DisplayName = "0029/AC-1, AC-2, AC-6, AC-7: tr adresinde NUL, yalnız denetim karakteri, U+007F ve U+0085 → 422 dealership.validation_failed, address.tr = text.invalid_characters; şube açılmaz")]
    [InlineData("nul")]
    [InlineData("denetim")]
    [InlineData("del")]
    [InlineData("nel")]
    public async Task Adres_Yasak(string durum)
    {
        string adres = durum switch
        {
            "nul" => "Bağdat\u0000Cad. 1",
            "denetim" => "\u0001\u0002",
            "del" => "Bağdat\u007FCad.",
            _ => "Bağdat\u0085Cad.",
        };
        string ad = Benzersiz("Yasak Şube");

        JsonElement hata = await Hata422Async(await Yonetici.PostAsJsonAsync(Subeler, SubeGovdesi(ad, adres)));

        Assert.Equal("dealership.validation_failed", hata.GetProperty("errorCode").GetString());
        Assert.Contains("address.tr", hata.GetProperty("fields").GetString()!.Split(','));
        Assert.Equal(Gecersiz, hata.GetProperty("address.tr").GetString());
        Assert.DoesNotContain(ad, await Yonetici.GetStringAsync(Subeler), StringComparison.Ordinal);
    }

    [Fact(DisplayName = "0029/AC-6 (AP-08): tr adresinde yarım vekil (JSON kaçışı \\ud800) → 422 request.invalid_body field addresses (sözlükte kesilir, QA 2 BULGU-2); şube açılmaz")]
    public async Task Adres_YarimVekil()
    {
        string ad = Benzersiz("Vekil Şube");
        string govde = SubeGovdesi(ad, "VEKIL").ToJsonString().Replace("VEKIL", "Bağdat \\ud800Cad.", StringComparison.Ordinal);

        JsonElement hata = await Hata422Async(await Yonetici.PostAsync(new Uri(Subeler, UriKind.Relative), new StringContent(govde, Encoding.UTF8, "application/json")));

        // QA 2 BULGU-2 (PM kararı (a)): `addresses` sözlüktür, dil kodu istemcinin anahtarı — `field` orada kesilir.
        Assert.Equal(("request.invalid_body", "addresses"), (hata.GetProperty("errorCode").GetString(), hata.GetProperty("field").GetString()));
        Assert.DoesNotContain(ad, await Yonetici.GetStringAsync(Subeler), StringComparison.Ordinal);
    }

    [Fact(DisplayName = "0029/AC-3: tr adında satır sonu → 422 name.tr = text.invalid_characters; şubenin hiçbir alanı ve sürümü değişmez")]
    public async Task Ad_SatirSonu()
    {
        (Guid id, JsonObject govde) = await SubeAcAsync();
        string once = (await SubeOkuAsync(id)).ToJsonString();
        govde["names"] = new JsonObject { ["tr"] = "Kadıköy\nŞubesi" };
        govde["phone"] = "+902165550000";

        JsonElement hata = await Hata422Async(await SubeKaydetAsync(id, govde));

        Assert.Equal(Gecersiz, hata.GetProperty("name.tr").GetString());
        Assert.Equal(once, (await SubeOkuAsync(id)).ToJsonString());
    }

    [Fact(DisplayName = "0029/AC-4, AC-5, AC-10: adreste satır sonu ve sekme aynen; CRLF ve CR → LF; Arapça ve yön işaretli adres aynen")]
    public async Task Adres_CokSatir()
    {
        (Guid a, _) = await SubeAcAsync("Bağdat Cad.\nNo:5\t1");
        Assert.Equal("Bağdat Cad.\nNo:5\t1", (await SubeOkuAsync(a))["addresses"]!["tr"]!.GetValue<string>());

        (Guid b, _) = await SubeAcAsync("Bağdat Cad.\r\nNo:5\rKat 2");
        Assert.Equal("Bağdat Cad.\nNo:5\nKat 2", (await SubeOkuAsync(b))["addresses"]!["tr"]!.GetValue<string>());

        (Guid c, _) = await SubeAcAsync("مكتب\u200Fالكويت");
        Assert.Equal("مكتب\u200Fالكويت", (await SubeOkuAsync(c))["addresses"]!["tr"]!.GetValue<string>());
    }

    [Theory(DisplayName = "0029/AC-8, AC-68: yalnız biçim/boşluk ya da Hangul doldurucusu olan tr adresi boştur → address.tr = branch.default_locale_address_required")]
    [InlineData("\u200F  \u200B")]
    [InlineData("\u3164")]
    public async Task Adres_Bos(string adres)
    {
        JsonElement hata = await Hata422Async(await Yonetici.PostAsJsonAsync(Subeler, SubeGovdesi(Benzersiz("Boş Adres"), adres)));

        Assert.Equal("branch.default_locale_address_required", hata.GetProperty("address.tr").GetString());
    }

    [Fact(DisplayName = "0029/AC-9: opsiyonel en adresi yalnız LRM iken kaydetme kabul edilir ve en adresi saklanmaz")]
    public async Task Adres_OpsiyonelBos()
    {
        HttpResponseMessage yanit = await Yonetici.PostAsJsonAsync(Subeler, SubeGovdesi(Benzersiz("LRM Şube"), "Bağdat Cad. 1", "\u200E"));
        Assert.Equal(HttpStatusCode.Created, yanit.StatusCode);
        Guid id = JsonDocument.Parse(await yanit.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();

        Assert.Null((await SubeOkuAsync(id))["addresses"]!["en"]);
    }

    [Fact(DisplayName = "0029/AC-11: uzunluk normalleştirmeden sonra — ortasında CRLF olan 299 harf kabul; ortasında LF olan 300 harf branch.address_too_long")]
    public async Task Adres_Uzunluk()
    {
        (Guid id, _) = await SubeAcAsync(new string('a', 150) + "\r\n" + new string('b', 149));
        Assert.Equal(300, (await SubeOkuAsync(id))["addresses"]!["tr"]!.GetValue<string>().Length);

        JsonElement hata = await Hata422Async(await Yonetici.PostAsJsonAsync(Subeler, SubeGovdesi(Benzersiz("Uzun"), new string('a', 150) + "\n" + new string('b', 150))));
        Assert.Equal("branch.address_too_long", hata.GetProperty("address.tr").GetString());
    }

    [Fact(DisplayName = "0029/AC-12: yasak karakterli adres ve boş tr adı birlikte → iki alan aynı yanıtta")]
    public async Task IkiAlan()
    {
        JsonObject govde = SubeGovdesi(string.Empty, "Bağdat\u0000Cad.");

        JsonElement hata = await Hata422Async(await Yonetici.PostAsJsonAsync(Subeler, govde));

        Assert.Equal(Gecersiz, hata.GetProperty("address.tr").GetString());
        Assert.Equal("branch.default_locale_name_required", hata.GetProperty("name.tr").GetString());
    }

    [Fact(DisplayName = "0029/AC-27: telefonda NUL → bugünkü biçim kodu phone_number.invalid_format (D5'in sırası), 500 değil")]
    public async Task Telefon_BicimKodu()
    {
        JsonObject govde = SubeGovdesi(Benzersiz("Telefon"), "Bağdat Cad. 1");
        govde["phone"] = "+90555\u00001112233";

        JsonElement hata = await Hata422Async(await Yonetici.PostAsJsonAsync(Subeler, govde));

        Assert.Equal("phone_number.invalid_format", hata.GetProperty("phone").GetString());
    }

    [Fact(DisplayName = "0029/AC-59 (PM şartı (d)): 400 karakter ve ortasında NUL → text.invalid_characters (too_long değil); 400 karakter yasaksız → branch.address_too_long")]
    public async Task Sira_KuralUzunluktanOnce()
    {
        JsonElement yasakli = await Hata422Async(await Yonetici.PostAsJsonAsync(Subeler, SubeGovdesi(Benzersiz("Sıra"), new string('a', 200) + "\u0000" + new string('a', 199))));
        Assert.Equal(Gecersiz, yasakli.GetProperty("address.tr").GetString());

        JsonElement uzun = await Hata422Async(await Yonetici.PostAsJsonAsync(Subeler, SubeGovdesi(Benzersiz("Sıra"), new string('a', 400))));
        Assert.Equal("branch.address_too_long", uzun.GetProperty("address.tr").GetString());
    }

    [Theory(DisplayName = "0029/AC-63: tr adının kenarındaki sekme ve CRLF kırpılır, kabul edilir ve 'Kadıköy Şubesi' saklanır")]
    [InlineData("Kadıköy Şubesi\t")]
    [InlineData(" Kadıköy Şubesi\r\n")]
    public async Task Ad_KenarKirpilir(string ad)
    {
        (Guid id, JsonObject govde) = await SubeAcAsync();
        govde["names"] = new JsonObject { ["tr"] = ad };

        HttpResponseMessage yanit = await SubeKaydetAsync(id, govde);

        Assert.True(yanit.IsSuccessStatusCode, await yanit.Content.ReadAsStringAsync());
        Assert.Equal("Kadıköy Şubesi", (await SubeOkuAsync(id))["names"]!["tr"]!.GetValue<string>());
    }

    [Fact(DisplayName = "0029 (QA 2 BULGU-4): geçersiz anahtardaki yasak karakter yanıtın alan anahtarında geri dönmez — names {\"t\\u0000r\"} → name; optionalValues fieldKey \"damage\\u0000\" → optionalValues; kod korunur")]
    public async Task AnahtarYansimaz()
    {
        JsonObject sube = SubeGovdesi(Benzersiz("Anahtar"), "Bağdat Cad. 1");
        sube["names"] = new JsonObject { ["tr"] = "Şube", ["t\u0000r"] = "x" };
        JsonElement ad = await Hata422Async(await Yonetici.PostAsJsonAsync(Subeler, sube));
        Assert.Equal("name", ad.GetProperty("fields").GetString());
        Assert.Equal("dealership.locale_not_enabled", ad.GetProperty("name").GetString());

        string vin = $"D29K{Guid.NewGuid().ToString("N")[..12].ToUpperInvariant()}";
        HttpResponseMessage acilis = await Yonetici.PostAsync(new Uri($"{AdminSurface.RoutePrefix}/vehicles", UriKind.Relative), Json(AracGovdesi(ortam.SubeId, g => g["vin"] = vin)));
        JsonElement acilan = JsonDocument.Parse(await acilis.Content.ReadAsStringAsync()).RootElement;
        Guid arac = (acilan.TryGetProperty("vehicleId", out JsonElement kimlik) ? kimlik : acilan.GetProperty("id")).GetGuid();
        JsonElement alan = await Hata422Async(await Yonetici.PutAsync(
            new Uri($"{AdminSurface.RoutePrefix}/vehicles/{arac}", UriKind.Relative),
            Json(AracGovdesi(ortam.SubeId, g =>
            {
                g["vin"] = vin;
                g["optionalValues"] = new JsonArray(new JsonObject { ["fieldKey"] = "damage\u0000", ["value"] = "1" });
            }))));
        Assert.Equal("optionalValues", alan.GetProperty("field").GetString());
        Assert.Equal("vehicle.field_not_declared", alan.GetProperty("errorCode").GetString());
    }

    // ----- Dealership: galeri (AC-13) -----

    [Fact(DisplayName = "0029/AC-13: tr görünen adında U+0007 → 422 displayName.tr = text.invalid_characters; galeri değişmez")]
    public async Task Galeri_GorunenAd()
    {
        string once = await Yonetici.GetStringAsync($"{AdminSurface.RoutePrefix}/gallery");
        JsonObject govde = JsonNode.Parse(once)!.AsObject();
        govde["displayNames"] = new JsonObject { ["tr"] = "Oto\u0007Galeri" };

        JsonElement hata = await Hata422Async(await Yonetici.PutAsync(new Uri($"{AdminSurface.RoutePrefix}/gallery", UriKind.Relative), Json(govde)));

        Assert.Equal(Gecersiz, hata.GetProperty("displayName.tr").GetString());
        Assert.Equal(once, await Yonetici.GetStringAsync($"{AdminSurface.RoutePrefix}/gallery"));
    }

    // ----- Content (AC-14–AC-17, AC-64) -----

    private Task<HttpResponseMessage> SayfaAcAsync(string title, string body) =>
        Yonetici.PostAsJsonAsync($"{AdminSurface.RoutePrefix}/content/pages", new JsonObject
        {
            ["locales"] = new JsonArray(new JsonObject { ["locale"] = "tr", ["title"] = title, ["body"] = body, ["slug"] = Benzersiz("sayfa") }),
        });

    [Fact(DisplayName = "0029/AC-14, AC-15: içerik başlığında NUL → content.validation_failed, tr.title = text.invalid_characters; gövdede satır sonu ve sekme kabul, NUL tr.body = text.invalid_characters")]
    public async Task Icerik_BaslikVeGovde()
    {
        JsonElement baslik = await Hata422Async(await SayfaAcAsync("Hakkımızda\u0000", "x"));
        Assert.Equal("content.validation_failed", baslik.GetProperty("errorCode").GetString());
        Assert.Equal(Gecersiz, baslik.GetProperty("tr.title").GetString());

        Assert.Equal(HttpStatusCode.Created, (await SayfaAcAsync("Hakkımızda", "Satır 1\nSatır\t2")).StatusCode);
        Assert.Equal(Gecersiz, (await Hata422Async(await SayfaAcAsync("Hakkımızda", "a\u0000b"))).GetProperty("tr.body").GetString());
    }

    [Fact(DisplayName = "0029/B7 (QA 2 BULGU-3): A sayfasının slug'ını alan B sayfasında başlık NUL iken yanıt yalnız tr.title = text.invalid_characters; slug_taken yok ve o istekte tekillik sorgusu yok (EF komut kaydı); başlık temizken slug_taken ve sorgu var")]
    public async Task Icerik_TekillikBellekIcidenSonra()
    {
        string slug = Benzersiz("ab-sayfasi");
        Task<HttpResponseMessage> Ac(string baslik) => Yonetici.PostAsJsonAsync($"{AdminSurface.RoutePrefix}/content/pages", new JsonObject
        {
            ["locales"] = new JsonArray(new JsonObject { ["locale"] = "tr", ["title"] = baslik, ["body"] = "x", ["slug"] = slug }),
        });
        Assert.Equal(HttpStatusCode.Created, (await Ac("A sayfası")).StatusCode);
        BaglamaOrtami.Gunluk gunluk = ortam.Gunlugu("Production");

        JsonObject Govde(string baslik) => new()
        {
            ["locales"] = new JsonArray(new JsonObject { ["locale"] = "tr", ["title"] = baslik, ["body"] = "x", ["slug"] = slug }),
        };
        (HttpRequestMessage istek, string iz) = BaglamaOrtami.Izli(HttpMethod.Post, $"{AdminSurface.RoutePrefix}/content/pages", Json(Govde("B\u0000sayfası")));
        JsonElement hata = await Hata422Async(await Yonetici.SendAsync(istek));

        Assert.Equal("tr.title", hata.GetProperty("fields").GetString());
        Assert.Equal(Gecersiz, hata.GetProperty("tr.title").GetString());
        Assert.False(hata.TryGetProperty("tr.slug", out _));
        Assert.DoesNotContain(gunluk.Kuyruk, kayit => BaglamaOrtami.IstegeAit(kayit, iz) && EfKomutu(kayit, "content."));

        // Olumlu denetim: başlık temizken aynı istek tekillik sorgusunu yapar ve slug_taken döner; süzgeç onu yakalar.
        (HttpRequestMessage temiz, string temizIz) = BaglamaOrtami.Izli(HttpMethod.Post, $"{AdminSurface.RoutePrefix}/content/pages", Json(Govde("B sayfası")));
        JsonElement tekil = await Hata422Async(await Yonetici.SendAsync(temiz));
        Assert.Equal("content.slug_taken", tekil.GetProperty("tr.slug").GetString());
        Assert.Contains(gunluk.Kuyruk, kayit => BaglamaOrtami.IstegeAit(kayit, temizIz) && EfKomutu(kayit, "content."));
    }

    [Fact(DisplayName = "0029/AC-64: içerik başlığı 'Hakkımızda\\t' kabul edilir ve saklanan değer main'deki gibi kırpılmamış")]
    public async Task Icerik_KenarSekme()
    {
        HttpResponseMessage yanit = await SayfaAcAsync("Hakkımızda\t", "x");
        Assert.Equal(HttpStatusCode.Created, yanit.StatusCode);
        Guid id = JsonDocument.Parse(await yanit.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();

        string okunan = await Yonetici.GetStringAsync($"{AdminSurface.RoutePrefix}/content/pages/{id}");
        Assert.Contains("\"Hakkımızda\\t\"", okunan, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "0029/AC-16: SSS sorusunda satır sonu 422 tr.question; cevabında kabul")]
    public async Task Sss()
    {
        Task<HttpResponseMessage> Ac(string soru, string cevap) => Yonetici.PostAsJsonAsync($"{AdminSurface.RoutePrefix}/content/faq", new JsonObject
        {
            ["locales"] = new JsonArray(new JsonObject { ["locale"] = "tr", ["question"] = soru, ["answer"] = cevap }),
        });

        Assert.Equal(Gecersiz, (await Hata422Async(await Ac("Soru\nikinci", "Cevap"))).GetProperty("tr.question").GetString());
        Assert.Equal(HttpStatusCode.Created, (await Ac("Soru", "Cevap\nikinci satır")).StatusCode);
    }

    [Fact(DisplayName = "0029/AC-17: ana sayfa introTitle'da satır sonu 422 tr.introTitle; introBody ve emptyBody'de kabul")]
    public async Task AnaSayfaMetinleri()
    {
        int surum = JsonDocument.Parse(await Yonetici.GetStringAsync($"{AdminSurface.RoutePrefix}/content/home")).RootElement.GetProperty("version").GetInt32();
        Task<HttpResponseMessage> Kaydet(int version, string baslik) => Yonetici.PutAsync(new Uri($"{AdminSurface.RoutePrefix}/content/home", UriKind.Relative), Json(new JsonObject
        {
            ["version"] = version,
            ["locales"] = new JsonArray(new JsonObject { ["locale"] = "tr", ["introTitle"] = baslik, ["introBody"] = "Gövde\nikinci", ["emptyBody"] = "Boş\nikinci" }),
        }));

        Assert.Equal(Gecersiz, (await Hata422Async(await Kaydet(surum, "Başlık\nikinci"))).GetProperty("tr.introTitle").GetString());
        HttpResponseMessage kabul = await Kaydet(surum, "Başlık");
        Assert.True(kabul.IsSuccessStatusCode, await kabul.Content.ReadAsStringAsync());
    }

    // ----- VehicleReference (AC-18, AC-69) -----

    [Fact(DisplayName = "0029/AC-18: marka canonicalName'de U+0001 → 422 text.invalid_characters field canonicalName; displayNames.ar → field displayNames.ar")]
    public async Task Marka()
    {
        string kok = $"{AdminSurface.RoutePrefix}/reference/brands";
        JsonElement ad = await Hata422Async(await Yonetici.PostAsJsonAsync(kok, new { canonicalName = "Toyota\u0001", displayNames = new Dictionary<string, string>() }));
        Assert.Equal(Gecersiz, ad.GetProperty("errorCode").GetString());
        Assert.Equal("canonicalName", ad.GetProperty("field").GetString());

        JsonElement gorunen = await Hata422Async(await Yonetici.PostAsJsonAsync(kok, new { canonicalName = Benzersiz("Marka"), displayNames = new Dictionary<string, string> { ["ar"] = "تويوتا\u0000" } }));
        Assert.Equal(Gecersiz, gorunen.GetProperty("errorCode").GetString());
        Assert.Equal("displayNames.ar", gorunen.GetProperty("field").GetString());
    }

    [Fact(DisplayName = "0029/AC-69 (CLARIFY B7): var olan Toyota varken 'Toyota\\u0001' → text.invalid_characters (tekillik hatası değil); bu istekte marka tablosunda ad araması yok (EF komut kaydı)")]
    public async Task Marka_VeritabanindanOnce()
    {
        string kok = $"{AdminSurface.RoutePrefix}/reference/brands";
        HttpResponseMessage var = await Yonetici.PostAsJsonAsync(kok, new { canonicalName = "Toyota", displayNames = new Dictionary<string, string>() });
        Assert.True(var.IsSuccessStatusCode || var.StatusCode == HttpStatusCode.UnprocessableEntity, await var.Content.ReadAsStringAsync());
        BaglamaOrtami.Gunluk gunluk = ortam.Gunlugu("Production");
        (HttpRequestMessage istek, string iz) = BaglamaOrtami.Izli(HttpMethod.Post, kok, Json(new JsonObject { ["canonicalName"] = "Toyota\u0001", ["displayNames"] = new JsonObject() }));

        JsonElement hata = await Hata422Async(await Yonetici.SendAsync(istek));

        Assert.Equal(Gecersiz, hata.GetProperty("errorCode").GetString());
        Assert.DoesNotContain(gunluk.Kuyruk, kayit => BaglamaOrtami.IstegeAit(kayit, iz) && EfKomutu(kayit, "vehicle_reference."));

        // Olumlu denetim: yasaksız yeni ad aynı süzgeçte marka sorgusunu bırakır.
        (HttpRequestMessage temiz, string temizIz) = BaglamaOrtami.Izli(HttpMethod.Post, kok, Json(new JsonObject { ["canonicalName"] = Benzersiz("Marka"), ["displayNames"] = new JsonObject() }));
        await Yonetici.SendAsync(temiz);
        Assert.Contains(gunluk.Kuyruk, kayit => BaglamaOrtami.IstegeAit(kayit, temizIz) && EfKomutu(kayit, "vehicle_reference."));
    }

    // ----- Identity (AC-19, AC-20, AC-65) -----

    [Fact(DisplayName = "0029/AC-19, AC-20: personel displayName'de NUL → 422 text.invalid_characters field displayName, eklenmez; initialPassword'teki U+0001 kural dışı (X1)")]
    public async Task Personel()
    {
        string kimlik = $"{Benzersiz("personel")}@galeri.example.com";
        JsonElement hata = await Hata422Async(await Yonetici.PostAsJsonAsync($"{AdminSurface.RoutePrefix}/staff", new { displayName = "Ayşe\u0000", loginId = kimlik, initialPassword = "gecici-parola-123", role = "sales_consultant", preferredLocale = "tr" }));
        Assert.Equal(Gecersiz, hata.GetProperty("errorCode").GetString());
        Assert.Equal("displayName", hata.GetProperty("field").GetString());
        Assert.DoesNotContain(kimlik, await Yonetici.GetStringAsync($"{AdminSurface.RoutePrefix}/staff"), StringComparison.Ordinal);

        HttpResponseMessage parola = await Yonetici.PostAsJsonAsync($"{AdminSurface.RoutePrefix}/staff", new { displayName = "Ayşe", loginId = $"{Benzersiz("p")}@galeri.example.com", initialPassword = "parola\u0001parola", role = "sales_consultant", preferredLocale = "tr" });
        Assert.DoesNotContain(Gecersiz, await parola.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Theory(DisplayName = "0029/AC-65 (CLARIFY B6, AP-08): giriş loginId NUL ve yarım vekil → 422, login_attempts'a satır yazılmaz, 500 yok; IP hız sınırı bu isteği de sayar")]
    [MemberData(nameof(Ortamlar))]
    public async Task Giris(string ortamAdi)
    {
        HttpClient ziyaretci = ortam.Ziyaretci(ortamAdi);
        long once = await SayAsync("SELECT count(*) FROM identity.login_attempts");

        JsonElement nul = await Hata422Async(await ziyaretci.PostAsJsonAsync("/api/identity/sessions", new { loginId = "yonetici\u0000", password = "x" }));
        Assert.Equal(Gecersiz, nul.GetProperty("errorCode").GetString());

        // Yarım vekil telde yalnız JSON kaçışıyla gelebilir (istemci serileştiricisi onu U+FFFD yapardı):
        // System.Text.Json gövdeyi okurken reddeder, bağlama hatası (D8) — işleyiciye ve sayaca hiç gidilmez.
        JsonElement vekil = await Hata422Async(await ziyaretci.PostAsync(
            new Uri("/api/identity/sessions", UriKind.Relative),
            new StringContent("{\"loginId\":\"yonetici\\ud800\",\"password\":\"x\"}", Encoding.UTF8, "application/json")));
        Assert.Equal(("request.invalid_body", "loginId"), (vekil.GetProperty("errorCode").GetString(), vekil.GetProperty("field").GetString()));

        Assert.Equal(once, await SayAsync("SELECT count(*) FROM identity.login_attempts"));

        // AP-08 — IP sınırlayıcısı ara katmanda: sınır 1 iken NUL'lu istek sayılır, ikinci istek 429.
        (HttpClient sinirli, _) = ortam.EkHost(ortamAdi, builder => builder.UseSetting("Identity:LoginRequestLimit", "1"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await sinirli.PostAsJsonAsync("/api/identity/sessions", new { loginId = "yonetici\u0000", password = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await sinirli.PostAsJsonAsync("/api/identity/sessions", new { loginId = "yonetici", password = "x" })).StatusCode);
    }

    // ----- VehicleCatalog, Media, Leads, Notifications (AC-21–AC-26, AC-66) -----

    private static JsonObject AracGovdesi(Guid sube, Action<JsonObject>? degistir = null)
    {
        JsonObject govde = new()
        {
            ["version"] = 1,
            ["branchId"] = sube,
            ["vehicleModelId"] = SeedModel,
            ["bodyType"] = "suv",
            ["fuelType"] = "diesel",
            ["transmissionType"] = "automatic",
            ["drivetrainType"] = "front-wheel-drive",
            ["trimLevel"] = "comfort",
            ["color"] = new JsonObject { ["tr"] = "Beyaz" },
            ["modelYear"] = 2019,
            ["mileageKilometers"] = 45_000,
            ["priceAmount"] = 750_000m,
            ["priceOnRequest"] = false,
            ["vin"] = "D29DOGRULAMA0001",
            ["listingTitle"] = new JsonObject(),
            ["listingDescription"] = new JsonObject(),
            ["optionalValues"] = new JsonArray(),
        };
        degistir?.Invoke(govde);
        return govde;
    }

    [Fact(DisplayName = "0029/AC-21, AC-22, AC-23: gerçek araçta en açıklama NUL → 422 text.invalid_characters field listingDescription locale en, araç değişmez; tr başlık satır sonu → field listingTitle locale tr; uzun açıklama vehicle.text_too_long + locale; tr açıklamada satır sonu kabul")]
    public async Task Arac()
    {
        string vin = $"D29A{Guid.NewGuid().ToString("N")[..12].ToUpperInvariant()}";
        HttpResponseMessage acilis = await Yonetici.PostAsync(new Uri($"{AdminSurface.RoutePrefix}/vehicles", UriKind.Relative), Json(AracGovdesi(ortam.SubeId, g => g["vin"] = vin)));
        Assert.True(acilis.StatusCode == HttpStatusCode.Created, await acilis.Content.ReadAsStringAsync());
        JsonElement acilan = JsonDocument.Parse(await acilis.Content.ReadAsStringAsync()).RootElement;
        Guid arac = (acilan.TryGetProperty("vehicleId", out JsonElement kimlik) ? kimlik : acilan.GetProperty("id")).GetGuid();
        string Detay() => $"{AdminSurface.RoutePrefix}/vehicles/{arac}?locale=tr";
        string once = await Yonetici.GetStringAsync(Detay());

        Task<HttpResponseMessage> Kaydet(Action<JsonObject> degistir) =>
            Yonetici.PutAsync(new Uri($"{AdminSurface.RoutePrefix}/vehicles/{arac}", UriKind.Relative), Json(AracGovdesi(ortam.SubeId, g =>
            {
                g["vin"] = vin;
                degistir(g);
            })));

        JsonElement aciklama = await Hata422Async(await Kaydet(g => g["listingDescription"] = new JsonObject { ["en"] = "Temiz\u0000araç" }));
        Assert.Equal((Gecersiz, "listingDescription", "en"), (aciklama.GetProperty("errorCode").GetString(), aciklama.GetProperty("field").GetString(), aciklama.GetProperty("locale").GetString()));
        Assert.Equal(once, await Yonetici.GetStringAsync(Detay()));

        JsonElement baslik = await Hata422Async(await Kaydet(g => g["listingTitle"] = new JsonObject { ["tr"] = "Başlık\nikinci" }));
        Assert.Equal((Gecersiz, "listingTitle", "tr"), (baslik.GetProperty("errorCode").GetString(), baslik.GetProperty("field").GetString(), baslik.GetProperty("locale").GetString()));

        JsonElement uzun = await Hata422Async(await Kaydet(g => g["listingDescription"] = new JsonObject { ["ar"] = new string('ع', 4001) }));
        Assert.Equal(("vehicle.text_too_long", "listingDescription", "ar"), (uzun.GetProperty("errorCode").GetString(), uzun.GetProperty("field").GetString(), uzun.GetProperty("locale").GetString()));
        Assert.Equal(once, await Yonetici.GetStringAsync(Detay()));

        HttpResponseMessage satir = await Kaydet(g => g["listingDescription"] = new JsonObject { ["tr"] = "Satır 1\nSatır 2" });
        Assert.True(satir.IsSuccessStatusCode, await satir.Content.ReadAsStringAsync());
        Assert.Equal("Satır 1\nSatır 2", JsonDocument.Parse(await Yonetici.GetStringAsync(Detay())).RootElement.GetProperty("listingDescription").GetProperty("tr").GetString());
    }

    [Fact(DisplayName = "0029/AC-28: özel günün tarihi \"2027-01\\u00000-01\" iken yanıt bugünkü gibi special_hours.invalid_date (0027 AC-10 değişmez)")]
    public async Task OzelGun_Tarih()
    {
        (Guid id, JsonObject govde) = await SubeAcAsync();
        govde["specialHours"] = new JsonArray(new JsonObject { ["from"] = "2027-01\u00000-01", ["intervals"] = new JsonArray() });

        JsonElement hata = await Hata422Async(await SubeKaydetAsync(id, govde));

        Assert.Equal("dealership.validation_failed", hata.GetProperty("errorCode").GetString());
        Assert.Equal("special_hours.invalid_date", hata.GetProperty("specialHours.0.from").GetString());
    }

    [Fact(DisplayName = "0029/AC-24 (uç yarısı): satış geri almada reason'da NUL → 422 text.invalid_characters field reason; satır sonu kuraldan geçer")]
    public async Task SatisGerekcesi()
    {
        Uri adres = new($"{AdminSurface.RoutePrefix}/vehicles/{Guid.CreateVersion7()}/revert-sale", UriKind.Relative);

        JsonElement hata = await Hata422Async(await Yonetici.PostAsJsonAsync(adres, new { reason = "Yanlış\u0000satış girildi", expectedStatus = "sold" }));
        Assert.Equal((Gecersiz, "reason"), (hata.GetProperty("errorCode").GetString(), hata.GetProperty("field").GetString()));

        HttpResponseMessage satir = await Yonetici.PostAsJsonAsync(adres, new { reason = "Yanlış satış\nikinci satır", expectedStatus = "sold" });
        Assert.DoesNotContain(Gecersiz, await satir.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact(DisplayName = "0029/AC-25 (uç yarısı): alt metinde ar değeri NUL → 422 text.invalid_characters locale ar")]
    public async Task AltMetin()
    {
        JsonElement hata = await Hata422Async(await Yonetici.PutAsync(
            new Uri($"{AdminSurface.RoutePrefix}/media/assets/{Guid.CreateVersion7()}/alt-text", UriKind.Relative),
            Json(new JsonObject { ["altText"] = new JsonObject { ["ar"] = "صورة\u0000" } })));

        Assert.Equal((Gecersiz, "ar"), (hata.GetProperty("errorCode").GetString(), hata.GetProperty("locale").GetString()));
    }

    private Task<HttpResponseMessage> TalepAsync(string ortamAdi, string fullName, string message)
    {
        HttpRequestMessage istek = new(HttpMethod.Post, "/api/leads")
        {
            Content = Json(new JsonObject
            {
                ["listingSlug"] = "yok-boyle-bir-ilan-2020-aaaaaa",
                ["leadType"] = "information_request",
                ["locale"] = "tr",
                ["fullName"] = fullName,
                ["phone"] = "+905551112233",
                ["message"] = message,
                ["consentGiven"] = true,
            }),
        };
        istek.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString("N"));
        return ortam.Ziyaretci(ortamAdi).SendAsync(istek);
    }

    [Fact(DisplayName = "0029/AC-26 (uç yarısı): talep formunda fullName NUL → 422 text.invalid_characters field fullName, talep oluşmaz; message'daki satır sonu kuraldan geçer (kabul: Leads.Tests DegerTipiTests)")]
    public async Task Talep()
    {
        long once = await SayAsync("SELECT count(*) FROM leads.leads");
        JsonElement hata = await Hata422Async(await TalepAsync("Production", "Ali\u0000Veli", "Merhaba"));
        Assert.Equal((Gecersiz, "fullName"), (hata.GetProperty("errorCode").GetString(), hata.GetProperty("field").GetString()));
        Assert.Equal(once, await SayAsync("SELECT count(*) FROM leads.leads"));

        HttpResponseMessage satir = await TalepAsync("Production", "Ali Veli", "Merhaba\nikinci satır");
        Assert.DoesNotContain(Gecersiz, await satir.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact(DisplayName = "0029/AC-66 (CLARIFY B6): bülten e-postasında NUL → 422 (bugünkü biçim kodu), 500 değil; abonelik oluşmaz")]
    public async Task Bulten()
    {
        long once = await SayAsync("SELECT count(*) FROM notifications.newsletter_subscriptions");

        HttpResponseMessage yanit = await ortam.Ziyaretci("Production").PostAsJsonAsync("/api/notifications/newsletter/subscriptions", new { email = "a\u0000@b.com", locale = "tr" });

        await Hata422Async(yanit);
        Assert.Equal(once, await SayAsync("SELECT count(*) FROM notifications.newsletter_subscriptions"));
    }

    // ----- AC-29: hiçbir alanda U+0000 → 500 yok (iki ortam) -----

    public static TheoryData<string, string> NulAlanlari()
    {
        TheoryData<string, string> veri = [];
        foreach (string ortamAdi in new[] { "Production", "Development" })
        {
            foreach (string alan in new[]
            {
                "şube.ad", "şube.adres", "şube.telefon", "şube.whatsapp", "şube.eposta", "şube.saatDilimi", "şube.slug",
                "galeri.unvan", "galeri.vergi", "galeri.sicil", "galeri.gorunenAd", "galeri.sosyal",
                "sayfa.baslik", "sayfa.govde", "sayfa.slug", "sss.soru", "sss.cevap",
                "anasayfa.introTitle", "anasayfa.introBody", "anasayfa.formTitle", "anasayfa.featuredTitle", "anasayfa.emptyTitle", "anasayfa.emptyBody",
                "marka.ad", "marka.gorunenAd", "personel.ad", "personel.kimlik", "personel.rol", "personel.dil",
                "arac.renk", "arac.sasi", "arac.baslik", "arac.aciklama", "arac.donanim",
                "satis.gerekce", "altmetin", "talep.ad", "talep.telefon", "talep.eposta", "talep.mesaj", "bulten.eposta", "giris.kimlik",
            })
            {
                veri.Add(ortamAdi, alan);
            }
        }

        return veri;
    }

    [Theory(DisplayName = "0029/AC-29: D6'nın her alanına U+0000 konarak denenen istek iki ortamda da 500 dönmez")]
    [MemberData(nameof(NulAlanlari))]
    public async Task Nul_500Yok(string ortamAdi, string alan)
    {
        HttpClient yonetici = ortam.Yonetici(ortamAdi);
        const string N = "x\u0000y";
        string api = AdminSurface.RoutePrefix;

        HttpResponseMessage yanit = alan switch
        {
            _ when alan.StartsWith("şube.", StringComparison.Ordinal) => await yonetici.PostAsJsonAsync(Subeler, Sube(alan)),
            _ when alan.StartsWith("galeri.", StringComparison.Ordinal) => await yonetici.PutAsync(new Uri($"{api}/gallery", UriKind.Relative), Json(await GaleriAsync(yonetici, alan))),
            "sayfa.baslik" or "sayfa.govde" or "sayfa.slug" => await yonetici.PostAsJsonAsync($"{api}/content/pages", new JsonObject
            {
                ["locales"] = new JsonArray(new JsonObject
                {
                    ["locale"] = "tr",
                    ["title"] = alan == "sayfa.baslik" ? N : "Başlık",
                    ["body"] = alan == "sayfa.govde" ? N : "Gövde",
                    ["slug"] = alan == "sayfa.slug" ? N : Benzersiz("nul"),
                }),
            }),
            "sss.soru" or "sss.cevap" => await yonetici.PostAsJsonAsync($"{api}/content/faq", new JsonObject
            {
                ["locales"] = new JsonArray(new JsonObject { ["locale"] = "tr", ["question"] = alan == "sss.soru" ? N : "Soru", ["answer"] = alan == "sss.cevap" ? N : "Cevap" }),
            }),
            _ when alan.StartsWith("anasayfa.", StringComparison.Ordinal) => await yonetici.PutAsync(new Uri($"{api}/content/home", UriKind.Relative), Json(new JsonObject
            {
                ["version"] = JsonDocument.Parse(await yonetici.GetStringAsync($"{api}/content/home")).RootElement.GetProperty("version").GetInt32(),
                ["locales"] = new JsonArray(new JsonObject { ["locale"] = "tr", [alan["anasayfa.".Length..]] = N }),
            })),
            "marka.ad" => await yonetici.PostAsJsonAsync($"{api}/reference/brands", new { canonicalName = N, displayNames = new Dictionary<string, string>() }),
            "marka.gorunenAd" => await yonetici.PostAsJsonAsync($"{api}/reference/brands", new { canonicalName = Benzersiz("Nul"), displayNames = new Dictionary<string, string> { ["tr"] = N } }),
            _ when alan.StartsWith("personel.", StringComparison.Ordinal) => await yonetici.PostAsJsonAsync($"{api}/staff", new
            {
                displayName = alan == "personel.ad" ? N : "Ad",
                loginId = alan == "personel.kimlik" ? N : $"{Benzersiz("nul")}@galeri.example.com",
                initialPassword = "gecici-parola-123",
                role = alan == "personel.rol" ? N : "sales_consultant",
                preferredLocale = alan == "personel.dil" ? N : "tr",
            }),
            _ when alan.StartsWith("arac.", StringComparison.Ordinal) => await yonetici.PutAsync(
                new Uri($"{api}/vehicles/{Guid.CreateVersion7()}", UriKind.Relative),
                Json(AracGovdesi(ortam.SubeId, g =>
                {
                    switch (alan)
                    {
                        case "arac.renk": g["color"] = new JsonObject { ["tr"] = N }; break;
                        case "arac.sasi": g["vin"] = N; break;
                        case "arac.baslik": g["listingTitle"] = new JsonObject { ["tr"] = N }; break;
                        case "arac.aciklama": g["listingDescription"] = new JsonObject { ["tr"] = N }; break;
                        default: g["trimLevel"] = N; break;
                    }
                }))),
            "satis.gerekce" => await yonetici.PostAsJsonAsync($"{api}/vehicles/{Guid.CreateVersion7()}/revert-sale", new { reason = N + " gerekçe", expectedStatus = "sold" }),
            "altmetin" => await yonetici.PutAsync(new Uri($"{api}/media/assets/{Guid.CreateVersion7()}/alt-text", UriKind.Relative), Json(new JsonObject { ["altText"] = new JsonObject { ["tr"] = N } })),
            _ when alan.StartsWith("talep.", StringComparison.Ordinal) => await TalepNulAsync(ortamAdi, alan, N),
            "bulten.eposta" => await ortam.Ziyaretci(ortamAdi).PostAsJsonAsync("/api/notifications/newsletter/subscriptions", new { email = "a" + N + "@b.com", locale = "tr" }),
            _ => await ortam.Ziyaretci(ortamAdi).PostAsJsonAsync("/api/identity/sessions", new { loginId = N, password = "x" }),
        };

        Assert.True(yanit.StatusCode != HttpStatusCode.InternalServerError, $"{ortamAdi} {alan}: 500 {await yanit.Content.ReadAsStringAsync()}");
        Assert.True((int)yanit.StatusCode < 500, $"{ortamAdi} {alan}: {(int)yanit.StatusCode}");
    }

    private static JsonObject Sube(string alan)
    {
        const string N = "x\u0000y";
        JsonObject govde = SubeGovdesi(Benzersiz("Nul Şube"), "Bağdat Cad. 1");
        switch (alan)
        {
            case "şube.ad": govde["names"] = new JsonObject { ["tr"] = N }; break;
            case "şube.adres": govde["addresses"] = new JsonObject { ["tr"] = N }; break;
            case "şube.telefon": govde["phone"] = N; break;
            case "şube.whatsapp": govde["whatsApp"] = N; break;
            case "şube.eposta": govde["email"] = N; break;
            case "şube.saatDilimi": govde["timeZone"] = N; break;
            default: govde["slug"] = N; break;
        }

        return govde;
    }

    private static async Task<JsonObject> GaleriAsync(HttpClient yonetici, string alan)
    {
        const string N = "x\u0000y";
        JsonObject govde = JsonNode.Parse(await yonetici.GetStringAsync($"{AdminSurface.RoutePrefix}/gallery"))!.AsObject();
        switch (alan)
        {
            case "galeri.unvan": govde["commercialName"] = N; break;
            case "galeri.vergi": govde["taxNumber"] = N; break;
            case "galeri.sicil": govde["tradeRegistryNumber"] = N; break;
            case "galeri.gorunenAd": govde["displayNames"] = new JsonObject { ["tr"] = N }; break;
            default: govde["socialLinks"] = new JsonObject { ["instagram"] = "https://www.instagram.com/" + N }; break;
        }

        return govde;
    }

    private Task<HttpResponseMessage> TalepNulAsync(string ortamAdi, string alan, string n)
    {
        HttpRequestMessage istek = new(HttpMethod.Post, "/api/leads")
        {
            Content = Json(new JsonObject
            {
                ["listingSlug"] = "yok-boyle-bir-ilan-2020-aaaaaa",
                ["leadType"] = "information_request",
                ["locale"] = "tr",
                ["fullName"] = alan == "talep.ad" ? n : "Ali Veli",
                ["phone"] = alan == "talep.telefon" ? n : "+905551112233",
                ["email"] = alan == "talep.eposta" ? n : null,
                ["message"] = alan == "talep.mesaj" ? n : "Merhaba",
                ["consentGiven"] = true,
            }),
        };
        istek.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString("N"));
        return ortam.Ziyaretci(ortamAdi).SendAsync(istek);
    }

    // ----- Kayıtlı veri ve vitrin slug okumaları (AC-51, AC-52, AC-67) -----

    [Fact(DisplayName = "0029/AC-51, AC-52: kayıtlı adresi 'Moda\\u0001Cad.' olan şube vitrinde okunur (galeri 200, iletişim 200, harita sorgusu Moda%20Cad.); aynı değer API ile yeniden gönderilince 422 text.invalid_characters")]
    public async Task KayitliVeri()
    {
        (Guid id, JsonObject govde) = await SubeAcAsync("Geçici Cad.");
        await using (NpgsqlConnection baglanti = new(ortam.Baglanti))
        {
            await baglanti.OpenAsync();
            await using NpgsqlCommand komut = new("UPDATE dealership.branches SET addresses = jsonb_set(addresses, '{tr}', to_jsonb(@adres::text)) WHERE id = @id", baglanti);
            komut.Parameters.AddWithValue("adres", "Moda\u0001Cad.");
            komut.Parameters.AddWithValue("id", id);
            Assert.Equal(1, await komut.ExecuteNonQueryAsync());
        }

        HttpClient ziyaretci = ortam.Ziyaretci("Production");
        HttpResponseMessage galeri = await ziyaretci.GetAsync(new Uri("/api/dealership/gallery?locale=tr", UriKind.Relative));
        Assert.Equal(HttpStatusCode.OK, galeri.StatusCode);
        Assert.Contains("query=Moda%20Cad.\"", await galeri.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.OK, (await ziyaretci.GetAsync(new Uri("/tr/contact", UriKind.Relative))).StatusCode);

        govde["addresses"] = new JsonObject { ["tr"] = "Moda\u0001Cad." };
        govde["version"] = (await SubeOkuAsync(id))["version"]!.GetValue<int>();
        Assert.Equal(Gecersiz, (await Hata422Async(await SubeKaydetAsync(id, govde))).GetProperty("address.tr").GetString());
    }

    [Fact(DisplayName = "0029/AC-67 (AP-08): %00'lı içerik, ilan ve belge yolları Kestrel'de 400, 500 değil; gövdede %00'dan sonraki parça yok")]
    public async Task VitrinSluglari_Nul()
    {
        HttpClient kestrel = ortam.KestrelZiyaretci();

        foreach (string adres in new[] { "/api/content/pages/%00xq?locale=tr", "/api/catalog/showcase-listings/%00xq?locale=tr", "/tr/%00xq", "/tr/cars/%00xq" })
        {
            HttpResponseMessage yanit = await kestrel.GetAsync(new Uri(adres, UriKind.Relative));
            Assert.True(yanit.StatusCode == HttpStatusCode.BadRequest, $"{adres}: {(int)yanit.StatusCode}");
            Assert.DoesNotContain("xq", await yanit.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        }
    }

    [Theory(DisplayName = "0029/AC-67 (CLARIFY B6, AP-08): %01'li slug'la içerik sayfası okuması, ilan detayı ve belgeler 404, 500 değil; bu isteklerde içerik ve ilan tablolarına EF komutu yok")]
    [MemberData(nameof(Ortamlar))]
    public async Task VitrinSluglari(string ortamAdi)
    {
        HttpClient ziyaretci = ortam.Ziyaretci(ortamAdi);
        BaglamaOrtami.Gunluk gunluk = ortam.Gunlugu(ortamAdi);
        List<string> izler = [];

        foreach (string adres in new[] { "/api/content/pages/%01x?locale=tr", "/api/catalog/showcase-listings/%01x?locale=tr", "/tr/%01", "/tr/cars/%01x" })
        {
            (HttpRequestMessage istek, string iz) = BaglamaOrtami.Izli(HttpMethod.Get, adres);
            izler.Add(iz);
            HttpResponseMessage yanit = await ziyaretci.SendAsync(istek);
            Assert.True(yanit.StatusCode == HttpStatusCode.NotFound, $"{adres}: {(int)yanit.StatusCode}");
        }

        // Yalnız BU isteklerin kayıtları (#153): arka plan servisinin aynı anda yaptığı sorgu sayılmaz.
        Assert.DoesNotContain(gunluk.Kuyruk, kayit => izler.Any(iz => BaglamaOrtami.IstegeAit(kayit, iz)) && EfKomutu(kayit, "content.", "vehicle_catalog."));

        // Olumlu denetim: aynı süzgeç, geçerli karakterli bir slug isteğinin sorgusunu YAKALIYOR (ölçü boş geçmiyor).
        (HttpRequestMessage olumlu, string olumluIz) = BaglamaOrtami.Izli(HttpMethod.Get, "/api/content/pages/olmayan-sayfa?locale=tr");
        Assert.Equal(HttpStatusCode.NotFound, (await ziyaretci.SendAsync(olumlu)).StatusCode);
        Assert.Contains(gunluk.Kuyruk, kayit => BaglamaOrtami.IstegeAit(kayit, olumluIz) && EfKomutu(kayit, "content."));
    }

    private static bool EfKomutu(string kayit, params string[] semalar) =>
        kayit.Contains("Microsoft.EntityFrameworkCore.Database.Command", StringComparison.Ordinal)
        && semalar.Any(sema => kayit.Contains(sema, StringComparison.Ordinal));

    private async Task<long> SayAsync(string sql)
    {
        await using NpgsqlConnection baglanti = new(ortam.Baglanti);
        await baglanti.OpenAsync();
        await using NpgsqlCommand komut = new(sql, baglanti);
        return (long)(await komut.ExecuteScalarAsync())!;
    }
}
