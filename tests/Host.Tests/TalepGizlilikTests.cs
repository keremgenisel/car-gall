using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CarGallery.Modules.Identity.Contracts;
using CarGallery.Modules.VehicleCatalog.Contracts.Listings;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace CarGallery.Host.Tests;

/// <summary>
/// `0032` **D11**, **D12** — talebin kişisel verisi hiçbir uygulama günlüğüne girmez; detayın açılması kimlikle kayda
/// geçer. Ölçü ÇALIŞMA ANINDADIR (Tuzak 3): işaret değerli bir talep bırakılır, panelin bütün okumaları yapılır ve
/// yakalanan her kayıt işaretlere karşı taranır.
///
/// <para><b>Host üretim kurallarını korur</b> (QA 1 B2): yalnız yapılandırmayla <c>CarGallery</c> ve
/// <c>Microsoft.EntityFrameworkCore</c> <c>Trace</c>'e, <c>Microsoft.AspNetCore</c> <c>Information</c>'a açılır;
/// <c>RequestLogSuppression</c> ve <c>appsettings.json</c> çalışır (AC-109).</para>
///
/// <para>Negatif kanıt: D11 kataloğunun her satırı bu sınıfın <c>Akis_IsaretSizmaz</c> testini kırmızı yapar (PR'da
/// tablo, betik <c>scratchpad</c>'te; sabotaj commit'lenmez).</para>
/// </summary>
public sealed class TalepGizlilikTests(BaglamaOrtami ortam) : IClassFixture<BaglamaOrtami>
{
    private const string Talepler = $"{AdminSurface.RoutePrefix}/leads";
    private const string Parola = "gizlilik-parolasi-1";

    [Fact(DisplayName = "0032/AC-39, AC-40, AC-42, AC-105 (işaret), AC-109: işaretli talep bırakılır, panelin bütün okumaları yapılır; hiçbir kayıt işaret taşımaz; detail_viewed ve EF komutu görünür; üretim filtreleri korunur")]
    public async Task Akis_IsaretSizmaz()
    {
        GizlilikYakalayicisi yakalayici = new();
        (HttpClient yonetici, HttpClient ziyaretci, IServiceProvider _) = await ortam.GizlilikHostuAsync(yakalayici);

        Isaretler isaret = Isaretler.Yeni();
        Guid talep = await TalepBirakAsync(yonetici, ziyaretci, isaret);
        await DagitimBitsinAsync(talep);

        // Durum kodları SONRA ölçülür: sabotaj bir isteği 500'e düşürse de (S15) kırmızının nedeni sızıntı olmalı.
        HttpStatusCode liste = (await yonetici.GetAsync(Adres(Talepler))).StatusCode;
        HttpStatusCode son = (await yonetici.GetAsync(Adres($"{Talepler}/recent"))).StatusCode;
        HttpResponseMessage detay = await yonetici.GetAsync(Adres($"{Talepler}/{talep}"));
        string detayGovdesi = await detay.Content.ReadAsStringAsync();
        HttpStatusCode tanimsiz = (await yonetici.GetAsync(Adres($"{Talepler}?q={isaret.Sorgu}"))).StatusCode;
        HttpStatusCode isaretliKimlik = (await yonetici.GetAsync(Adres($"{Talepler}/{isaret.Kimlik}"))).StatusCode;

        GizlilikYakalayicisi.Kayit[] kayitlar = [.. yakalayici.Kayitlar];

        // AC-39 — hiçbir kayıt işaret taşımaz.
        // Kişisel işaretler ve sorgu işareti HİÇBİR yüzde (kapsamlar dâhil) geçmez. Kimlik işareti yalnız istek
        // kapsamının RequestPath'inde geçebilir (AC-105, AP-08): yol kimlik taşır, kişisel veri değil (C11).
        string[] sizan =
        [
            .. kayitlar.Where(kayit => isaret.Kisisel.Any(deger => kayit.Metin.Contains(deger, StringComparison.Ordinal))
                    || kayit.YolsuzMetin.Contains(isaret.Kimlik, StringComparison.Ordinal))
                .Select(kayit => kayit.Metin),
        ];
        // S17 — arka plan işi ortamın başka bir Host'unda koşmuş olabilir: kişisel işaretler oraya da girmez.
        string[] baskaHost = [.. ortam.TumKayitlar().Where(kayit => isaret.Kisisel.Any(deger => kayit.Contains(deger, StringComparison.Ordinal)))];
        Assert.True(sizan.Length == 0 && baskaHost.Length == 0, string.Join("\n---\n", sizan.Concat(baskaHost)));

        Assert.Equal(
            (HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.UnprocessableEntity, HttpStatusCode.NotFound),
            (liste, son, detay.StatusCode, tanimsiz, isaretliKimlik));
        Assert.Contains(isaret.Eposta, detayGovdesi, StringComparison.Ordinal);

        // AC-40 / AC-42 — pozitif kontrol: aynı yakalayıcı erişim kaydını ve EF komutunu görüyor.
        GizlilikYakalayicisi.Kayit erisim = Assert.Single(kayitlar, kayit => kayit.Olay.Name == "lead.detail_viewed");
        Assert.Equal(LogLevel.Information, erisim.Seviye);
        Assert.Contains($"LeadId={talep}", erisim.Metin, StringComparison.Ordinal);
        Assert.Contains($"StaffId={await YoneticiKimligiAsync()}", erisim.Metin, StringComparison.Ordinal);
        Assert.Contains(kayitlar, kayit => kayit.Kategori == "Microsoft.EntityFrameworkCore.Database.Command");

        // AC-109 — üretim kuralları korunuyor.
        Assert.DoesNotContain(kayitlar, kayit => kayit.Kategori == "Microsoft.AspNetCore.Hosting.Diagnostics");
        Assert.Contains(kayitlar, kayit => kayit.Kategori.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal) && kayit.Seviye == LogLevel.Information);
        Assert.Contains(kayitlar, kayit => kayit.Kategori.StartsWith("CarGallery", StringComparison.Ordinal));
        Assert.DoesNotContain(kayitlar, kayit => kayit.Kategori.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal) && kayit.Seviye < LogLevel.Information);
    }

    [Fact(DisplayName = "0032/AC-43: 404, 403 ve liste isteği lead.detail_viewed yazmaz; araç kimliği okuması istisna atınca 500 dönen detay da yazmaz")]
    public async Task Erisim_YalnizBasarida()
    {
        GizlilikYakalayicisi yakalayici = new();
        (HttpClient yonetici, HttpClient ziyaretci, IServiceProvider _) = await ortam.GizlilikHostuAsync(yakalayici);
        Guid talep = await TalepVerisi.YazAsync(ortam.Baglanti, ortam.SubeId);

        Assert.Equal(HttpStatusCode.NotFound, (await yonetici.GetAsync(Adres($"{Talepler}/{Guid.CreateVersion7()}"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await yonetici.GetAsync(Adres(Talepler))).StatusCode);
        HttpClient editor = await EditorAsync(yonetici, ziyaretci);
        Assert.Equal(HttpStatusCode.Forbidden, (await editor.GetAsync(Adres($"{Talepler}/{talep}"))).StatusCode);
        Assert.DoesNotContain(yakalayici.Kayitlar, kayit => kayit.Olay.Name == "lead.detail_viewed");

        // 500 yolu: araç kimliği okuması istisna atar (D12 "yazılma yeri").
        GizlilikYakalayicisi atan = new();
        (HttpClient yonetici500, _, _) = await ortam.GizlilikHostuAsync(
            atan,
            builder => builder.ConfigureTestServices(services => services.AddScoped<IListingVehicleQueries, AtanAracSorgusu>()));
        Assert.Equal(HttpStatusCode.InternalServerError, (await yonetici500.GetAsync(Adres($"{Talepler}/{talep}"))).StatusCode);
        Assert.DoesNotContain(atan.Kayitlar, kayit => kayit.Olay.Name == "lead.detail_viewed");

        // Pozitif kontrol: aynı host başarılı detayda kaydı yazıyor.
        Assert.Equal(HttpStatusCode.OK, (await yonetici.GetAsync(Adres($"{Talepler}/{talep}"))).StatusCode);
        Assert.Single(yakalayici.Kayitlar, kayit => kayit.Olay.Name == "lead.detail_viewed");
    }

    // ---------------------------------------------------------------- yardımcılar

    /// <summary>Benzersiz işaretler: ad, telefon, e-posta, mesaj, sorgu değeri ve detay kimliği.</summary>
    internal sealed record Isaretler(string Ad, string Telefon, string Eposta, string Mesaj, string Sorgu, string Kimlik)
    {
        internal string[] Kisisel => [Ad, Telefon, Eposta, Mesaj, Sorgu];

        internal static Isaretler Yeni()
        {
            string harf = new([.. Guid.NewGuid().ToString("N")[..10].Select(c => (char)('a' + (Convert.ToInt32(c.ToString(), 16) % 26)))]);
            string rakam = Random.Shared.Next(1_000_000, 9_999_999).ToString(System.Globalization.CultureInfo.InvariantCulture);
            return new(
                $"Isaretad {harf}",
                $"+90532{rakam}",
                $"isaret-{harf}@ornek.com",
                $"isaretmesaj-{harf}",
                $"isaretsorgu{harf}",
                $"isaretkimlik{harf}");
        }
    }

    internal sealed class AtanAracSorgusu : IListingVehicleQueries
    {
        public Task<Guid?> FindVehicleIdAsync(Guid listingId, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("araç okuması düştü");
    }

    private static Uri Adres(string yol) => new(yol, UriKind.Relative);

    private async Task<Guid> TalepBirakAsync(HttpClient yonetici, HttpClient ziyaretci, Isaretler isaret)
    {
        (_, _, string slug) = await TalepVerisi.YayindaIlanSlugAsync(yonetici, ortam.Baglanti, ortam.SubeId);
        HttpRequestMessage istek = new(HttpMethod.Post, Adres("/api/leads"))
        {
            Content = JsonContent.Create(new
            {
                listingSlug = slug,
                leadType = "information_request",
                locale = "tr",
                fullName = isaret.Ad,
                phone = isaret.Telefon,
                email = isaret.Eposta,
                message = isaret.Mesaj,
                consentGiven = true,
            }),
        };
        istek.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString("N"));
        HttpResponseMessage yanit = await ziyaretci.SendAsync(istek);
        string govde = await yanit.Content.ReadAsStringAsync();
        Assert.True(yanit.StatusCode == HttpStatusCode.Created, govde);
        return JsonDocument.Parse(govde).RootElement.GetProperty("leadId").GetGuid();
    }

    /// <summary>S17 — talebin olayı dağıtılır: outbox satırı işlenmiş olur (bildirim işleyicisi koşmuştur).</summary>
    private async Task DagitimBitsinAsync(Guid talep)
    {
        for (int deneme = 0; deneme < 60; deneme++)
        {
            await using NpgsqlConnection db = new(ortam.Baglanti);
            await db.OpenAsync();
            await using NpgsqlCommand komut = new(
                "SELECT count(*) FROM leads.outbox_messages WHERE (payload ->> 'LeadId')::uuid = @t AND processed_at IS NOT NULL",
                db);
            komut.Parameters.AddWithValue("t", talep);
            if ((long)(await komut.ExecuteScalarAsync())! > 0)
            {
                return;
            }

            await Task.Delay(500);
        }

        Assert.Fail("talep olayı dağıtılmadı");
    }

    private async Task<Guid> YoneticiKimligiAsync()
    {
        await using NpgsqlConnection db = new(ortam.Baglanti);
        await db.OpenAsync();
        await using NpgsqlCommand komut = new("SELECT id FROM identity.staff WHERE normalized_login_id = lower(@k)", db);
        komut.Parameters.AddWithValue("k", IdentityTestSettings.SeedAdminLoginId);
        return (Guid)(await komut.ExecuteScalarAsync())!;
    }

    private static async Task<HttpClient> EditorAsync(HttpClient yonetici, HttpClient ziyaretci)
    {
        string kimlik = $"gizlilik-editor-{Guid.NewGuid():N}@ornek.com";
        const string Ilk = "ilk-parola-1234";
        HttpResponseMessage acildi = await yonetici.PostAsJsonAsync($"{AdminSurface.RoutePrefix}/staff", new
        {
            displayName = "Gizlilik Editörü",
            loginId = kimlik,
            initialPassword = Ilk,
            role = "content_editor",
            preferredLocale = "tr",
            branchId = (Guid?)null,
        });
        Assert.True(acildi.StatusCode == HttpStatusCode.Created, await acildi.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, (await ziyaretci.PostAsJsonAsync("/api/identity/sessions", new { loginId = kimlik, password = Ilk })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await ziyaretci.PostAsJsonAsync($"{AdminSurface.RoutePrefix}/me/password", new { currentPassword = Ilk, newPassword = Parola })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ziyaretci.PostAsJsonAsync("/api/identity/sessions", new { loginId = kimlik, password = Parola })).StatusCode);
        return ziyaretci;
    }
}
