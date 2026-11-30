using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using CarGallery.Modules.Identity.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace CarGallery.Host.Tests;

/// <summary>
/// `0032` — panelin talep okuma yüzeyi ve bülten özeti, GERÇEK zincirde: yetki (D2), liste (D4), detay (D5, D6),
/// bülten özeti (D8), `no-store` (D9), tanınmayan parametre (D23), Pano'nun dar okuması (D24).
///
/// <para><b>Yalıtım:</b> ortam bu sınıfa ÖZEL bir veritabanı kurar; sayılar yine farkla ölçülür (Tuzak 5). Anonim
/// ve tutarsız satırlar doğrudan veritabanına yazılır (D21): anonimleştirme komutu yok.</para>
/// </summary>
public sealed class TalepPaneliZinciriTests(BaglamaOrtami ortam) : IClassFixture<BaglamaOrtami>
{
    private const string Talepler = $"{AdminSurface.RoutePrefix}/leads";
    private const string Ozet = $"{AdminSurface.RoutePrefix}/newsletter/summary";

    private HttpClient Yonetici => ortam.Yonetici("Production");

    private HttpClient Ziyaretci => ortam.Ziyaretci("Production");

    // ---------------------------------------------------------------- yetki (D2)

    [Fact(DisplayName = "0032/AC-1, AC-2, AC-3, AC-4: dört uç oturumsuz 401; Yönetici ve Satış Danışmanı 200; İçerik Editörü 403")]
    public async Task Yetki_DortUc()
    {
        Guid talep = await TalepYazAsync();
        string[] uclar = [Talepler, $"{Talepler}/recent", $"{Talepler}/{talep}", Ozet];
        HttpClient danisman = await ortam.PersonelAsync(Kimlik("danisman"), "sales_advisor");
        HttpClient editor = await ortam.PersonelAsync(Kimlik("editor"), "content_editor");

        foreach (string uc in uclar)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await Ziyaretci.GetAsync(Adres(uc))).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await Yonetici.GetAsync(Adres(uc))).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await danisman.GetAsync(Adres(uc))).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await editor.GetAsync(Adres(uc))).StatusCode);
        }
    }

    [Fact(DisplayName = "0032/AC-5: kayıtlı \"admin.leads\" politikasının tek rol şartı tam olarak manager ve sales_advisor")]
    public async Task Politika_Kayitli()
    {
        IAuthorizationPolicyProvider saglayici = ortam.Hizmetler("Production").GetRequiredService<IAuthorizationPolicyProvider>();
        AuthorizationPolicy? politika = await saglayici.GetPolicyAsync(AdminSurface.LeadsPolicy);

        Assert.NotNull(politika);
        Assert.Equal("admin.leads", AdminSurface.LeadsPolicy);
        RolesAuthorizationRequirement rol = Assert.Single(politika.Requirements.OfType<RolesAuthorizationRequirement>());
        Assert.Equal(["manager", "sales_advisor"], rol.AllowedRoles.Order(StringComparer.Ordinal));
    }

    /// <summary>`0033` test tablosu — dört <c>GET</c>'e silme ucunun <c>POST</c>'u eklendi.</summary>
    [Fact(DisplayName = "0032/AC-6, 0033/AC-13: /api/admin/leads ve /api/admin/newsletter altındaki uçlar tam olarak dört GET ve 0033'ün silme POST'u")]
    public void UcListesi_DortGet()
    {
        EndpointDataSource kaynak = ortam.Hizmetler("Production").GetRequiredService<EndpointDataSource>();
        string[] uclar =
        [
            .. kaynak.Endpoints.OfType<RouteEndpoint>()
                .Where(uc => uc.RoutePattern.RawText is { } yol
                    && (yol.StartsWith("/api/admin/leads", StringComparison.Ordinal) || yol.StartsWith("/api/admin/newsletter", StringComparison.Ordinal)))
                .SelectMany(uc => (uc.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? ["*"]).Select(metot => $"{metot} {uc.RoutePattern.RawText}"))
                .Order(StringComparer.Ordinal),
        ];

        Assert.Equal(
            ["GET /api/admin/leads", "GET /api/admin/leads/recent", "GET /api/admin/leads/{id}", "GET /api/admin/newsletter/summary", "POST /api/admin/leads/{id}/anonymize"],
            uclar);
    }

    [Fact(DisplayName = "0032/AC-7: A şubesine bağlı danışman A ve B şubelerine bırakılmış iki talebi de listede görür")]
    public async Task Danisman_BirdenCokSube()
    {
        Guid a = await TalepYazAsync(sube: ortam.SubeId);
        Guid b = await TalepYazAsync(sube: Guid.CreateVersion7());
        HttpClient danisman = await ortam.PersonelAsync(Kimlik("subeli"), "sales_advisor");

        JsonElement liste = await OkAsync(await danisman.GetAsync(Adres($"{Talepler}?pageSize=100")));
        Guid[] kimlikler = [.. liste.GetProperty("items").EnumerateArray().Select(satir => satir.GetProperty("id").GetGuid())];
        Assert.Contains(a, kimlikler);
        Assert.Contains(b, kimlikler);
    }

    [Fact(DisplayName = "0032/AC-8: danışmanın rolü oturum açıkken İçerik Editörü'ne çevrilir; aynı oturumun sonraki liste isteği 403")]
    public async Task RolDuser_Ayni0turum403()
    {
        string kimlik = Kimlik("dusen");
        HttpClient danisman = await ortam.PersonelAsync(kimlik, "sales_advisor");
        Assert.Equal(HttpStatusCode.OK, (await danisman.GetAsync(Adres(Talepler))).StatusCode);

        Guid personel = await PersonelKimligiAsync(kimlik);
        HttpResponseMessage degisti = await Yonetici.PostAsJsonAsync($"{AdminSurface.RoutePrefix}/staff/{personel}/role", new { role = "content_editor" });
        Assert.True(degisti.IsSuccessStatusCode, await degisti.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.Forbidden, (await danisman.GetAsync(Adres(Talepler))).StatusCode);
    }

    // ---------------------------------------------------------------- liste (D4)

    [Fact(DisplayName = "0032/AC-9, AC-10, AC-15, AC-19, AC-20: capturedAt azalan, eşitlikte id azalan; PagedResult zarfı; satır anahtarları tam; type/status kod; no-store")]
    public async Task Liste_SiraZarfAlanlar()
    {
        DateTimeOffset an = new(2040, 1, 1, 0, 0, 0, TimeSpan.Zero);
        Guid eski = await TalepYazAsync(an: an.AddMinutes(-1));
        Guid ikinci = await TalepYazAsync(an: an);
        Guid birinci = await TalepYazAsync(an: an);
        (Guid buyuk, Guid kucuk) = birinci.CompareTo(ikinci) > 0 ? (birinci, ikinci) : (ikinci, birinci);

        HttpResponseMessage yanit = await Yonetici.GetAsync(Adres($"{Talepler}?pageSize=3"));
        Assert.Equal("no-store", yanit.Headers.CacheControl?.ToString());
        JsonElement kok = await OkAsync(yanit);

        Assert.Equal(["items", "page", "pageSize", "totalCount", "totalPages"], kok.EnumerateObject().Select(alan => alan.Name));
        JsonElement[] satirlar = [.. kok.GetProperty("items").EnumerateArray()];
        Assert.Equal([buyuk, kucuk, eski], satirlar.Select(satir => satir.GetProperty("id").GetGuid()));
        Assert.Equal(
            ["id", "type", "status", "capturedAt", "branchId", "vehicleModelName", "fullName", "isAnonymized"],
            satirlar[0].EnumerateObject().Select(alan => alan.Name));
        Assert.Equal(("information_request", "new"), (satirlar[0].GetProperty("type").GetString(), satirlar[0].GetProperty("status").GetString()));
    }

    [Fact(DisplayName = "0032/AC-11, AC-12, AC-13, AC-14: varsayılan 25; 1000 → 100'e kırpılır; page 0/-1/abc → 1, pageSize abc/0 → 25; son sayfanın ötesi 200, boş items, doğru totalCount")]
    public async Task Liste_Sayfalama()
    {
        for (int i = 0; i < 3; i++)
        {
            await TalepYazAsync();
        }

        Assert.Equal(25, (await OkAsync(await Yonetici.GetAsync(Adres(Talepler)))).GetProperty("pageSize").GetInt32());

        JsonElement buyuk = await OkAsync(await Yonetici.GetAsync(Adres($"{Talepler}?pageSize=1000")));
        Assert.Equal(100, buyuk.GetProperty("pageSize").GetInt32());
        Assert.True(buyuk.GetProperty("items").GetArrayLength() <= 100);

        foreach (string sayfa in new[] { "0", "-1", "abc" })
        {
            Assert.Equal(1, (await OkAsync(await Yonetici.GetAsync(Adres($"{Talepler}?page={sayfa}")))).GetProperty("page").GetInt32());
        }

        foreach (string boyut in new[] { "abc", "0" })
        {
            Assert.Equal(25, (await OkAsync(await Yonetici.GetAsync(Adres($"{Talepler}?pageSize={boyut}")))).GetProperty("pageSize").GetInt32());
        }

        int toplam = (await OkAsync(await Yonetici.GetAsync(Adres(Talepler)))).GetProperty("totalCount").GetInt32();
        JsonElement ote = await OkAsync(await Yonetici.GetAsync(Adres($"{Talepler}?page=100000&pageSize=1")));
        Assert.Equal(0, ote.GetProperty("items").GetArrayLength());
        Assert.True(ote.GetProperty("totalCount").GetInt32() >= toplam);
    }

    [Fact(DisplayName = "0032 QA 2 BULGU-3: page=2147483647 ve pageSize=100 talep listesinde ve (önceden var) araç listesinde 200 ve boş liste; toplam doğru")]
    public async Task Liste_IntTasmasi()
    {
        await TalepYazAsync();
        foreach (string adres in new[] { $"{Talepler}?page=2147483647&pageSize=100", $"{AdminSurface.RoutePrefix}/vehicles?page=2147483647&pageSize=100" })
        {
            JsonElement kok = await OkAsync(await Yonetici.GetAsync(Adres(adres)));
            Assert.Equal(0, kok.GetProperty("items").GetArrayLength());
            // Talep listesinde en az bir satır var (yukarıda yazıldı): sonun ötesi gerçekten ötede.
            Assert.True(!adres.StartsWith(Talepler, StringComparison.Ordinal) || kok.GetProperty("totalCount").GetInt32() >= 1, adres);
            Assert.Equal(2147483647, kok.GetProperty("page").GetInt32());
        }
    }

    [Fact(DisplayName = "0032/AC-101: AdminPaging:MaxPageSize=1000 ve PageSize=500 ile kurulan Host'ta varsayılan 25, pageSize=1000 → 100")]
    public async Task Liste_SinirYapilandirmadanBagimsiz()
    {
        (HttpClient yonetici, _) = await ortam.EkYoneticiAsync(builder =>
        {
            builder.UseSetting("AdminPaging:MaxPageSize", "1000");
            builder.UseSetting("AdminPaging:PageSize", "500");
        });

        Assert.Equal(25, (await OkAsync(await yonetici.GetAsync(Adres(Talepler)))).GetProperty("pageSize").GetInt32());
        Assert.Equal(100, (await OkAsync(await yonetici.GetAsync(Adres($"{Talepler}?pageSize=1000")))).GetProperty("pageSize").GetInt32());
    }

    [Fact(DisplayName = "0032/AC-16, AC-17: liste komutları (TraceId + leads şeması) en çok 2; phone/email/message değer olarak seçilmez, yalnız IS [NOT] NULL; idempotency_key hiç yok; süzgeç boş değil")]
    public async Task Liste_Komutlari()
    {
        await TalepYazAsync();
        string[] komutlar = await KomutlarAsync(Talepler, "leads");

        Assert.NotEmpty(komutlar);
        Assert.True(komutlar.Length <= 2, string.Join('\n', komutlar));
        Assert.All(komutlar, komut => Assert.Empty(KisiselDegerKolonlari(komut)));
        Assert.All(komutlar, komut => Assert.DoesNotContain("idempotency_key", komut, StringComparison.Ordinal));
    }

    [Fact(DisplayName = "0032/AC-16 (pozitif kontrol, AP-08): ölçü projeksiyonda değer olarak geçen kolonu yakalar, IS [NOT] NULL'ı (CASE WHEN içinde de) geçirir")]
    public void Liste_KomutOlcusu_PozitifKontrol()
    {
        Assert.Equal(["phone"], KisiselDegerKolonlari("SELECT l.id, l.phone FROM leads.leads AS l"));
        Assert.Empty(KisiselDegerKolonlari("SELECT CASE WHEN l.full_name IS NULL AND l.phone IS NULL AND l.email IS NOT NULL AND l.message IS NULL THEN TRUE ELSE FALSE END FROM leads.leads AS l"));
        Assert.Equal(["email"], KisiselDegerKolonlari("SELECT l.email AS \"Email\" FROM leads.leads AS l WHERE l.email IS NULL"));
    }

    [Fact(DisplayName = "0032/AC-18: kişisel alanları boşaltılmış talep listede kalır: fullName null, isAnonymized true")]
    public async Task Liste_Anonim()
    {
        Guid anonim = await TalepYazAsync(anonim: true);
        JsonElement satir = await SatirAsync(anonim);

        Assert.Equal(JsonValueKind.Null, satir.GetProperty("fullName").ValueKind);
        Assert.True(satir.GetProperty("isAnonymized").GetBoolean());
    }

    // ---------------------------------------------------------------- detay (D5, D6)

    /// <summary>`0033` test tablosu — <c>anonymizedAt</c> ve <c>relatedLeads</c> eklendi; <c>leads</c> sınırı 2 (D6).</summary>
    [Fact(DisplayName = "0032/AC-21, AC-25, AC-29, AC-28, 0033/AC-20, AC-24: detay D5'in alanlarını, anonymizedAt ve relatedLeads'i döner; vehicleId ilanın aracı; no-store; leads 2, vehicle_catalog en çok 1 komut")]
    public async Task Detay_Alanlar()
    {
        (Guid arac, Guid ilan) = await IlanAsync();
        Guid talep = await TalepYazAsync(ilan: ilan, fiyat: (false, 750_000m, "TRY", 2));

        HttpResponseMessage yanit = await Yonetici.GetAsync(Adres($"{Talepler}/{talep}"));
        Assert.Equal("no-store", yanit.Headers.CacheControl?.ToString());
        JsonElement detay = await OkAsync(yanit);

        Assert.Equal(
            ["id", "type", "status", "capturedAt", "submittedLocale", "branchId", "consentGiven", "privacyNoticeStatus", "contact", "isAnonymized", "vehicle", "anonymizedAt", "relatedLeads"],
            detay.EnumerateObject().Select(alan => alan.Name));
        Assert.Equal(("information_request", "new", "tr", true, "not_recorded"), (
            detay.GetProperty("type").GetString(),
            detay.GetProperty("status").GetString(),
            detay.GetProperty("submittedLocale").GetString(),
            detay.GetProperty("consentGiven").GetBoolean(),
            detay.GetProperty("privacyNoticeStatus").GetString()));
        JsonElement iletisim = detay.GetProperty("contact");
        Assert.Equal(("Ayşe Yılmaz", "+905321112233", "ayse@ornek.com", "Hafta sonu arayın"), (
            iletisim.GetProperty("fullName").GetString(),
            iletisim.GetProperty("phone").GetString(),
            iletisim.GetProperty("email").GetString(),
            iletisim.GetProperty("message").GetString()));
        JsonElement aracSatiri = detay.GetProperty("vehicle");
        Assert.Equal(ilan, aracSatiri.GetProperty("listingId").GetGuid());
        Assert.Equal(arac, aracSatiri.GetProperty("vehicleId").GetGuid());
        Assert.Equal("Toyota Corolla", aracSatiri.GetProperty("modelName").GetString());
        Assert.Equal(["onRequest", "amount", "currencyCode", "minorUnitExponent"], aracSatiri.GetProperty("price").EnumerateObject().Select(alan => alan.Name));
        Assert.DoesNotContain("idempotency", detay.GetRawText(), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("privacyNoticeVersionId", detay.GetRawText(), StringComparison.Ordinal);

        Assert.Equal(JsonValueKind.Null, detay.GetProperty("anonymizedAt").ValueKind);
        Assert.Equal(JsonValueKind.Array, detay.GetProperty("relatedLeads").ValueKind);

        Assert.Equal(2, (await KomutlarAsync($"{Talepler}/{talep}", "leads")).Length);
        Assert.True((await KomutlarAsync($"{Talepler}/{talep}", "vehicle_catalog")).Length <= 1);
    }

    [Fact(DisplayName = "0032/AC-22, AC-23, AC-105 (TestServer): bilinmeyen kılavuz, abc, %01x ve 2000 karakterlik kimlik aynı 404 lead.not_found gövdesi; kimliği yansıtmaz; kılavuz olmayanda EF komutu yok")]
    public async Task Detay_Bulunamaz()
    {
        HttpResponseMessage bilinmeyen = await Yonetici.GetAsync(Adres($"{Talepler}/{Guid.CreateVersion7()}"));
        Assert.Equal(HttpStatusCode.NotFound, bilinmeyen.StatusCode);
        Assert.Equal("application/problem+json", bilinmeyen.Content.Headers.ContentType?.MediaType);
        string govde = await bilinmeyen.Content.ReadAsStringAsync();
        Assert.Equal("lead.not_found", JsonDocument.Parse(govde).RootElement.GetProperty("errorCode").GetString());

        // Pozitif kontrol: aynı süzgeç kılavuz kimlikte `leads` komutunu görüyor.
        BaglamaOrtami.Gunluk olcu = ortam.Gunlugu("Production");
        (HttpRequestMessage kilavuz, string kilavuzIz) = BaglamaOrtami.Izli(HttpMethod.Get, $"{Talepler}/{Guid.CreateVersion7()}");
        Assert.Equal(HttpStatusCode.NotFound, (await Yonetici.SendAsync(kilavuz)).StatusCode);
        Assert.Contains(olcu.Kuyruk, kayit => BaglamaOrtami.IstegeAit(kayit, kilavuzIz)
            && kayit.Contains("Microsoft.EntityFrameworkCore.Database.Command", StringComparison.Ordinal)
            && kayit.Contains("leads.", StringComparison.Ordinal));

        string uzun = new('k', 2_000);
        foreach (string kimlik in new[] { "abc", "%01x", uzun })
        {
            BaglamaOrtami.Gunluk gunluk = ortam.Gunlugu("Production");
            (HttpRequestMessage istek, string iz) = BaglamaOrtami.Izli(HttpMethod.Get, $"{Talepler}/{kimlik}");
            HttpResponseMessage yanit = await Yonetici.SendAsync(istek);
            Assert.Equal(HttpStatusCode.NotFound, yanit.StatusCode);
            Assert.Equal(govde, await yanit.Content.ReadAsStringAsync());
            // Oturum doğrulamasının `identity` komutları her istekte koşar; ölçülen, talebin şemalarına komut gitmemesi.
            Assert.DoesNotContain(gunluk.Kuyruk, kayit => BaglamaOrtami.IstegeAit(kayit, iz)
                && kayit.Contains("Microsoft.EntityFrameworkCore.Database.Command", StringComparison.Ordinal)
                && (kayit.Contains("leads.", StringComparison.Ordinal) || kayit.Contains("vehicle_catalog.", StringComparison.Ordinal)));
        }
    }

    /// <summary>`0033` test tablosu — iddia değişmez; elle boşaltılmış satırda <c>anonymizedAt</c> <c>null</c>.</summary>
    [Fact(DisplayName = "0032/AC-24, 0033/AC-20: anonim talepte contact'ın dört alanı null, isAnonymized true; anonymizedAt null (elle boşaltılmış); consentGiven, privacyNoticeStatus ve vehicle korunur")]
    public async Task Detay_Anonim()
    {
        Guid talep = await TalepYazAsync(anonim: true, gizlilik: "published");
        JsonElement detay = await OkAsync(await Yonetici.GetAsync(Adres($"{Talepler}/{talep}")));

        Assert.All(detay.GetProperty("contact").EnumerateObject(), alan => Assert.Equal(JsonValueKind.Null, alan.Value.ValueKind));
        Assert.True(detay.GetProperty("isAnonymized").GetBoolean());
        Assert.Equal(JsonValueKind.Null, detay.GetProperty("anonymizedAt").ValueKind);
        Assert.True(detay.GetProperty("consentGiven").GetBoolean());
        Assert.Equal("published", detay.GetProperty("privacyNoticeStatus").GetString());
        Assert.Equal("Toyota Corolla", detay.GetProperty("vehicle").GetProperty("modelName").GetString());
    }

    [Fact(DisplayName = "0032/AC-26, AC-27: ilanı bulunamayan talepte vehicleId null, 200; KWD fiyatı amount 1250.500, minorUnitExponent 3")]
    public async Task Detay_IlansizVeKwd()
    {
        Guid talep = await TalepYazAsync(fiyat: (false, 1250.500m, "KWD", 3));
        JsonElement arac = (await OkAsync(await Yonetici.GetAsync(Adres($"{Talepler}/{talep}")))).GetProperty("vehicle");

        Assert.Equal(JsonValueKind.Null, arac.GetProperty("vehicleId").ValueKind);
        Assert.Equal("1250.500", arac.GetProperty("price").GetProperty("amount").GetRawText());
        Assert.Equal(3, arac.GetProperty("price").GetProperty("minorUnitExponent").GetInt32());
    }

    [Fact(DisplayName = "0032/AC-30: privacyNoticeStatus üç durumda published, not_published, not_recorded")]
    public async Task Detay_AydinlatmaKodlari()
    {
        foreach (string kod in new[] { "published", "not_published", "not_recorded" })
        {
            Guid talep = await TalepYazAsync(gizlilik: kod);
            Assert.Equal(kod, (await OkAsync(await Yonetici.GetAsync(Adres($"{Talepler}/{talep}")))).GetProperty("privacyNoticeStatus").GetString());
        }
    }

    [Fact(DisplayName = "0032/AC-102, AC-103: İçerik Editörüne var olan, olmayan ve abc kimliği aynı 403 (durum, gövde, Content-Type); oturumsuz aynı 401")]
    public async Task Detay_VarlikSizmaz()
    {
        Guid var = await TalepYazAsync();
        string[] kimlikler = [var.ToString(), Guid.CreateVersion7().ToString(), "abc"];
        HttpClient editor = await ortam.PersonelAsync(Kimlik("sizinti"), "content_editor");

        foreach ((HttpClient istemci, HttpStatusCode beklenen) in new[] { (editor, HttpStatusCode.Forbidden), (Ziyaretci, HttpStatusCode.Unauthorized) })
        {
            List<(HttpStatusCode, string, string?)> yanitlar = [];
            foreach (string kimlik in kimlikler)
            {
                HttpResponseMessage yanit = await istemci.GetAsync(Adres($"{Talepler}/{kimlik}"));
                yanitlar.Add((yanit.StatusCode, await yanit.Content.ReadAsStringAsync(), yanit.Content.Headers.ContentType?.ToString()));
            }

            Assert.All(yanitlar, yanit => Assert.Equal(beklenen, yanit.Item1));
            Assert.Single(yanitlar.Distinct());
        }
    }

    [Fact(DisplayName = "0032/AC-105 (Kestrel): abc, %01x ve 2000 karakterlik kimlik 404 lead.not_found; /api/admin/leads/%00x 400, 500 değil, gövde x'i içermez; uygulama kaydı yok")]
    public async Task Detay_Kestrel()
    {
        (HttpClient kestrel, BaglamaOrtami.Gunluk gunluk) = await ortam.KestrelYoneticiAsync();
        HttpResponseMessage bilinmeyen = await kestrel.GetAsync(Adres($"{Talepler}/{Guid.CreateVersion7()}"));
        Assert.Equal(HttpStatusCode.NotFound, bilinmeyen.StatusCode);
        string govde = await bilinmeyen.Content.ReadAsStringAsync();

        foreach (string kimlik in new[] { "abc", "%01x", new string('k', 2_000) })
        {
            HttpResponseMessage yanit = await kestrel.GetAsync(Adres($"{Talepler}/{kimlik}"));
            Assert.Equal(HttpStatusCode.NotFound, yanit.StatusCode);
            Assert.Equal(govde, await yanit.Content.ReadAsStringAsync());
        }

        (HttpRequestMessage istek, string iz) = BaglamaOrtami.Izli(HttpMethod.Get, $"{Talepler}/%00x");
        HttpResponseMessage nul = await kestrel.SendAsync(istek);
        Assert.Equal(HttpStatusCode.BadRequest, nul.StatusCode);
        Assert.DoesNotContain("x", await nul.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.DoesNotContain(gunluk.Kuyruk, kayit => BaglamaOrtami.IstegeAit(kayit, iz));
    }

    // ---------------------------------------------------------------- Pano'nun dar okuması (D24)

    [Fact(DisplayName = "0032/AC-97, AC-98: recent öğe anahtarları tam olarak id, type, capturedAt, vehicleModelName; en çok 5; leads'te tam 1 komut, kişisel ve idempotency kolon adları komutta yok")]
    public async Task Recent_Dar()
    {
        for (int i = 0; i < 6; i++)
        {
            await TalepYazAsync();
        }

        HttpResponseMessage yanit = await Yonetici.GetAsync(Adres($"{Talepler}/recent"));
        Assert.Equal("no-store", yanit.Headers.CacheControl?.ToString());
        JsonElement[] ogeler = [.. (await OkAsync(yanit)).EnumerateArray()];
        Assert.Equal(5, ogeler.Length);
        Assert.All(ogeler, oge => Assert.Equal(["id", "type", "capturedAt", "vehicleModelName"], oge.EnumerateObject().Select(alan => alan.Name)));

        string komut = Assert.Single(await KomutlarAsync($"{Talepler}/recent", "leads"));
        foreach (string kolon in new[] { "full_name", "phone", "email", "message", "idempotency_key" })
        {
            Assert.DoesNotContain(kolon, komut, StringComparison.Ordinal);
        }
    }

    // ---------------------------------------------------------------- bülten özeti (D8)

    [Fact(DisplayName = "0032/AC-31–AC-37: etkin +1; geçerli bekleyen +1; süresi geçmiş bekleyen ve çıkmış hiçbir sayıyı artırmaz; anahtarlar tam; notifications'ta tam 1 komut; no-store")]
    public async Task BultenOzeti()
    {
        (int etkin, int bekleyen) once = await OzetAsync();
        DateTimeOffset simdi = ortam.Simdi;

        await AboneYazAsync(durum: 2, sure: null);                         // etkin
        await AboneYazAsync(durum: 1, sure: simdi.AddHours(1));            // geçerli bekleyen
        await AboneYazAsync(durum: 1, sure: simdi.AddSeconds(-1));         // süresi geçmiş
        await AboneYazAsync(durum: 3, sure: null, teyit: simdi.AddDays(-1)); // teyit edip çıkmış

        Assert.Equal((once.etkin + 1, once.bekleyen + 1), await OzetAsync());

        HttpResponseMessage yanit = await Yonetici.GetAsync(Adres(Ozet));
        Assert.Equal("no-store", yanit.Headers.CacheControl?.ToString());
        Assert.Equal(["activeCount", "pendingCount"], (await OkAsync(yanit)).EnumerateObject().Select(alan => alan.Name));
        Assert.Single(await KomutlarAsync(Ozet, "notifications"));
    }

    // ---------------------------------------------------------------- tanınmayan parametre (D23)

    [Fact(DisplayName = "0032/AC-94, AC-95: liste q/name/sort, yinelenen page ve diğer uçlarda her parametre 422; kodlar lead./newsletter.unknown_query_parameter; gövde ad ve değeri taşımaz; Page/PAGESIZE geçerli")]
    public async Task Parametre_422()
    {
        Guid talep = await TalepYazAsync();
        (string Adres, string Kod)[] reddedilen =
        [
            ($"{Talepler}?q=x", "lead.unknown_query_parameter"),
            ($"{Talepler}?name=", "lead.unknown_query_parameter"),
            ($"{Talepler}?sort=new", "lead.unknown_query_parameter"),
            ($"{Talepler}?page=1&page=2", "lead.unknown_query_parameter"),
            ($"{Talepler}/recent?page=1", "lead.unknown_query_parameter"),
            ($"{Talepler}/{talep}?x=1", "lead.unknown_query_parameter"),
            ($"{Ozet}?x=1", "newsletter.unknown_query_parameter"),
        ];

        foreach ((string adres, string kod) in reddedilen)
        {
            HttpResponseMessage yanit = await Yonetici.GetAsync(Adres(adres));
            string govde = await yanit.Content.ReadAsStringAsync();
            Assert.True(yanit.StatusCode == HttpStatusCode.UnprocessableEntity, $"{adres}: {(int)yanit.StatusCode} {govde}");
            JsonElement kok = JsonDocument.Parse(govde).RootElement;
            Assert.Equal(kod, kok.GetProperty("errorCode").GetString());
            Assert.Equal(["type", "status", "errorCode"], kok.EnumerateObject().Select(alan => alan.Name));
        }

        Assert.Equal(HttpStatusCode.OK, (await Yonetici.GetAsync(Adres($"{Talepler}?Page=1&PAGESIZE=5"))).StatusCode);
    }

    // ---------------------------------------------------------------- yardımcılar

    private static Uri Adres(string yol) => new(yol, UriKind.Relative);

    private static string Kimlik(string onek) => $"{onek}-{Guid.NewGuid():N}@ornek.com";

    private static async Task<JsonElement> OkAsync(HttpResponseMessage yanit)
    {
        string metin = await yanit.Content.ReadAsStringAsync();
        Assert.True(yanit.StatusCode == HttpStatusCode.OK, $"{(int)yanit.StatusCode}: {metin}");
        return JsonDocument.Parse(metin).RootElement.Clone();
    }

    private async Task<JsonElement> SatirAsync(Guid talep)
    {
        JsonElement liste = await OkAsync(await Yonetici.GetAsync(Adres($"{Talepler}?pageSize=100")));
        return liste.GetProperty("items").EnumerateArray().Single(satir => satir.GetProperty("id").GetGuid() == talep).Clone();
    }

    private async Task<(int, int)> OzetAsync()
    {
        JsonElement kok = await OkAsync(await Yonetici.GetAsync(Adres(Ozet)));
        return (kok.GetProperty("activeCount").GetInt32(), kok.GetProperty("pendingCount").GetInt32());
    }

    /// <summary>`0029` #153 — isteğin TraceId'si ve şema adı (AC-16, AC-17, AC-28, AC-36, AC-98).</summary>
    private async Task<string[]> KomutlarAsync(string adres, string sema)
    {
        BaglamaOrtami.Gunluk gunluk = ortam.Gunlugu("Production");
        (HttpRequestMessage istek, string iz) = BaglamaOrtami.Izli(HttpMethod.Get, adres);
        Assert.Equal(HttpStatusCode.OK, (await Yonetici.SendAsync(istek)).StatusCode);
        return
        [
            .. gunluk.Kuyruk.Where(kayit => BaglamaOrtami.IstegeAit(kayit, iz)
                && kayit.Contains("Microsoft.EntityFrameworkCore.Database.Command", StringComparison.Ordinal)
                && kayit.Contains("Executed DbCommand", StringComparison.Ordinal)
                && kayit.Contains($"{sema}.", StringComparison.Ordinal)),
        ];
    }

    /// <summary>
    /// AC-16 (AP-08, Proje Yöneticisi kararı 2026-11-30): <c>phone</c>, <c>email</c>, <c>message</c> komut metninde yalnız
    /// <c>IS NULL</c> / <c>IS NOT NULL</c> sınamasında geçebilir; bir geçişi değer olarak (projeksiyonda) ise döner.
    /// </summary>
    internal static string[] KisiselDegerKolonlari(string komut) =>
    [
        .. new[] { "phone", "email", "message" }
            .Where(kolon => Regex.Matches(komut, $@"\.{kolon}\b(?!\s+IS\s+(NOT\s+)?NULL)", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(2)).Count > 0),
    ];

    private async Task<Guid> PersonelKimligiAsync(string loginId)
    {
        await using NpgsqlConnection db = new(ortam.Baglanti);
        await db.OpenAsync();
        await using NpgsqlCommand komut = new("SELECT id FROM identity.staff WHERE normalized_login_id = lower(@k)", db);
        komut.Parameters.AddWithValue("k", loginId);
        return (Guid)(await komut.ExecuteScalarAsync())!;
    }

    /// <summary>Yayında bir araç: kayıt, hazır medya, yayın. Araç ve ilan kimliği döner.</summary>
    private async Task<(Guid Arac, Guid Ilan)> IlanAsync() => await TalepVerisi.YayindaIlanAsync(ortam);

    /// <summary>D21 — talep satırı doğrudan veritabanına (anonim ve tutarsız durumlar komutla üretilemez).</summary>
    private Task<Guid> TalepYazAsync(
        Guid? sube = null,
        DateTimeOffset? an = null,
        bool anonim = false,
        Guid? ilan = null,
        (bool OnRequest, decimal? Amount, string? Currency, int? Exponent)? fiyat = null,
        string gizlilik = "not_recorded") =>
        TalepVerisi.YazAsync(ortam.Baglanti, sube ?? ortam.SubeId, an, anonim, ilan, fiyat, gizlilik);

    private async Task AboneYazAsync(int durum, DateTimeOffset? sure, DateTimeOffset? teyit = null)
    {
        string adres = $"abone-{Guid.NewGuid():N}@ornek.com";
        await using NpgsqlConnection db = new(ortam.Baglanti);
        await db.OpenAsync();
        await using NpgsqlCommand komut = new(
            """
            INSERT INTO notifications.newsletter_subscriptions
                (id, email, normalized_email, locale, status, confirmation_expires_at, created_at, confirmed_at, unsubscribed_at, version)
            VALUES (@id, @e, @e, 'tr', @d, @s, now(), @t, CASE WHEN @d = 3 THEN now() ELSE NULL END, 1)
            """,
            db);
        komut.Parameters.AddWithValue("id", Guid.CreateVersion7());
        komut.Parameters.AddWithValue("e", adres);
        komut.Parameters.AddWithValue("d", durum);
        komut.Parameters.AddWithValue("s", (object?)sure ?? DBNull.Value);
        komut.Parameters.AddWithValue("t", (object?)teyit ?? DBNull.Value);
        await komut.ExecuteNonQueryAsync();
    }
}
