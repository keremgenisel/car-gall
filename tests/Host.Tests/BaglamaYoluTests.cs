using CarGallery.Host.Errors;

namespace CarGallery.Host.Tests;

/// <summary>`0029` **AC-62** — `JsonException.Path` → yanıtın `field`'i. Kalıba uymayan yol hiç yazılmaz.</summary>
public sealed class BaglamaYoluTests
{
    [Theory(DisplayName = "0029/AC-62: $.specialHours[0].from → specialHours.0.from; iç içe indeks ve alan da çevrilir")]
    [InlineData("$.specialHours[0].from", "specialHours.0.from")]
    [InlineData("$.specialHours[0].intervals[1].start", "specialHours.0.intervals.1.start")]
    [InlineData("$.addresses.tr", "addresses.tr")]
    public void Cevrilir(string yol, string beklenen) => Assert.Equal(beklenen, BindingErrorPath.From(yol));

    [Theory(DisplayName = "0029/AC-62: $, boş, null, kalıba uymayan anahtar ($.openingHours['a b'], $.x-y) → yok")]
    [InlineData("$")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("$.openingHours['a b']")]
    [InlineData("$.x-y")]
    [InlineData("$.ISARET-7f3a9c")]
    public void Yazilmaz(string? yol) => Assert.Null(BindingErrorPath.From(yol));

    [Fact(DisplayName = "0029/AC-62: 128 karakterlik yol yazılır, 129 karakterlik yol yok")]
    public void Uzunluk()
    {
        Assert.Equal(128, BindingErrorPath.From("$." + new string('a', 128))!.Length);
        Assert.Null(BindingErrorPath.From("$." + new string('a', 129)));
    }
}
