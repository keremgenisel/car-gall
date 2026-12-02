using System.Diagnostics;
using CarGallery.BuildingBlocks;
using CarGallery.BuildingBlocks.Errors;

namespace CarGallery.Architecture.Tests;

/// <summary>
/// `0037` **AC-1** (D1, D1a) — <see cref="ProblemBody.Create"/>'in birim ölçüsü. Test kendi <see cref="Activity"/>'sini
/// başlatır (B5 iv): yoksa <see cref="Activity.Current"/> boştur ve düşme olayı ölçülemez. Olaylar testin KENDİ
/// etkinliğinden okunur; paralel koşan başka testlerin etkinlikleri karışmaz.
/// </summary>
public sealed class ProblemBodyTests
{
    private const string Kod = "test.code";
    private const string Deger = "ISARET0037DEGER";

    private static readonly ActivitySource Kaynak = new("CarGallery.Architecture.Tests.ProblemBody");

    private static readonly ActivityListener Dinleyici = Dinle();

    public static TheoryData<string> AyrilmisAdlar => ["type", "title", "status", "detail", "instance", "errorCode", "traceId"];

    [Theory(DisplayName = "0037/AC-1: ayrılmış adlı parametre yanıta yazılmaz; type/status/errorCode yazıcının, öbürleri yok; field yazılır; tek olay, değer etikette yok")]
    [MemberData(nameof(AyrilmisAdlar))]
    public void AyrilmisAd_Duser(string ad)
    {
        (Dictionary<string, object?> govde, ActivityEvent[] olaylar) = Olc(new Error(Kod, new Dictionary<string, string>
        {
            [ad] = Deger,
            ["field"] = "alan",
        }));

        Assert.Equal("about:blank", govde["type"]);
        Assert.Equal(422, Assert.IsType<int>(govde["status"]));
        Assert.Equal(Kod, govde["errorCode"]);
        Assert.Equal("alan", govde["field"]);
        Assert.Equal(["errorCode", "field", "status", "type"], govde.Keys.Order(StringComparer.Ordinal));
        Assert.DoesNotContain(govde.Values, deger => Equals(deger, Deger));

        ActivityEvent olay = Assert.Single(olaylar);
        Assert.Equal(ProblemBody.DroppedEvent, olay.Name);
        Dictionary<string, object?> etiketler = olay.Tags.ToDictionary(StringComparer.Ordinal);
        Assert.Equal(Kod, etiketler[ProblemBody.ErrorCodeTag]);
        Assert.Equal(ad, etiketler[ProblemBody.ParameterTag]);
        Assert.Equal(2, etiketler.Count);
        Assert.DoesNotContain(etiketler.Values, deger => Equals(deger, Deger));
    }

    [Fact(DisplayName = "0037/AC-1 (B7): büyük harfli `Status` ayrılmış DEĞİL — yazılır, status tamsayı kalır, olay yok")]
    public void BuyukHarfliStatus_Yazilir()
    {
        (Dictionary<string, object?> govde, ActivityEvent[] olaylar) = Olc(new Error(Kod, new Dictionary<string, string> { ["Status"] = "kapali" }));

        Assert.Equal("kapali", govde["Status"]);
        Assert.Equal(422, Assert.IsType<int>(govde["status"]));
        Assert.Empty(olaylar);
    }

    [Fact(DisplayName = "0037/AC-1 (var eşi): ayrılmış ad taşımayan hata olay üretmez; parametreler yazılır")]
    public void AyrilmisAdYok_OlayYok()
    {
        (Dictionary<string, object?> govde, ActivityEvent[] olaylar) = Olc(new Error(Kod, new Dictionary<string, string>
        {
            ["field"] = "alan",
            ["locale"] = "tr",
        }));

        Assert.Equal("alan", govde["field"]);
        Assert.Equal("tr", govde["locale"]);
        Assert.Equal(5, govde.Count);
        Assert.Empty(olaylar);
    }

    [Fact(DisplayName = "0037/AC-1: parametresiz hata yalnız üç üye taşır")]
    public void Parametresiz_UcUye()
    {
        (Dictionary<string, object?> govde, ActivityEvent[] olaylar) = Olc(new Error(Kod));

        Assert.Equal(["errorCode", "status", "type"], govde.Keys.Order(StringComparer.Ordinal));
        Assert.Empty(olaylar);
    }

    [Fact(DisplayName = "0037/AC-1 (D1a): Activity yoksa düşme yine olur, olay yazılacak yer yok")]
    public void ActivityYok_YineDuser()
    {
        Assert.Null(Activity.Current);

        Dictionary<string, object?> govde = ProblemBody.Create(409, new Error(Kod, new Dictionary<string, string> { ["status"] = Deger }));

        Assert.Equal(409, Assert.IsType<int>(govde["status"]));
        Assert.DoesNotContain(govde.Values, deger => Equals(deger, Deger));
    }

    [Fact(DisplayName = "0037/AC-1 (pozitif kontrol): ölçünün kendi etkinliği gerçekten başlıyor")]
    public void Olcum_EtkinlikBasliyor()
    {
        GC.KeepAlive(Dinleyici);
        using Activity? etkinlik = Kaynak.StartActivity("pozitif-kontrol");
        Assert.NotNull(etkinlik);
        Assert.Same(etkinlik, Activity.Current);
    }

    private static (Dictionary<string, object?> Govde, ActivityEvent[] Olaylar) Olc(Error hata)
    {
        GC.KeepAlive(Dinleyici);
        using Activity etkinlik = Kaynak.StartActivity("problem-body") ?? throw new InvalidOperationException("Dinleyici etkinliği başlatmadı.");
        Dictionary<string, object?> govde = ProblemBody.Create(422, hata);
        return (govde, [.. etkinlik.Events]);
    }

    private static ActivityListener Dinle()
    {
        ActivityListener dinleyici = new()
        {
            ShouldListenTo = kaynak => ReferenceEquals(kaynak, Kaynak) || kaynak.Name == "CarGallery.Architecture.Tests.ProblemBody",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
        };
        ActivitySource.AddActivityListener(dinleyici);
        return dinleyici;
    }
}
