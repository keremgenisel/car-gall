using System.Net;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using CarGallery.Modules.Identity.Contracts;
using Npgsql;

namespace CarGallery.Host.Tests;

/// <summary>
/// `0035` **D5** — araç yazma uçlarında hata sırası: § Context tablosunun 31 satırı (matris), R9'un iki hatalı
/// çiftleri, R5'in komut sayacı (<see cref="SemaSayaci"/>), yansıtma yok (şart (a)).
///
/// <para><b>Neden iki hatalı gövde:</b> sıra kuralı en kolay "tek hata" testleriyle kaçırılır. Bugünkü testlerin
/// hepsi tek hatalı gövde kullanıyordu ve hepsi yeşilken kusur yaşıyordu.</para>
///
/// <para><b>Yalıtım:</b> ortam bu sınıfa özel bir veritabanı kurar. Var olan araç bir kez kurulur (reddedilen
/// istekler ona dokunmaz, AC-10 bunu ölçer). Alan ayarını değiştiren tek test <c>finally</c>'de tohuma döner
/// (`0030` AC-76 kapısı).</para>
/// </summary>
public sealed partial class AracYazmaSirasiTests(BaglamaOrtami ortam) : IClassFixture<BaglamaOrtami>
{
    private const string Araclar = $"{AdminSurface.RoutePrefix}/vehicles";
    private const string Ayarlar = $"{AdminSurface.RoutePrefix}/catalog/field-settings";
    private const string Tramer = "damage_record_amount";
    private const string Harita = "paint_change_map";
    private static readonly Guid SeedModel = Guid.Parse("0192c000-0000-7000-8000-00000000000a");
    private static readonly string[] AracSemalari = ["vehicle_catalog", "vehicle_reference", "dealership", "media"];
    private static readonly ConditionalWeakTable<BaglamaOrtami, Task<(Guid Id, string Vin)>> VarAraclar = [];

    private HttpClient Yonetici => ortam.Yonetici("Production");

    // ================================================================ satırlar

    /// <summary>Bir uç isteği: uç türü, hedef (var olan araç mı), gövde bozmaları ve beklenen yanıt.</summary>
    internal sealed record Satir(
        string No,
        string Aciklama,
        string Uc,
        bool Var,
        Func<JsonObject, JsonObject>[] Bozmalar,
        int Durum,
        string? Kod,
        string? Alan,
        string MedyaDeseni = "");

    private const string Put = "PUT";
    private const string Medya = "media";
    private const string GeriAl = "revert-sale";
    private const string Post = "POST";

    /// <summary>§ Context tablosu, satır 1–31 (satır 20, satır 2–11'in var olan araçtaki her biridir).</summary>
    internal static readonly IReadOnlyList<Satir> Matris =
    [
        new("01", "YOK, geçerli", Put, false, [], 404, "vehicle.not_found", "vehicleId"),
        new("02", "YOK, tramer NEL", Put, false, [Opsiyonel(TramerDegeri("1000\u0085"))], 422, "text.invalid_characters", Tramer),
        new("03", "YOK, tramer abc", Put, false, [Opsiyonel(TramerDegeri("abc"))], 422, "vehicle.invalid_field_value", Tramer),
        new("04", "YOK, tanımsız anahtar", Put, false, [Opsiyonel(new JsonObject { ["fieldKey"] = "yok_alan", ["value"] = "1" })], 422, "vehicle.field_not_declared", "optionalValues"), // `0037` T1 (D3, K9): temel ad
        new("05", "YOK, harita null", Put, false, [Opsiyonel(HaritaNull())], 422, "vehicle.invalid_field_value", Harita),
        new("06", "YOK, şube boş", Put, false, [SubeBos], 422, "vehicle.branch_required", "branchId"),
        new("07", "YOK, model boş", Put, false, [ModelBos], 422, "vehicle.reference_not_found", "vehicleModelId"),
        new("08", "YOK, yıl 1800", Put, false, [Yil1800], 422, "vehicle.implausible_model_year", "modelYear"),
        new("09", "YOK, km −1", Put, false, [KmEksi], 422, "vehicle.negative_mileage", "mileageKilometers"),
        new("10", "YOK, renk NUL", Put, false, [RenkNul], 422, "text.invalid_characters", "color"),
        new("11", "YOK, km eksik", Put, false, [KmYok], 422, "vehicle.core_field_missing", "mileageKilometers"),
        new("12", "YOK, yıl metin (bağlama)", Put, false, [YilMetin], 422, "request.invalid_body", "modelYear"),
        new("13", "YOK, bilinmeyen model + yıl 1800", Put, false, [ModelBilinmeyen, Yil1800], 422, "vehicle.implausible_model_year", "modelYear"),
        new("14", "YOK, bilinmeyen kasa + km −1", Put, false, [KasaBilinmeyen, KmEksi], 422, "vehicle.negative_mileage", "mileageKilometers"),
        new("15", "YOK, şase değişik + NEL", Put, false, [SaseDegisik, Opsiyonel(TramerDegeri("1000\u0085"))], 422, "text.invalid_characters", Tramer),
        new("16", "YOK, şase değişik + km −1", Put, false, [SaseDegisik, KmEksi], 422, "vehicle.negative_mileage", "mileageKilometers"),
        new("17", "YOK, şase değişik + şube boş", Put, false, [SaseDegisik, SubeBos], 422, "vehicle.branch_required", "branchId"),
        new("18", "YOK, bilinmeyen şube + NEL", Put, false, [SubeBilinmeyen, Opsiyonel(TramerDegeri("1000\u0085"))], 422, "text.invalid_characters", Tramer),
        new("19", "VAR, geçerli", Put, true, [], 204, null, null),
        new("20.02", "VAR, tramer NEL", Put, true, [Opsiyonel(TramerDegeri("1000\u0085"))], 422, "text.invalid_characters", Tramer),
        new("20.03", "VAR, tramer abc", Put, true, [Opsiyonel(TramerDegeri("abc"))], 422, "vehicle.invalid_field_value", Tramer),
        new("20.04", "VAR, tanımsız anahtar", Put, true, [Opsiyonel(new JsonObject { ["fieldKey"] = "yok_alan", ["value"] = "1" })], 422, "vehicle.field_not_declared", "optionalValues"), // `0037` T1 (D3, K9): temel ad
        new("20.05", "VAR, harita null", Put, true, [Opsiyonel(HaritaNull())], 422, "vehicle.invalid_field_value", Harita),
        new("20.06", "VAR, şube boş", Put, true, [SubeBos], 422, "vehicle.branch_required", "branchId"),
        new("20.07", "VAR, model boş", Put, true, [ModelBos], 422, "vehicle.reference_not_found", "vehicleModelId"),
        new("20.08", "VAR, yıl 1800", Put, true, [Yil1800], 422, "vehicle.implausible_model_year", "modelYear"),
        new("20.09", "VAR, km −1", Put, true, [KmEksi], 422, "vehicle.negative_mileage", "mileageKilometers"),
        new("20.10", "VAR, renk NUL", Put, true, [RenkNul], 422, "text.invalid_characters", "color"),
        new("20.11", "VAR, km eksik", Put, true, [KmYok], 422, "vehicle.core_field_missing", "mileageKilometers"),
        new("21", "VAR, bilinmeyen model + yıl 1800", Put, true, [ModelBilinmeyen, Yil1800], 422, "vehicle.implausible_model_year", "modelYear"),
        new("22", "VAR, bilinmeyen kasa + km −1", Put, true, [KasaBilinmeyen, KmEksi], 422, "vehicle.negative_mileage", "mileageKilometers"),
        new("23", "VAR, şase değişik + NEL", Put, true, [SaseDegisik, Opsiyonel(TramerDegeri("1000\u0085"))], 422, "text.invalid_characters", Tramer),
        new("24", "VAR, şase değişik + km −1", Put, true, [SaseDegisik, KmEksi], 422, "vehicle.negative_mileage", "mileageKilometers"),
        new("25", "VAR, şase değişik + şube boş", Put, true, [SaseDegisik, SubeBos], 422, "vehicle.branch_required", "branchId"),
        new("26", "VAR, bilinmeyen şube + NEL", Put, true, [SubeBilinmeyen, Opsiyonel(TramerDegeri("1000\u0085"))], 422, "text.invalid_characters", Tramer),
        new("27", "medya YOK, yinelenen var olmayan kimlik ×2", Medya, false, [], 422, "vehicle.duplicate_media_asset", null, MedyaDeseni: "aa"),
        new("28", "medya VAR, yinelenen var olmayan kimlik ×2", Medya, true, [], 422, "vehicle.duplicate_media_asset", null, MedyaDeseni: "aa"),
        new("29", "satışı geri alma YOK, boş gerekçe (X4)", GeriAl, false, [], 422, "listing.sale_reversal.reason_required", null),
        new("30", "kayıt, bilinmeyen model + yıl 1800", Post, false, [ModelBilinmeyen, Yil1800], 422, "vehicle.implausible_model_year", "modelYear"),
        new("31", "kayıt, bilinmeyen şube + km −1", Post, false, [SubeBilinmeyen, KmEksi], 422, "vehicle.negative_mileage", "mileageKilometers"),
    ];

    /// <summary>AC-5 — var olmayan araç ve YALNIZ veritabanına bağlı bir sorun: `404` hâlâ veritabanından önce.</summary>
    internal static readonly IReadOnlyList<Satir> YalnizVeritabani =
    [
        new("AC-5.model", "YOK, bilinmeyen model", Put, false, [ModelBilinmeyen], 404, "vehicle.not_found", "vehicleId"),
        new("AC-5.kasa", "YOK, bilinmeyen kasa tipi", Put, false, [KasaBilinmeyen], 404, "vehicle.not_found", "vehicleId"),
        new("AC-5.sube", "YOK, bilinmeyen şube", Put, false, [SubeBilinmeyen], 404, "vehicle.not_found", "vehicleId"),
        new("AC-5.sase", "YOK, şase değişik", Put, false, [SaseDegisik], 404, "vehicle.not_found", "vehicleId"),
        new("AC-7", "YOK, iki opsiyonel girdi: ilki geçerli (boş harita), ikincisi NEL", Put, false, [Opsiyonel(HaritaBos(), TramerDegeri("1000\u0085"))], 422, "text.invalid_characters", Tramer),
        new("AC-13.model", "kayıt, yalnız bilinmeyen model", Post, false, [ModelBilinmeyen], 422, "vehicle.reference_not_found", "vehicleModelId"),
        new("AC-13.sube", "kayıt, yalnız bilinmeyen şube", Post, false, [SubeBilinmeyen], 422, "vehicle.branch_not_found", "branchId"),
        new("AC-15.abb", "medya VAR, yinelenen 2. ve 3. sırada (S18)", Medya, true, [], 422, "vehicle.duplicate_media_asset", null, MedyaDeseni: "abb"),
        new("AC-16.yok", "medya YOK, tekil var olmayan varlık", Medya, false, [], 404, "vehicle.not_found", "vehicleId", MedyaDeseni: "a"),
        new("AC-16.bos", "medya YOK, boş liste", Medya, false, [], 404, "vehicle.not_found", "vehicleId"),
        new("AC-16.var", "medya VAR, tekil var olmayan varlık", Medya, true, [], 422, "vehicle.media_asset_not_found", null, MedyaDeseni: "a"),
    ];

    /// <summary>
    /// AC-27 (CLARIFY B3) — R9'un düzenleme listesindeki her ardışık çift, iki girdi içi ve iki girdiler arası satır;
    /// var olmayan araç kimliğiyle.
    /// </summary>
    internal static readonly IReadOnlyList<Satir> DuzenlemeCiftleri =
    [
        new("R9.D01", "renk NUL + kasa boş", Put, false, [RenkNul, KasaBos], 422, "text.invalid_characters", "color"),
        new("R9.D02", "kasa boş + fiyat −1", Put, false, [KasaBos, FiyatEksi], 422, "vehicle.core_field_missing", "bodyType"),
        new("R9.D03", "fiyat −1 + başlık NUL", Put, false, [FiyatEksi, BaslikNul], 422, "vehicle.invalid_price", "price"),
        new("R9.D04", "başlık NUL + açıklama NUL", Put, false, [BaslikNul, AciklamaNul], 422, "text.invalid_characters", "listingTitle"),
        new("R9.D05", "açıklama NUL + km eksik", Put, false, [AciklamaNul, KmYok], 422, "text.invalid_characters", "listingDescription"),
        new("R9.D06", "km eksik + yıl eksik", Put, false, [KmYok, YilYok], 422, "vehicle.core_field_missing", "mileageKilometers"),
        new("R9.D07", "yıl eksik + km −1 (en riskli halka)", Put, false, [YilYok, KmEksi], 422, "vehicle.core_field_missing", "modelYear"),
        new("R9.D08", "km −1 + yıl 1800", Put, false, [KmEksi, Yil1800], 422, "vehicle.negative_mileage", "mileageKilometers"),
        new("R9.D09", "yıl 1800 + şube boş", Put, false, [Yil1800, SubeBos], 422, "vehicle.implausible_model_year", "modelYear"),
        new("R9.D10", "şube boş + model boş", Put, false, [SubeBos, ModelBos], 422, "vehicle.branch_required", "branchId"),
        new("R9.D11", "model boş + opsiyonel NEL", Put, false, [ModelBos, Opsiyonel(TramerDegeri("1000\u0085"))], 422, "vehicle.reference_not_found", "vehicleModelId"),
        new("R9.G1", "girdi içi: tramer harita taşır ve değer NEL (biçim, metin kuralından önce)", Put, false, [Opsiyonel(new JsonObject { ["fieldKey"] = Tramer, ["value"] = "1000\u0085", ["partMap"] = new JsonArray() })], 422, "vehicle.invalid_field_value", Tramer),
        new("R9.G2", "girdi içi: tramer abc NEL (ayrıştırma, metin kuralından önce)", Put, false, [Opsiyonel(TramerDegeri("abc\u0085"))], 422, "vehicle.invalid_field_value", Tramer),
        new("R9.A1", "girdiler arası: harita null, sonra tramer abc", Put, false, [Opsiyonel(HaritaNull(), TramerDegeri("abc"))], 422, "vehicle.invalid_field_value", Harita),
        new("R9.A2", "girdiler arası: tramer abc, sonra harita null", Put, false, [Opsiyonel(TramerDegeri("abc"), HaritaNull())], 422, "vehicle.invalid_field_value", Tramer),
    ];

    /// <summary>AC-28 (CLARIFY B3) — kayıtta R9 listesinin her ardışık çifti.</summary>
    internal static readonly IReadOnlyList<Satir> KayitCiftleri =
    [
        new("R9.K1", "şase NUL + renk NUL", Post, false, [SaseNul, RenkNul], 422, "text.invalid_characters", "vin"),
        new("R9.K2", "renk NUL + kasa boş", Post, false, [RenkNul, KasaBos], 422, "text.invalid_characters", "color"),
        new("R9.K3", "kasa boş + fiyat −1", Post, false, [KasaBos, FiyatEksi], 422, "vehicle.core_field_missing", "bodyType"),
        new("R9.K4", "fiyat −1 + km −1 (en riskli halka)", Post, false, [FiyatEksi, KmEksi], 422, "vehicle.invalid_price", "price"),
        new("R9.K5", "km −1 + yıl 1800", Post, false, [KmEksi, Yil1800], 422, "vehicle.negative_mileage", "mileageKilometers"),
        new("R9.K6", "yıl 1800 + şube boş", Post, false, [Yil1800, SubeBos], 422, "vehicle.implausible_model_year", "modelYear"),
        new("R9.K7", "şube boş + model boş", Post, false, [SubeBos, ModelBos], 422, "vehicle.branch_required", "branchId"),
    ];

    public static TheoryData<string> MatrisNo => [.. Matris.Select(satir => satir.No)];

    public static TheoryData<string> YalnizVeritabaniNo => [.. YalnizVeritabani.Select(satir => satir.No)];

    public static TheoryData<string> DuzenlemeCiftNo => [.. DuzenlemeCiftleri.Select(satir => satir.No)];

    public static TheoryData<string> KayitCiftNo => [.. KayitCiftleri.Select(satir => satir.No)];

    // ================================================================ matris

    [Theory(DisplayName = "0035/AC-1, AC-2, AC-3, AC-9, AC-11, AC-14, AC-15: § Context tablosunun 31 satırı — tam status, errorCode ve field")]
    [MemberData(nameof(MatrisNo))]
    public async Task Matris_Satiri(string no) => await BekleAsync(Matris.Single(satir => satir.No == no));

    [Theory(DisplayName = "0035/AC-4, AC-5, AC-7, AC-13, AC-16: var eşleri — 404 hâlâ veritabanından önce, ikinci opsiyonel girdi, kayıt ve medya bugünkü kodları")]
    [MemberData(nameof(YalnizVeritabaniNo))]
    public async Task VarEsi_Satiri(string no) => await BekleAsync(YalnizVeritabani.Single(satir => satir.No == no));

    [Theory(DisplayName = "0035/AC-27: düzenlemede iki bellek içi hata — dönen hata R9 sırasında önce gelendir (her ardışık çift, girdi içi, girdiler arası)")]
    [MemberData(nameof(DuzenlemeCiftNo))]
    public async Task R9_DuzenlemeCifti(string no) => await BekleAsync(DuzenlemeCiftleri.Single(satir => satir.No == no));

    [Theory(DisplayName = "0035/AC-28: kayıtta iki bellek içi hata — dönen hata R9 sırasında önce gelendir; aynı gövde iki kez aynı yanıtı alır")]
    [MemberData(nameof(KayitCiftNo))]
    public async Task R9_KayitCifti(string no)
    {
        Satir satir = KayitCiftleri.Single(aday => aday.No == no);
        JsonObject govde = await GovdeAsync(satir);

        string birinci = await BekleAsync(satir, govde);
        string ikinci = await BekleAsync(satir, govde);

        Assert.Equal(birinci, ikinci);
    }

    // ================================================================ AC-6, AC-10

    [Theory(DisplayName = "0035/AC-6: kapalı tramer + bozuk değer 422 vehicle.invalid_field_value (a); kapalı tramer + geçerli değer 422 vehicle.field_closed (b, var eşi); QA 2 BULGU-3: kapalı tramer (geçerli) + bilinmeyen model → reference_not_found (c), + bilinmeyen şube → branch_not_found (d) — kapalılık aşama 3'ün sonunda")]
    [InlineData("AC-6a", "abc", "", "vehicle.invalid_field_value", Tramer)]
    [InlineData("AC-6b", "1000", "", "vehicle.field_closed", Tramer)]
    [InlineData("AC-6c", "1000", "model", "vehicle.reference_not_found", "vehicleModelId")]
    [InlineData("AC-6d", "1000", "sube", "vehicle.branch_not_found", "branchId")]
    public async Task KapaliAlan(string no, string deger, string ek, string kod, string alan)
    {
        try
        {
            HttpResponseMessage kapandi = await Yonetici.PutAsync(
                new Uri($"{Ayarlar}/{Tramer}", UriKind.Relative),
                Json(new JsonObject { ["formState"] = "closed", ["publicVisibility"] = "hidden", ["version"] = 1 }));
            Assert.True(kapandi.StatusCode == HttpStatusCode.OK, await kapandi.Content.ReadAsStringAsync());

            Func<JsonObject, JsonObject>[] bozmalar = ek switch
            {
                "model" => [ModelBilinmeyen, Opsiyonel(TramerDegeri(deger))],
                "sube" => [SubeBilinmeyen, Opsiyonel(TramerDegeri(deger))],
                _ => [Opsiyonel(TramerDegeri(deger))],
            };
            await BekleAsync(new Satir(no, $"VAR, kapalı tramer {deger} {ek}", Put, true, bozmalar, 422, kod, alan));
        }
        finally
        {
            await ResetSettingsAsync();
        }
    }

    [Fact(DisplayName = "0035/AC-10: AC-3'ün reddedilen her isteğinden sonra aracın kilometresi, şasesi ve opsiyonel değerleri (ayrıntı ucunun tamamı) değişmemiş")]
    public async Task Reddedilen_AracaDokunmaz()
    {
        (Guid id, _) = await VarAsync();
        string once = await AyrintiAsync(id);

        foreach (Satir satir in Matris.Where(satir => satir.Uc == Put && satir.Var && satir.Durum == 422 && string.CompareOrdinal(satir.No, "21") >= 0))
        {
            await BekleAsync(satir);
            Assert.True(once == await AyrintiAsync(id), $"Satır {satir.No} aracı değiştirdi.");
        }
    }

    // ================================================================ R5: komut sayacı (AC-8, AC-12, AC-14–16, AC-26)

    [Fact(DisplayName = "0035/AC-8, AC-26: bellek içi redde (satır 2–9) dört araç şemasında 0 komut — eşzamanlı bariyerli gürültü isteğiyle; aynı düzenekte veritabanına bağlı üç red > 0 (vehicle_catalog, vehicle_reference, dealership) ve satır 1 vehicle_catalog ≥ 1")]
    public async Task Sayac_BellekIciRedVeritabaninaGitmez()
    {
        // AC-26 — sıfırlar ancak aynı düzenek aynı koşuda sayabiliyorsa kabul edilir.
        (Guid varId, string vin) = await VarAsync();
        (Satir Satir, string Sema)[] veritabani =
        [
            (new("AC-26.sase", "VAR, şase değişik", Put, true, [SaseDegisik], 422, "vehicle.vin_immutable", "vin"), "vehicle_catalog"),
            (new("AC-26.model", "VAR, bilinmeyen model", Put, true, [ModelBilinmeyen], 422, "vehicle.reference_not_found", "vehicleModelId"), "vehicle_reference"),
            (new("AC-26.sube", "VAR, bilinmeyen şube", Put, true, [SubeBilinmeyen], 422, "vehicle.branch_not_found", "branchId"), "dealership"),
        ];

        foreach ((Satir satir, string sema) in veritabani)
        {
            SemaSayaci.Sayim sayi = await SayarakBekleAsync(satir);
            Assert.True(sayi.Pozitif(sema), $"{satir.No}: {sema} bir katmanda 0 — sayaç bu şemayı görmüyor ({sayi}).");
        }

        SemaSayaci.Sayim bir = await SayarakBekleAsync(Matris.Single(satir => satir.No == "01"));
        Assert.True(bir.Pozitif("vehicle_catalog"), $"Satır 1: aracın okunması bir katmanda sayılmıyor ({bir}).");

        foreach (Satir satir in Matris.Where(satir => satir.No is "02" or "03" or "04" or "05" or "06" or "07" or "08" or "09"))
        {
            SemaSayaci.Sayim sayi = await SayarakBekleAsync(satir);
            Assert.True(sayi.Sifir(AracSemalari), $"Satır {satir.No}: {sayi}");
        }

        Assert.NotEqual(Guid.Empty, varId);
        Assert.False(string.IsNullOrEmpty(vin));
    }

    [Fact(DisplayName = "0035/AC-12: bellek içi sorunla reddedilen kayıt (yıl 1800, şube boş, model boş) dört araç şemasında 0 komut; geçerli kayıt üç araç şemasında ≥ 1 (var eşi)")]
    public async Task Sayac_Kayit()
    {
        foreach (Satir satir in new Satir[]
        {
            new("AC-12.yil", "kayıt, yıl 1800", Post, false, [Yil1800], 422, "vehicle.implausible_model_year", "modelYear"),
            new("AC-12.sube", "kayıt, şube boş", Post, false, [SubeBos], 422, "vehicle.branch_required", "branchId"),
            new("AC-12.model", "kayıt, model boş", Post, false, [ModelBos], 422, "vehicle.reference_not_found", "vehicleModelId"),
        })
        {
            SemaSayaci.Sayim sayi = await SayarakBekleAsync(satir);
            Assert.True(sayi.Sifir(AracSemalari), $"{satir.No}: {sayi}");
        }

        SemaSayaci.Sayim gecerli = await SayarakBekleAsync(new Satir("AC-12.gecerli", "kayıt, geçerli", Post, false, [], 201, null, null));
        Assert.True(new[] { "vehicle_catalog", "vehicle_reference", "dealership" }.All(gecerli.Pozitif), gecerli.ToString());
    }

    [Fact(DisplayName = "0035/AC-14, AC-15, AC-16: medyada yinelenen kimlik vehicle_catalog ve media'da 0 komut (YOK ve VAR); tekil var olmayan varlık media > 0 (var eşi)")]
    public async Task Sayac_Medya()
    {
        foreach (string no in new[] { "27", "28" })
        {
            SemaSayaci.Sayim sayi = await SayarakBekleAsync(Matris.Single(satir => satir.No == no));
            Assert.True(sayi.Sifir(["vehicle_catalog", "media"]), $"Satır {no}: {sayi}");
        }

        SemaSayaci.Sayim ucuncu = await SayarakBekleAsync(YalnizVeritabani.Single(satir => satir.No == "AC-15.abb"));
        Assert.True(ucuncu.Sifir(["vehicle_catalog", "media"]), $"AC-15.abb: {ucuncu}");

        SemaSayaci.Sayim varEsi = await SayarakBekleAsync(YalnizVeritabani.Single(satir => satir.No == "AC-16.var"));
        Assert.True(varEsi.Pozitif("media"), $"AC-16: varlık araması bir katmanda sayılmıyor ({varEsi}).");
    }

    // ================================================================ yansıtma yok (şart (a))

    private const string IsaretTramer = "735291046";

    [Fact(DisplayName = "0035/AC-24, AC-25: ayırt edici işaret 422 gövdesinde ve isteğin TraceId'li günlük kayıtlarında yok; gövde yalnız type/status/errorCode/field(/locale); her istekte ≥ 1 kayıt ve işaret gönderilen baytlarda var (var eşleri)")]
    public async Task Yansitma_GovdeVeGunluk()
    {
        GizlilikYakalayicisi yakalayici = new();
        (HttpClient yonetici, _, _) = await ortam.GizlilikHostuAsync(yakalayici);
        (Guid varId, string vin) = await VarAsync();
        string[] izinli = ["type", "status", "errorCode", "field", "locale"];

        (string Isaret, HttpMethod Metot, string Adres, JsonObject Govde)[] istekler =
        [
            (IsaretTramer, HttpMethod.Put, $"{Araclar}/{Guid.CreateVersion7()}", Opsiyonel(TramerDegeri(IsaretTramer + "\u0085"))(Gecerli(vin))),
            ("ISARET0035RENK", HttpMethod.Put, $"{Araclar}/{Guid.CreateVersion7()}", Renk("ISARET0035RENK\u0000")(Gecerli(vin))),
            ("ISARET0035BASLIK", HttpMethod.Put, $"{Araclar}/{Guid.CreateVersion7()}", Baslik("ISARET0035BASLIK\u0001")(Gecerli(vin))),
            ("ISARET0035SASE01", HttpMethod.Put, $"{Araclar}/{varId}", Sase("ISARET0035SASE01")(Gecerli(vin))),
            ("ISARET0035KAYIT1", HttpMethod.Post, Araclar, Yil1800(Sase("ISARET0035KAYIT1")(Kayit()))),
            ("isaret0035rol", HttpMethod.Post, $"{AdminSurface.RoutePrefix}/staff/{Guid.CreateVersion7()}/role", new JsonObject { ["role"] = "isaret0035rol" }),
        ];

        foreach ((string isaret, HttpMethod metot, string adres, JsonObject govde) in istekler)
        {
            string gonderilen = govde.ToJsonString();
            Assert.Contains(isaret, gonderilen, StringComparison.Ordinal);

            (HttpRequestMessage istek, string iz) = BaglamaOrtami.Izli(metot, adres, Json(govde));
            HttpResponseMessage yanit = await yonetici.SendAsync(istek);
            string metin = await yanit.Content.ReadAsStringAsync();

            Assert.True(yanit.StatusCode == HttpStatusCode.UnprocessableEntity, $"{isaret}: {(int)yanit.StatusCode} {metin}");
            Assert.False(IsaretVar(metin, isaret), $"{isaret}: işaret 422 gövdesinde.");
            Assert.All(JsonDocument.Parse(metin).RootElement.EnumerateObject(), alan => Assert.Contains(alan.Name, izinli));

            GizlilikYakalayicisi.Kayit[] kayitlar = [.. yakalayici.Kayitlar.Where(kayit => BaglamaOrtami.IstegeAit(kayit.Metin, iz))];
            Assert.True(kayitlar.Length >= 1, $"{isaret}: yakalayıcı isteği görmüyor (0 kayıt).");
            Assert.DoesNotContain(kayitlar, kayit => IsaretVar(kayit.Metin, isaret));
        }
    }

    [Fact(DisplayName = "0035/AC-25 (PM kararı (b)): işaret araması 16–32 haneli onaltılık koşuları boşaltır ama maskelenmemiş bir kontrol satırındaki işareti yine bulur")]
    public void Yansitma_IsaretAramasiKontrolu()
    {
        const string Iz = "4bf92f3577b34da6a3ce929d0e0e4736";
        Assert.True(IsaretVar($"Warning CarGallery deger={IsaretTramer} | TraceId:{Iz}, SpanId:00f067aa0ba902b7", IsaretTramer));
        Assert.True(IsaretVar("ISARET0035SASE01 alındı", "ISARET0035SASE01"));
        Assert.False(IsaretVar($"TraceId:{Iz[..10]}{IsaretTramer}{Iz[..13]}", IsaretTramer));
    }

    /// <summary>İşaret metinde mi; önce 16–32 haneli onaltılık koşular (TraceId, SpanId) boşaltılır (PM kararı (b)).</summary>
    internal static bool IsaretVar(string metin, string isaret) =>
        OnaltilikKosu().Replace(metin, string.Empty).Contains(isaret, StringComparison.OrdinalIgnoreCase);

    [GeneratedRegex("[0-9a-f]{16,32}")]
    private static partial Regex OnaltilikKosu();

    // ================================================================ gönderme

    private async Task<string> BekleAsync(Satir satir) => await BekleAsync(satir, await GovdeAsync(satir));

    /// <summary>İsteği gönderir, tam status/errorCode/field'ı doğrular; yanıtın üç değerini döner.</summary>
    private async Task<string> BekleAsync(Satir satir, JsonObject govde)
    {
        (HttpRequestMessage istek, _) = await IstekAsync(satir, govde);
        HttpResponseMessage yanit = await Yonetici.SendAsync(istek);
        return await DogrulaAsync(satir, yanit);
    }

    private async Task<SemaSayaci.Sayim> SayarakBekleAsync(Satir satir)
    {
        BaglamaOrtami.Gunluk gunluk = ortam.Gunlugu("Production");
        (HttpRequestMessage istek, string iz) = await IstekAsync(satir, await GovdeAsync(satir));
        (HttpRequestMessage gurultu, string gurultuIzi) = BaglamaOrtami.Izli(HttpMethod.Get, Araclar);
        using NpgsqlGunlugu.Olcum surucu = NpgsqlGunlugu.Kur(iz, gurultuIzi);

        // CLARIFY B6 — ölçülen istekle AYNI ANDA, başka TraceId'li ve veritabanına giden bir istek. Bariyer gönderim
        // anına konur (paralel-test-bariyer): zaman penceresiyle sayan bir sayaç onu da sayardı (S23).
        using Barrier bariyer = new(2);
        Task<HttpResponseMessage> olculen = Task.Run(async () =>
        {
            bariyer.SignalAndWait();
            return await Yonetici.SendAsync(istek);
        });
        Task<HttpResponseMessage> gurultuYaniti = Task.Run(async () =>
        {
            bariyer.SignalAndWait();
            return await Yonetici.SendAsync(gurultu);
        });
        await Task.WhenAll(olculen, gurultuYaniti);

        Assert.Equal(HttpStatusCode.OK, (await gurultuYaniti).StatusCode);
        Assert.True(SemaSayaci.IkiKatman(gunluk.Kuyruk, surucu.Kuyruk, gurultuIzi).Pozitif("vehicle_catalog"), "Gürültü isteği vehicle_catalog'u okumadı.");

        await DogrulaAsync(satir, await olculen);
        return SemaSayaci.IkiKatman(gunluk.Kuyruk, surucu.Kuyruk, iz);
    }

    private async Task<(HttpRequestMessage Istek, string Iz)> IstekAsync(Satir satir, JsonObject govde)
    {
        Guid hedef = satir.Var ? (await VarAsync()).Id : Guid.CreateVersion7();

        return satir.Uc switch
        {
            Put => BaglamaOrtami.Izli(HttpMethod.Put, $"{Araclar}/{hedef}", Json(govde)),
            Medya => BaglamaOrtami.Izli(HttpMethod.Put, $"{Araclar}/{hedef}/media", Json(govde)),
            GeriAl => BaglamaOrtami.Izli(HttpMethod.Post, $"{Araclar}/{hedef}/revert-sale", Json(govde)),
            Post => BaglamaOrtami.Izli(HttpMethod.Post, Araclar, Json(govde)),
            _ => throw new ArgumentOutOfRangeException(nameof(satir), satir.Uc, null),
        };
    }

    private async Task<JsonObject> GovdeAsync(Satir satir)
    {
        JsonObject govde = satir.Uc switch
        {
            Put => Gecerli((await VarAsync()).Vin),
            Medya => MedyaGovdesi(satir.MedyaDeseni),
            GeriAl => new JsonObject { ["reason"] = string.Empty, ["expectedStatus"] = "sold" },
            Post => Kayit(),
            _ => throw new ArgumentOutOfRangeException(nameof(satir), satir.Uc, null),
        };

        foreach (Func<JsonObject, JsonObject> bozma in satir.Bozmalar)
        {
            govde = bozma(govde);
        }

        return govde;
    }

    /// <summary>Desenin her harfi bir var olmayan varlık kimliği; aynı harf aynı kimlik ("abb": ikinci ve üçüncü aynı).</summary>
    private static JsonObject MedyaGovdesi(string desen)
    {
        Dictionary<char, Guid> kimlikler = desen.Distinct().ToDictionary(harf => harf, _ => Guid.CreateVersion7());
        return new JsonObject { ["mediaAssetIds"] = new JsonArray([.. desen.Select(harf => (JsonNode)kimlikler[harf].ToString())]) };
    }

    private static async Task<string> DogrulaAsync(Satir satir, HttpResponseMessage yanit)
    {
        string metin = await yanit.Content.ReadAsStringAsync();
        string ozet = $"Satır {satir.No} ({satir.Aciklama}): {(int)yanit.StatusCode} {metin}";

        Assert.True((int)yanit.StatusCode == satir.Durum, ozet);

        if (satir.Kod is null)
        {
            return $"{(int)yanit.StatusCode}";
        }

        JsonElement kok = JsonDocument.Parse(metin).RootElement;
        string? kod = kok.TryGetProperty("errorCode", out JsonElement k) ? k.GetString() : null;
        string? alan = kok.TryGetProperty("field", out JsonElement a) ? a.GetString() : null;

        Assert.True(kod == satir.Kod, ozet);
        Assert.True(alan == satir.Alan, ozet);

        return $"{(int)yanit.StatusCode} {kod} {alan}";
    }

    // ================================================================ kurulum

    private Task<(Guid Id, string Vin)> VarAsync() => VarAraclar.GetValue(ortam, _ => KurAsync());

    private async Task<(Guid Id, string Vin)> KurAsync()
    {
        JsonObject govde = Kayit();
        HttpResponseMessage acildi = await Yonetici.PostAsync(new Uri(Araclar, UriKind.Relative), Json(govde));
        string metin = await acildi.Content.ReadAsStringAsync();
        Assert.True(acildi.StatusCode == HttpStatusCode.Created, metin);

        return (JsonDocument.Parse(metin).RootElement.GetProperty("vehicleId").GetGuid(), govde["vin"]!.GetValue<string>());
    }

    private async Task<string> AyrintiAsync(Guid id)
    {
        HttpResponseMessage yanit = await Yonetici.GetAsync(new Uri($"{Araclar}/{id}", UriKind.Relative));
        string metin = await yanit.Content.ReadAsStringAsync();
        Assert.True(yanit.StatusCode == HttpStatusCode.OK, metin);
        return metin;
    }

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

    private JsonObject Gecerli(string vin)
    {
        JsonObject govde = Kayit();
        govde["vin"] = vin;
        govde["listingTitle"] = new JsonObject { ["tr"] = "Temiz araç" };
        govde["listingDescription"] = new JsonObject { ["tr"] = "Bakımları yapıldı" };
        govde["optionalValues"] = new JsonArray();
        return govde;
    }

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

    private static StringContent Json(JsonNode govde) => new(govde.ToJsonString(), Encoding.UTF8, "application/json");

    // ================================================================ bozmalar

    private static JsonObject Ata(JsonObject govde, string ad, JsonNode? deger)
    {
        govde[ad] = deger;
        return govde;
    }

    private static JsonObject RenkNul(JsonObject govde) => Ata(govde, "color", new JsonObject { ["tr"] = "Bey\u0000az" });

    private static Func<JsonObject, JsonObject> Renk(string deger) => govde => Ata(govde, "color", new JsonObject { ["tr"] = deger });

    private static JsonObject KasaBos(JsonObject govde) => Ata(govde, "bodyType", string.Empty);

    private static JsonObject KasaBilinmeyen(JsonObject govde) => Ata(govde, "bodyType", "bilinmeyen-kasa");

    private static JsonObject FiyatEksi(JsonObject govde) => Ata(govde, "priceAmount", -1m);

    private static JsonObject BaslikNul(JsonObject govde) => Ata(govde, "listingTitle", new JsonObject { ["tr"] = "Baş\u0000lık" });

    private static Func<JsonObject, JsonObject> Baslik(string deger) => govde => Ata(govde, "listingTitle", new JsonObject { ["tr"] = deger });

    private static JsonObject AciklamaNul(JsonObject govde) => Ata(govde, "listingDescription", new JsonObject { ["tr"] = "Açık\u0000lama" });

    private static JsonObject KmYok(JsonObject govde)
    {
        govde.Remove("mileageKilometers");
        return govde;
    }

    private static JsonObject YilYok(JsonObject govde)
    {
        govde.Remove("modelYear");
        return govde;
    }

    private static JsonObject KmEksi(JsonObject govde) => Ata(govde, "mileageKilometers", -1);

    private static JsonObject Yil1800(JsonObject govde) => Ata(govde, "modelYear", 1800);

    private static JsonObject YilMetin(JsonObject govde) => Ata(govde, "modelYear", "x");

    private static JsonObject SubeBos(JsonObject govde) => Ata(govde, "branchId", Guid.Empty);

    private static JsonObject SubeBilinmeyen(JsonObject govde) => Ata(govde, "branchId", Guid.CreateVersion7());

    private static JsonObject ModelBos(JsonObject govde) => Ata(govde, "vehicleModelId", Guid.Empty);

    private static JsonObject ModelBilinmeyen(JsonObject govde) => Ata(govde, "vehicleModelId", Guid.CreateVersion7());

    private static JsonObject SaseDegisik(JsonObject govde) => Ata(govde, "vin", "FARKLISASE0000001");

    private static JsonObject SaseNul(JsonObject govde) => Ata(govde, "vin", "SASE\u0000NUL000001");

    private static Func<JsonObject, JsonObject> Sase(string deger) => govde => Ata(govde, "vin", deger);

    private static Func<JsonObject, JsonObject> Opsiyonel(params JsonObject[] girdiler) =>
        govde => Ata(govde, "optionalValues", new JsonArray([.. girdiler.Select(girdi => (JsonNode)girdi.DeepClone())]));

    private static JsonObject TramerDegeri(string deger) => new() { ["fieldKey"] = Tramer, ["value"] = deger };

    private static JsonObject HaritaNull() => new() { ["fieldKey"] = Harita, ["partMap"] = null };

    private static JsonObject HaritaBos() => new() { ["fieldKey"] = Harita, ["partMap"] = new JsonArray() };
}
