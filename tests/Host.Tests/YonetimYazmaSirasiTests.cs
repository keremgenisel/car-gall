using System.Net;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using CarGallery.Modules.Identity.Contracts;
using static CarGallery.Host.Tests.YazmaSirasiOlcumu;

namespace CarGallery.Host.Tests;

/// <summary>
/// `0036` **D5** — yönetim yazma uçlarında hata sırası: bağlama → gövde → `404` → sürüm `409` → hedefe bağlı.
/// § Context tablosunun "Sonra" sütunu, AC-1–AC-18 ve AC-28 satırları; AC-10 gövde eşi, AC-12 hedefe dokunmama,
/// AC-13/AC-14 komut sayacı (<see cref="SemaSayaci"/>, iki katman).
///
/// <para><b>Yansıtmadan bağımsız (PM şartı 1, 2026-12-02):</b> kapalı (<c>de</c>) ya da tanınmayan anahtar taşıyan
/// satırda yalnız durum ve <c>errorCode</c> beklenir; <c>field</c>/<c>fields</c> yalnız VAR eşiyle bayt
/// karşılaştırmasından gelir (<see cref="Satir.Alanlar"/> = <c>null</c>). `0037` yansıtmayı değiştirdiğinde bu
/// testler değişmez.</para>
///
/// <para><b>Yalıtım:</b> ortam sınıfa özel bir veritabanı kurar; hedefler bir kez kurulur ve reddedilen istekler
/// onlara dokunmaz (AC-12 bunu ölçer). "Doğru sürüm" her istekten hemen önce ayrıntı ucundan okunur.</para>
/// </summary>
public sealed class YonetimYazmaSirasiTests(BaglamaOrtami ortam) : IClassFixture<BaglamaOrtami>
{
    private const string Ref = $"{AdminSurface.RoutePrefix}/reference";
    private const string Subeler = BaglamaOrtami.Subeler;
    private const string Galeri = $"{AdminSurface.RoutePrefix}/gallery";
    private const string Icerik = $"{AdminSurface.RoutePrefix}/content";
    private const string Kapali = "de";
    private const string Gecersiz = "text.invalid_characters";
    private const string Kayip = "concurrency.lost";
    private const int Eski = 99;

    private static readonly Guid About = Guid.Parse("0192c000-0000-7000-8000-0000c0a70001");
    private static readonly ConditionalWeakTable<BaglamaOrtami, Task<Baglam>> Baglamlar = [];

    private HttpClient Yonetici => ortam.Yonetici("Production");

    // ================================================================ satırlar

    /// <summary>Hedef: var olmayan kimlik, var olan, kapatılmış şube ya da sistem sayfası.</summary>
    internal enum Hedef
    {
        Yok,
        Var,
        Kapali,
        Sistem,
    }

    /// <summary>
    /// Bir uç isteği. <see cref="Alanlar"/>: problem gövdesinin alan üyeleri (tek hatalı uçta <c>field</c>); <c>null</c>
    /// = yansıtmadan bağımsız satır. <see cref="Degisir"/>: § Context'te "Önce" ≠ "Sonra" (eski kodda kırmızı beklenir).
    /// </summary>
    internal sealed record Satir(
        string No,
        string Uc,
        Hedef Hedef,
        bool EskiSurum,
        Func<Baglam, JsonObject> Govde,
        int Durum,
        string? Kod,
        IReadOnlyDictionary<string, string?>? Alanlar,
        bool Degisir,
        YansimaKisiti? Kisit = null);

    private static Dictionary<string, string?> Alan(params (string Ad, string? Kod)[] alanlar) =>
        alanlar.ToDictionary(cift => cift.Ad, cift => cift.Kod, StringComparer.Ordinal);

    private static Dictionary<string, string?> Tek(string field) => Alan(("field", field));

    /// <summary>
    /// Yansıtmadan bağımsız satırda alan sayısı ve yansıtma taşımayan alanlar (PM şartı 1). Yalnız AC-17'nin üç çiftinde
    /// (S05, G03, P06 ve YOK/eski eşleri; S9/S9b'nin ölçtüğü): PM kararı 2026-12-02, `0037`'ye bağı en aza indirmek için.
    /// </summary>
    private static YansimaKisiti Kisit(int sayi, (string Ad, string Kod)[]? icerir = null, params string[] icermez) =>
        new(sayi, (icerir ?? []).ToDictionary(cift => cift.Ad, cift => cift.Kod, StringComparer.Ordinal), icermez);

    private const string MarkaCn = "brand.canonical_name_required";
    private const string ModelCn = "vehicle_model.canonical_name_required";
    private const string Vf = "dealership.validation_failed";
    private const string Cf = "content.validation_failed";

    internal static readonly IReadOnlyList<Satir> Matris =
    [
        // ---- U1 marka (AC-1, AC-11, AC-16)
        new("B01", "U1", Hedef.Yok, false, b => MarkaGovdesi(b.MarkaAd), 404, "brand.not_found", null, false),
        new("B02", "U1", Hedef.Yok, false, _ => Ad(string.Empty), 422, MarkaCn, Tek("canonicalName"), true),
        new("B03", "U1", Hedef.Yok, false, _ => Ad("A\u0000"), 422, Gecersiz, Tek("canonicalName"), true),
        new("B04", "U1", Hedef.Yok, false, b => Ad(b.MarkaAd, (Kapali, "x")), 422, "reference.locale_not_enabled", null, true),
        new("B05", "U1", Hedef.Var, true, _ => Ad(string.Empty), 422, MarkaCn, Tek("canonicalName"), true),
        new("B06", "U1", Hedef.Var, true, b => Ad(b.MarkaBAd), 409, Kayip, null, false),
        new("B07", "U1", Hedef.Var, false, _ => Ad(string.Empty), 422, MarkaCn, Tek("canonicalName"), false),
        new("B08", "U1", Hedef.Var, false, b => Ad(b.MarkaBAd), 422, "brand.name_taken", Tek("canonicalName"), false),
        new("B12", "U1", Hedef.Var, false, _ => Ad(string.Empty, (Kapali, "x")), 422, MarkaCn, Tek("canonicalName"), false),
        new("B13", "U1", Hedef.Var, false, b => Ad(b.MarkaAd, ("en", Uzun), ("tr", "x\u0000")), 422, "reference.display_name_too_long", Tek("displayNames.en"), false),
        new("AC-16.U1.a", "U1", Hedef.Yok, false, _ => Ad(string.Empty, (Kapali, "x")), 422, MarkaCn, Tek("canonicalName"), true),
        new("AC-16.U1.b", "U1", Hedef.Yok, false, b => Ad(b.MarkaAd, (Kapali, "x\u0000")), 422, "reference.locale_not_enabled", null, true),
        new("AC-16.U1.c", "U1", Hedef.Yok, false, b => Ad(b.MarkaAd, ("en", Uzun), ("tr", "x\u0000")), 422, "reference.display_name_too_long", Tek("displayNames.en"), true),
        new("AC-16.U1.d", "U1", Hedef.Yok, false, b => Ad(b.MarkaAd, ("tr", "x\u0000"), ("en", Uzun)), 422, Gecersiz, Tek("displayNames.tr"), true),

        // ---- U2 model (AC-2, AC-11, AC-16)
        new("M01", "U2", Hedef.Yok, false, b => Model(b.MarkaId, b.ModelAd), 404, "vehicle_model.not_found", null, false),
        new("M02", "U2", Hedef.Yok, false, b => Model(b.MarkaId, string.Empty), 422, ModelCn, Tek("canonicalName"), true),
        new("M03", "U2", Hedef.Var, false, b => Model(b.MarkaBId, string.Empty), 422, ModelCn, Tek("canonicalName"), true),
        new("M04", "U2", Hedef.Var, true, b => Model(b.MarkaBId, b.ModelAd), 409, Kayip, null, true),
        new("M05", "U2", Hedef.Var, true, b => Model(b.MarkaId, string.Empty), 422, ModelCn, Tek("canonicalName"), true),
        new("M06", "U2", Hedef.Var, true, b => Model(b.MarkaId, b.ModelDigerAd), 409, Kayip, null, false),
        new("M07", "U2", Hedef.Var, false, b => Model(b.MarkaId, string.Empty), 422, ModelCn, Tek("canonicalName"), false),
        new("M10", "U2", Hedef.Var, false, b => Model(Guid.Empty, b.ModelAd), 422, "vehicle_model.brand_immutable", Tek("brandId"), false),
        new("AC-11.M.bos404", "U2", Hedef.Yok, false, b => Model(Guid.Empty, b.ModelAd), 404, "vehicle_model.not_found", null, false),
        new("AC-11.M.baskaMarka", "U2", Hedef.Var, false, b => Model(b.MarkaBId, b.ModelAd), 422, "vehicle_model.brand_immutable", Tek("brandId"), false),
        new("AC-16.U2.a", "U2", Hedef.Yok, false, b => Model(b.MarkaId, string.Empty, (Kapali, "x")), 422, ModelCn, Tek("canonicalName"), true),
        new("AC-16.U2.b", "U2", Hedef.Yok, false, b => Model(b.MarkaId, b.ModelAd, (Kapali, "x\u0000")), 422, "reference.locale_not_enabled", null, true),
        new("AC-16.U2.c", "U2", Hedef.Yok, false, b => Model(b.MarkaId, b.ModelAd, ("en", Uzun), ("tr", "x\u0000")), 422, "reference.display_name_too_long", Tek("displayNames.en"), true),
        new("AC-16.U2.d", "U2", Hedef.Yok, false, b => Model(b.MarkaId, b.ModelAd, ("tr", "x\u0000"), ("en", Uzun)), 422, Gecersiz, Tek("displayNames.tr"), true),

        // ---- U3 model ekleme (AC-3, AC-16); hedef üst marka
        new("M08", "U3", Hedef.Yok, false, _ => Ad(string.Empty), 422, ModelCn, Tek("canonicalName"), true),
        new("M09", "U3", Hedef.Yok, false, _ => Ad(Benzersiz("Yeni Model")), 404, "brand.not_found", null, false),
        new("AC-16.U3.a", "U3", Hedef.Yok, false, _ => Ad(string.Empty, (Kapali, "x")), 422, ModelCn, Tek("canonicalName"), true),
        new("AC-16.U3.b", "U3", Hedef.Yok, false, _ => Ad("Model Q", (Kapali, "x\u0000")), 422, "reference.locale_not_enabled", null, true),
        new("AC-16.U3.c", "U3", Hedef.Yok, false, _ => Ad("Model Q", ("en", Uzun), ("tr", "x\u0000")), 422, "reference.display_name_too_long", Tek("displayNames.en"), true),
        new("AC-16.U3.d", "U3", Hedef.Yok, false, _ => Ad("Model Q", ("tr", "x\u0000"), ("en", Uzun)), 422, Gecersiz, Tek("displayNames.tr"), true),

        // ---- U4 şube (AC-4, AC-11, AC-17)
        new("S01", "U4", Hedef.Yok, false, b => Sube(b), 404, "branch.not_found", null, false),
        new("S02", "U4", Hedef.Yok, false, b => Sube(b, telefon: "abc"), 422, Vf, Alan(("phone", null)), true),
        new("S03", "U4", Hedef.Var, true, b => Sube(b, telefon: "abc"), 422, Vf, Alan(("phone", null)), true),
        new("S04", "U4", Hedef.Var, false, b => Sube(b, telefon: "abc", kisaltma: "A B"), 422, Vf, Alan(("phone", null), ("slug", null)), false),
        new("S05", "U4", Hedef.Var, false, b => Sube(b, telefon: "abc", kapaliDil: true), 422, Vf, null, false, Kisit(1, null, "phone")),
        new("AC-17.S05.yok", "U4", Hedef.Yok, false, b => Sube(b, telefon: "abc", kapaliDil: true), 422, Vf, null, true, Kisit(1, null, "phone")),
        new("AC-4.kapali", "U4", Hedef.Kapali, false, b => Sube(b, telefon: "abc", kisaltma: b.SubeKapaliKisaltma), 422, Vf, Alan(("phone", null)), true),
        new("AC-4.kapaliEski", "U4", Hedef.Kapali, true, b => Sube(b, telefon: "abc", kisaltma: b.SubeKapaliKisaltma), 422, Vf, Alan(("phone", null)), true),
        new("AC-11.S.eski", "U4", Hedef.Var, true, b => Sube(b), 409, Kayip, null, false),
        new("AC-11.S.kapali", "U4", Hedef.Kapali, false, b => Sube(b, kisaltma: b.SubeKapaliKisaltma), 409, "branch.closed_read_only", null, false),
        new("AC-11.S.slug", "U4", Hedef.Var, false, b => Sube(b, kisaltma: b.SubeDigerKisaltma), 422, Vf, Alan(("slug", "branch.slug_taken")), false),

        // QA 2 BULGU-1 (PM kararı 2026-12-02) — sürüm hedefe bağlı kuralların ÖNÜNDE: eski sürüm + yalnız hedefe bağlı hata → 409.
        new("AC-11.S.kapaliEski", "U4", Hedef.Kapali, true, b => Sube(b, kisaltma: b.SubeKapaliKisaltma), 409, Kayip, null, false),
        new("AC-11.S.eskiSlug", "U4", Hedef.Var, true, b => Sube(b, kisaltma: b.SubeDigerKisaltma), 409, Kayip, null, false),

        // ---- U5 galeri (AC-5, AC-11, AC-17); hedef tekil satır
        new("G01", "U5", Hedef.Var, true, _ => Profil(unvan: string.Empty), 422, Vf, Alan(("commercialName", "gallery.commercial_name_required")), true),
        new("G02", "U5", Hedef.Var, false, _ => Profil(unvan: string.Empty, vergi: new string('1', 300)), 422, Vf, Alan(("taxNumber", "gallery.tax_number_too_long"), ("commercialName", "gallery.commercial_name_required")), false),
        new("G03", "U5", Hedef.Var, false, _ => Profil(unvan: string.Empty, kapaliDil: true), 422, Vf, null, false, Kisit(1, null, "commercialName")),
        new("AC-17.G03.eski", "U5", Hedef.Var, true, _ => Profil(unvan: string.Empty, kapaliDil: true), 422, Vf, null, true, Kisit(1, null, "commercialName")),
        new("G05", "U5", Hedef.Var, true, _ => Profil(), 409, Kayip, null, false),

        // ---- U6 sayfa, tr yayında (AC-6, AC-11, AC-17, AC-18)
        new("P01", "U6", Hedef.Yok, false, b => Sayfa(b), 404, "content.page_not_found", null, false),
        new("P02", "U6", Hedef.Yok, false, b => Sayfa(b, baslik: "a\u0000"), 422, Cf, Alan(("tr.title", Gecersiz)), true),
        new("P03", "U6", Hedef.Var, true, b => Sayfa(b, baslik: "a\u0000"), 422, Cf, Alan(("tr.title", Gecersiz)), true),
        new("P04", "U6", Hedef.Var, false, b => Sayfa(b, baslik: "a\u0000", kisaltma: "A B"), 422, Cf, Alan(("tr.title", Gecersiz), ("tr.slug", null)), false),
        new("P06", "U6", Hedef.Var, false, b => Sayfa(b, baslik: "a\u0000", kapaliDil: true), 422, Cf, null, false, Kisit(2, [("tr.title", Gecersiz)])),
        new("AC-17.P06.yok", "U6", Hedef.Yok, false, b => Sayfa(b, baslik: "a\u0000", kapaliDil: true), 422, Cf, null, true, Kisit(2, [("tr.title", Gecersiz)])),
        new("P08", "U6", Hedef.Var, false, b => Sayfa(b, baslik: string.Empty, govde: "g\u0000"), 422, Cf, Alan(("tr.body", Gecersiz)), true),
        new("P09", "U6", Hedef.Var, false, b => Sayfa(b, baslik: string.Empty), 422, Cf, Alan(("tr.title", "content.field_required")), false),
        new("P10", "U6", Hedef.Var, true, b => Sayfa(b, baslik: string.Empty), 409, Kayip, null, false),
        new("AC-18.P.slug", "U6", Hedef.Var, false, b => Sayfa(b, baslik: string.Empty, kisaltma: b.SayfaDigerKisaltma), 422, Cf, Alan(("tr.title", "content.field_required")), false),
        new("AC-11.P.eskiSlug", "U6", Hedef.Var, true, b => Sayfa(b, kisaltma: b.SayfaDigerKisaltma), 409, Kayip, null, false),

        // ---- U7 SSS, tr yayında (AC-7, AC-11, AC-18)
        new("F01", "U7", Hedef.Yok, false, _ => Sss(), 404, "content.faq_entry_not_found", null, false),
        new("F02", "U7", Hedef.Yok, false, _ => Sss(soru: "s\u0000"), 422, Cf, Alan(("tr.question", Gecersiz)), true),
        new("F03", "U7", Hedef.Var, true, _ => Sss(soru: "s\u0000"), 422, Cf, Alan(("tr.question", Gecersiz)), true),
        new("AC-7.yayinda", "U7", Hedef.Var, false, _ => Sss(soru: string.Empty, cevap: "c\u0000"), 422, Cf, Alan(("tr.answer", Gecersiz)), true),
        new("AC-18.F.duzeltilmis", "U7", Hedef.Var, false, _ => Sss(soru: string.Empty), 422, Cf, Alan(("tr.question", "content.field_required")), false),
        new("AC-11.F.eskiZorunlu", "U7", Hedef.Var, true, _ => Sss(soru: string.Empty), 409, Kayip, null, false),

        // ---- U8–U11 yayınla/geri çek (AC-8, AC-11)
        .. new[] { "U8", "U9", "U10", "U11" }.SelectMany(uc => new Satir[]
        {
            new($"AC-8.{uc}.yok", uc, Hedef.Yok, false, _ => Dil(Kapali), 422, Cf, null, true),
            new($"AC-8.{uc}.eskiKapali", uc, Hedef.Var, true, _ => Dil(Kapali), 422, Cf, null, false),
            new($"AC-8.{uc}.eskiEtkin", uc, Hedef.Var, true, _ => Dil("tr"), 409, Kayip, null, false),
        }),
        new("AC-11.U8.zorunlu", "U8", Hedef.Var, false, _ => Dil("en"), 422, Cf, Alan(("en.title", "content.field_required"), ("en.body", "content.field_required"), ("en.slug", "content.field_required")), false),
        new("AC-11.U8.eskiZorunlu", "U8", Hedef.Var, true, _ => Dil("en"), 409, Kayip, null, false),
        new("AC-11.U10.eskiZorunlu", "U10", Hedef.Var, true, _ => Dil("en"), 409, Kayip, null, false),

        // ---- U12 ana sayfa (AC-9); hedef tekil satır
        new("H1", "U12", Hedef.Var, true, _ => AnaSayfa(Kapali), 422, Cf, null, true),
        new("AC-9.nul", "U12", Hedef.Var, true, _ => AnaSayfa("tr", baslik: "b\u0000"), 422, Cf, Alan(("tr.introTitle", Gecersiz)), true),

        // ---- U13 sayfa silme (AC-28); gövde yok, sürüm sorgu parametresi
        new("AC-28.eski", "U13", Hedef.Sistem, true, _ => [], 409, Kayip, null, true),
        new("AC-28.dogru", "U13", Hedef.Sistem, false, _ => [], 422, "content.system_page_not_deletable", null, false),
        new("AC-28.yok", "U13", Hedef.Yok, false, _ => [], 404, "content.page_not_found", null, false),
    ];

    public static TheoryData<string> Satirlar => new(Matris.Select(satir => satir.No));

    [Theory(DisplayName = "0036/AC-1–AC-11, AC-16–AC-18, AC-28: yönetim uçlarında sıra (gövde → 404 → sürüm → hedefe bağlı); AC-10 gövde eşi, AC-12 hedef değişmez")]
    [MemberData(nameof(Satirlar))]
    public async Task Sira(string no)
    {
        Satir satir = Matris.Single(aday => aday.No == no);
        Baglam baglam = await BaglamAsync();
        JsonObject govde = satir.Govde(baglam);

        string? onceki = satir.Hedef is Hedef.Yok ? null : await AyrintiAsync(satir.Uc, baglam, satir.Hedef);
        HttpResponseMessage yanit = await Yonetici.SendAsync(await IstekAsync(satir, baglam, govde.DeepClone().AsObject(), satir.Hedef, satir.EskiSurum));
        string metin = await DogrulaAsync($"{satir.No} ({satir.Uc})", yanit, satir.Durum, satir.Kod, satir.Alanlar, satir.Kisit);

        // AC-12 — reddedilen istek hedefe dokunmaz: ayrıntı ve sürüm aynı.
        if (onceki is not null)
        {
            Assert.True(onceki == await AyrintiAsync(satir.Uc, baglam, satir.Hedef), $"{satir.No}: reddedilen istek hedefi değiştirdi (AC-12).");
        }

        // AC-10 — YOK ya da eski sürümle 422 dönen satırın gövdesi VAR eşininkiyle (aynı gövde, doğru sürüm) bayt bayt aynı.
        bool esGerekli = satir.Durum == 422 && (satir.Hedef is Hedef.Yok || satir.EskiSurum);
        int esGonderilen = 0;

        if (esGerekli)
        {
            Hedef esHedef = satir.Hedef is Hedef.Yok ? Hedef.Var : satir.Hedef;
            HttpResponseMessage es = await Yonetici.SendAsync(await IstekAsync(satir, baglam, govde.DeepClone().AsObject(), esHedef, eskiSurum: false));
            esGonderilen++;
            string esMetin = await DogrulaAsync($"{satir.No} VAR eşi", es, satir.Durum, satir.Kod, satir.Alanlar, satir.Kisit);
            Assert.True(IzsizGovde(metin) == IzsizGovde(esMetin), $"{satir.No}: gövde VAR eşininkinden farklı (AC-10).\n  satır: {metin}\n  eş:    {esMetin}");
        }

        // S27 — eş isteği gönderilmeyen bir AC-10 ölçüsü sessizce yeşil kalmaz.
        Assert.Equal(esGerekli ? 1 : 0, esGonderilen);
    }

    // ================================================================ sayaç (AC-13, AC-14)

    public static TheoryData<string> SifirSatirlari =>
    [
        "B02", "B05", "M02", "M03", "M05", "M08", "S02", "S03", "G01", "P02", "P03", "P08", "F02", "F03", "AC-8.U8.yok", "H1",
    ];

    [Theory(DisplayName = "0036/AC-13: bellek içi redde identity dışındaki bütün şemalarda iki katmanda 0 komut (eşzamanlı bariyerli gürültü isteğiyle, ucun kendi şemasında)")]
    [MemberData(nameof(SifirSatirlari))]
    public async Task Sayac_BellekIciRedVeritabaninaGitmez(string no)
    {
        Satir satir = Matris.Single(aday => aday.No == no);
        Baglam baglam = await BaglamAsync();
        (HttpResponseMessage yanit, SemaSayaci.Sayim sayi) = await SayarakAsync(satir, baglam, satir.Govde(baglam), satir.Hedef, satir.EskiSurum);

        await DogrulaAsync(satir.No, yanit, satir.Durum, satir.Kod, satir.Alanlar, satir.Kisit);
        Assert.True(sayi.Sifir(SifirSemalari), $"{satir.No}: {sayi}");
    }

    [Fact(DisplayName = "0036/AC-13 (U14, delta N3): soru NUL'lü SSS oluşturma bugünkü gibi 422 tr.question ve iki katmanda 0 komut")]
    public async Task Sayac_SssOlusturmaBellekIci()
    {
        (HttpRequestMessage istek, string iz) = BaglamaOrtami.Izli(HttpMethod.Post, $"{Icerik}/faq", Json(Sss(soru: "s\u0000")));
        (HttpResponseMessage yanit, SemaSayaci.Sayim sayi) = await OlcAsync(Yonetici, ortam.Gunlugu("Production"), istek, iz, $"{Icerik}/pages", "content");

        await DogrulaAsync("U14 NUL", yanit, 422, Cf, Alan(("tr.question", Gecersiz)));
        Assert.True(sayi.Sifir(SifirSemalari), $"U14 NUL: {sayi}");
    }

    public static TheoryData<string, string> VarEsleri => new()
    {
        { "B01", "vehicle_reference" },
        { "S01", "dealership" },
        { "P01", "content" },
        { "G05", "dealership" },
    };

    [Theory(DisplayName = "0036/AC-14: var eşleri aynı düzenekte iki katmanda > 0 (B01, S01, P01, G05)")]
    [MemberData(nameof(VarEsleri))]
    public async Task Sayac_VarEsi(string no, string sema)
    {
        Satir satir = Matris.Single(aday => aday.No == no);
        Baglam baglam = await BaglamAsync();
        (HttpResponseMessage yanit, SemaSayaci.Sayim sayi) = await SayarakAsync(satir, baglam, satir.Govde(baglam), satir.Hedef, satir.EskiSurum);

        await DogrulaAsync(satir.No, yanit, satir.Durum, satir.Kod, satir.Alanlar, satir.Kisit);
        Assert.True(sayi.Pozitif(sema), $"{satir.No}: {sema} bir katmanda 0 — sayaç bu şemayı görmüyor ({sayi}).");
    }

    [Fact(DisplayName = "0036/AC-14: H1'in geçerli gövdeli eşi (eski sürüm → 409) ve geçerli SSS oluşturma (201) content'te iki katmanda > 0")]
    public async Task Sayac_IcerikVarEsleri()
    {
        Baglam baglam = await BaglamAsync();
        Satir h1 = Matris.Single(aday => aday.No == "H1");
        (HttpResponseMessage gecerli, SemaSayaci.Sayim sayi) = await SayarakAsync(h1, baglam, AnaSayfa("tr"), Hedef.Var, eskiSurum: true);
        await DogrulaAsync("H1 geçerli eş", gecerli, 409, Kayip, null);
        Assert.True(sayi.Pozitif("content"), $"H1 geçerli eş: {sayi}");

        (HttpRequestMessage istek, string iz) = BaglamaOrtami.Izli(HttpMethod.Post, $"{Icerik}/faq", Json(Sss()));
        (HttpResponseMessage olusan, SemaSayaci.Sayim olusanSayi) = await OlcAsync(Yonetici, ortam.Gunlugu("Production"), istek, iz, $"{Icerik}/pages", "content");
        await DogrulaAsync("U14 geçerli", olusan, 201, null, null);
        Assert.True(olusanSayi.Pozitif("content"), $"U14 geçerli: {olusanSayi}");
    }

    private async Task<(HttpResponseMessage Yanit, SemaSayaci.Sayim Sayim)> SayarakAsync(Satir satir, Baglam baglam, JsonObject govde, Hedef hedef, bool eskiSurum)
    {
        HttpRequestMessage istek = await IstekAsync(satir, baglam, govde, hedef, eskiSurum);
        string iz = istek.Headers.GetValues("traceparent").Single().Split('-')[1];
        (string adres, string sema) = satir.Uc switch
        {
            "U1" or "U2" or "U3" => ($"{Ref}/brands", "vehicle_reference"),
            "U4" or "U5" => (Subeler, "dealership"),
            _ => ($"{Icerik}/pages", "content"),
        };

        return await OlcAsync(Yonetici, ortam.Gunlugu("Production"), istek, iz, adres, sema);
    }

    // ================================================================ istek

    private async Task<HttpRequestMessage> IstekAsync(Satir satir, Baglam baglam, JsonObject govde, Hedef hedef, bool eskiSurum)
    {
        Guid id = hedef switch
        {
            Hedef.Yok => Guid.CreateVersion7(),
            Hedef.Kapali => baglam.SubeKapaliId,
            Hedef.Sistem => About,
            _ => satir.Uc switch
            {
                "U1" or "U3" => baglam.MarkaId,
                "U2" => baglam.ModelId,
                "U4" => baglam.SubeId,
                "U6" or "U8" or "U9" or "U13" => baglam.SayfaId,
                "U7" or "U10" or "U11" => baglam.SssId,
                _ => Guid.Empty,
            },
        };

        int surum = hedef is Hedef.Yok ? 1 : eskiSurum ? Eski : await SurumAsync(satir.Uc, baglam, hedef);

        if (satir.Uc != "U3" && satir.Uc != "U13")
        {
            govde["version"] = surum;
        }

        return satir.Uc switch
        {
            "U1" => BaglamaOrtami.Izli(HttpMethod.Put, $"{Ref}/brands/{id}", Json(govde)).Istek,
            "U2" => BaglamaOrtami.Izli(HttpMethod.Put, $"{Ref}/models/{id}", Json(govde)).Istek,
            "U3" => BaglamaOrtami.Izli(HttpMethod.Post, $"{Ref}/brands/{id}/models", Json(govde)).Istek,
            "U4" => BaglamaOrtami.Izli(HttpMethod.Put, $"{Subeler}/{id}", Json(govde)).Istek,
            "U5" => BaglamaOrtami.Izli(HttpMethod.Put, Galeri, Json(govde)).Istek,
            "U6" => BaglamaOrtami.Izli(HttpMethod.Put, $"{Icerik}/pages/{id}", Json(govde)).Istek,
            "U7" => BaglamaOrtami.Izli(HttpMethod.Put, $"{Icerik}/faq/{id}", Json(govde)).Istek,
            "U8" => BaglamaOrtami.Izli(HttpMethod.Post, $"{Icerik}/pages/{id}/publish", Json(govde)).Istek,
            "U9" => BaglamaOrtami.Izli(HttpMethod.Post, $"{Icerik}/pages/{id}/unpublish", Json(govde)).Istek,
            "U10" => BaglamaOrtami.Izli(HttpMethod.Post, $"{Icerik}/faq/{id}/publish", Json(govde)).Istek,
            "U11" => BaglamaOrtami.Izli(HttpMethod.Post, $"{Icerik}/faq/{id}/unpublish", Json(govde)).Istek,
            "U12" => BaglamaOrtami.Izli(HttpMethod.Put, $"{Icerik}/home", Json(govde)).Istek,
            "U13" => BaglamaOrtami.Izli(HttpMethod.Delete, $"{Icerik}/pages/{id}?version={surum}").Istek,
            _ => throw new ArgumentOutOfRangeException(nameof(satir), satir.Uc, null),
        };
    }

    /// <summary>AC-12 — hedefin ayrıntı ucunun yanıtı (sürüm dahil).</summary>
    private async Task<string> AyrintiAsync(string uc, Baglam baglam, Hedef hedef) => uc switch
    {
        "U1" or "U2" or "U3" => await Yonetici.GetStringAsync($"{Ref}/brands/{baglam.MarkaId}"),
        "U4" => await Yonetici.GetStringAsync($"{Subeler}/{(hedef is Hedef.Kapali ? baglam.SubeKapaliId : baglam.SubeId)}"),
        "U5" => await Yonetici.GetStringAsync(Galeri),
        "U6" or "U8" or "U9" => await Yonetici.GetStringAsync($"{Icerik}/pages/{baglam.SayfaId}"),
        "U13" => await Yonetici.GetStringAsync($"{Icerik}/pages/{About}"),
        "U7" or "U10" or "U11" => await Yonetici.GetStringAsync($"{Icerik}/faq"),
        "U12" => await Yonetici.GetStringAsync($"{Icerik}/home"),
        _ => throw new ArgumentOutOfRangeException(nameof(uc), uc, null),
    };

    private async Task<int> SurumAsync(string uc, Baglam baglam, Hedef hedef)
    {
        JsonNode kok = JsonNode.Parse(await AyrintiAsync(uc, baglam, hedef))!;

        return uc switch
        {
            "U1" or "U3" => kok["brand"]!["version"]!.GetValue<int>(),
            "U2" => kok["models"]!.AsArray().Single(model => model!["id"]!.GetValue<Guid>() == baglam.ModelId)!["version"]!.GetValue<int>(),
            "U7" or "U10" or "U11" => kok.AsArray().Single(girdi => girdi!["id"]!.GetValue<Guid>() == baglam.SssId)!["version"]!.GetValue<int>(),
            _ => kok["version"]!.GetValue<int>(),
        };
    }

    // ================================================================ gövdeler

    private static string Uzun => new('u', 300);

    private static string Benzersiz(string onek) => $"{onek} {Guid.NewGuid().ToString("N")[..8]}";

    private static JsonObject Adlar(params (string Dil, string Deger)[] adlar)
    {
        JsonObject harita = [];
        foreach ((string dil, string deger) in adlar)
        {
            harita[dil] = deger;
        }

        return harita;
    }

    private static JsonObject Ad(string kanonik, params (string Dil, string Deger)[] adlar) =>
        new() { ["canonicalName"] = kanonik, ["displayNames"] = Adlar(adlar) };

    private static JsonObject MarkaGovdesi(string kanonik) => Ad(kanonik, ("tr", kanonik));

    private static JsonObject Model(Guid marka, string kanonik, params (string Dil, string Deger)[] adlar)
    {
        JsonObject govde = Ad(kanonik, adlar);
        govde["brandId"] = marka.ToString();
        return govde;
    }

    private static JsonObject Sube(Baglam b, string telefon = "+902165554433", string? kisaltma = null, bool kapaliDil = false)
    {
        JsonObject adlar = new() { ["tr"] = b.SubeAd };
        if (kapaliDil)
        {
            adlar[Kapali] = "Filiale";
        }

        return new JsonObject
        {
            ["names"] = adlar,
            ["addresses"] = new JsonObject { ["tr"] = "Bağdat Caddesi 1" },
            ["phone"] = telefon,
            ["timeZone"] = "Europe/Istanbul",
            ["slug"] = kisaltma ?? b.SubeKisaltma,
        };
    }

    private static JsonObject Profil(string unvan = "Sıra Galerisi", string? vergi = null, bool kapaliDil = false)
    {
        JsonObject adlar = new() { ["tr"] = "Sıra Galerisi" };
        if (kapaliDil)
        {
            adlar[Kapali] = "Galerie";
        }

        return new JsonObject { ["commercialName"] = unvan, ["taxNumber"] = vergi, ["tradeRegistryNumber"] = null, ["displayNames"] = adlar };
    }

    private static JsonObject Sayfa(Baglam b, string baslik = "Sıra Sayfası", string govde = "Gövde metni", string? kisaltma = null, bool kapaliDil = false)
    {
        JsonArray diller = [];
        if (kapaliDil)
        {
            diller.Add(new JsonObject { ["locale"] = Kapali, ["title"] = "Seite", ["body"] = "Text", ["slug"] = "seite" });
        }

        diller.Add(new JsonObject { ["locale"] = "tr", ["title"] = baslik, ["body"] = govde, ["slug"] = kisaltma ?? b.SayfaKisaltma });
        return new JsonObject { ["locales"] = diller };
    }

    private static JsonObject Sss(string soru = "Soru?", string cevap = "Cevap.") =>
        new() { ["locales"] = new JsonArray(new JsonObject { ["locale"] = "tr", ["question"] = soru, ["answer"] = cevap }) };

    private static JsonObject Dil(string dil) => new() { ["locale"] = dil };

    private static JsonObject AnaSayfa(string dil, string baslik = "Hoş geldiniz") => new()
    {
        ["locales"] = new JsonArray(new JsonObject
        {
            ["locale"] = dil,
            ["introTitle"] = baslik,
            ["introBody"] = "Giriş",
            ["formTitle"] = "Form",
            ["featuredTitle"] = "Öne çıkanlar",
            ["emptyTitle"] = "Boş",
            ["emptyBody"] = "Henüz yok",
        }),
    };

    // ================================================================ kurulum

    /// <summary>Hedeflerin kimlikleri ve adları; sınıf başına bir kez kurulur.</summary>
    internal sealed record Baglam(
        Guid MarkaId,
        string MarkaAd,
        Guid MarkaBId,
        string MarkaBAd,
        Guid ModelId,
        string ModelAd,
        string ModelDigerAd,
        Guid SubeId,
        string SubeAd,
        string SubeKisaltma,
        string SubeDigerKisaltma,
        Guid SubeKapaliId,
        string SubeKapaliKisaltma,
        Guid SayfaId,
        string SayfaKisaltma,
        string SayfaDigerKisaltma,
        Guid SssId);

    private Task<Baglam> BaglamAsync() => Baglamlar.GetValue(ortam, _ => KurAsync());

    private async Task<Baglam> KurAsync()
    {
        string markaAd = Benzersiz("Sira Marka");
        string markaBAd = Benzersiz("Sira Marka B");
        Guid marka = await OlusturAsync($"{Ref}/brands", MarkaGovdesi(markaAd));
        Guid markaB = await OlusturAsync($"{Ref}/brands", MarkaGovdesi(markaBAd));

        string modelAd = Benzersiz("Sira Model");
        string modelDigerAd = Benzersiz("Sira Model D");
        Guid model = await OlusturAsync($"{Ref}/brands/{marka}/models", Ad(modelAd, ("tr", modelAd)));
        await OlusturAsync($"{Ref}/brands/{marka}/models", Ad(modelDigerAd, ("tr", modelDigerAd)));

        string subeAd = Benzersiz("Sıra Şubesi");
        string kisaltma = Kisaltma("sira-sube");
        string digerKisaltma = Kisaltma("sira-diger");
        string kapaliKisaltma = Kisaltma("sira-kapali");
        Baglam taslak = new(marka, markaAd, markaB, markaBAd, model, modelAd, modelDigerAd, Guid.Empty, subeAd, kisaltma, digerKisaltma, Guid.Empty, kapaliKisaltma, Guid.Empty, string.Empty, string.Empty, Guid.Empty);
        Guid sube = await OlusturAsync(Subeler, Sube(taslak));
        await OlusturAsync(Subeler, Sube(taslak with { SubeAd = Benzersiz("Sıra Diğer"), SubeKisaltma = digerKisaltma }));
        Guid kapali = await OlusturAsync(Subeler, Sube(taslak with { SubeAd = Benzersiz("Sıra Kapalı"), SubeKisaltma = kapaliKisaltma }));
        int kapaliSurum = JsonNode.Parse(await Yonetici.GetStringAsync($"{Subeler}/{kapali}"))!["version"]!.GetValue<int>();
        await BasariliAsync(await Yonetici.PostAsync(new Uri($"{Subeler}/{kapali}/close", UriKind.Relative), Json(new JsonObject { ["version"] = kapaliSurum })));

        string sayfaKisaltma = Kisaltma("sira-sayfa");
        string sayfaDigerKisaltma = Kisaltma("sira-sayfa-diger");
        taslak = taslak with { SubeId = sube, SubeKapaliId = kapali, SayfaKisaltma = sayfaKisaltma };
        Guid sayfa = await OlusturAsync($"{Icerik}/pages", Sayfa(taslak));
        await OlusturAsync($"{Icerik}/pages", Sayfa(taslak with { SayfaKisaltma = sayfaDigerKisaltma }));
        await YayinlaAsync($"{Icerik}/pages/{sayfa}", JsonNode.Parse(await Yonetici.GetStringAsync($"{Icerik}/pages/{sayfa}"))!["version"]!.GetValue<int>());

        Guid sss = await OlusturAsync($"{Icerik}/faq", Sss());
        int sssSurum = JsonNode.Parse(await Yonetici.GetStringAsync($"{Icerik}/faq"))!.AsArray()
            .Single(girdi => girdi!["id"]!.GetValue<Guid>() == sss)!["version"]!.GetValue<int>();
        await YayinlaAsync($"{Icerik}/faq/{sss}", sssSurum);

        return taslak with { SayfaId = sayfa, SayfaDigerKisaltma = sayfaDigerKisaltma, SssId = sss };
    }

    private static string Kisaltma(string onek) => $"{onek}-{Guid.NewGuid().ToString("N")[..8]}";

    private async Task<Guid> OlusturAsync(string adres, JsonObject govde)
    {
        HttpResponseMessage yanit = await Yonetici.PostAsync(new Uri(adres, UriKind.Relative), Json(govde));
        string metin = await yanit.Content.ReadAsStringAsync();
        Assert.True(yanit.StatusCode == HttpStatusCode.Created, $"Kurulum {adres}: {(int)yanit.StatusCode} {metin}");
        return JsonNode.Parse(metin)!["id"]!.GetValue<Guid>();
    }

    private async Task YayinlaAsync(string adres, int surum) =>
        await BasariliAsync(await Yonetici.PostAsync(new Uri($"{adres}/publish", UriKind.Relative), Json(new JsonObject { ["version"] = surum, ["locale"] = "tr" })));

    private static async Task BasariliAsync(HttpResponseMessage yanit) =>
        Assert.True(yanit.IsSuccessStatusCode, $"Kurulum: {(int)yanit.StatusCode} {await yanit.Content.ReadAsStringAsync()}");
}
