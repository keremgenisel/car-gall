using CarGallery.BuildingBlocks;
using CarGallery.Modules.VehicleCatalog.Domain;

namespace CarGallery.Modules.VehicleCatalog.Tests.Domain;

/// <summary>
/// `0035` **D2** · AC-17 — yıl/km ve yinelenen medya kuralının tek yeri <see cref="Vehicle"/>'dır. Komutlar aynı
/// yöntemleri erken çağırır; agregatın yazma yolları (<see cref="Vehicle.ChangeCoreDetails"/>,
/// <see cref="Vehicle.Create"/>, <see cref="Vehicle.ReplaceMediaAssets"/>) aynı sonucu vermeyi sürdürür.
/// `VehicleTests.cs` değişmez.
/// </summary>
public sealed class VehicleCoreRuleTests
{
    public static TheoryData<int, int, string?> Sinirlar => new()
    {
        { 1900, 0, null },
        { 2200, 0, null },
        { 1899, 0, Vehicle.ImplausibleModelYear },
        { 2201, 0, Vehicle.ImplausibleModelYear },
        { 2019, 0, null },
        { 2019, -1, Vehicle.NegativeMileage },
        // R9 — önce km: ikisi birden bozuksa km'nin hatası döner.
        { 1800, -1, Vehicle.NegativeMileage },
    };

    [Theory(DisplayName = "0035/AC-17: ValidateCoreValues sınırları — yıl 1900 ve 2200 dâhil, km 0 geçerli, −1 geçersiz; ikisi bozuksa km önce")]
    [MemberData(nameof(Sinirlar))]
    public void ValidateCoreValues_Sinirlar(int yil, int km, string? beklenen)
    {
        Result sonuc = Vehicle.ValidateCoreValues(yil, km);

        Assert.Equal(beklenen, sonuc.IsFailure ? sonuc.Error.Code : null);
    }

    [Theory(DisplayName = "0035/AC-17: ChangeCoreDetails ve Create, ValidateCoreValues ile aynı sonucu verir (kendi denetimleri yerinde)")]
    [MemberData(nameof(Sinirlar))]
    public void YazmaYollari_AyniKurali(int yil, int km, string? beklenen)
    {
        Vehicle arac = new VehicleBuilder().Build();
        Result degisim = arac.ChangeCoreDetails(arac.Specification, arac.Color, yil, km, DateTimeOffset.UtcNow);

        Assert.Equal(beklenen, degisim.IsFailure ? degisim.Error.Code : null);

        Result<Vehicle> kayit = Vehicle.Create(
            arac.BranchId, arac.VehicleModelId, arac.Specification, arac.Color, yil, km, arac.Price, arac.Vin, DateTimeOffset.UtcNow);

        Assert.Equal(beklenen, kayit.IsFailure ? kayit.Error.Code : null);
    }

    public static TheoryData<string, bool> Desenler => new()
    {
        { string.Empty, false },
        { "a", false },
        { "ab", false },
        { "aa", true },
        { "abb", true },
        { "aba", true },
        { "abcc", true },
    };

    [Theory(DisplayName = "0035/AC-17: HasDuplicateMedia her konumdaki yineleneni bulur; ReplaceMediaAssets aynı kararla reddeder ve listeyi bozmaz")]
    [MemberData(nameof(Desenler))]
    public void HasDuplicateMedia_HerKonum(string desen, bool yinelenen)
    {
        Dictionary<char, Guid> kimlikler = desen.Distinct().ToDictionary(harf => harf, _ => Guid.CreateVersion7());
        Guid[] liste = [.. desen.Select(harf => kimlikler[harf])];

        Assert.Equal(yinelenen, Vehicle.HasDuplicateMedia(liste));

        Vehicle arac = new VehicleBuilder().WithoutMedia().Build();
        Result sonuc = arac.ReplaceMediaAssets(liste);

        Assert.Equal(yinelenen ? Vehicle.DuplicateMediaAsset : null, sonuc.IsFailure ? sonuc.Error.Code : null);
        Assert.Equal(yinelenen ? [] : liste, arac.MediaAssetIds);
    }
}
