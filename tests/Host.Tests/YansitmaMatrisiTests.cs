using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using CarGallery.Modules.Identity.Contracts;
using Npgsql;

namespace CarGallery.Host.Tests;

/// <summary>
/// `0037` **D5** — istemci anahtarının yansıtma matrisi, GERÇEK istekle (Production Host'u, sınıfa özel veritabanı):
/// envanterin K1–K11 sitelerinin her biri (AC-5; K12 = liste biçimli satırların <c>fields</c> özeti), üç anahtar biçimi
/// (işaret, 300 <c>k</c>, <c>\u0001</c>; AC-6) ve dil kümesi olan sitelerde etkin olmayan <c>de</c>, var eşleri (AC-7),
/// günlük (AC-8), R3 tekilliği (AC-9) ve renk ↔ başlık sırası (AC-10, AC-11).
///
/// <para><b>Renk (K10):</b> tanınmayan dilin değeri metin kuralını bozar (<c>"B\u0000"</c>): `19ce47c`'de ham anahtar
/// yalnız o yoldan <c>locale</c>'e sızıyordu (§ Context ölçümü); temiz değerle renk satırı eski kodda da yeşildi (DEV eski kod
/// denetimi). D4'ten sonra dil önce denetlenir: <c>vehicle.locale_not_enabled</c>, <c>locale</c> yok.</para>
///
/// <para><b>Gövde önce:</b> `0035`/`0036`'dan sonra bellek içi doğrulama hedef okunmadan koşar; satırların çoğu rastgele
/// kimlik ve sürüm 1 ile gider ve <c>422</c> gövdeden gelir (404/409 değil). Medya gerçek bir hazır varlıkla gider.</para>
/// </summary>
public sealed partial class YansitmaMatrisiTests(BaglamaOrtami ortam) : IClassFixture<BaglamaOrtami>
{
    private const string Ref = $"{AdminSurface.RoutePrefix}/reference";
    private const string Subeler = BaglamaOrtami.Subeler;
    private const string Galeri = $"{AdminSurface.RoutePrefix}/gallery";
    private const string Icerik = $"{AdminSurface.RoutePrefix}/content";
    private const string Araclar = $"{AdminSurface.RoutePrefix}/vehicles";
    private const string Medya = $"{AdminSurface.RoutePrefix}/media/assets";
    private static readonly Guid SeedModel = Guid.Parse("0192c000-0000-7000-8000-00000000000a");
    private static readonly string Uzun = new('k', 300);

    private static readonly string[] Ust = ["type", "status", "errorCode", "fields"];

    private HttpClient Yonetici => ortam.Yonetici("Production");

    /// <summary>Bir site: hata kodu (liste biçiminde <c>errorCode:üye kodu</c>), biçim (tek <c>field</c> ya da <c>fields</c> listesi), temel ad, <c>locale</c> yokluğu ve isteği.</summary>
    private sealed record Site(string Kod, bool Liste, string TemelAd, bool LocaleYok, bool DilKumesi, Func<YansitmaMatrisiTests, string, Task<(HttpMethod Metot, string Adres, JsonObject Govde)>> Istek);

    private static readonly Dictionary<string, Site> Siteler = new(StringComparer.Ordinal)
    {
        ["K1 marka ekle"] = new("reference.locale_not_enabled", false, "displayNames", false, true, (_, k) => Hazir(HttpMethod.Post, $"{Ref}/brands", RefAd(k))),
        ["K1 marka düzenle"] = new("reference.locale_not_enabled", false, "displayNames", false, true, (_, k) => Hazir(HttpMethod.Put, $"{Ref}/brands/{Guid.CreateVersion7()}", Surumlu(RefAd(k)))),
        ["K1 model ekle"] = new("reference.locale_not_enabled", false, "displayNames", false, true, (_, k) => Hazir(HttpMethod.Post, $"{Ref}/brands/{Guid.CreateVersion7()}/models", RefAd(k))),
        ["K1 model düzenle"] = new("reference.locale_not_enabled", false, "displayNames", false, true, (_, k) => Hazir(HttpMethod.Put, $"{Ref}/models/{Guid.CreateVersion7()}", Surumlu(RefAd(k)))),
        ["K2 şube açma ad"] = new("dealership.validation_failed:dealership.locale_not_enabled", true, "name", false, true, (_, k) => Hazir(HttpMethod.Post, Subeler, Sube(ad: k))),
        ["K2 şube açma adres"] = new("dealership.validation_failed:dealership.locale_not_enabled", true, "address", false, true, (_, k) => Hazir(HttpMethod.Post, Subeler, Sube(adres: k))),
        ["K2 şube düzenleme ad"] = new("dealership.validation_failed:dealership.locale_not_enabled", true, "name", false, true, (_, k) => Hazir(HttpMethod.Put, $"{Subeler}/{Guid.CreateVersion7()}", Surumlu(Sube(ad: k)))),
        ["K2 şube düzenleme adres"] = new("dealership.validation_failed:dealership.locale_not_enabled", true, "address", false, true, (_, k) => Hazir(HttpMethod.Put, $"{Subeler}/{Guid.CreateVersion7()}", Surumlu(Sube(adres: k)))),
        ["K2 galeri görünen ad"] = new("dealership.validation_failed:dealership.locale_not_enabled", true, "displayName", false, true, (_, k) => Hazir(HttpMethod.Put, Galeri, Profil(ad: k))),
        ["K3 galeri sosyal"] = new("dealership.validation_failed:gallery.social_platform_unknown", true, "socialLinks", false, false, (_, k) => Hazir(HttpMethod.Put, Galeri, Profil(sosyal: k))),
        ["K4 şube çalışma saati"] = new("dealership.validation_failed:opening_hours.unknown_day", true, "openingHours", false, false, (_, k) => Hazir(HttpMethod.Post, Subeler, Sube(gun: k))),
        ["K5 sayfa yayınla"] = new("content.validation_failed:content.locale_not_enabled", true, "locale", false, true, (_, k) => Hazir(HttpMethod.Post, $"{Icerik}/pages/{Guid.CreateVersion7()}/publish", new JsonObject { ["version"] = 1, ["locale"] = k })),
        ["K5 sayfa geri çek"] = new("content.validation_failed:content.locale_not_enabled", true, "locale", false, true, (_, k) => Hazir(HttpMethod.Post, $"{Icerik}/pages/{Guid.CreateVersion7()}/unpublish", new JsonObject { ["version"] = 1, ["locale"] = k })),
        ["K5 SSS yayınla"] = new("content.validation_failed:content.locale_not_enabled", true, "locale", false, true, (_, k) => Hazir(HttpMethod.Post, $"{Icerik}/faq/{Guid.CreateVersion7()}/publish", new JsonObject { ["version"] = 1, ["locale"] = k })),
        ["K5 SSS geri çek"] = new("content.validation_failed:content.locale_not_enabled", true, "locale", false, true, (_, k) => Hazir(HttpMethod.Post, $"{Icerik}/faq/{Guid.CreateVersion7()}/unpublish", new JsonObject { ["version"] = 1, ["locale"] = k })),
        ["K6 sayfa kaydet"] = new("content.validation_failed:content.locale_not_enabled", true, "locales", false, true, (_, k) => Hazir(HttpMethod.Put, $"{Icerik}/pages/{Guid.CreateVersion7()}", Surumlu(Sayfa(k)))),
        ["K6 sayfa oluştur"] = new("content.validation_failed:content.locale_not_enabled", true, "locales", false, true, (_, k) => Hazir(HttpMethod.Post, $"{Icerik}/pages", Sayfa(k))),
        ["K7 SSS kaydet"] = new("content.validation_failed:content.locale_not_enabled", true, "locales", false, true, (_, k) => Hazir(HttpMethod.Put, $"{Icerik}/faq/{Guid.CreateVersion7()}", Surumlu(Sss(k)))),
        ["K7 SSS oluştur"] = new("content.validation_failed:content.locale_not_enabled", true, "locales", false, true, (_, k) => Hazir(HttpMethod.Post, $"{Icerik}/faq", Sss(k))),
        ["K8 ana sayfa"] = new("content.validation_failed:content.locale_not_enabled", true, "locales", false, true, (_, k) => Hazir(HttpMethod.Put, $"{Icerik}/home", Surumlu(new JsonObject { ["locales"] = new JsonArray(new JsonObject { ["locale"] = k, ["introTitle"] = "Başlık" }) }))),
        ["K9 araç opsiyonel"] = new("vehicle.field_not_declared", false, "optionalValues", false, false, (t, k) => Hazir(HttpMethod.Put, $"{Araclar}/{Guid.CreateVersion7()}", Ata(t.Duzenleme(), "optionalValues", new JsonArray(new JsonObject { ["fieldKey"] = k, ["value"] = "1" })))),
        ["K10 araç düzenleme rengi"] = new("vehicle.locale_not_enabled", false, "color", true, true, (t, k) => Hazir(HttpMethod.Put, $"{Araclar}/{Guid.CreateVersion7()}", Ata(t.Duzenleme(), "color", new JsonObject { ["tr"] = "Beyaz", [k] = "B\u0000" }))),
        ["K10 araç kayıt rengi"] = new("vehicle.locale_not_enabled", false, "color", true, true, (t, k) => Hazir(HttpMethod.Post, Araclar, Ata(t.Kayit(), "color", new JsonObject { ["tr"] = "Beyaz", [k] = "B\u0000" }))),
        ["K11 medya alt metni"] = new("media.locale_not_enabled", false, "", true, true, async (t, k) => (HttpMethod.Put, $"{Medya}/{await t.HazirVarlikAsync()}/alt-text", new JsonObject { ["altText"] = new JsonObject { [k] = "metin" } })),
    };

    /// <summary>AC-5/AC-6 satırları: her site × (işaret, 300 k, \u0001); dil kümesi olan sitelerde ek olarak <c>de</c>.</summary>
    public static TheoryData<string, string> Satirlar()
    {
        TheoryData<string, string> satirlar = [];
        foreach ((string ad, Site site) in Siteler)
        {
            satirlar.Add(ad, "isaret");
            satirlar.Add(ad, "uzun");
            satirlar.Add(ad, "denetim");
            if (site.DilKumesi)
            {
                satirlar.Add(ad, "de");
            }
        }

        return satirlar;
    }

    [Theory(DisplayName = "0037/AC-5, AC-6: tanınmayan istemci anahtarı → 422, kod aynı, alan anahtarı temel ad; anahtar gövdede yok; denetim karakteri yok; fields özeti üyelerle küme eşit")]
    [MemberData(nameof(Satirlar))]
    public async Task TaninmayanAnahtar_TemelAd(string siteAdi, string bicim)
    {
        Site site = Siteler[siteAdi];
        string anahtar = Anahtar(siteAdi, bicim);
        (HttpMethod metot, string adres, JsonObject govde) = await site.Istek(this, anahtar);
        Assert.Contains(bicim == "uzun" ? Uzun : bicim == "denetim" ? "\\u0001" : anahtar, govde.ToJsonString(), StringComparison.Ordinal);

        HttpResponseMessage yanit = await Yonetici.SendAsync(new HttpRequestMessage(metot, adres) { Content = Json(govde) });
        string metin = await yanit.Content.ReadAsStringAsync();

        Assert.True(yanit.StatusCode == HttpStatusCode.UnprocessableEntity, $"{siteAdi}/{bicim}: {(int)yanit.StatusCode} {metin}");
        JsonElement kok = JsonDocument.Parse(metin).RootElement;
        Assert.Equal(site.Kod.Split(':')[0], kok.GetProperty("errorCode").GetString());
        GovdeDogrula(siteAdi, site, kok, metin, bicim, anahtar);
    }

    [Fact(DisplayName = "0037/AC-8: AC-5 satırlarının her birinde isteğin TraceId'li günlük kayıtları ≥ 1 ve hiçbirinde işaret yok")]
    public async Task Gunluk_IsaretYok()
    {
        GizlilikYakalayicisi yakalayici = new();
        (HttpClient yonetici, _, _) = await ortam.GizlilikHostuAsync(yakalayici);

        foreach ((string ad, Site site) in Siteler)
        {
            string isaret = Anahtar(ad, "isaret");
            (HttpMethod metot, string adres, JsonObject govde) = await site.Istek(this, isaret);
            (HttpRequestMessage istek, string iz) = BaglamaOrtami.Izli(metot, adres, Json(govde));

            HttpResponseMessage yanit = await yonetici.SendAsync(istek);
            Assert.True(yanit.StatusCode == HttpStatusCode.UnprocessableEntity, $"{ad}: {(int)yanit.StatusCode} {await yanit.Content.ReadAsStringAsync()}");

            GizlilikYakalayicisi.Kayit[] kayitlar = [.. yakalayici.Kayitlar.Where(kayit => BaglamaOrtami.IstegeAit(kayit.Metin, iz))];
            Assert.True(kayitlar.Length >= 1, $"{ad}: isteğin günlük kaydı yok (ölçü boş koşar).");
            Assert.DoesNotContain(kayitlar, kayit => AracYazmaSirasiTests.IsaretVar(kayit.Metin, isaret));
        }
    }

    [Fact(DisplayName = "0037/AC-6 (B6) var eşi: denetim karakteri ölçüsü kaçışlı (\\u0001) ve ham (U+0085) sentetik metinde kırmızı verir")]
    public void DenetimOlcusu_VarEsi()
    {
        Assert.True(DenetimKarakteriVar("{\"x\":\"a\\u0001\"}"));
        Assert.True(DenetimKarakteriVar("{\"x\":\"a\u0085\"}"));
        Assert.True(DenetimKarakteriVar("{\"x\":\"a\\u009F\"}"));
        Assert.False(DenetimKarakteriVar("{\"x\":\"\\u0131\\u00E7 temiz\"}"));
    }

    [Fact(DisplayName = "0037/AC-5 (S26) pozitif kontrol: işaret araması gövdenin tamamına bakar — fields elemanında, alan anahtarında ve field üyesinde bulur")]
    public void IsaretAramasi_PozitifKontrol()
    {
        Assert.True(IsaretGovdede("{\"errorCode\":\"x\",\"fields\":\"name.ISARET0037K2\"}", "ISARET0037K2"));
        Assert.True(IsaretGovdede("{\"errorCode\":\"x\",\"name.ISARET0037K2\":\"x\"}", "ISARET0037K2"));
        Assert.True(IsaretGovdede("{\"errorCode\":\"x\",\"field\":\"ISARET0037K2\"}", "ISARET0037K2"));
        Assert.False(IsaretGovdede("{\"errorCode\":\"x\",\"field\":\"color\"}", "ISARET0037K2"));
    }

    // ================================================================ AC-7 var eşleri

    [Fact(DisplayName = "0037/AC-7: tanınan anahtar bugünkü gibi döner (marka, şube, galeri sosyal, gün, sayfa, opsiyonel, renk, medya) ve özette de korunur")]
    public async Task TaninanAnahtar_Korunur()
    {
        JsonElement marka = await Hata422Async(HttpMethod.Post, $"{Ref}/brands", RefAd("en", new string('a', 300)));
        Assert.Equal(("reference.display_name_too_long", "displayNames.en"), (marka.GetProperty("errorCode").GetString(), marka.GetProperty("field").GetString()));

        JsonElement sube = await Hata422Async(HttpMethod.Post, Subeler, Sube(trAd: " "));
        Assert.True(sube.TryGetProperty("name.tr", out _), sube.GetRawText());
        Assert.Contains("name.tr", sube.GetProperty("fields").GetString()!.Split(','));

        JsonElement sosyal = await Hata422Async(HttpMethod.Put, Galeri, Profil(sosyalAdres: ("instagram", "javascript:alert(1)")));
        Assert.True(sosyal.TryGetProperty("socialLinks.instagram", out _), sosyal.GetRawText());

        JsonElement gun = await Hata422Async(HttpMethod.Post, Subeler, Sube(gecersizSaat: true));
        Assert.Contains(gun.EnumerateObject(), uye => uye.Name.StartsWith("openingHours.monday", StringComparison.Ordinal));

        JsonElement sayfa = await Hata422Async(HttpMethod.Post, $"{Icerik}/pages", Sayfa("tr", baslik: "Baş\u0000lık"));
        Assert.Equal("tr.title", sayfa.GetProperty("fields").GetString());

        JsonElement opsiyonel = await Hata422Async(HttpMethod.Put, $"{Araclar}/{Guid.CreateVersion7()}", Ata(Duzenleme(), "optionalValues", new JsonArray(new JsonObject { ["fieldKey"] = "damage_record_amount", ["value"] = "abc" })));
        Assert.Equal("damage_record_amount", opsiyonel.GetProperty("field").GetString());

        JsonElement renk = await Hata422Async(HttpMethod.Put, $"{Araclar}/{Guid.CreateVersion7()}", Ata(Duzenleme(), "color", new JsonObject { ["tr"] = "Bey\u0000az" }));
        Assert.Equal(("color", "tr"), (renk.GetProperty("field").GetString(), renk.GetProperty("locale").GetString()));

        JsonElement medya = await Hata422Async(HttpMethod.Put, $"{Medya}/{await HazirVarlikAsync()}/alt-text", new JsonObject { ["altText"] = new JsonObject { ["tr"] = new string('m', 201) } });
        Assert.Equal(("media.alt_text_too_long", "tr"), (medya.GetProperty("errorCode").GetString(), medya.GetProperty("locale").GetString()));
    }

    // ================================================================ AC-9 R3

    [Fact(DisplayName = "0037/AC-9 (R3): iki tanınmayan dil → fields=name (tek girdi); iki tanınmayan gün → tek openingHours unknown_day; iki tanınmayan platform → tek socialLinks")]
    public async Task IkiTaninmayan_TekGirdi()
    {
        JsonObject ikiDil = Sube();
        ikiDil["names"]!["ISARET0037R3A"] = "a";
        ikiDil["names"]!["ISARET0037R3B"] = "b";
        JsonElement ad = await Hata422Async(HttpMethod.Post, Subeler, ikiDil);
        Assert.Equal("name", ad.GetProperty("fields").GetString());

        JsonObject ikiGun = Sube(gun: "ISARET0037GUNA");
        ikiGun["openingHours"]!["ISARET0037GUNB"] = new JsonArray();
        JsonElement gun = await Hata422Async(HttpMethod.Post, Subeler, ikiGun);
        Assert.Equal("openingHours", gun.GetProperty("fields").GetString());
        Assert.Equal("opening_hours.unknown_day", gun.GetProperty("openingHours").GetString());

        JsonObject ikiPlatform = Profil(sosyal: "ISARET0037AGA");
        ikiPlatform["socialLinks"]!["ISARET0037AGB"] = "https://example.com/b";
        JsonElement sosyal = await Hata422Async(HttpMethod.Put, Galeri, ikiPlatform);
        Assert.Equal("socialLinks", sosyal.GetProperty("fields").GetString());
    }

    // ================================================================ AC-10 / AC-11 (D4)

    public static TheoryData<string, string, string, string?> RenkSatirlari => new()
    {
        { "işaret, NUL", "{\"ISARET0037RENK\":\"B\\u0000\"}", "vehicle.locale_not_enabled", null },
        { "en uzun, tr NUL", $"{{\"en\":\"{new string('k', 300)}\",\"tr\":\"B\\u0000\"}}", "vehicle.text_too_long", null },
        { "tr NUL, en uzun", $"{{\"tr\":\"B\\u0000\",\"en\":\"{new string('k', 300)}\"}}", "text.invalid_characters", "tr" },
        { "tr NUL, işaret", "{\"tr\":\"B\\u0000\",\"ISARET0037RENK\":\"x\"}", "vehicle.locale_not_enabled", null },
    };

    [Theory(DisplayName = "0037/AC-10: renk (düzenleme ve kayıt) — dil önce, sonra gövde sırasıyla kural → uzunluk; locale yalnız etkin dilde")]
    [MemberData(nameof(RenkSatirlari))]
    public async Task Renk_Sirasi(string durum, string renk, string kod, string? locale)
    {
        _ = durum;
        foreach ((HttpMethod metot, string adres, JsonObject govde) in new[]
        {
            (HttpMethod.Put, $"{Araclar}/{Guid.CreateVersion7()}", Duzenleme()),
            (HttpMethod.Post, Araclar, Kayit()),
        })
        {
            JsonElement hata = await Hata422Async(metot, adres, Ata(govde, "color", JsonNode.Parse(renk)));
            Assert.Equal((kod, "color"), (hata.GetProperty("errorCode").GetString(), hata.GetProperty("field").GetString()));
            Assert.Equal(locale, hata.TryGetProperty("locale", out JsonElement dil) ? dil.GetString() : null);
        }
    }

    [Fact(DisplayName = "0037/AC-10: renk {tr: \"   \"} → vehicle.core_field_missing field=color (düzenleme ve kayıt)")]
    public async Task Renk_DoluYok()
    {
        foreach ((HttpMethod metot, string adres, JsonObject govde) in new[] { (HttpMethod.Put, $"{Araclar}/{Guid.CreateVersion7()}", Duzenleme()), (HttpMethod.Post, Araclar, Kayit()) })
        {
            JsonElement hata = await Hata422Async(metot, adres, Ata(govde, "color", new JsonObject { ["tr"] = "   " }));
            Assert.Equal(("vehicle.core_field_missing", "color"), (hata.GetProperty("errorCode").GetString(), hata.GetProperty("field").GetString()));
        }
    }

    public static TheoryData<string, string, string, string?> BaslikSatirlari => new()
    {
        { "işaret, NUL", "{\"ISARET0037RENK\":\"B\\u0000\"}", "vehicle.locale_not_enabled", null },
        { "en uzun, tr NUL", $"{{\"en\":\"{new string('k', 300)}\",\"tr\":\"B\\u0000\"}}", "vehicle.text_too_long", "en" },
        { "tr NUL, en uzun", $"{{\"tr\":\"B\\u0000\",\"en\":\"{new string('k', 300)}\"}}", "text.invalid_characters", "tr" },
        { "tr NUL, işaret", "{\"tr\":\"B\\u0000\",\"ISARET0037RENK\":\"x\"}", "vehicle.locale_not_enabled", null },
    };

    [Theory(DisplayName = "0037/AC-11: ilan başlığı aynı dört gövdede bugünkü gibi; kodlar AC-10 ile satır satır aynı")]
    [MemberData(nameof(BaslikSatirlari))]
    public async Task Baslik_Sirasi(string durum, string baslik, string kod, string? locale)
    {
        JsonElement hata = await Hata422Async(HttpMethod.Put, $"{Araclar}/{Guid.CreateVersion7()}", Ata(Duzenleme(), "listingTitle", JsonNode.Parse(baslik)));
        Assert.Equal((kod, "listingTitle"), (hata.GetProperty("errorCode").GetString(), hata.GetProperty("field").GetString()));
        Assert.Equal(locale, hata.TryGetProperty("locale", out JsonElement dil) ? dil.GetString() : null);
        _ = durum;

        // "Kodlar satır satır aynı" GÖZLENİR: aynı gövde renkte de gönderilir (tablo sabitiyle karşılaştırma renk
        // yolunun sırasını görmüyordu; S20 bu yüzden AC-11'de yeşil kalıyordu).
        JsonElement renk = await Hata422Async(HttpMethod.Put, $"{Araclar}/{Guid.CreateVersion7()}", Ata(Duzenleme(), "color", JsonNode.Parse(baslik)));
        Assert.Equal((kod, "color"), (renk.GetProperty("errorCode").GetString(), renk.GetProperty("field").GetString()));
    }

    // ================================================================ ölçü

    private static void GovdeDogrula(string siteAdi, Site site, JsonElement kok, string metin, string bicim, string anahtar)
    {
        string satir = $"{siteAdi}/{bicim}: {metin}";

        if (bicim == "uzun")
        {
            Assert.False(metin.Contains(Uzun[..64], StringComparison.Ordinal), satir);
        }
        else if (bicim == "de")
        {
            Assert.DoesNotContain(kok.EnumerateObject(), uye => uye.Name.Contains(".de", StringComparison.Ordinal) || uye.Name == "de");
            Assert.DoesNotContain(kok.EnumerateObject(), uye => uye.Value.ValueKind == JsonValueKind.String && (uye.Value.GetString() == "de" || uye.Value.GetString()!.Split(',').Any(eleman => eleman == "de" || eleman.EndsWith(".de", StringComparison.Ordinal))));
        }
        else
        {
            Assert.False(IsaretGovdede(metin, anahtar.Replace("\u0001", string.Empty, StringComparison.Ordinal)), satir);
        }

        Assert.False(DenetimKarakteriVar(metin), satir);

        if (site.LocaleYok)
        {
            Assert.False(kok.TryGetProperty("locale", out _), satir);
        }

        if (site.Liste)
        {
            string[] ozet = kok.GetProperty("fields").GetString()!.Split(',');
            string[] uyeler = [.. kok.EnumerateObject().Select(uye => uye.Name).Where(ad => !Ust.Contains(ad, StringComparer.Ordinal))];
            Assert.Equal(ozet.Length, ozet.Distinct(StringComparer.Ordinal).Count());
            Assert.Equal(uyeler.Order(StringComparer.Ordinal), ozet.Order(StringComparer.Ordinal));
            Assert.Equal([site.TemelAd], ozet);
            Assert.All(ozet, eleman => Assert.False(IsaretGovdede(eleman, anahtar), satir));
            Assert.Equal(site.Kod.Split(':')[1], kok.GetProperty(site.TemelAd).GetString());
        }
        else if (site.TemelAd.Length > 0)
        {
            Assert.Equal(site.TemelAd, kok.GetProperty("field").GetString());
        }
    }

    /// <summary>
    /// İşaret yanıt metninin TAMAMINDA mı (`0035` <c>IsaretVar</c>: onaltılık koşular boşaltılır). AC-5'in ölçüsü bu tek
    /// yerden geçer; S26 (yalnız <c>field</c>'a bakan arama) pozitif kontrolde kırmızı verir.
    /// </summary>
    private static bool IsaretGovdede(string metin, string isaret) => AracYazmaSirasiTests.IsaretVar(metin, isaret);

    /// <summary>U+0000–U+001F ve U+007F–U+009F: ham ya da JSON kaçışı olarak (AC-6).</summary>
    private static bool DenetimKarakteriVar(string metin) =>
        metin.Any(karakter => karakter <= '\u001F' || karakter is >= '\u007F' and <= '\u009F') || KacisliDenetim().IsMatch(metin);

    [GeneratedRegex(@"\\u00(?:[01][0-9A-Fa-f]|7[Ff]|[89][0-9A-Fa-f])")]
    private static partial Regex KacisliDenetim();

    private static string Anahtar(string siteAdi, string bicim)
    {
        string isaret = "ISARET0037" + siteAdi.Split(' ')[0] + Math.Abs(StringComparer.Ordinal.GetHashCode(siteAdi) % 1000).ToString("D3", System.Globalization.CultureInfo.InvariantCulture);
        return bicim switch
        {
            "uzun" => Uzun,
            "denetim" => isaret + "\u0001",
            "de" => "de",
            _ => isaret,
        };
    }

    private async Task<JsonElement> Hata422Async(HttpMethod metot, string adres, JsonObject govde)
    {
        HttpResponseMessage yanit = await Yonetici.SendAsync(new HttpRequestMessage(metot, adres) { Content = Json(govde) });
        string metin = await yanit.Content.ReadAsStringAsync();
        Assert.True(yanit.StatusCode == HttpStatusCode.UnprocessableEntity, $"{metot} {adres}: {(int)yanit.StatusCode} {metin}");
        return JsonDocument.Parse(metin).RootElement;
    }

    // ================================================================ gövdeler

    private static Task<(HttpMethod, string, JsonObject)> Hazir(HttpMethod metot, string adres, JsonObject govde) => Task.FromResult((metot, adres, govde));

    private static JsonObject Surumlu(JsonObject govde)
    {
        govde["version"] = 1;
        return govde;
    }

    private static JsonObject Ata(JsonObject govde, string ad, JsonNode? deger)
    {
        govde[ad] = deger;
        return govde;
    }

    private static JsonObject RefAd(string dil, string deger = "x") =>
        new() { ["canonicalName"] = $"Marka {Guid.NewGuid().ToString("N")[..8]}", ["displayNames"] = new JsonObject { ["tr"] = "Marka", [dil] = deger } };

    private static JsonObject Sube(string? ad = null, string? adres = null, string? gun = null, string trAd = "Matris Şubesi", bool gecersizSaat = false)
    {
        JsonObject adlar = new() { ["tr"] = trAd };
        JsonObject adresler = new() { ["tr"] = "Bağdat Caddesi 1" };
        if (ad is not null)
        {
            adlar[ad] = "x";
        }

        if (adres is not null)
        {
            adresler[adres] = "x";
        }

        JsonObject govde = new()
        {
            ["names"] = adlar,
            ["addresses"] = adresler,
            ["phone"] = "+902165554433",
            ["timeZone"] = "Europe/Istanbul",
            ["slug"] = $"matris-{Guid.NewGuid().ToString("N")[..8]}",
        };

        if (gun is not null || gecersizSaat)
        {
            JsonObject saatler = [];
            foreach (string gunAdi in new[] { "monday", "tuesday", "wednesday", "thursday", "friday", "saturday", "sunday" })
            {
                saatler[gunAdi] = new JsonArray();
            }

            saatler["monday"] = new JsonArray(new JsonObject { ["start"] = gecersizSaat ? "25:00" : "09:00", ["end"] = "18:00" });
            if (gun is not null)
            {
                saatler[gun] = new JsonArray();
            }

            govde["openingHours"] = saatler;
        }

        return govde;
    }

    private static JsonObject Profil(string? ad = null, string? sosyal = null, (string Platform, string Adres)? sosyalAdres = null)
    {
        JsonObject adlar = new() { ["tr"] = "Matris Galerisi" };
        if (ad is not null)
        {
            adlar[ad] = "x";
        }

        JsonObject govde = new() { ["version"] = 1, ["commercialName"] = "Matris Galerisi", ["taxNumber"] = null, ["tradeRegistryNumber"] = null, ["displayNames"] = adlar };
        if (sosyal is not null)
        {
            govde["socialLinks"] = new JsonObject { [sosyal] = "https://example.com/a" };
        }

        if (sosyalAdres is { } hesap)
        {
            govde["socialLinks"] = new JsonObject { [hesap.Platform] = hesap.Adres };
        }

        return govde;
    }

    private static JsonObject Sayfa(string dil, string baslik = "Başlık") =>
        new() { ["locales"] = new JsonArray(new JsonObject { ["locale"] = dil, ["title"] = baslik, ["body"] = "Gövde", ["slug"] = $"matris-{Guid.NewGuid().ToString("N")[..8]}" }) };

    private static JsonObject Sss(string dil) =>
        new() { ["locales"] = new JsonArray(new JsonObject { ["locale"] = dil, ["question"] = "Soru?", ["answer"] = "Cevap." }) };

    private JsonObject Kayit() => new()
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

    private JsonObject Duzenleme()
    {
        JsonObject govde = Kayit();
        govde["listingTitle"] = new JsonObject { ["tr"] = "Temiz araç" };
        govde["listingDescription"] = new JsonObject { ["tr"] = "Bakımları yapıldı" };
        govde["optionalValues"] = new JsonArray();
        return govde;
    }

    /// <summary>Hazır (3) bir medya varlığı, SQL ile.</summary>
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

    private static StringContent Json(JsonNode govde) => new(govde.ToJsonString(), Encoding.UTF8, "application/json");
}
