using System.Net;
using System.Net.Http.Json;
using System.Text;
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

    [Fact(DisplayName = "0032/AC-39, AC-40, AC-42, AC-105 (işaret), AC-109: işaretli talep bırakılır (ve reddedilir), Yönetici ve danışman bütün okumaları yapar (ilansız talep dâhil); hiçbir kayıt ve konsol çıktısı işaret çekirdeğini taşımaz; detail_viewed ve EF komutu görünür; üretim filtreleri korunur")]
    public async Task Akis_IsaretSizmaz()
    {
        // QA 2 Q6, Q7 — konsola doğrudan yazım ve ayrı konsol günlükçüsü de ölçülür. Yakalayıcı Host'tan ÖNCE kurulur:
        // konsol günlükçüsü Console.Out'u kurulduğu anda saklar; sonra kurulsa Host'un kendi konsol çıktısı ölçülmezdi.
        using KonsolYakalayici konsol = new();
        GizlilikYakalayicisi yakalayici = new();
        (HttpClient yonetici, HttpClient ziyaretci, IServiceProvider _) = await ortam.GizlilikHostuAsync(yakalayici);
        Isaretler isaret = Isaretler.Yeni();

        Guid talep = await TalepBirakAsync(yonetici, ziyaretci, isaret);
        // QA 2 Q11 — talep bırakmanın hata dalı: aynı işaretlerle reddedilen istek.
        HttpStatusCode reddedilen = await ReddedilenTalepAsync(yonetici, ziyaretci, isaret);
        await DagitimBitsinAsync(talep);
        // QA 2 Q10 — aracı bulunamayan detay dalı: ilanı olmayan, işaretli talep.
        Guid ilansiz = await TalepVerisi.YazAsync(ortam.Baglanti, ortam.SubeId, iletisim: (isaret.Ad, isaret.Telefon, isaret.Eposta, isaret.Mesaj));

        // Durum kodları SONRA ölçülür: sabotaj bir isteği 500'e düşürse de (S15) kırmızının nedeni sızıntı olmalı.
        HttpStatusCode liste = (await yonetici.GetAsync(Adres(Talepler))).StatusCode;
        HttpStatusCode son = (await yonetici.GetAsync(Adres($"{Talepler}/recent"))).StatusCode;
        HttpResponseMessage detay = await yonetici.GetAsync(Adres($"{Talepler}/{talep}"));
        string detayGovdesi = await detay.Content.ReadAsStringAsync();
        HttpStatusCode ilansizDetay = (await yonetici.GetAsync(Adres($"{Talepler}/{ilansiz}"))).StatusCode;
        HttpStatusCode tanimsiz = (await yonetici.GetAsync(Adres($"{Talepler}?q={isaret.Sorgu}"))).StatusCode;
        HttpStatusCode isaretliKimlik = (await yonetici.GetAsync(Adres($"{Talepler}/{isaret.Kimlik}"))).StatusCode;

        // QA 2 Q16 — Satış Danışmanının dalı.
        HttpClient danisman = await PersonelAsync(yonetici, ziyaretci, "sales_advisor");
        HttpStatusCode danismanListe = (await danisman.GetAsync(Adres(Talepler))).StatusCode;
        HttpStatusCode danismanDetay = (await danisman.GetAsync(Adres($"{Talepler}/{talep}"))).StatusCode;
        HttpStatusCode danismanIlansiz = (await danisman.GetAsync(Adres($"{Talepler}/{ilansiz}"))).StatusCode;

        // QA 2 Q9 — gecikmeli arka plan yazımı ve konsol günlükçüsünün kuyruğu boşalsın.
        await Task.Delay(TimeSpan.FromSeconds(4));
        string konsolMetni = konsol.Metin();

        GizlilikYakalayicisi.Kayit[] kayitlar = [.. yakalayici.Kayitlar];

        // AC-39 — işaret çekirdeği hiçbir yüzde geçmez (QA 2 BULGU-1: büyük/küçük harf, URL ve JSON çözülmüş biçim,
        // yalnız rakamlara indirgenmiş telefon). Kimlik işaretinin ayrı çekirdeği yalnız RequestPath kapsamında
        // geçebilir (AC-105, AP-08).
        string[] sizan =
        [
            .. kayitlar.Where(kayit => isaret.Sizar(kayit.Metin) || isaret.KimlikSizar(kayit.YolsuzMetin)).Select(kayit => kayit.Metin),
            .. ortam.TumKayitlar().Where(isaret.Sizar),
            .. (isaret.Sizar(konsolMetni) || isaret.KimlikSizar(konsolMetni) ? [$"konsol: {konsolMetni}"] : Array.Empty<string>()),
        ];
        Assert.True(sizan.Length == 0, string.Join("\n---\n", sizan));
        // Pozitif kontrol: konsol ölçüsü Host'un kendi konsol günlükçüsünü görüyor (yakalayıcı Host'tan önce kuruldu).
        Assert.Contains("CarGallery", konsolMetni, StringComparison.Ordinal);

        Assert.Equal(
            (HttpStatusCode.UnprocessableEntity, HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.UnprocessableEntity, HttpStatusCode.NotFound),
            (reddedilen, liste, son, detay.StatusCode, ilansizDetay, tanimsiz, isaretliKimlik));
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK), (danismanListe, danismanDetay, danismanIlansiz));
        Assert.Contains(isaret.Eposta, detayGovdesi, StringComparison.Ordinal);

        // AC-40 / AC-42 — pozitif kontrol: aynı yakalayıcı erişim kaydını ve EF komutunu görüyor.
        string yoneticiKimligi = (await YoneticiKimligiAsync()).ToString();
        GizlilikYakalayicisi.Kayit erisim = Assert.Single(
            kayitlar,
            kayit => kayit.Olay.Name == "lead.detail_viewed" && kayit.Metin.Contains($"LeadId={talep}", StringComparison.Ordinal)
                && kayit.Metin.Contains($"StaffId={yoneticiKimligi}", StringComparison.Ordinal));
        Assert.Equal(LogLevel.Information, erisim.Seviye);
        Assert.Contains(kayitlar, kayit => kayit.Kategori == "Microsoft.EntityFrameworkCore.Database.Command");
        // Pozitif kontrol (QA 2): ölçü normalleştirilmiş biçimleri görüyor.
        Assert.True(isaret.Sizar(isaret.Eposta.ToUpperInvariant()));
        Assert.True(isaret.Sizar(Uri.EscapeDataString(isaret.Eposta)));
        Assert.True(isaret.Sizar(System.Text.Json.JsonSerializer.Serialize(new { isaret.Telefon })));
        Assert.True(isaret.Sizar("+90 " + string.Join(' ', isaret.Telefon[3..].Chunk(3).Select(parca => new string(parca)))));
        // QA 2 BULGU-5a — ulusal ve gruplanmış ulusal biçim (R1, R2).
        string ulusal = "0" + isaret.Telefon[3..];
        Assert.True(isaret.Sizar(ulusal));
        Assert.True(isaret.Sizar($"{ulusal[..4]} {ulusal[4..7]} {ulusal[7..9]} {ulusal[9..]}"));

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

    /// <summary>
    /// QA 2 BULGU-1 — işaretler ORTAK bir rastgele çekirdek taşır; ölçü çekirdeği arar. Bu yüzden büyük harfe çevrilmiş,
    /// URL ya da JSON kodlanmış, bölünmüş (soyad, e-postanın yerel kısmı, mesajın başı) değerler de yakalanır. Telefon
    /// rakam olduğu için ayrıca yalnız rakamlara indirgenmiş metinde, ülke kodu olmadan SON 10 HANESİYLE aranır: ulusal
    /// biçim (<c>0532…</c>) ve gruplanmış ulusal biçim (<c>0532 867 43 26</c>) da yakalanır (QA 2 BULGU-5a). Kimlik
    /// işaretinin çekirdeği ayrıdır.
    /// </summary>
    internal sealed record Isaretler(string Cekirdek, string KimlikCekirdegi, string Ad, string Telefon, string Eposta, string Mesaj, string Sorgu, string Kimlik)
    {
        private string TelefonRakamlari => new string([.. Telefon.Where(char.IsAsciiDigit)])[^10..];

        internal static Isaretler Yeni()
        {
            static string Harf() => new([.. Guid.NewGuid().ToString("N")[..10].Select(c => (char)('a' + (Convert.ToInt32(c.ToString(), 16) % 26)))]);
            string cekirdek = Harf();
            string kimlik = Harf();
            string rakam = Random.Shared.Next(1_000_000, 9_999_999).ToString(System.Globalization.CultureInfo.InvariantCulture);
            return new(
                cekirdek,
                kimlik,
                $"Ad{cekirdek} Soyad{cekirdek}",
                $"+90532{rakam}",
                $"{cekirdek}.posta@ornek.com",
                $"{cekirdek} mesaj satiri",
                $"q{cekirdek}",
                $"k{kimlik}");
        }

        internal bool Sizar(string metin) => Biçimler(metin).Any(bicim =>
            bicim.Contains(Cekirdek, StringComparison.OrdinalIgnoreCase)
            || new string([.. bicim.Where(char.IsAsciiDigit)]).Contains(TelefonRakamlari, StringComparison.Ordinal));

        internal bool KimlikSizar(string metin) => Biçimler(metin).Any(bicim => bicim.Contains(KimlikCekirdegi, StringComparison.OrdinalIgnoreCase));

        /// <summary>Metnin kendisi, URL-çözülmüş ve JSON-çözülmüş hâli.</summary>
        private static IEnumerable<string> Biçimler(string metin)
        {
            yield return metin;
            yield return System.Net.WebUtility.UrlDecode(metin);
            string? json = null;
            try
            {
                json = System.Text.RegularExpressions.Regex.Unescape(metin);
            }
            catch (ArgumentException)
            {
            }

            if (json is not null)
            {
                yield return json;
            }
        }
    }

    /// <summary>
    /// QA 2 Q6, Q7 — test boyunca <c>Console.Out</c> ve <c>Console.Error</c> yalnız tampona yazılır.
    ///
    /// <para><b>Asıl yazıcıya iletmez (kilitlenme, CI'da 2 sa asılı kaldı):</b> <c>Console.SetOut</c> yazıcıyı
    /// <c>SyncTextWriter</c>'a sarar ve Unix'te konsol akışı yazarken <c>lock (Console.Out)</c> alır. İletseydi
    /// yakalayıcıyı saklamış günlükçü <c>Sync(Catal) → Sync(asıl)</c>, asılı saklamış günlükçü
    /// <c>Sync(asıl) → lock(Console.Out = Sync(Catal))</c> sırasıyla kilit alır: iki iş parçacığı birbirini bekler.
    /// Çatal başka kilit almaz.</para>
    ///
    /// <para>Bırakıldıktan sonra gelen yazımlar (çatalı saklamış günlükçüler) atılır; tampon büyümez.</para>
    /// </summary>
    private sealed class KonsolYakalayici : IDisposable
    {
        private readonly TextWriter asilCikti = Console.Out;
        private readonly TextWriter asilHata = Console.Error;
        private readonly Tampon tampon = new();

        internal KonsolYakalayici()
        {
            Console.SetOut(new Catal(tampon));
            Console.SetError(new Catal(tampon));
        }

        internal string Metin() => tampon.Metin();

        public void Dispose()
        {
            Console.SetOut(asilCikti);
            Console.SetError(asilHata);
            tampon.Kapat();
        }

        private sealed class Tampon
        {
            private readonly StringBuilder metin = new();
            private bool kapali;

            internal void Ekle(string? deger)
            {
                lock (metin)
                {
                    if (!kapali)
                    {
                        metin.Append(deger);
                    }
                }
            }

            internal string Metin()
            {
                lock (metin)
                {
                    return metin.ToString();
                }
            }

            internal void Kapat()
            {
                lock (metin)
                {
                    kapali = true;
                }
            }
        }

        private sealed class Catal(Tampon tampon) : TextWriter
        {
            public override Encoding Encoding => Encoding.UTF8;

            public override void Write(char value) => tampon.Ekle(value.ToString());

            public override void Write(string? value) => tampon.Ekle(value);

            public override void Write(char[] buffer, int index, int count) => tampon.Ekle(new string(buffer, index, count));

            public override void WriteLine(string? value) => tampon.Ekle(value + NewLine);
        }
    }

    internal sealed class AtanAracSorgusu : IListingVehicleQueries
    {
        public Task<Guid?> FindVehicleIdAsync(Guid listingId, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("araç okuması düştü");
    }

    private static Uri Adres(string yol) => new(yol, UriKind.Relative);

    /// <summary>QA 2 Q11 — aynı işaretlerle, kabul edilmeyen tiple (`trade_in`) reddedilen talep: hata dalı da koşar.</summary>
    private static async Task<HttpStatusCode> ReddedilenTalepAsync(HttpClient yonetici, HttpClient ziyaretci, Isaretler isaret)
    {
        _ = yonetici;
        HttpRequestMessage istek = new(HttpMethod.Post, Adres("/api/leads"))
        {
            Content = JsonContent.Create(new
            {
                listingSlug = $"yok-{isaret.Cekirdek}",
                leadType = "trade_in",
                locale = "tr",
                fullName = isaret.Ad,
                phone = isaret.Telefon,
                email = isaret.Eposta,
                message = isaret.Mesaj,
                consentGiven = true,
            }),
        };
        istek.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString("N"));
        return (await ziyaretci.SendAsync(istek)).StatusCode;
    }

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

    private static Task<HttpClient> EditorAsync(HttpClient yonetici, HttpClient ziyaretci) =>
        PersonelAsync(yonetici, ziyaretci, "content_editor");

    /// <summary>Gizlilik Host'unda yeni personel; ziyaretçi istemcisi onun oturumuna geçer.</summary>
    private static async Task<HttpClient> PersonelAsync(HttpClient yonetici, HttpClient ziyaretci, string rol)
    {
        string kimlik = $"gizlilik-{rol}-{Guid.NewGuid():N}@ornek.com";
        const string Ilk = "ilk-parola-1234";
        HttpResponseMessage acildi = await yonetici.PostAsJsonAsync($"{AdminSurface.RoutePrefix}/staff", new
        {
            displayName = "Gizlilik Editörü",
            loginId = kimlik,
            initialPassword = Ilk,
            role = rol,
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
