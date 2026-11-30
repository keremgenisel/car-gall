using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using CarGallery.Modules.Identity.Contracts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using Xunit.Abstractions;

namespace CarGallery.Host.Tests;

/// <summary>
/// `0033` **D12** — silinen bilgi sistemin kendi saklama yerlerinin HİÇBİRİNDE kalmaz: veritabanının herhangi bir
/// şeması ve tablosu, sistem günlüğü, yanıtlar. Ölçü gerçek akışı yürür (talep → outbox → kuyruğa girmiş iletiler →
/// silme → kuyruk) ve şemayı çalışma anında okur (<see cref="VeritabaniTaramasi"/>).
///
/// <para><b>Ortam</b> (P5): <see cref="SessizKuyrukOrtami"/> — kendi konteyneri; Leads'in outbox dağıtıcısı ve bildirim
/// kuyruğu bütün Host'larda kapalı. Akış adımlarını test, ilgili hizmeti AÇIK bir Host başlatıp işini bitirince
/// bırakarak işletir. Eşi (<see cref="ArkaPlanAcikken_NormalAkisDagitir"/>) hizmetler açıkken normal akışın dağıttığını
/// gösterir: kaldırma bir şeyi gizlemiyor.</para>
///
/// <para><b>İşaretler koşuya özgüdür</b> (B8) ve yalnız ASCII'dir (B4); maske parçaları (telefonun son yedi hanesi,
/// e-postanın yerel kısmı, alan adı) kendi başına işaret taşır.</para>
/// </summary>
public sealed class TalepSilmeKapisiTests(SessizKuyrukOrtami ortam, ITestOutputHelper cikti) : IClassFixture<SessizKuyrukOrtami>
{
    private const string Talepler = $"{AdminSurface.RoutePrefix}/leads";

    [Fact(DisplayName = "0033/AC-25, AC-26, AC-27, AC-33–AC-36, AC-67, AC-69: işlenmiş talep ve kuyrukta bekleyen talep → silme → kuyruk; silmeden sonra hiçbir şema, tablo, günlük satırı ve yanıt işaret, maske parçası ya da özet taşımaz; bekleyen ziyaretçi iletisi kanal yok diye düşer, galeri bildirimi işaretsiz gider; pozitif kontroller aynı koşuda")]
    public async Task Akis_HicbirYerdeKalmaz()
    {
        Isaretler isaret = Isaretler.Yeni();
        await using YakalayanSmtp smtp = YakalayanSmtp.Baslat();
        GizlilikYakalayicisi yakalayici = new();
        (HttpClient yonetici, HttpClient ziyaretci, IServiceProvider _) = await ortam.GizlilikHostuAsync(yakalayici);

        string smtpPortu = smtp.Port.ToString(System.Globalization.CultureInfo.InvariantCulture);

        // 1. ÖNCEKİ talep (D12 adım 1–2): outbox ve kuyruk BİTENE kadar işletilir; ziyaretçi iletisi silmeden önce
        // taşıyıcıya gider. Silmeden önce işlenmiş bir iletinin izi (A16 gibi) de taramaya girer.
        Isaretler onceki = Isaretler.Yeni();
        (Guid oncekiTalep, _, _) = await TalepBirakAsync(yonetici, ziyaretci, onceki);
        await using (WebApplicationFactory<Program> tam = ortam.ArkaPlanliHost(
            BaglamaOrtami.ArkaPlan.LeadsOutbox | BaglamaOrtami.ArkaPlan.BildirimKuyrugu,
            yakalayici,
            ek: builder => builder.UseSetting("Notifications:Smtp:Port", smtpPortu)))
        {
            await BekleAsync($"SELECT count(*) FROM notifications.messages WHERE lead_id = '{oncekiTalep}' AND completed_at IS NOT NULL", 2);
        }

        Assert.Contains(smtp.Alicilar, alici => alici.Contains(onceki.Eposta, StringComparison.OrdinalIgnoreCase));
        int oncekiGovdeler = smtp.Govdeler.Count;

        // 1b. BEKLEYEN talep (AC-25): işaretli dört değer. Outbox dağıtıcısı kapalı: olay yalnız yazılır.
        (Guid talep, string anahtar, object govde) = await TalepBirakAsync(yonetici, ziyaretci, isaret);

        // 2. Outbox işletilir: iki ileti kuyruğa girer (galeri + ziyaretçi); kuyruk kapalı kalır.
        await using (WebApplicationFactory<Program> outbox = ortam.ArkaPlanliHost(BaglamaOrtami.ArkaPlan.LeadsOutbox, yakalayici))
        {
            await BekleAsync($"SELECT count(*) FROM notifications.messages WHERE lead_id = '{talep}'", 2);
        }

        Assert.Equal(2L, await SayAsync($"SELECT count(*) FROM notifications.messages WHERE lead_id = '{talep}' AND completed_at IS NULL"));

        // 3. Pozitif kontrol (AC-34): silmeden ÖNCE tarama leads.leads'te tam dört kolonda eşleşme bulur.
        string[] belirtecler = [.. isaret.Belirtecler, .. onceki.Belirtecler];
        byte[][] hamBaytlar = [.. isaret.HamBaytlar, .. onceki.HamBaytlar];
        bool Sizar(string metin) => isaret.Sizar(metin) || onceki.Sizar(metin);
        VeritabaniTaramasi.Sonuc once = await VeritabaniTaramasi.TaraAsync(ortam.Baglanti, belirtecler, hamBaytlar);
        cikti.WriteLine($"silmeden önce: {once.Semalar.Count} şema ({string.Join(", ", once.Semalar)}), {once.TabloSayisi} tablo, {once.KolonSayisi} taranan kolon");
        foreach ((string kolon, string belirtec) in once.Eslesmeler)
        {
            cikti.WriteLine($"  önce: {kolon} ← {belirtec}");
        }

        Assert.Equal(
            ["leads.leads.email", "leads.leads.full_name", "leads.leads.message", "leads.leads.phone"],
            once.Eslesmeler.Select(e => e.Kolon).Distinct().Order(StringComparer.Ordinal));
        Assert.Contains("leads", once.Semalar);
        Assert.Contains("notifications", once.Semalar);
        Assert.Contains("identity", once.Semalar);
        Assert.Empty(once.Taranmayanlar);

        // 4. Silme (önce işlenmiş talep, sonra bekleyen). Yanıt gövdesi ve başlıkları (AC-36).
        Assert.Equal(HttpStatusCode.NoContent, (await yonetici.PostAsync(Adres($"{Talepler}/{oncekiTalep}/anonymize"), null)).StatusCode);
        HttpResponseMessage silme = await yonetici.PostAsync(Adres($"{Talepler}/{talep}/anonymize"), null);
        Assert.Equal(HttpStatusCode.NoContent, silme.StatusCode);
        string silmeYaniti = $"{silme.Headers}{silme.Content.Headers}{await silme.Content.ReadAsStringAsync()}";
        int sinir = yakalayici.Kayitlar.Count;

        // 5. Silmeden sonraki akış (AC-67): detay, liste, son talepler, kuyruk, tekrarlanan talep, ikinci silme,
        // işaretli kimlikle silme (AC-69).
        HttpResponseMessage detay = await yonetici.GetAsync(Adres($"{Talepler}/{talep}"));
        Assert.Equal(HttpStatusCode.OK, detay.StatusCode);
        string detayYaniti = $"{detay.Headers}{detay.Content.Headers}{await detay.Content.ReadAsStringAsync()}";
        Assert.Equal(HttpStatusCode.OK, (await yonetici.GetAsync(Adres(Talepler))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await yonetici.GetAsync(Adres($"{Talepler}/recent"))).StatusCode);

        await using (WebApplicationFactory<Program> kuyruk = ortam.ArkaPlanliHost(
            BaglamaOrtami.ArkaPlan.BildirimKuyrugu,
            yakalayici,
            ek: builder => builder.UseSetting("Notifications:Smtp:Port", smtpPortu)))
        {
            await BekleAsync($"SELECT count(*) FROM notifications.messages WHERE lead_id = '{talep}' AND completed_at IS NOT NULL", 2);
        }

        HttpResponseMessage tekrar = await TekrarAsync(ziyaretci, anahtar, govde);
        Assert.True(tekrar.IsSuccessStatusCode, await tekrar.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Conflict, (await yonetici.PostAsync(Adres($"{Talepler}/{talep}/anonymize"), null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await yonetici.PostAsync(Adres($"{Talepler}/{isaret.Kimlik}/anonymize"), null)).StatusCode);

        // AC-25 — bekleyen ziyaretçi iletisi kanal yok diye düştü; taşıyıcı ziyaretçi adresine hiç bağlanmadı.
        Assert.Equal(
            (3, "notification.no_channel"),
            await IletiAsync(talep, "lead.received.visitor"));
        Assert.DoesNotContain(smtp.Alicilar, alici => isaret.Sizar(alici));

        // AC-26 — galeri bildirimi gitti; taşıyıcıya giden konu ve gövde işaretsiz (MIME çözülmüş hâliyle).
        Assert.Equal(2, (await IletiAsync(talep, "lead.received.gallery")).Durum);
        string[] giden = [.. smtp.Govdeler.Skip(oncekiGovdeler).Select(Coz)];
        Assert.NotEmpty(giden);
        Assert.DoesNotContain(giden, isaret.Sizar);

        // AC-27 — aynı anahtarla tekrar yeni kayıt üretmedi; silinmiş satır boş kaldı.
        Assert.Equal(1L, await SayAsync($"SELECT count(*) FROM leads.leads WHERE idempotency_key = '{anahtar}'"));
        Assert.Equal(1L, await SayAsync($"SELECT count(*) FROM leads.leads WHERE id = '{talep}' AND full_name IS NULL AND phone IS NULL AND email IS NULL AND message IS NULL"));

        // AC-33 — veritabanı: 0 eşleşme; taranmayan metin benzeri tür yok.
        VeritabaniTaramasi.Sonuc sonra = await VeritabaniTaramasi.TaraAsync(ortam.Baglanti, belirtecler, hamBaytlar);
        Assert.True(sonra.Eslesmeler.Count == 0, string.Join("\n", sonra.Eslesmeler.Select(e => $"{e.Kolon} ← {e.Belirteç}")));
        Assert.Empty(sonra.Taranmayanlar);

        // AC-36 — yanıtlar.
        Assert.False(Sizar(silmeYaniti), silmeYaniti);
        Assert.False(Sizar(detayYaniti), detayYaniti);

        // AC-35, AC-67, AC-69 — günlük, iki pencere ayrı raporlanır. Kişisel işaretler her yerde (kapsamlar dâhil);
        // kimlik işareti istek kapsamının RequestPath'i dışında.
        GizlilikYakalayicisi.Kayit[] kayitlar = [.. yakalayici.Kayitlar];
        GizlilikYakalayicisi.Kayit[] sonraki = [.. kayitlar.Skip(sinir)];
        cikti.WriteLine($"günlük: akış {kayitlar.Length} kayıt, silmeden sonra {sonraki.Length} kayıt");
        string[] sizan =
        [
            .. kayitlar.Where(kayit => Sizar(kayit.Metin) || kayit.YolsuzMetin.Contains(isaret.KimlikCekirdegi, StringComparison.OrdinalIgnoreCase))
                .Select(kayit => kayit.Metin),
            .. ortam.TumKayitlar().Where(Sizar),
        ];
        Assert.True(sizan.Length == 0, string.Join("\n---\n", sizan));

        // Pozitif kontroller: yakalayıcı silme satırını, EF komutunu ve silmeden sonraki pencerede kayıt görüyor; ölçü
        // normalleştirilmiş biçimleri görüyor.
        Assert.Contains(kayitlar, kayit => kayit.Olay.Name == "lead.anonymized");
        Assert.Contains(kayitlar, kayit => kayit.Kategori == "Microsoft.EntityFrameworkCore.Database.Command");
        Assert.NotEmpty(sonraki);
        Assert.Contains(sonraki, kayit => kayit.Kategori == "Microsoft.EntityFrameworkCore.Database.Command");
        Assert.True(isaret.Sizar(isaret.Eposta.ToUpperInvariant()));
        Assert.True(isaret.Sizar(Uri.EscapeDataString(isaret.Eposta)));
        Assert.True(isaret.Sizar("0" + isaret.Telefon[3..]));
        // AC-69 — kimlik işareti RequestPath kapsamı dışında aranır (yukarıda). Ölçüldü: üretim Host'unda istek kapsamı
        // hiç kurulmuyor (`Microsoft.AspNetCore.Hosting.Diagnostics` bastırılmış, `0032` AC-109); işaretli kimlik
        // RequestPath dâhil HİÇBİR kayıtta yok. Kişisel işaretlerin kapsamda yakalandığının pozitif kontrolü A18'dir.
        Assert.DoesNotContain(yakalayici.Kayitlar, kayit => kayit.Metin.Contains(isaret.KimlikCekirdegi, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// P5 eşi — aynı ortamda, arka plan hizmetleri AÇIK bir Host'ta normal akış dağıtır: talep → iki ileti → kuyruk
    /// işler. Kaldırmanın bir şeyi gizlemediğini gösterir. Host test sonunda bırakılır.
    /// </summary>
    [Fact(DisplayName = "0033/P5 (eş): arka plan hizmetleri açıkken talep olayı dağıtılır, iki ileti kuyruğa girer ve kuyruk onları sonuçlandırır")]
    public async Task ArkaPlanAcikken_NormalAkisDagitir()
    {
        await using YakalayanSmtp smtp = YakalayanSmtp.Baslat();
        Isaretler isaret = Isaretler.Yeni();
        GizlilikYakalayicisi yakalayici = new();
        (HttpClient yonetici, HttpClient ziyaretci, IServiceProvider _) = await ortam.GizlilikHostuAsync(yakalayici);
        (Guid talep, _, _) = await TalepBirakAsync(yonetici, ziyaretci, isaret);

        await using (WebApplicationFactory<Program> acik = ortam.ArkaPlanliHost(
            BaglamaOrtami.ArkaPlan.LeadsOutbox | BaglamaOrtami.ArkaPlan.BildirimKuyrugu,
            ek: builder => builder.UseSetting("Notifications:Smtp:Port", smtp.Port.ToString(System.Globalization.CultureInfo.InvariantCulture))))
        {
            await BekleAsync($"SELECT count(*) FROM notifications.messages WHERE lead_id = '{talep}' AND completed_at IS NOT NULL", 2);
        }

        Assert.Equal(2, (await IletiAsync(talep, "lead.received.visitor")).Durum);
        Assert.Contains(smtp.Alicilar, alici => alici.Contains(isaret.Eposta, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// AC-72, AC-73 (B4) — tarayıcının kendi pozitif kontrolü, AYRI bir veritabanında (P6): burada açılan
    /// <c>tsvector</c>/<c>xml</c> kolonu ana taramanın "taranmayan tür 0" ölçüsünü paralel koşuda bozmasın.
    /// </summary>
    [Fact(DisplayName = "0033/AC-72, AC-73: tarayıcı citext, text[], metin temelli DOMAIN, jsonb ve bytea kolonlarını bulur; JSON-kaçışlı ve URL-kodlu hâli text'te, hex ve ham bayt hâli bytea'da bulur; tsvector/xml kolonu taranmayan tür olarak sayılır")]
    public async Task Tarayici_TurleriBulur()
    {
        Isaretler isaret = Isaretler.Yeni();
        string ad = $"tarama_{Guid.NewGuid():N}";
        await using (NpgsqlConnection ana = new(ortam.Baglanti))
        {
            await ana.OpenAsync();
            await using NpgsqlCommand olustur = new($"CREATE DATABASE {ad}", ana);
            await olustur.ExecuteNonQueryAsync();
        }

        string baglanti = new NpgsqlConnectionStringBuilder(ortam.Baglanti) { Database = ad }.ConnectionString;
        await using NpgsqlConnection db = new(baglanti);
        await db.OpenAsync();
        await using (NpgsqlCommand kur = new(
            """
            CREATE EXTENSION IF NOT EXISTS citext;
            CREATE SCHEMA olcu;
            CREATE DOMAIN olcu.eposta_alani AS text;
            CREATE TABLE olcu.turler (
                c citext, dizi text[], alan olcu.eposta_alani, j jsonb, b bytea, ozet bytea, kacisli text, kodlu text, sayi integer);
            INSERT INTO olcu.turler VALUES (@e, ARRAY['x', @e], @e, jsonb_build_object('e', @e), convert_to(@e, 'UTF8'), @ozet, @kacisli, @kodlu, 1);
            """,
            db))
        {
            kur.Parameters.AddWithValue("e", isaret.Eposta);
            kur.Parameters.AddWithValue("ozet", SHA256.HashData(Encoding.UTF8.GetBytes(isaret.Eposta.ToLowerInvariant())));
            // JSON-kaçışlı hâl: `@` metinde `@` olarak durur (serileştiricinin kaçışını taklit eden ham metin).
            kur.Parameters.AddWithValue("kacisli", "{\"e\":\"" + isaret.Eposta.Replace("@", "\\u0040", StringComparison.Ordinal) + "\"}");
            kur.Parameters.AddWithValue("kodlu", $"https://ornek.com/?e={Uri.EscapeDataString(isaret.Eposta)}");
            await kur.ExecuteNonQueryAsync();
        }

        // Ölçülecek her türün kendi belirteci: tam e-posta yalnız düz türlerde, kodlu hâller yalnız kendi kolonlarında.
        VeritabaniTaramasi.Sonuc sonuc = await VeritabaniTaramasi.TaraAsync(baglanti, isaret.Belirtecler, isaret.HamBaytlar);
        string[] kolonlar = [.. sonuc.Eslesmeler.Select(e => e.Kolon).Distinct().Order(StringComparer.Ordinal)];
        Assert.Equal(
            ["olcu.turler.alan", "olcu.turler.b", "olcu.turler.c", "olcu.turler.dizi", "olcu.turler.j", "olcu.turler.kacisli", "olcu.turler.kodlu", "olcu.turler.ozet"],
            kolonlar);
        Assert.Contains(sonuc.Eslesmeler, e => e.Kolon == "olcu.turler.b" && e.Belirteç.EndsWith("(bytea hex)", StringComparison.Ordinal));
        Assert.Contains(sonuc.Eslesmeler, e => e.Kolon == "olcu.turler.ozet" && e.Belirteç.EndsWith("(ham bayt)", StringComparison.Ordinal));
        Assert.Contains(sonuc.Eslesmeler, e => e.Kolon == "olcu.turler.kacisli" && e.Belirteç.Contains("\\u0040", StringComparison.Ordinal));
        Assert.Contains(sonuc.Eslesmeler, e => e.Kolon == "olcu.turler.kodlu" && e.Belirteç.Contains("%40", StringComparison.Ordinal));
        Assert.Empty(sonuc.Taranmayanlar);

        await using (NpgsqlCommand ekle = new("ALTER TABLE olcu.turler ADD COLUMN arama tsvector", db))
        {
            await ekle.ExecuteNonQueryAsync();
        }

        Assert.Equal(["olcu.turler.arama"], (await VeritabaniTaramasi.TaraAsync(baglanti, isaret.Belirtecler, isaret.HamBaytlar)).Taranmayanlar);

        await using (NpgsqlCommand ekle = new("ALTER TABLE olcu.turler ADD COLUMN belge xml", db))
        {
            await ekle.ExecuteNonQueryAsync();
        }

        Assert.Equal(2, (await VeritabaniTaramasi.TaraAsync(baglanti, isaret.Belirtecler, isaret.HamBaytlar)).Taranmayanlar.Count);
    }

    /// <summary>
    /// QA 2 BULGU-1 — P0–P9: QA 2'nin saklama biçimleri, gerçek işaretlerle, AYRI bir veritabanında, her biri kendi
    /// tablosunda. P8 (gzip'lenmiş bytea) bilinen sınırdır (D12 notu, AP-08): bulunmaz ve bu iddia edilir. P9'un
    /// <c>oid</c> kolonu (içerik <c>pg_largeobject</c>'te) taranmayan tür olarak raporlanır.
    /// </summary>
    [Fact(DisplayName = "0033 QA 2 BULGU-1 (P0–P9, n2, n3, n5): düz e-posta, gruplanmış ve ulusal telefon, JSON'un Base64'ü, e-posta özetinin Base64'ü, telefon rakamlarının SHA-256'sı, MD5 (Gravatar), bileşik tür, büyük harfli e-postanın Base64'ü (n2), e-postanın SHA-1'i (n3) ve baytlarının onaltılık metni (n5) bulunur; gzip'li bytea bilinen sınır; büyük nesne oid kolonu taranmayan tür")]
    public async Task Tarayici_QaBicimleri()
    {
        Isaretler isaret = Isaretler.Yeni();
        string ad = $"qa2_{Guid.NewGuid():N}";
        await using (NpgsqlConnection ana = new(ortam.Baglanti))
        {
            await ana.OpenAsync();
            await using NpgsqlCommand olustur = new($"CREATE DATABASE {ad}", ana);
            await olustur.ExecuteNonQueryAsync();
        }

        string baglanti = new NpgsqlConnectionStringBuilder(ortam.Baglanti) { Database = ad }.ConnectionString;
        string tel = isaret.Telefon;
        string ulusal = "0" + tel[3..];
        string rakamlar = new([.. tel.Where(char.IsAsciiDigit)]);
        string kucuk = isaret.Eposta.ToLowerInvariant();
        string json = JsonSerializer.Serialize(new { email = isaret.Eposta });
        byte[] gzip;
        using (MemoryStream hedef = new())
        {
            using (System.IO.Compression.GZipStream sikistir = new(hedef, System.IO.Compression.CompressionLevel.Optimal))
            {
                sikistir.Write(Encoding.UTF8.GetBytes(json));
            }

            gzip = hedef.ToArray();
        }

        (string Tablo, string Kolon, object Deger)[] bicimler =
        [
            ("p0", "text", isaret.Eposta),
            ("p1", "text", $"{tel[..3]} {tel[3..6]} {tel[6..9]} {tel[9..11]} {tel[11..]}"),
            ("p2", "text", $"{ulusal[..4]} {ulusal[4..7]} {ulusal[7..9]} {ulusal[9..]}"),
            ("p3", "text", Convert.ToBase64String(Encoding.UTF8.GetBytes(json))),
            ("p4", "text", Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(kucuk)))),
            ("p5", "text", Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(rakamlar)))),
            ("p6", "text", Convert.ToHexStringLower(MD5.HashData(Encoding.UTF8.GetBytes(isaret.Eposta.Trim().ToLowerInvariant())))),
            ("p8", "bytea", gzip),
            ("n2", "text", Convert.ToBase64String(Encoding.UTF8.GetBytes(isaret.Eposta.ToUpperInvariant()))),
            ("n3", "text", Convert.ToHexStringLower(SHA1.HashData(Encoding.UTF8.GetBytes(kucuk)))),
            ("n5", "text", Convert.ToHexString(Encoding.UTF8.GetBytes(isaret.Eposta))),
        ];

        await using NpgsqlConnection db = new(baglanti);
        await db.OpenAsync();
        await using (NpgsqlCommand sema = new("CREATE SCHEMA p; CREATE TYPE p.kisi AS (eposta text, ad text);", db))
        {
            await sema.ExecuteNonQueryAsync();
        }

        foreach ((string tablo, string kolon, object deger) in bicimler)
        {
            await using NpgsqlCommand komut = new($"CREATE TABLE p.{tablo} (deger {kolon}); INSERT INTO p.{tablo} VALUES (@d)", db);
            komut.Parameters.AddWithValue("d", deger);
            await komut.ExecuteNonQueryAsync();
        }

        await using (NpgsqlCommand p7 = new("CREATE TABLE p.p7 (k p.kisi); INSERT INTO p.p7 VALUES (ROW(@e, 'x')::p.kisi)", db))
        {
            p7.Parameters.AddWithValue("e", isaret.Eposta);
            await p7.ExecuteNonQueryAsync();
        }

        await using (NpgsqlCommand p9 = new("CREATE TABLE p.p9 (nesne oid); INSERT INTO p.p9 VALUES (lo_from_bytea(0, convert_to(@e, 'UTF8')))", db))
        {
            p9.Parameters.AddWithValue("e", isaret.Eposta);
            await p9.ExecuteNonQueryAsync();
        }

        VeritabaniTaramasi.Sonuc sonuc = await VeritabaniTaramasi.TaraAsync(baglanti, isaret.Belirtecler, isaret.HamBaytlar);
        foreach ((string kolon, string belirtec) in sonuc.Eslesmeler)
        {
            cikti.WriteLine($"  {kolon} ← {belirtec}");
        }

        string[] bulunan = [.. sonuc.Eslesmeler.Select(e => e.Kolon.Split('.')[1]).Distinct().Order(StringComparer.Ordinal)];
        Assert.Equal(["n2", "n3", "n5", "p0", "p1", "p2", "p3", "p4", "p5", "p6", "p7"], bulunan);
        Assert.DoesNotContain("p8", bulunan);
        Assert.Equal(["p.p9.nesne"], sonuc.Taranmayanlar);
    }

    // ---------------------------------------------------------------- işaretler

    /// <summary>
    /// Koşuya özgü, yalnız ASCII işaretler (B4, B8). Çekirdek ad, e-posta (yerel kısım ve alan adı) ve mesajda; telefonun
    /// son yedi hanesi koşudan türetilir. Kimlik işareti ayrı çekirdek taşır (AC-69).
    /// </summary>
    internal sealed record Isaretler(string Cekirdek, string KimlikCekirdegi, string Ad, string Telefon, string Eposta, string Mesaj)
    {
        internal string Kimlik => $"k{KimlikCekirdegi}";

        internal static Isaretler Yeni()
        {
            static string Harf() => new([.. RandomNumberGenerator.GetBytes(10).Select(b => (char)('a' + (b % 26)))]);
            string c = Harf();
            string yedi = RandomNumberGenerator.GetInt32(1_000_000, 9_999_999).ToString(System.Globalization.CultureInfo.InvariantCulture);
            return new(c, Harf(), $"Ad{c} Soyad{c}", $"+90532{yedi}", $"{c}.posta@{c}.isaret.example", $"{c} birinci satir\nikinci satir {c}");
        }

        private string SonYedi => Telefon[^7..];

        private string SonDort => Telefon[^4..];

        private string YerelKisim => Eposta[..Eposta.IndexOf('@', StringComparison.Ordinal)];

        private string AlanAdi => Eposta[(Eposta.IndexOf('@', StringComparison.Ordinal) + 1)..];

        /// <summary>
        /// Aranan bütün biçimler: dört değer, çekirdek, maske parçaları (son 7 hane, yerel kısım, alan adı; maske
        /// desenli son 4 hane <c>*1234</c>), e-postanın (küçük harf) ve telefonun SHA-256 onaltılık özeti, JSON-kaçışlı,
        /// URL-kodlu, Base64 ve ters çevrilmiş hâller; telefonun rakamları (sayı kolonu).
        /// </summary>
        internal IReadOnlyCollection<string> Belirtecler
        {
            get
            {
                string[] degerler = [Ad, Telefon, Eposta, Mesaj, .. Mesaj.Split('\n'), Cekirdek, SonYedi, YerelKisim, AlanAdi];
                string[] ozetler = [Ozet(Eposta.ToLowerInvariant()), Ozet(Telefon)];
                return
                [
                    .. degerler,
                    .. ozetler,
                    $"*{SonDort}",
                    $"•{SonDort}",
                    new string([.. Telefon.Where(char.IsAsciiDigit)]),
                    // QA 2 BULGU-1 (c) — türetilmiş belirteçler: küçük harfli e-postanın SHA-256'sı Base64, MD5 (Gravatar),
                    // telefon rakamlarının SHA-256'sı (+ olmadan); yalnız rakamlarda son 10 hane.
                    Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(Eposta.ToLowerInvariant()))),
                    Convert.ToHexStringLower(MD5.HashData(Encoding.UTF8.GetBytes(Eposta.Trim().ToLowerInvariant()))),
                    Ozet(new string([.. Telefon.Where(char.IsAsciiDigit)])),
                    Telefon[^10..],
                    // QA 2 yeniden denetim n2, n3, n5 — büyük harfli e-postanın Base64'ü, küçük harfli e-postanın SHA-1'i,
                    // e-postanın UTF-8 baytlarının onaltılık METNİ. Liste sayımlıdır (D12 notu): listede olmayan türetme
                    // biçimi bilinçli sınırdır.
                    Convert.ToBase64String(Encoding.UTF8.GetBytes(Eposta.ToUpperInvariant())),
                    Convert.ToHexStringLower(SHA1.HashData(Encoding.UTF8.GetBytes(Eposta.ToLowerInvariant()))),
                    Convert.ToHexStringLower(Encoding.UTF8.GetBytes(Eposta)),
                    .. degerler.SelectMany(KaymaliBase64),
                    .. degerler.Select(d => Convert.ToBase64String(Encoding.UTF8.GetBytes(d))),
                    .. degerler.Select(d => new string([.. d.Reverse()])),
                    .. degerler.Select(JsonKacisli),
                    .. degerler.Select(d => d.Replace("@", "\\u0040", StringComparison.Ordinal).Replace("+", "\\u002B", StringComparison.Ordinal)),
                    .. degerler.Select(Uri.EscapeDataString),
                ];
            }
        }

        /// <summary>Ham bayt hâlleri: SHA-256 özetleri (A27).</summary>
        internal IReadOnlyCollection<byte[]> HamBaytlar =>
            [SHA256.HashData(Encoding.UTF8.GetBytes(Eposta.ToLowerInvariant())), SHA256.HashData(Encoding.UTF8.GetBytes(Telefon))];

        /// <summary>Günlük ve yanıt ölçüsü: her biçim büyük/küçük harf duyarsız; telefon ayrıca rakamlara indirgenmiş metinde (son 10 hane).</summary>
        internal bool Sizar(string metin) =>
            Belirtecler.Any(belirtec => metin.Contains(belirtec, StringComparison.OrdinalIgnoreCase))
            || new string([.. metin.Where(char.IsAsciiDigit)]).Contains(Telefon[^10..], StringComparison.Ordinal);

        private static string Ozet(string deger) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(deger)));

        /// <summary>
        /// QA 2 P3 — değer daha büyük bir metnin içinde Base64'lenirse (ör. <c>{"email":"…"}</c>) karakterleri değerin
        /// 3 baytlık hizasına göre değişir. Üç hizanın her biri için, yalnız değerin baytlarına bağlı orta kısım belirteç
        /// olur: baştaki ve sondaki karışık 4'lü gruplar atılır.
        /// </summary>
        private static IEnumerable<string> KaymaliBase64(string deger)
        {
            byte[] baytlar = Encoding.UTF8.GetBytes(deger);
            for (int kayma = 0; kayma < 3; kayma++)
            {
                string kodlu = Convert.ToBase64String([.. new byte[kayma], .. baytlar]);
                int bas = kayma == 0 ? 0 : 4;
                if (kodlu.Length - 4 - bas >= 12)
                {
                    yield return kodlu[bas..^4];
                }
            }
        }

        private static string JsonKacisli(string deger) => JsonSerializer.Serialize(deger, new JsonSerializerOptions { Encoder = JavaScriptEncoder.Default }).Trim('"');
    }

    // ---------------------------------------------------------------- yardımcılar

    private async Task<(Guid Talep, string Anahtar, object Govde)> TalepBirakAsync(HttpClient yonetici, HttpClient ziyaretci, Isaretler isaret)
    {
        (_, _, string slug) = await TalepVerisi.YayindaIlanSlugAsync(yonetici, ortam.Baglanti, ortam.SubeId);
        object govde = new
        {
            listingSlug = slug,
            leadType = "information_request",
            locale = "tr",
            fullName = isaret.Ad,
            phone = isaret.Telefon,
            email = isaret.Eposta,
            message = isaret.Mesaj,
            consentGiven = true,
        };
        string anahtar = Guid.NewGuid().ToString("N");
        HttpResponseMessage yanit = await TekrarAsync(ziyaretci, anahtar, govde);
        string metin = await yanit.Content.ReadAsStringAsync();
        Assert.True(yanit.StatusCode == HttpStatusCode.Created, metin);
        return (JsonDocument.Parse(metin).RootElement.GetProperty("leadId").GetGuid(), anahtar, govde);
    }

    private static Task<HttpResponseMessage> TekrarAsync(HttpClient ziyaretci, string anahtar, object govde)
    {
        HttpRequestMessage istek = new(HttpMethod.Post, Adres("/api/leads")) { Content = JsonContent.Create(govde) };
        istek.Headers.Add("Idempotency-Key", anahtar);
        return ziyaretci.SendAsync(istek);
    }

    private async Task<(int Durum, string? Kod)> IletiAsync(Guid talep, string sablon)
    {
        await using NpgsqlConnection db = new(ortam.Baglanti);
        await db.OpenAsync();
        await using NpgsqlCommand komut = new("SELECT status, failure_code FROM notifications.messages WHERE lead_id = @t AND template_key = @s", db);
        komut.Parameters.AddWithValue("t", talep);
        komut.Parameters.AddWithValue("s", sablon);
        await using NpgsqlDataReader okuyucu = await komut.ExecuteReaderAsync();
        Assert.True(await okuyucu.ReadAsync(), $"{sablon} iletisi yok");
        return (okuyucu.GetInt32(0), okuyucu.IsDBNull(1) ? null : okuyucu.GetString(1));
    }

    private async Task BekleAsync(string sql, long beklenen)
    {
        for (int deneme = 0; deneme < 120; deneme++)
        {
            if (await SayAsync(sql) >= beklenen)
            {
                return;
            }

            await Task.Delay(250);
        }

        Assert.Fail($"beklenen {beklenen} kayda ulaşılmadı: {sql}");
    }

    private async Task<long> SayAsync(string sql)
    {
        await using NpgsqlConnection db = new(ortam.Baglanti);
        await db.OpenAsync();
        await using NpgsqlCommand komut = new(sql, db);
        return (long)(await komut.ExecuteScalarAsync())!;
    }

    /// <summary>Taşıyıcıya giden MIME iletisi çözülür: konu ve gövdeler (quoted-printable/base64 ölçüyü atlatmasın).</summary>
    private static string Coz(string ham)
    {
        using MemoryStream akis = new(Encoding.UTF8.GetBytes(ham));
        MimeKit.MimeMessage ileti = MimeKit.MimeMessage.Load(akis);
        return $"{ileti.Subject}\n{ileti.TextBody}\n{ileti.HtmlBody}\n{ham}";
    }

    private static Uri Adres(string yol) => new(yol, UriKind.Relative);
}
