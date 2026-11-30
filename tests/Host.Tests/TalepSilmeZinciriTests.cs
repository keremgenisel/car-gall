using System.Net;
using System.Reflection;
using System.Text.Json;
using CarGallery.Modules.Identity.Contracts;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace CarGallery.Host.Tests;

/// <summary>
/// `0033` D1, D4, D5, D6 — talepte kişisel bilgileri silme ucu ve detay ucunun genişlemesi, gerçek boru hattında.
/// </summary>
public sealed class TalepSilmeZinciriTests(BaglamaOrtami ortam) : IClassFixture<BaglamaOrtami>
{
    private const string Talepler = $"{AdminSurface.RoutePrefix}/leads";

    private HttpClient Yonetici => ortam.Yonetici("Production");

    // ---------------------------------------------------------------- uç (D1, D5)

    [Fact(DisplayName = "0033/AC-13, AC-20: Yönetici var olan silinmemiş talepte 204 alır; yanıt gövdesiz ve no-store; detayda anonymizedAt silme anı, isAnonymized true")]
    public async Task Sil_204()
    {
        Guid talep = await YazAsync(Iletisim("ac13"));

        HttpResponseMessage yanit = await SilAsync(Yonetici, talep);
        DateTimeOffset an = ortam.Simdi;

        Assert.Equal(HttpStatusCode.NoContent, yanit.StatusCode);
        Assert.Equal("no-store", yanit.Headers.CacheControl?.ToString());
        Assert.Empty(await yanit.Content.ReadAsByteArrayAsync());

        JsonElement detay = await DetayAsync(talep);
        Assert.True(detay.GetProperty("isAnonymized").GetBoolean());
        Assert.Equal(an, detay.GetProperty("anonymizedAt").GetDateTimeOffset());
        Assert.All(detay.GetProperty("contact").EnumerateObject(), alan => Assert.Equal(JsonValueKind.Null, alan.Value.ValueKind));
    }

    [Fact(DisplayName = "0033/AC-2 (uç), D1: zaten silinmiş talep 409 lead.already_anonymized; silme kaydı değişmez")]
    public async Task IkinciSilme_409()
    {
        Guid talep = await YazAsync(Iletisim("ac409"));
        Assert.Equal(HttpStatusCode.NoContent, (await SilAsync(Yonetici, talep)).StatusCode);
        (DateTimeOffset? an, Guid? silen) = await KayitAsync(talep);

        HttpResponseMessage ikinci = await SilAsync(Yonetici, talep);

        Assert.Equal(HttpStatusCode.Conflict, ikinci.StatusCode);
        Assert.Equal("no-store", ikinci.Headers.CacheControl?.ToString());
        Assert.Equal("lead.already_anonymized", await HataKoduAsync(ikinci));
        Assert.Equal((an, silen), await KayitAsync(talep));
    }

    [Fact(DisplayName = "0033/AC-14: satış danışmanı ve İçerik Editörü var olan, olmayan ve kılavuz olmayan kimlikte aynı gövdesiz 403; satır değişmez; oturumsuz istek 401")]
    public async Task Yetki_403_401()
    {
        Guid talep = await YazAsync(Iletisim("ac14"));
        HttpClient danisman = await ortam.PersonelAsync($"silme-danisman-{Guid.NewGuid():N}@ornek.com", "sales_advisor");
        HttpClient editor = await ortam.PersonelAsync($"silme-editor-{Guid.NewGuid():N}@ornek.com", "content_editor");

        foreach (HttpClient istemci in new[] { danisman, editor })
        {
            foreach (string kimlik in new[] { talep.ToString(), Guid.CreateVersion7().ToString(), "abc" })
            {
                HttpResponseMessage yanit = await istemci.PostAsync(Adres($"{Talepler}/{kimlik}/anonymize"), null);
                Assert.Equal(HttpStatusCode.Forbidden, yanit.StatusCode);
                Assert.Empty(await yanit.Content.ReadAsByteArrayAsync());
            }
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await ortam.Ziyaretci("Production").PostAsync(Adres($"{Talepler}/{talep}/anonymize"), null)).StatusCode);
        Assert.Equal((null, null), await KayitAsync(talep));
        Assert.False((await DetayAsync(talep)).GetProperty("isAnonymized").GetBoolean());
    }

    [Fact(DisplayName = "0033/AC-15: var olmayan kimlik ve kılavuz olmayan kimlik (abc, 2000 karakter) Yöneticiye 404 lead.not_found; gövde kimliği yankılamaz")]
    public async Task Bulunamaz_404()
    {
        string uzun = new('k', 2_000);
        foreach (string kimlik in new[] { Guid.CreateVersion7().ToString(), "abc", uzun })
        {
            HttpResponseMessage yanit = await SilAsync(Yonetici, kimlik);
            Assert.Equal(HttpStatusCode.NotFound, yanit.StatusCode);
            string govde = await yanit.Content.ReadAsStringAsync();
            Assert.Equal("lead.not_found", JsonDocument.Parse(govde).RootElement.GetProperty("errorCode").GetString());
            Assert.DoesNotContain(kimlik, govde, StringComparison.Ordinal);
        }
    }

    [Fact(DisplayName = "0033/AC-16: tanınmayan sorgu parametresi (?email=x, ?x=) 422 lead.unknown_query_parameter; gövde adı ve değeri yankılamaz; satır değişmez")]
    public async Task TaninmayanParametre_422()
    {
        Guid talep = await YazAsync(Iletisim("ac16"));
        string deger = $"sizinti{Guid.NewGuid():N}";

        foreach (string sorgu in new[] { $"?email={deger}", "?x=" })
        {
            HttpResponseMessage yanit = await Yonetici.PostAsync(Adres($"{Talepler}/{talep}/anonymize{sorgu}"), null);
            Assert.Equal(HttpStatusCode.UnprocessableEntity, yanit.StatusCode);
            string govde = await yanit.Content.ReadAsStringAsync();
            Assert.Equal("lead.unknown_query_parameter", JsonDocument.Parse(govde).RootElement.GetProperty("errorCode").GetString());
            Assert.DoesNotContain("email", govde, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(deger, govde, StringComparison.Ordinal);
        }

        Assert.Equal((null, null), await KayitAsync(talep));
    }

    [Fact(DisplayName = "0033/AC-17: başka Origin ile gelen istek CrossOriginGuard'ın 403'ünü alır; satır değişmez")]
    public async Task BaskaKoken_403()
    {
        Guid talep = await YazAsync(Iletisim("ac17"));
        HttpRequestMessage istek = new(HttpMethod.Post, Adres($"{Talepler}/{talep}/anonymize"));
        istek.Headers.Add("Origin", "https://kotu.ornek");

        HttpResponseMessage yanit = await Yonetici.SendAsync(istek);

        Assert.Equal(HttpStatusCode.Forbidden, yanit.StatusCode);
        Assert.Equal((null, null), await KayitAsync(talep));
    }

    [Fact(DisplayName = "0033/AC-18, AC-19: lead.anonymized satırı Information, yapılandırılmış alanları tam olarak LeadId ve StaffId (oturumun kimliği); 404, 409, 403, 401 ve 422 satır yazmaz")]
    public async Task Gunluk_Satiri()
    {
        GizlilikYakalayicisi yakalayici = new();
        (HttpClient yonetici, HttpClient ziyaretci, IServiceProvider _) = await ortam.GizlilikHostuAsync(yakalayici);
        Guid talep = await YazAsync(Iletisim("ac18"));

        Assert.Equal(HttpStatusCode.NoContent, (await SilAsync(yonetici, talep)).StatusCode);
        GizlilikYakalayicisi.Kayit satir = Assert.Single(yakalayici.Kayitlar, kayit => kayit.Olay.Name == "lead.anonymized");
        Assert.Equal(LogLevel.Information, satir.Seviye);
        Assert.Equal(["LeadId", "StaffId"], satir.Anahtarlar);
        Assert.Contains($"LeadId={talep}", satir.Metin, StringComparison.Ordinal);
        Assert.Contains($"StaffId={await YoneticiKimligiAsync()}", satir.Metin, StringComparison.Ordinal);

        // AC-19 — hata yanıtları satır yazmaz.
        Guid baska = await YazAsync(Iletisim("ac19"));
        HttpClient danisman = await DanismanAsync(yonetici, ziyaretci);
        Assert.Equal(HttpStatusCode.Conflict, (await SilAsync(yonetici, talep)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SilAsync(yonetici, Guid.CreateVersion7())).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await yonetici.PostAsync(Adres($"{Talepler}/{baska}/anonymize?x=1"), null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SilAsync(danisman, baska)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SilAsync(ortam.Ziyaretci("Production"), baska)).StatusCode);
        Assert.Single(yakalayici.Kayitlar, kayit => kayit.Olay.Name == "lead.anonymized");
        Assert.Equal((null, null), await KayitAsync(baska));
    }

    /// <summary>
    /// AC-12, AC-70 — bariyer OKUMA ile <c>SaveChanges</c> arasındadır: iki istek de talebi okuyup yazmaya geldiğinde
    /// birlikte bırakılır (<c>Task.WhenAll</c> yarışı göstermez; "paralel test bariyer ister"). Pozitif kontrol: aynı
    /// koşuda eşzamanlılık dalı (<c>DbUpdateConcurrencyException</c>) TAM BİR KEZ koşar.
    /// </summary>
    [Fact(DisplayName = "0033/AC-12, AC-70: bariyerle aynı anda iki silme isteği — tam biri 204, öbürü 409 lead.already_anonymized; tek silme kaydı; tek lead.anonymized satırı; eşzamanlılık dalı tam bir kez koştu")]
    public async Task Eszamanli_TekSilme()
    {
        KayitBariyeri bariyer = new(2);
        GizlilikYakalayicisi yakalayici = new();
        (HttpClient yonetici, HttpClient _, IServiceProvider _) = await ortam.GizlilikHostuAsync(
            yakalayici,
            ek: builder => builder.ConfigureTestServices(services => TalepBaglaminaEkle(services, bariyer)));
        Guid talep = await YazAsync(Iletisim("ac12"));

        Task<HttpResponseMessage> birinci = SilAsync(yonetici, talep);
        Task<HttpResponseMessage> ikinci = SilAsync(yonetici, talep);
        HttpResponseMessage[] yanitlar = await Task.WhenAll(birinci, ikinci);

        Assert.Equal([HttpStatusCode.NoContent, HttpStatusCode.Conflict], yanitlar.Select(y => y.StatusCode).Order());
        Assert.Equal("lead.already_anonymized", await HataKoduAsync(yanitlar.Single(y => y.StatusCode == HttpStatusCode.Conflict)));
        Assert.Equal(2, bariyer.Gelen);
        Assert.Equal(1, bariyer.Cakisma);
        Assert.Single(yakalayici.Kayitlar, kayit => kayit.Olay.Name == "lead.anonymized");
        Assert.NotNull((await KayitAsync(talep)).Silen);
    }

    // ---------------------------------------------------------------- detay (D6, D21)

    [Fact(DisplayName = "0033/AC-21: relatedLeads — büyük/küçük harf farklı aynı e-posta ve aynı telefon listede; yalnız adı aynı olan, talebin kendisi, telefonu ya da e-postası NULL olan çiftler eşleşmez")]
    public async Task Ilgili_Eslesme()
    {
        string c = Cekirdek();
        Guid kaynak = await YazAsync(($"Kaynak {c}", Telefon(c, 1), $"{c}@ornek.com", "m"));
        Guid ayniEposta = await YazAsync(($"Başka {c}", Telefon(c, 2), $"{c.ToUpperInvariant()}@ORNEK.com", "m"));
        Guid ayniTelefon = await YazAsync(($"Üçüncü {c}", Telefon(c, 1), $"diger{c}@ornek.com", "m"));
        Guid yalnizAd = await YazAsync(($"Kaynak {c}", Telefon(c, 3), $"ad{c}@ornek.com", "m"));

        // Telefonu NULL iki talep telefondan, e-postası NULL iki talep e-postadan eşleşmez.
        Guid telefonsuzA = await YazAsync(($"T {c}", null, $"ta{c}@ornek.com", "m"));
        Guid telefonsuzB = await YazAsync(($"T {c}", null, $"tb{c}@ornek.com", "m"));
        Guid epostasizA = await YazAsync(($"E {c}", Telefon(c, 4), null, "m"));
        Guid epostasizB = await YazAsync(($"E {c}", Telefon(c, 5), null, "m"));

        Assert.Equal(new[] { ayniEposta, ayniTelefon }.Order(), (await IlgiliAsync(kaynak)).Order());
        Assert.DoesNotContain(yalnizAd, await IlgiliAsync(kaynak));
        Assert.DoesNotContain(kaynak, await IlgiliAsync(kaynak));
        Assert.Empty(await IlgiliAsync(telefonsuzA));
        Assert.Empty(await IlgiliAsync(telefonsuzB));
        Assert.Empty(await IlgiliAsync(epostasizA));
        Assert.Empty(await IlgiliAsync(epostasizB));
    }

    [Fact(DisplayName = "0033/AC-22: relatedLeads en çok 20, capturedAt azalan (eşitlikte id azalan); her öğenin anahtarları tam olarak id, type, capturedAt, vehicleModelName; kişisel alan ve isAnonymized yok")]
    public async Task Ilgili_SinirVeSira()
    {
        string c = Cekirdek();
        string eposta = $"{c}@ornek.com";
        DateTimeOffset taban = new(2026, 10, 1, 9, 0, 0, TimeSpan.Zero);
        Guid kaynak = await YazAsync(($"Kaynak {c}", null, eposta, "m"), taban.AddDays(-1));
        for (int i = 0; i < 22; i++)
        {
            // İkişer talep aynı anda: eşitlikte kimlik azalan sırası da ölçülür.
            await YazAsync(($"İlgili {c}", null, eposta, "m"), taban.AddHours(i / 2));
        }

        JsonElement[] ogeler = [.. (await DetayAsync(kaynak)).GetProperty("relatedLeads").EnumerateArray()];

        Assert.Equal(20, ogeler.Length);
        Assert.All(ogeler, oge => Assert.Equal(["id", "type", "capturedAt", "vehicleModelName"], oge.EnumerateObject().Select(alan => alan.Name)));
        (DateTimeOffset An, Guid Id)[] sira = [.. ogeler.Select(oge => (oge.GetProperty("capturedAt").GetDateTimeOffset(), oge.GetProperty("id").GetGuid()))];
        Assert.Equal(sira.OrderByDescending(x => x.An).ThenByDescending(x => x.Id.ToString(), StringComparer.Ordinal), sira);
        Assert.DoesNotContain(c, string.Join('|', ogeler.Select(oge => oge.GetRawText())), StringComparison.OrdinalIgnoreCase);
    }

    [Fact(DisplayName = "0033/AC-23, AC-61: silinmiş kaynağın (uçtan silinmiş ya da elle boşaltılmış) relatedLeads'i boş ve detay isteği eşleşme komutunu çalıştırmaz (leads komut sayısı 0032 sınırında)")]
    public async Task SilinmisKaynak_Bos()
    {
        string c = Cekirdek();
        Guid silinecek = await YazAsync(($"K {c}", Telefon(c, 1), $"{c}@ornek.com", "m"));
        await YazAsync(($"I {c}", Telefon(c, 1), $"{c}@ornek.com", "m"));
        Assert.Equal(HttpStatusCode.NoContent, (await SilAsync(Yonetici, silinecek)).StatusCode);
        Guid elleBos = await TalepVerisi.YazAsync(ortam.Baglanti, ortam.SubeId, anonim: true);

        foreach (Guid kaynak in new[] { silinecek, elleBos })
        {
            Assert.Empty((await DetayAsync(kaynak)).GetProperty("relatedLeads").EnumerateArray());
            Assert.Single(await KomutlarAsync($"{Talepler}/{kaynak}", "leads"));
        }

        // Eş: silinmemiş kaynakta eşleşme komutu koşar (2 komut).
        Guid canli = await YazAsync(($"C {c}", Telefon(c, 6), $"canli{c}@ornek.com", "m"));
        Assert.Equal(2, (await KomutlarAsync($"{Talepler}/{canli}", "leads")).Length);
    }

    [Fact(DisplayName = "0033/AC-60: A ve B aynı e-postayla bırakılır, B silinir; A'nın relatedLeads'i B'yi taşımaz")]
    public async Task SilinenIlgili_Duser()
    {
        string c = Cekirdek();
        Guid a = await YazAsync(($"A {c}", null, $"{c}@ornek.com", "m"));
        Guid b = await YazAsync(($"B {c}", null, $"{c}@ornek.com", "m"));
        Assert.Equal([b], await IlgiliAsync(a));

        Assert.Equal(HttpStatusCode.NoContent, (await SilAsync(Yonetici, b)).StatusCode);

        Assert.Empty(await IlgiliAsync(a));
    }

    // ---------------------------------------------------------------- yardımcılar

    /// <summary>
    /// AC-12 — bariyer yalnız talep bağlamına eklenir. <c>LeadsDbContext</c> Host.Tests'e kapalı (internal); tür adıyla
    /// bulunur ve EF'in <c>ConfigureDbContext&lt;T&gt;</c>'i yansımayla çağrılır. Bulunamazsa test düşer.
    /// </summary>
    private static void TalepBaglaminaEkle(IServiceCollection services, IInterceptor onleyici)
    {
        Type baglam = typeof(CarGallery.Modules.Leads.LeadsModule).Assembly.GetType("CarGallery.Modules.Leads.Infrastructure.LeadsDbContext", throwOnError: true)!;
        MethodInfo yontem = typeof(EntityFrameworkServiceCollectionExtensions).GetMethods()
            .Single(m => m.Name == nameof(EntityFrameworkServiceCollectionExtensions.ConfigureDbContext)
                && m.GetParameters() is [_, { ParameterType: var tur }, _] && tur == typeof(Action<DbContextOptionsBuilder>))
            .MakeGenericMethod(baglam);
        yontem.Invoke(null, [services, (Action<DbContextOptionsBuilder>)(secenek => secenek.AddInterceptors(onleyici)), ServiceLifetime.Scoped]);
    }

    /// <summary>
    /// İlk <c>katilimci</c> sayıda SİLME <c>SaveChanges</c>'ini hepsi gelene kadar bekletir (`0018` deseni). Yalnız
    /// değiştirilmiş bir talep (<c>Lead</c>) taşıyan kayıt sayılır: aynı bağlamı kullanan outbox dağıtıcısının kaydı
    /// bariyerin yerini almaz (ölçüldü: sayılmasaydı 3 geliş). Eşzamanlılık hatalarını sayar (AC-70).
    /// </summary>
    private sealed class KayitBariyeri(int katilimci) : SaveChangesInterceptor
    {
        private readonly TaskCompletionSource hepsiGeldi = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int gelen;
        private int cakisma;

        internal int Gelen => Volatile.Read(ref gelen);

        internal int Cakisma => Volatile.Read(ref cakisma);

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (!SilmeKaydi(eventData))
            {
                return result;
            }

            int sira = Interlocked.Increment(ref gelen);
            if (sira <= katilimci)
            {
                if (sira == katilimci)
                {
                    hepsiGeldi.SetResult();
                }

                await hepsiGeldi.Task.WaitAsync(TimeSpan.FromSeconds(30), cancellationToken);
            }

            return result;
        }

        /// <summary>AC-70 — eşzamanlılık dalı: EF istisnayı fırlatmadan hemen önce çakışan talep satırlarıyla çağırır.</summary>
        public override ValueTask<InterceptionResult> ThrowingConcurrencyExceptionAsync(
            ConcurrencyExceptionEventData eventData,
            InterceptionResult result,
            CancellationToken cancellationToken = default)
        {
            if (eventData.Entries.Any(giris => giris.Entity.GetType().Name == "Lead"))
            {
                Interlocked.Increment(ref cakisma);
            }

            return base.ThrowingConcurrencyExceptionAsync(eventData, result, cancellationToken);
        }

        private static bool SilmeKaydi(DbContextEventData eventData) =>
            eventData.Context?.ChangeTracker.Entries().Any(giris => giris.Entity.GetType().Name == "Lead" && giris.State == EntityState.Modified) == true;
    }

    private static Task<HttpResponseMessage> SilAsync(HttpClient istemci, Guid talep) => SilAsync(istemci, talep.ToString());

    private static Task<HttpResponseMessage> SilAsync(HttpClient istemci, string kimlik) =>
        istemci.PostAsync(Adres($"{Talepler}/{kimlik}/anonymize"), null);

    private async Task<JsonElement> DetayAsync(Guid talep)
    {
        HttpResponseMessage yanit = await Yonetici.GetAsync(Adres($"{Talepler}/{talep}"));
        Assert.Equal(HttpStatusCode.OK, yanit.StatusCode);
        return JsonDocument.Parse(await yanit.Content.ReadAsStringAsync()).RootElement;
    }

    private async Task<Guid[]> IlgiliAsync(Guid talep) =>
        [.. (await DetayAsync(talep)).GetProperty("relatedLeads").EnumerateArray().Select(oge => oge.GetProperty("id").GetGuid())];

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

    private static async Task<string?> HataKoduAsync(HttpResponseMessage yanit) =>
        JsonDocument.Parse(await yanit.Content.ReadAsStringAsync()).RootElement.GetProperty("errorCode").GetString();

    private async Task<(DateTimeOffset? An, Guid? Silen)> KayitAsync(Guid talep)
    {
        await using NpgsqlConnection db = new(ortam.Baglanti);
        await db.OpenAsync();
        await using NpgsqlCommand komut = new("SELECT anonymized_at, anonymized_by_staff_id FROM leads.leads WHERE id = @id", db);
        komut.Parameters.AddWithValue("id", talep);
        await using NpgsqlDataReader okuyucu = await komut.ExecuteReaderAsync();
        Assert.True(await okuyucu.ReadAsync());
        return (okuyucu.IsDBNull(0) ? null : okuyucu.GetFieldValue<DateTimeOffset>(0), okuyucu.IsDBNull(1) ? null : okuyucu.GetGuid(1));
    }

    private async Task<Guid> YoneticiKimligiAsync()
    {
        await using NpgsqlConnection db = new(ortam.Baglanti);
        await db.OpenAsync();
        await using NpgsqlCommand komut = new("SELECT id FROM identity.staff WHERE normalized_login_id = lower(@k)", db);
        komut.Parameters.AddWithValue("k", IdentityTestSettings.SeedAdminLoginId);
        return (Guid)(await komut.ExecuteScalarAsync())!;
    }

    /// <summary>Gizlilik Host'unda yeni bir satış danışmanı; ziyaretçi istemcisi onun oturumuna geçer.</summary>
    private static async Task<HttpClient> DanismanAsync(HttpClient yonetici, HttpClient ziyaretci)
    {
        string kimlik = $"silme-danisman-{Guid.NewGuid():N}@ornek.com";
        const string Ilk = "ilk-parola-1234";
        const string Yeni = "silme-parolasi-1";
        HttpResponseMessage acildi = await yonetici.PostAsync(
            Adres($"{AdminSurface.RoutePrefix}/staff"),
            JsonContent(new { displayName = "Silme Danışmanı", loginId = kimlik, initialPassword = Ilk, role = "sales_advisor", preferredLocale = "tr", branchId = (Guid?)null }));
        Assert.Equal(HttpStatusCode.Created, acildi.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ziyaretci.PostAsync(Adres("/api/identity/sessions"), JsonContent(new { loginId = kimlik, password = Ilk }))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await ziyaretci.PostAsync(Adres($"{AdminSurface.RoutePrefix}/me/password"), JsonContent(new { currentPassword = Ilk, newPassword = Yeni }))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ziyaretci.PostAsync(Adres("/api/identity/sessions"), JsonContent(new { loginId = kimlik, password = Yeni }))).StatusCode);
        return ziyaretci;
    }

    private static StringContent JsonContent(object govde) =>
        new(JsonSerializer.Serialize(govde), System.Text.Encoding.UTF8, "application/json");

    private Task<Guid> YazAsync((string? Ad, string? Telefon, string? Eposta, string? Mesaj) iletisim, DateTimeOffset? an = null) =>
        TalepVerisi.YazAsync(ortam.Baglanti, ortam.SubeId, an: an, iletisim: iletisim);

    private static (string?, string?, string?, string?) Iletisim(string ek) =>
        ($"Ad {ek}", "+905321112233", $"{ek}{Guid.NewGuid():N}@ornek.com", "Merhaba");

    /// <summary>Bu teste özgü işaret: başka testlerin talepleri eşleşmeye karışmaz.</summary>
    private static string Cekirdek() => $"k{Guid.NewGuid():N}"[..16];

    /// <summary>Teste özgü E.164 telefon: son yedi hane çekirdekten, sonda sıra.</summary>
    private static string Telefon(string cekirdek, int sira) =>
        $"+90532{Math.Abs(cekirdek.GetHashCode(StringComparison.Ordinal)) % 1_000_000:D6}{sira}";

    private static Uri Adres(string yol) => new(yol, UriKind.Relative);
}
