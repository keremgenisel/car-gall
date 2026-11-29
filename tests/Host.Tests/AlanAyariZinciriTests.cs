using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CarGallery.Modules.Identity.Contracts;
using Npgsql;

namespace CarGallery.Host.Tests;

/// <summary>
/// `0030` — panelden alan görünürlüğü, GERÇEK zincirde: yetki, yazma ucunun kapı sırası (D6),
/// sürüm (D7), okuma anında vitrin kapısı (D8), önbellek başlıkları (D9) ve eksik bilgi sayısı (D16).
///
/// <para><b>Yalıtım (D15 şart d):</b> ortam (<see cref="BaglamaOrtami"/>) bu sınıfa ÖZEL bir veritabanı
/// kurar; sınıfın içinde ayarı değiştiren her test kendi <c>finally</c> bloğunda tohuma döner.</para>
///
/// <para><b>D8 ölçüleri ilanı yeniden yansıtmadan</b> alınır: ayar uçtan değişir, araç ve ilan arada
/// dokunulmaz (AC-29–31, AC-43, AC-71–73).</para>
/// </summary>
public sealed class AlanAyariZinciriTests(BaglamaOrtami ortam) : IClassFixture<BaglamaOrtami>
{
    private const string Ayarlar = $"{AdminSurface.RoutePrefix}/catalog/field-settings";
    private const string Harita = "paint_change_map";
    private const string Tramer = "damage_record_amount";
    private const string TramerIsareti = "987654";
    private static readonly Guid SeedModel = Guid.Parse("0192c000-0000-7000-8000-00000000000a");

    /// <summary>C10 sırası; AC-68'in işareti `right_rear_door` = `replaced`.</summary>
    private static readonly string[] Parcalar =
    [
        "front_bumper", "hood", "roof", "trunk_lid", "rear_bumper",
        "left_front_fender", "left_front_door", "left_rear_door", "left_rear_fender",
        "right_front_fender", "right_front_door", "right_rear_door", "right_rear_fender",
    ];

    public static TheoryData<string> Ortamlar => ["Production", "Development"];

    private HttpClient Yonetici => ortam.Yonetici("Production");

    private HttpClient Ziyaretci => ortam.Ziyaretci("Production");

    // ---------------------------------------------------------------- okuma ucu ve yetki

    [Fact(DisplayName = "0030/AC-1, AC-2, AC-3, AC-46: panel okuması iki alanı ordinal sırayla döner, body_type yok; tohum değerleri; Cache-Control no-store, ETag yok")]
    public async Task Okuma_TohumDegerleri()
    {
        HttpResponseMessage yanit = await Yonetici.GetAsync(new Uri(Ayarlar, UriKind.Relative));
        Assert.Equal(HttpStatusCode.OK, yanit.StatusCode);
        Assert.Equal("no-store", yanit.Headers.CacheControl?.ToString());
        Assert.Null(yanit.Headers.ETag);

        JsonElement[] alanlar = [.. JsonDocument.Parse(await yanit.Content.ReadAsStringAsync()).RootElement.GetProperty("fields").EnumerateArray()];
        Assert.Equal([Tramer, Harita], alanlar.Select(alan => alan.GetProperty("fieldKey").GetString()));
        Assert.DoesNotContain("body_type", await (await Yonetici.GetAsync(new Uri(Ayarlar, UriKind.Relative))).Content.ReadAsStringAsync(), StringComparison.Ordinal);

        Assert.Equal(("Amount", "optional", "hidden", false, 1), Ozet(alanlar[0]));
        Assert.Equal(("PartMap", "optional", "visible", true, 1), Ozet(alanlar[1]));

        static (string?, string?, string?, bool, int) Ozet(JsonElement alan) => (
            alan.GetProperty("kind").GetString(),
            alan.GetProperty("formState").GetString(),
            alan.GetProperty("publicVisibility").GetString(),
            alan.GetProperty("canBePublic").GetBoolean(),
            alan.GetProperty("version").GetInt32());
    }

    [Fact(DisplayName = "0030/AC-4: vehiclesWithValue farkla ölçülür — iki haritalı araç +2, tramerli arşivlenmiş araç tramerde +1")]
    public async Task Sayi_DegerOlanAraclar()
    {
        (int haritaOnce, int tramerOnce) = (await SayiAsync(Harita), await SayiAsync(Tramer));

        await AracAsync(harita: true);
        await AracAsync(harita: true);
        Guid arsiv = await AracAsync(tramer: true);
        Assert.Equal(HttpStatusCode.NoContent, (await EylemAsync(arsiv, "archive")).StatusCode);

        Assert.Equal(haritaOnce + 2, await SayiAsync(Harita));
        Assert.Equal(tramerOnce + 1, await SayiAsync(Tramer));
    }

    [Fact(DisplayName = "0030/AC-5, AC-6: satış danışmanı ve içerik editörü iki uçta 403, oturumsuz 401; danışmanın PUT'undan sonra satır ve sürüm aynı")]
    public async Task Yetki()
    {
        HttpClient danisman = await ortam.PersonelAsync($"danisman-{Kisa()}@ornek.com", "sales_advisor");
        HttpClient editor = await ortam.PersonelAsync($"editor-{Kisa()}@ornek.com", "content_editor");
        string once = await SatirAsync(Harita);

        foreach (HttpClient istemci in new[] { danisman, editor })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await istemci.GetAsync(new Uri(Ayarlar, UriKind.Relative))).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await PutAsync(istemci, Harita, Govde("closed", "visible", 1))).StatusCode);
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await Ziyaretci.GetAsync(new Uri(Ayarlar, UriKind.Relative))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await PutAsync(Ziyaretci, Harita, Govde("closed", "visible", 1))).StatusCode);
        Assert.Equal(once, await SatirAsync(Harita));
    }

    // ---------------------------------------------------------------- yazma ucu: mutlu yol

    [Fact(DisplayName = "0030/AC-7, AC-10: parça haritası closed + visible kaydedilir, sürüm 2, GET aynı; herkese açık uç isOpen:false, isPublic:true, isFilterable:false ve şekil aynı")]
    public async Task Kaydedilir_KapaliGorunur()
    {
        try
        {
            HttpResponseMessage yanit = await PutAsync(Yonetici, Harita, Govde("closed", "visible", 1));
            JsonElement satir = await OkAsync(yanit);
            Assert.Equal(("closed", "visible", 2), (satir.GetProperty("formState").GetString(), satir.GetProperty("publicVisibility").GetString(), satir.GetProperty("version").GetInt32()));

            JsonElement okunan = await PanelSatiriAsync(Harita);
            Assert.Equal(("closed", "visible", 2), (okunan.GetProperty("formState").GetString(), okunan.GetProperty("publicVisibility").GetString(), okunan.GetProperty("version").GetInt32()));

            JsonElement herkes = await HerkeseAcikAsync(Harita);
            Assert.Equal(["fieldKey", "isOpen", "isPublic", "isFilterable"], herkes.EnumerateObject().Select(o => o.Name));
            Assert.Equal((false, true, false), (herkes.GetProperty("isOpen").GetBoolean(), herkes.GetProperty("isPublic").GetBoolean(), herkes.GetProperty("isFilterable").GetBoolean()));
        }
        finally
        {
            await ResetSettingsAsync();
        }
    }

    [Fact(DisplayName = "0030/AC-8, AC-11: tramer required + hidden 200; gerçek değişiklik tek Information kaydı — fieldKey, eski/yeni değerler, staffId; çerez ve parola yok")]
    public async Task Kaydedilir_TramerZorunlu_Gunluk()
    {
        BaglamaOrtami.Gunluk gunluk = ortam.Gunlugu("Production");
        try
        {
            (HttpRequestMessage istek, string iz) = BaglamaOrtami.Izli(HttpMethod.Put, $"{Ayarlar}/{Tramer}", Json(Govde("required", "hidden", 1)));
            await OkAsync(await Yonetici.SendAsync(istek));

            // Yalnız BU isteğin kayıtları (`0029` #153 dersi: zaman penceresi değil, isteğin TraceId'si).
            string[] kayitlar = [.. gunluk.Kuyruk.Where(kayit => BaglamaOrtami.IstegeAit(kayit, iz) && kayit.Contains("Alan ayarı değişti", StringComparison.Ordinal))];
            string kayit = Assert.Single(kayitlar);
            Assert.StartsWith("Information ", kayit, StringComparison.Ordinal);
            Assert.Contains($"{Tramer} optional/hidden → required/hidden", kayit, StringComparison.Ordinal);
            Assert.Contains("(personel ", kayit, StringComparison.Ordinal);
            Assert.DoesNotContain(AdminSurface.SessionCookieName, kayit, StringComparison.Ordinal);
            Assert.DoesNotContain("password", kayit, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("parola", kayit, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            await ResetSettingsAsync();
        }
    }

    [Fact(DisplayName = "0030/AC-9: kayıtlı değerle aynı gövde doğru sürümle 200, sürüm artmaz, günlükte değişiklik kaydı yok")]
    public async Task DegisiklikYok()
    {
        BaglamaOrtami.Gunluk gunluk = ortam.Gunlugu("Production");
        (HttpRequestMessage istek, string iz) = BaglamaOrtami.Izli(HttpMethod.Put, $"{Ayarlar}/{Harita}", Json(Govde("optional", "visible", 1)));

        JsonElement satir = await OkAsync(await Yonetici.SendAsync(istek));

        Assert.Equal(1, satir.GetProperty("version").GetInt32());
        Assert.Equal(1, (await PanelSatiriAsync(Harita)).GetProperty("version").GetInt32());
        Assert.Contains(gunluk.Kuyruk, kayit => BaglamaOrtami.IstegeAit(kayit, iz));
        Assert.DoesNotContain(gunluk.Kuyruk, kayit => BaglamaOrtami.IstegeAit(kayit, iz) && kayit.Contains("Alan ayarı değişti", StringComparison.Ordinal));
    }

    [Fact(DisplayName = "0030/AC-24: isFilterable:true taşıyan geçerli gövde 200; herkese açık uç parça haritası için isFilterable:false")]
    public async Task FiltrelenebilirlikYazilmaz()
    {
        try
        {
            JsonObject govde = Govde("optional", "visible", 1);
            govde["isFilterable"] = true;
            await OkAsync(await PutAsync(Yonetici, Harita, govde));
            Assert.False((await HerkeseAcikAsync(Harita)).GetProperty("isFilterable").GetBoolean());
        }
        finally
        {
            await ResetSettingsAsync();
        }
    }

    // ---------------------------------------------------------------- yazma ucu: hata yolu ve sıra

    [Theory(DisplayName = "0030/AC-12, AC-13: body_type ve defterde olmayan warranty_status 404 field_setting.not_found; body_type satırı değişmez")]
    [InlineData("body_type")]
    [InlineData("warranty_status")]
    public async Task Bulunamaz_DefterDisi(string anahtar)
    {
        string once = await SatirAsync("body_type");

        HttpResponseMessage yanit = await PutAsync(Yonetici, anahtar, Govde("optional", "visible", 1));

        Assert.Equal(HttpStatusCode.NotFound, yanit.StatusCode);
        Assert.Equal("field_setting.not_found", await KodAsync(yanit));
        Assert.Equal(once, await SatirAsync("body_type"));
    }

    [Theory(DisplayName = "0030/AC-14, AC-15: denetim karakterli rota anahtarı (%0A, %1F, %E2%80%8B) iki ortamda 404, 500 değil; vehicle_field_settings için EF komutu yok")]
    [MemberData(nameof(Ortamlar))]
    public async Task Bulunamaz_DenetimKarakterli(string ortamAdi)
    {
        HttpClient yonetici = ortam.Yonetici(ortamAdi);
        BaglamaOrtami.Gunluk gunluk = ortam.Gunlugu(ortamAdi);

        foreach (string anahtar in new[] { "a%0Ab", "a%1Fb", "a%E2%80%8Bb", "warranty_status" })
        {
            (HttpRequestMessage istek, string iz) = BaglamaOrtami.Izli(HttpMethod.Put, $"{Ayarlar}/{anahtar}", Json(Govde("optional", "visible", 1)));
            HttpResponseMessage yanit = await yonetici.SendAsync(istek);

            Assert.True(yanit.StatusCode == HttpStatusCode.NotFound, $"{anahtar}: {(int)yanit.StatusCode} {await yanit.Content.ReadAsStringAsync()}");
            Assert.Equal("field_setting.not_found", await KodAsync(yanit));
            // Yalnız BU isteğin kayıtları (`0029` #153): arka plan servisinin aynı anda yaptığı sorgu sayılmaz.
            Assert.DoesNotContain(gunluk.Kuyruk, kayit => BaglamaOrtami.IstegeAit(kayit, iz) && AyarKomutu(kayit));
        }

        // Olumlu denetim: aynı süzgeç, defterdeki anahtarın ayar sorgusunu YAKALIYOR (ölçü boş geçmiyor).
        (HttpRequestMessage olumlu, string olumluIz) = BaglamaOrtami.Izli(HttpMethod.Put, $"{Ayarlar}/{Harita}", Json(Govde("optional", "visible", 1)));
        await OkAsync(await yonetici.SendAsync(olumlu));
        Assert.Contains(gunluk.Kuyruk, kayit => BaglamaOrtami.IstegeAit(kayit, olumluIz) && AyarKomutu(kayit));
    }

    [Fact(DisplayName = "0030/AC-16: formState \"Closed\", \"kapali\", null ve yokluk ayrı ayrı 422 field_setting.invalid_form_state, field formState")]
    public async Task Gecersiz_FormDurumu()
    {
        foreach (JsonObject govde in new[]
        {
            Govde("Closed", "visible", 1),
            Govde("kapali", "visible", 1),
            new JsonObject { ["formState"] = null, ["publicVisibility"] = "visible", ["version"] = 1 },
            new JsonObject { ["publicVisibility"] = "visible", ["version"] = 1 },
        })
        {
            await HataAsync(await PutAsync(Yonetici, Harita, govde), "field_setting.invalid_form_state", "formState");
        }
    }

    [Fact(DisplayName = "0030/AC-17: publicVisibility \"Visible\", \"shown\", null ve yokluk ayrı ayrı 422 field_setting.invalid_visibility, field publicVisibility")]
    public async Task Gecersiz_Gorunurluk()
    {
        foreach (JsonObject govde in new[]
        {
            Govde("optional", "Visible", 1),
            Govde("optional", "shown", 1),
            new JsonObject { ["formState"] = "optional", ["publicVisibility"] = null, ["version"] = 1 },
            new JsonObject { ["formState"] = "optional", ["version"] = 1 },
        })
        {
            await HataAsync(await PutAsync(Yonetici, Harita, govde), "field_setting.invalid_visibility", "publicVisibility");
        }
    }

    [Theory(DisplayName = "0030/AC-18: formState:42 iki ortamda 422 request.invalid_body (0029 D8)")]
    [MemberData(nameof(Ortamlar))]
    public async Task Baglanamaz_Sayi(string ortamAdi)
    {
        HttpResponseMessage yanit = await PutAsync(ortam.Yonetici(ortamAdi), Harita, new JsonObject { ["formState"] = 42, ["publicVisibility"] = "visible", ["version"] = 1 });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, yanit.StatusCode);
        Assert.Equal("request.invalid_body", await KodAsync(yanit));
    }

    [Theory(DisplayName = "0030/AC-19, AC-20: tramer optional + visible ve closed + visible 422 field_setting.public_unsupported, field publicVisibility; satır değişmez")]
    [InlineData("optional")]
    [InlineData("closed")]
    public async Task Reddedilir_KanalsizGorunur(string formDurumu)
    {
        string once = await SatirAsync(Tramer);

        await HataAsync(await PutAsync(Yonetici, Tramer, Govde(formDurumu, "visible", 1)), "field_setting.public_unsupported", "publicVisibility");

        Assert.Equal(once, await SatirAsync(Tramer));
    }

    [Fact(DisplayName = "0030/AC-21, AC-22, AC-23: geçersiz formState önce gelir — geçersiz görünürlükle, kanalsız görünürle ve bayat sürümle birlikte de invalid_form_state (422, 409 değil)")]
    public async Task Sira_FormDurumuOnce()
    {
        await HataAsync(await PutAsync(Yonetici, Harita, Govde("bogus", "shown", 1)), "field_setting.invalid_form_state", "formState");
        await HataAsync(await PutAsync(Yonetici, Tramer, Govde("bogus", "visible", 1)), "field_setting.invalid_form_state", "formState");
        await HataAsync(await PutAsync(Yonetici, Harita, Govde("bogus", "visible", 99)), "field_setting.invalid_form_state", "formState");
    }

    [Theory(DisplayName = "0030/AC-80: defterde olmayan anahtar ve bozuk gövde birlikte 422 request.invalid_body, 404 değil")]
    [InlineData("{")]
    [InlineData("{\"formState\":42,\"publicVisibility\":\"visible\",\"version\":1}")]
    public async Task Sira_BaglamaOnce(string govde)
    {
        HttpResponseMessage yanit = await Yonetici.PutAsync(
            new Uri($"{Ayarlar}/warranty_status", UriKind.Relative),
            new StringContent(govde, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, yanit.StatusCode);
        Assert.Equal("request.invalid_body", await KodAsync(yanit));
    }

    // ---------------------------------------------------------------- eşzamanlılık

    [Fact(DisplayName = "0030/AC-25, AC-82: version:1 ile başarılı kayıttan sonra version:1 ile farklı ve AYNI değerler 409 concurrency.lost; ilk kayıt korunur")]
    public async Task Bayat_Surum()
    {
        try
        {
            await OkAsync(await PutAsync(Yonetici, Harita, Govde("closed", "visible", 1)));

            foreach (JsonObject govde in new[] { Govde("required", "hidden", 1), Govde("closed", "visible", 1) })
            {
                HttpResponseMessage yanit = await PutAsync(Yonetici, Harita, govde);
                Assert.Equal(HttpStatusCode.Conflict, yanit.StatusCode);
                Assert.Equal("concurrency.lost", await KodAsync(yanit));
            }

            JsonElement satir = await PanelSatiriAsync(Harita);
            Assert.Equal(("closed", "visible", 2), (satir.GetProperty("formState").GetString(), satir.GetProperty("publicVisibility").GetString(), satir.GetProperty("version").GetInt32()));
        }
        finally
        {
            await ResetSettingsAsync();
        }
    }

    [Fact(DisplayName = "0030/AC-26: version anahtarı olmayan gövde 409 concurrency.lost")]
    public async Task SurumYok()
    {
        HttpResponseMessage yanit = await PutAsync(Yonetici, Harita, new JsonObject { ["formState"] = "optional", ["publicVisibility"] = "visible" });

        Assert.Equal(HttpStatusCode.Conflict, yanit.StatusCode);
        Assert.Equal("concurrency.lost", await KodAsync(yanit));
    }

    [Fact(DisplayName = "0030/AC-27: aynı alana version:1 ile bariyerle aynı anda iki farklı kayıt — tam biri 200, öbürü 409; son sürüm 2")]
    public async Task Esanli_IkiKayit()
    {
        try
        {
            using Barrier bariyer = new(2);
            Task<HttpResponseMessage>[] istekler =
            [
                Task.Run(async () => { bariyer.SignalAndWait(); return await PutAsync(Yonetici, Harita, Govde("closed", "visible", 1)); }),
                Task.Run(async () => { bariyer.SignalAndWait(); return await PutAsync(Yonetici, Harita, Govde("required", "hidden", 1)); }),
            ];

            HttpStatusCode[] kodlar = [.. (await Task.WhenAll(istekler)).Select(yanit => yanit.StatusCode).OrderBy(kod => (int)kod)];

            Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], kodlar);
            Assert.Equal(2, (await PanelSatiriAsync(Harita)).GetProperty("version").GetInt32());
        }
        finally
        {
            await ResetSettingsAsync();
        }
    }

    [Fact(DisplayName = "0030/AC-28: tramerin sürümü parça haritasının kaydından etkilenmez")]
    public async Task SatirBasinaSurum()
    {
        try
        {
            await OkAsync(await PutAsync(Yonetici, Harita, Govde("closed", "visible", 1)));
            JsonElement tramer = await OkAsync(await PutAsync(Yonetici, Tramer, Govde("required", "hidden", 1)));
            Assert.Equal(2, tramer.GetProperty("version").GetInt32());
        }
        finally
        {
            await ResetSettingsAsync();
        }
    }

    // ---------------------------------------------------------------- vitrine yansıma (D8)

    [Fact(DisplayName = "0030/AC-29, AC-30, AC-38: yeniden yansıtmadan — Gizli yapılınca detayda paintChangeMap yok, Görünür yapılınca aynı 13 çift C10 sırasıyla; JSON-LD iki hâlde aynı ve paint taşımaz")]
    public async Task Yansir_GizleGoster()
    {
        string slug = await YayindaHaritaliAsync();
        try
        {
            JsonElement gorunur = await DetayAsync(slug);
            string ldGorunur = JsonLd(await BelgeAsync($"/tr/cars/{slug}"));

            await OkAsync(await PutAsync(Yonetici, Harita, Govde("optional", "hidden", 1)));
            Assert.False((await DetayAsync(slug)).TryGetProperty("paintChangeMap", out _));
            string ldGizli = JsonLd(await BelgeAsync($"/tr/cars/{slug}"));

            await OkAsync(await PutAsync(Yonetici, Harita, Govde("optional", "visible", 2)));
            JsonElement geri = await DetayAsync(slug);
            Assert.Equal(Ciftler(gorunur), Ciftler(geri));
            Assert.Equal(Parcalar, Ciftler(geri).Select(cift => cift.Part));

            Assert.Equal(ldGorunur, ldGizli);
            Assert.DoesNotContain("paint", ldGorunur, StringComparison.Ordinal);
        }
        finally
        {
            await ResetSettingsAsync();
        }
    }

    /// <summary>`main`'de kırmızı (harita `null` yansıtılıyordu), head'de yeşil (DoD satırı).</summary>
    [Fact(DisplayName = "0030/AC-31: harita Gizli iken yayına alınan ilan, harita Görünür yapılınca ilk detay okumasında haritayı taşır")]
    public async Task Yansir_GizliyenYayinlanan()
    {
        try
        {
            await OkAsync(await PutAsync(Yonetici, Harita, Govde("optional", "hidden", 1)));
            string slug = await YayindaHaritaliAsync();
            Assert.False((await DetayAsync(slug)).TryGetProperty("paintChangeMap", out _));

            await OkAsync(await PutAsync(Yonetici, Harita, Govde("optional", "visible", 2)));

            Assert.Equal(13, Ciftler(await DetayAsync(slug)).Count);
        }
        finally
        {
            await ResetSettingsAsync();
        }
    }

    [Fact(DisplayName = "0030/AC-36, AC-37, AC-47: parça haritası Kapalı, Gizli ve Görünür iken body_type isFilterable:true, ?bodyType=sedan sonucu ve sitemap adres kümesi aynı; liste yanıtında Cache-Control yok")]
    public async Task Degismez_EksenVeSitemap()
    {
        try
        {
            List<(bool, string, string)> haller = [];
            int surum = 1;
            foreach ((string form, string gorunurluk) in new[] { ("optional", "visible"), ("closed", "visible"), ("optional", "hidden") })
            {
                if (form != "optional" || gorunurluk != "visible")
                {
                    await OkAsync(await PutAsync(Yonetici, Harita, Govde(form, gorunurluk, surum++)));
                }

                HttpResponseMessage liste = await Ziyaretci.GetAsync(new Uri("/api/catalog/showcase-listings?locale=tr&bodyType=sedan&pageSize=100", UriKind.Relative));
                Assert.Null(liste.Headers.CacheControl);
                haller.Add((
                    (await HerkeseAcikAsync("body_type")).GetProperty("isFilterable").GetBoolean(),
                    await liste.Content.ReadAsStringAsync(),
                    await SitemapAsync()));
            }

            Assert.All(haller, hal => Assert.True(hal.Item1));
            Assert.Single(haller.Select(hal => hal.Item2).Distinct());
            Assert.Single(haller.Select(hal => hal.Item3).Distinct());
        }
        finally
        {
            await ResetSettingsAsync();
        }
    }

    [Fact(DisplayName = "0030/AC-39: tramer değeri olan ilan yansıtıldıktan sonra okuma modelinde ve detayda damage_record_amount yok")]
    public async Task TramerInmez()
    {
        Guid arac = await AracAsync(tramer: true, yayinla: true);
        string slug = (await SlugAsync(arac))!;

        Assert.DoesNotContain(Tramer, await DetayMetniAsync(slug), StringComparison.Ordinal);
        Assert.Equal(0L, await SayAsync($"SELECT count(*) FROM vehicle_catalog.showcase_listing_optional_values v JOIN vehicle_catalog.showcase_listings l ON l.listing_id = v.listing_id WHERE l.slug = '{slug}' AND v.field_key = '{Tramer}'"));
    }

    // ---------------------------------------------------------------- panel formu ve yayın kapısı

    [Fact(DisplayName = "0030/AC-41, AC-42: uçtan Kapalı yapılınca vehicle-fields haritayı listelemez ve panel detayı haritayı taşımaz; yeniden Opsiyonel yapılınca aynı 13 çift (kapatmak silmez)")]
    public async Task PanelFormu_KapatAc()
    {
        Guid arac = await AracAsync(harita: true);
        try
        {
            string once = HaritaMetni(await PanelDetayAsync(arac));
            Assert.Contains("right_rear_door", once, StringComparison.Ordinal);

            await OkAsync(await PutAsync(Yonetici, Harita, Govde("closed", "visible", 1)));
            Assert.DoesNotContain(Harita, await Yonetici.GetStringAsync(new Uri($"{AdminSurface.RoutePrefix}/vehicle-fields", UriKind.Relative)), StringComparison.Ordinal);
            Assert.Equal(string.Empty, HaritaMetni(await PanelDetayAsync(arac)));

            await OkAsync(await PutAsync(Yonetici, Harita, Govde("optional", "visible", 2)));
            Assert.Equal(once, HaritaMetni(await PanelDetayAsync(arac)));
        }
        finally
        {
            await ResetSettingsAsync();
        }
    }

    /// <summary>
    /// AC-43–45, AC-71–73'ün senaryosu. "+ 2" mutlak bir farktır: veritabanında başka haritasız araç
    /// olmamalı. Bu yüzden senaryo kendi veritabanında koşar (<see cref="EksikBilgiZinciriTests"/>).
    /// </summary>
    internal async Task EksikBilgiSenaryosuAsync()
    {
        Guid yayindaki = await AracAsync(yayinla: true);
        Guid taslak = await AracAsync(medya: true);
        string slug = (await SlugAsync(yayindaki))!;
        int sayiOnce = await EksikSayisiAsync();
        (string detay, string liste, string belge) vitrinOnce = await VitrinAsync(slug);

        try
        {
            await OkAsync(await PutAsync(Yonetici, Harita, Govde("required", "visible", 1)));

            Assert.Equal(HttpStatusCode.OK, (await Ziyaretci.GetAsync(new Uri($"/api/catalog/showcase-listings/{slug}?locale=tr", UriKind.Relative))).StatusCode);
            Assert.True(await EksikMiAsync(yayindaki));
            Assert.True(await EksikMiAsync(taslak));
            Assert.Equal(sayiOnce + 2, await EksikSayisiAsync());
            Assert.Equal(sayiOnce + 2, await EksikSayisiAsync("&pageSize=1&page=1"));

            (string detay, string liste, string belge) vitrinZorunlu = await VitrinAsync(slug);
            Assert.Equal(vitrinOnce, vitrinZorunlu);
            foreach (string metin in new[] { vitrinZorunlu.detay, vitrinZorunlu.liste, vitrinZorunlu.belge })
            {
                Assert.DoesNotContain("missing", metin, StringComparison.Ordinal);
                Assert.DoesNotContain("required", metin, StringComparison.Ordinal);
                Assert.DoesNotContain("eksik", metin, StringComparison.Ordinal);
            }

            HttpResponseMessage yayin = await EylemAsync(taslak, "publish");
            Assert.Equal(HttpStatusCode.UnprocessableEntity, yayin.StatusCode);
            string yayinMetni = await yayin.Content.ReadAsStringAsync();
            Assert.Contains("vehicle.cannot_publish.required_field", yayinMetni, StringComparison.Ordinal);
            Assert.Contains(Harita, yayinMetni, StringComparison.Ordinal);

            await OkAsync(await PutAsync(Yonetici, Harita, Govde("optional", "visible", 2)));
            Assert.False(await EksikMiAsync(yayindaki));
            Assert.False(await EksikMiAsync(taslak));
            Assert.Equal(sayiOnce, await EksikSayisiAsync());
        }
        finally
        {
            await ResetSettingsAsync();
        }
    }

    // ---------------------------------------------------------------- ek şart (a): gizlilik, işaret değeriyle

    [Fact(DisplayName = "0030/AC-68: harita Opsiyonel+Gizli ve Kapalı+Görünür iken işaretler (right_rear_door, paintChangeMap, 987654) hiçbir public yüzeyde yok; pozitif kontrol Opsiyonel+Görünür'de detayda var; tramer işareti üç hâlde yok")]
    public async Task Gizlilik_IsaretDegeriyle()
    {
        // B10 — değerler YAZMA MODELİNE araç düzenleme komutuyla, ilan projektörden geçerek.
        Guid arac = await AracAsync(harita: true, tramer: true, yayinla: true);
        string slug = (await SlugAsync(arac))!;
        try
        {
            string gorunur = await DetayMetniAsync(slug);
            Assert.Contains("right_rear_door", gorunur, StringComparison.Ordinal);
            Assert.Contains("paintChangeMap", gorunur, StringComparison.Ordinal);
            Assert.All(await YuzeylerAsync(slug), yuzey => Assert.DoesNotContain(TramerIsareti, yuzey.Govde, StringComparison.Ordinal));

            int surum = 1;
            foreach ((string form, string gorunurluk) in new[] { ("optional", "hidden"), ("closed", "visible") })
            {
                await OkAsync(await PutAsync(Yonetici, Harita, Govde(form, gorunurluk, surum++)));

                foreach ((string ad, string govde) in await YuzeylerAsync(slug))
                {
                    foreach (string isaret in new[] { "right_rear_door", "paintChangeMap", TramerIsareti })
                    {
                        Assert.False(govde.Contains(isaret, StringComparison.Ordinal), $"{form}+{gorunurluk}: {ad} '{isaret}' taşıyor");
                    }
                }
            }
        }
        finally
        {
            await ResetSettingsAsync();
        }
    }

    // ---------------------------------------------------------------- AC-62'nin sunucu yarısı

    /// <summary>
    /// AC-62'nin e2e'si panel belgesinin dil etiketini `ar`/`rtl`'ye çevirir (AP-08, Proje Yöneticisi
    /// kararı). Etiketi gerçekte Host basar; burada Arapça tercihli GERÇEK bir Yöneticiyle ölçülür.
    /// `0006/AC-54` yalnız Türkçe (`ltr`) hâli ölçüyordu.
    /// </summary>
    [Fact(DisplayName = "0030/AC-62 (sunucu yarısı): Arapça tercihli Yönetici /admin/field-settings belgesini <html lang=\"ar\" dir=\"rtl\"> ile alır; Türkçe tercihli Yönetici lang=\"tr\" dir=\"ltr\"")]
    public async Task Basar_PanelBelgesi_PersonelinDiliyle()
    {
        HttpClient arapca = await ortam.YoneticiAsync($"ar-yonetici-{Kisa()}@ornek.com", "ar");

        HttpResponseMessage yanit = await arapca.GetAsync(new Uri("/admin/field-settings", UriKind.Relative));
        Assert.Equal(HttpStatusCode.OK, yanit.StatusCode);
        string belge = await yanit.Content.ReadAsStringAsync();
        Assert.Matches("<html[^>]*lang=\"ar\"[^>]*dir=\"rtl\"", belge);

        string turkce = await (await Yonetici.GetAsync(new Uri("/admin/field-settings", UriKind.Relative))).Content.ReadAsStringAsync();
        Assert.Matches("<html[^>]*lang=\"tr\"[^>]*dir=\"ltr\"", turkce);
    }

    // ---------------------------------------------------------------- CLARIFY B1: %00 Kestrel'de

    [Fact(DisplayName = "0030/AC-78: Kestrel'li Host'ta Yönetici oturumuyla PUT …/field-settings/a%00b 400; günlükte işleyici kaydı ve 500 yok; ayar satırları değişmez")]
    public async Task Nul_Kestrelde400()
    {
        (HttpClient kestrel, BaglamaOrtami.Gunluk gunluk) = await ortam.KestrelYoneticiAsync();
        string once = await TumSatirlarAsync();

        // Olumlu denetim: oturum Kestrel'de GEÇERLİ (400 yetkiden doğmuyor).
        Assert.Equal(HttpStatusCode.OK, (await kestrel.GetAsync(new Uri(Ayarlar, UriKind.Relative))).StatusCode);

        // Ölçü isteğe bağlı (`0029` #153): Kestrel `%00`'ı uygulamadan ÖNCE reddeder, yani bu isteğin
        // TraceId'sini ve yolunu taşıyan HİÇBİR uygulama kaydı (istek kapsamı, uç seçimi, işleyici, 500) olmamalı.
        // Zaman penceresi yok: aynı anda koşan arka plan servisinin kaydı bu kimliği taşımaz.
        (HttpRequestMessage istek, string iz) = BaglamaOrtami.Izli(HttpMethod.Put, $"{Ayarlar}/a%00b", Json(Govde("closed", "visible", 1)));
        HttpResponseMessage yanit = await kestrel.SendAsync(istek);

        Assert.Equal(HttpStatusCode.BadRequest, yanit.StatusCode);
        Assert.DoesNotContain(gunluk.Kuyruk, kayit => BaglamaOrtami.IstegeAit(kayit, iz));
        // Kestrel'de istek kapsamı yolu kodlanmış hâliyle yazar (`a%01b`; olumlu denetimde ölçüldü).
        Assert.DoesNotContain(gunluk.Kuyruk, kayit => kayit.Contains($"RequestPath:{Ayarlar}/a%00b", StringComparison.Ordinal));
        Assert.Equal(once, await TumSatirlarAsync());

        // Olumlu denetim: uygulamaya ULAŞAN bir istek (`%01`, 404) aynı süzgeçte kayıt bırakır — işleyici kaydı ve
        // istek kapsamı görünür; yani yukarıdaki yokluk ölçüsü boş geçmiyor.
        (HttpRequestMessage olumlu, string olumluIz) = BaglamaOrtami.Izli(HttpMethod.Put, $"{Ayarlar}/a%01b", Json(Govde("closed", "visible", 1)));
        Assert.Equal(HttpStatusCode.NotFound, (await kestrel.SendAsync(olumlu)).StatusCode);
        Assert.Contains(gunluk.Kuyruk, kayit => BaglamaOrtami.IstegeAit(kayit, olumluIz) && kayit.Contains(UcSablonu, StringComparison.Ordinal));
        Assert.Contains(gunluk.Kuyruk, kayit => kayit.Contains($"RequestPath:{Ayarlar}/a%01b", StringComparison.Ordinal));
    }

    // ================================================================= yardımcılar

    private static string Kisa() => Guid.NewGuid().ToString("N")[..8];

    private static StringContent Json(JsonNode govde) => new(govde.ToJsonString(), Encoding.UTF8, "application/json");

    private static JsonObject Govde(string formState, string publicVisibility, int version) => new()
    {
        ["formState"] = formState,
        ["publicVisibility"] = publicVisibility,
        ["version"] = version,
    };

    private static Task<HttpResponseMessage> PutAsync(HttpClient istemci, string anahtar, JsonObject govde) =>
        istemci.PutAsync(new Uri($"{Ayarlar}/{anahtar}", UriKind.Relative), Json(govde));

    private static async Task<JsonElement> OkAsync(HttpResponseMessage yanit)
    {
        string metin = await yanit.Content.ReadAsStringAsync();
        Assert.True(yanit.StatusCode == HttpStatusCode.OK, $"{(int)yanit.StatusCode}: {metin}");
        return JsonDocument.Parse(metin).RootElement.Clone();
    }

    private static async Task<string?> KodAsync(HttpResponseMessage yanit) =>
        JsonDocument.Parse(await yanit.Content.ReadAsStringAsync()).RootElement.GetProperty("errorCode").GetString();

    private static async Task HataAsync(HttpResponseMessage yanit, string kod, string alan)
    {
        string metin = await yanit.Content.ReadAsStringAsync();
        Assert.True(yanit.StatusCode == HttpStatusCode.UnprocessableEntity, $"{(int)yanit.StatusCode}: {metin}");
        JsonElement govde = JsonDocument.Parse(metin).RootElement;
        Assert.Equal((kod, alan), (govde.GetProperty("errorCode").GetString(), govde.GetProperty("field").GetString()));
    }

    /// <summary>Yazma ucunun yönlendirme kaydındaki görünen adı (uç seçimi ve işleyici kayıtları bunu taşır).</summary>
    private const string UcSablonu = "PUT /api/admin/catalog/field-settings/{fieldKey}";

    private static bool AyarKomutu(string kayit) =>
        kayit.Contains("Microsoft.EntityFrameworkCore.Database.Command", StringComparison.Ordinal)
        && kayit.Contains("vehicle_field_settings", StringComparison.Ordinal);

    private async Task<JsonElement> PanelSatiriAsync(string anahtar)
    {
        JsonElement kok = JsonDocument.Parse(await Yonetici.GetStringAsync(new Uri(Ayarlar, UriKind.Relative))).RootElement;
        return kok.GetProperty("fields").EnumerateArray().Single(alan => alan.GetProperty("fieldKey").GetString() == anahtar).Clone();
    }

    private async Task<int> SayiAsync(string anahtar) => (await PanelSatiriAsync(anahtar)).GetProperty("vehiclesWithValue").GetInt32();

    private async Task<JsonElement> HerkeseAcikAsync(string anahtar)
    {
        HttpResponseMessage yanit = await Ziyaretci.GetAsync(new Uri("/api/catalog/field-settings", UriKind.Relative));
        Assert.Equal("no-store", yanit.Headers.CacheControl?.ToString());
        JsonElement kok = JsonDocument.Parse(await yanit.Content.ReadAsStringAsync()).RootElement;
        return kok.GetProperty("fields").EnumerateArray().Single(alan => alan.GetProperty("fieldKey").GetString() == anahtar).Clone();
    }

    /// <summary>D15 — ayar tablosu tohum kümesine eşitlenir (`ShowcaseDatabase.ResetSettingsAsync`'in Host eşi).</summary>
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

    private async Task<string> SatirAsync(string anahtar)
    {
        await using NpgsqlConnection db = new(ortam.Baglanti);
        await db.OpenAsync();
        await using NpgsqlCommand komut = new("SELECT form_state || '/' || public_visibility || '/' || version FROM vehicle_catalog.vehicle_field_settings WHERE field_key = @k", db);
        komut.Parameters.AddWithValue("k", anahtar);
        return (string)(await komut.ExecuteScalarAsync())!;
    }

    private async Task<string> TumSatirlarAsync()
    {
        await using NpgsqlConnection db = new(ortam.Baglanti);
        await db.OpenAsync();
        await using NpgsqlCommand komut = new("SELECT string_agg(field_key || '/' || form_state || '/' || public_visibility || '/' || version, ',' ORDER BY field_key) FROM vehicle_catalog.vehicle_field_settings", db);
        return (string)(await komut.ExecuteScalarAsync())!;
    }

    private async Task<long> SayAsync(string sql)
    {
        await using NpgsqlConnection db = new(ortam.Baglanti);
        await db.OpenAsync();
        await using NpgsqlCommand komut = new(sql, db);
        return (long)(await komut.ExecuteScalarAsync())!;
    }

    private async Task<string?> SlugAsync(Guid arac)
    {
        await using NpgsqlConnection db = new(ortam.Baglanti);
        await db.OpenAsync();
        await using NpgsqlCommand komut = new("SELECT slug FROM vehicle_catalog.listings WHERE vehicle_id = @id", db);
        komut.Parameters.AddWithValue("id", arac);
        return await komut.ExecuteScalarAsync() as string;
    }

    /// <summary>Kendi şasesiyle bir araç; istenirse harita/tramer DÜZENLEME KOMUTUYLA yazılır, medya eklenir, yayına alınır.</summary>
    private async Task<Guid> AracAsync(bool harita = false, bool tramer = false, bool yayinla = false, bool medya = false)
    {
        string sase = Guid.NewGuid().ToString("N")[..17].ToUpperInvariant();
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
            ["vin"] = sase,
        };

        HttpResponseMessage acildi = await Yonetici.PostAsync(new Uri($"{AdminSurface.RoutePrefix}/vehicles", UriKind.Relative), Json(govde));
        Assert.True(acildi.StatusCode == HttpStatusCode.Created, await acildi.Content.ReadAsStringAsync());
        Guid id = JsonDocument.Parse(await acildi.Content.ReadAsStringAsync()).RootElement.GetProperty("vehicleId").GetGuid();

        if (harita || tramer)
        {
            JsonArray degerler = [];
            if (harita)
            {
                degerler.Add(new JsonObject
                {
                    ["fieldKey"] = Harita,
                    ["partMap"] = new JsonArray([.. Parcalar.Select(parca => (JsonNode)new JsonObject { ["part"] = parca, ["state"] = parca == "right_rear_door" ? "replaced" : "original" })]),
                });
            }

            if (tramer)
            {
                degerler.Add(new JsonObject { ["fieldKey"] = Tramer, ["value"] = TramerIsareti });
            }

            JsonObject duzenleme = govde.DeepClone().AsObject();
            duzenleme["listingTitle"] = new JsonObject();
            duzenleme["listingDescription"] = new JsonObject();
            duzenleme["optionalValues"] = degerler;
            HttpResponseMessage kayit = await Yonetici.PutAsync(new Uri($"{AdminSurface.RoutePrefix}/vehicles/{id}", UriKind.Relative), Json(duzenleme));
            Assert.True(kayit.StatusCode == HttpStatusCode.NoContent, await kayit.Content.ReadAsStringAsync());
        }

        if (medya || yayinla)
        {
            Guid varlik = await HazirMedyaAsync();
            Assert.Equal(HttpStatusCode.NoContent, (await Yonetici.PutAsJsonAsync($"{AdminSurface.RoutePrefix}/vehicles/{id}/media", new { mediaAssetIds = new[] { varlik } })).StatusCode);
        }

        if (yayinla)
        {
            HttpResponseMessage yayin = await EylemAsync(id, "publish");
            Assert.True(yayin.StatusCode == HttpStatusCode.NoContent, await yayin.Content.ReadAsStringAsync());
        }

        return id;
    }

    private async Task<string> YayindaHaritaliAsync() => (await SlugAsync(await AracAsync(harita: true, yayinla: true)))!;

    private Task<HttpResponseMessage> EylemAsync(Guid arac, string eylem) =>
        Yonetici.PostAsync(new Uri($"{AdminSurface.RoutePrefix}/vehicles/{arac}/{eylem}", UriKind.Relative), content: null);

    /// <summary>Medya varlığı doğrudan `media` şemasına (`YayinZinciriTests` deseni; işleme hattı bu testin konusu değil).</summary>
    private async Task<Guid> HazirMedyaAsync()
    {
        Guid varlik = Guid.CreateVersion7();
        await using NpgsqlConnection db = new(ortam.Baglanti);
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
        return varlik;
    }

    private async Task<string> DetayMetniAsync(string slug)
    {
        HttpResponseMessage yanit = await Ziyaretci.GetAsync(new Uri($"/api/catalog/showcase-listings/{slug}?locale=tr", UriKind.Relative));
        Assert.Equal(HttpStatusCode.OK, yanit.StatusCode);
        Assert.Equal("no-store", yanit.Headers.CacheControl?.ToString());
        Assert.Null(yanit.Headers.ETag);
        return await yanit.Content.ReadAsStringAsync();
    }

    private async Task<JsonElement> DetayAsync(string slug) => JsonDocument.Parse(await DetayMetniAsync(slug)).RootElement.Clone();

    private static List<(string? Part, string? State)> Ciftler(JsonElement detay) =>
        [.. detay.GetProperty("paintChangeMap").EnumerateArray().Select(cift => (cift.GetProperty("part").GetString(), cift.GetProperty("state").GetString()))];

    private async Task<string> BelgeAsync(string yol)
    {
        HttpResponseMessage yanit = await Ziyaretci.GetAsync(new Uri(yol, UriKind.Relative));
        Assert.True(yanit.StatusCode == HttpStatusCode.OK, $"{yol}: {(int)yanit.StatusCode}");
        return await yanit.Content.ReadAsStringAsync();
    }

    private static string JsonLd(string belge)
    {
        int bas = belge.IndexOf("application/ld+json", StringComparison.Ordinal);
        Assert.True(bas >= 0, "JSON-LD yok");
        int son = belge.IndexOf("</script>", bas, StringComparison.Ordinal);
        return belge[bas..son];
    }

    private async Task<string> SitemapAsync()
    {
        StringBuilder metin = new(await BelgeAsync("/sitemap.xml"));
        foreach (string dil in new[] { "tr", "en", "ar" })
        {
            metin.Append(await BelgeAsync($"/sitemap-{dil}.xml"));
        }

        return metin.ToString();
    }

    /// <summary>AC-68'in public yüzeyleri: JSON uçları, sunucu HTML belgeleri (başlık, OG, JSON-LD, gömülü her şey) ve sitemap.</summary>
    private async Task<List<(string Ad, string Govde)>> YuzeylerAsync(string slug)
    {
        List<(string, string)> yuzeyler =
        [
            ("detay JSON", await DetayMetniAsync(slug)),
            ("liste JSON", await Ziyaretci.GetStringAsync(new Uri("/api/catalog/showcase-listings?locale=tr&pageSize=100", UriKind.Relative))),
            ("öne çıkan JSON", await Ziyaretci.GetStringAsync(new Uri("/api/catalog/featured-listings?locale=tr", UriKind.Relative))),
            ("marka JSON", await Ziyaretci.GetStringAsync(new Uri("/api/catalog/showcase-brands?locale=tr", UriKind.Relative))),
            ("detay belgesi", await BelgeAsync($"/tr/cars/{slug}")),
            ("liste belgesi", await BelgeAsync("/tr/cars")),
            ("ana sayfa belgesi", await BelgeAsync("/tr/")),
            ("karşılaştırma belgesi", await BelgeAsync($"/tr/compare?listing={slug}")),
            ("favoriler belgesi", await BelgeAsync("/tr/favorites")),
            ("sitemap", await SitemapAsync()),
        ];
        return yuzeyler;
    }

    private async Task<(string Detay, string Liste, string Belge)> VitrinAsync(string slug) => (
        await DetayMetniAsync(slug),
        await Ziyaretci.GetStringAsync(new Uri("/api/catalog/showcase-listings?locale=tr&pageSize=100", UriKind.Relative)),
        await BelgeAsync($"/tr/cars/{slug}"));

    private async Task<JsonElement> PanelDetayAsync(Guid arac) =>
        JsonDocument.Parse(await Yonetici.GetStringAsync(new Uri($"{AdminSurface.RoutePrefix}/vehicles/{arac}", UriKind.Relative))).RootElement.Clone();

    private static string HaritaMetni(JsonElement detay) =>
        string.Join(
            ",",
            detay.GetProperty("optionalValues").EnumerateArray()
                .Where(deger => deger.GetProperty("fieldKey").GetString() == Harita)
                .Select(deger => deger.GetRawText()));

    private async Task<bool> EksikMiAsync(Guid arac)
    {
        for (int sayfa = 1; ; sayfa++)
        {
            JsonElement kok = JsonDocument.Parse(await Yonetici.GetStringAsync(new Uri($"{AdminSurface.RoutePrefix}/vehicles?page={sayfa}&pageSize=100", UriKind.Relative))).RootElement;
            JsonElement[] ogeler = [.. kok.GetProperty("items").EnumerateArray()];
            if (ogeler.FirstOrDefault(oge => oge.GetProperty("vehicleId").GetGuid() == arac) is { ValueKind: JsonValueKind.Object } bulunan)
            {
                return bulunan.GetProperty("hasMissingRequiredInfo").GetBoolean();
            }

            Assert.True(ogeler.Length > 0, $"{arac} listede yok");
        }
    }

    private async Task<int> EksikSayisiAsync(string ek = "") =>
        JsonDocument.Parse(await Yonetici.GetStringAsync(new Uri($"{AdminSurface.RoutePrefix}/vehicles/summary?archived=false{ek}", UriKind.Relative)))
            .RootElement.GetProperty("missingRequiredInfoCount").GetInt32();
}

/// <summary>
/// `0030` **D16** — eksik bilgi sayısının farkı (AC-71: "+ 2"). Senaryo <see cref="AlanAyariZinciriTests"/>'te;
/// bu sınıf ona KENDİ veritabanını verir. Ortak veritabanında başka testlerin haritasız araçları da
/// sayılır ve fark 2 olmaz.
/// </summary>
public sealed class EksikBilgiZinciriTests(BaglamaOrtami ortam) : IClassFixture<BaglamaOrtami>
{
    [Fact(DisplayName = "0030/AC-43, AC-44, AC-45, AC-71, AC-72, AC-73: harita Zorunlu — haritasız yayındaki ilan yayında (200) ve eksik bilgi işaretli; sayı +2 (sayfa boyutu 1 iken de); haritasız taslak yayına alınamaz; Opsiyonel'e dönünce işaret ve sayı geri; vitrin yanıtları bayt bayt aynı")]
    public Task Zorunlu_EksikBilgi() => new AlanAyariZinciriTests(ortam).EksikBilgiSenaryosuAsync();
}
