using System.Text.Json.Serialization;
using CarGallery.Host.Errors;

namespace CarGallery.Host.Tests;

/// <summary>
/// `0029` **AC-62** (QA 2 BULGU-2 ile) — <c>JsonException.Path</c> → yanıtın <c>field</c>'i, gövdenin TİPİYLE
/// yürünerek. Sözlük anahtarı ve tipte karşılığı olmayan segment yazılmaz; yol orada kesilir.
/// </summary>
public sealed class BaglamaYoluTests
{
    private sealed record Aralik(string? Start, string? End);

    private sealed record Gun(string? From, List<Aralik>? Intervals);

    private sealed class Zincir
    {
        public Zincir? A { get; init; }
    }

    private sealed record Govde(
        List<Gun>? SpecialHours,
        Dictionary<string, List<Aralik>?>? OpeningHours,
        IReadOnlyDictionary<string, string>? Names,
        [property: JsonPropertyName("vinNo")] string? Vin,
        System.Text.Json.Nodes.JsonObject? Serbest,
        Zincir? A);

    [Theory(DisplayName = "0029/AC-62: $.specialHours[0].from → specialHours.0.from; iç içe indeks ve alan; özellik adı tipten (istemcinin yazımından değil); JsonPropertyName")]
    [InlineData("$.specialHours[0].from", "specialHours.0.from")]
    [InlineData("$.specialHours[0].intervals[1].start", "specialHours.0.intervals.1.start")]
    [InlineData("$.SPECIALHOURS[0].FROM", "specialHours.0.from")]
    [InlineData("$.VINNO", "vinNo")]
    public void Cevrilir(string yol, string beklenen) => Assert.Equal(beklenen, BindingErrorPath.From(yol, typeof(Govde)));

    [Theory(DisplayName = "0029/AC-62 (AP-08, QA 2 BULGU-2): sözlük ve serbest JSON'da yol kesilir — anahtar (ISARET7f3a9c, 'a b', gün adı) yazılmaz")]
    [InlineData("$.openingHours.ISARET7f3a9c", "openingHours")]
    [InlineData("$.openingHours.monday[0].start", "openingHours")]
    [InlineData("$.openingHours['a b']", "openingHours")]
    [InlineData("$.names.AyseYilmaz05321234567", "names")]
    [InlineData("$.serbest.GIZLI4242", "serbest")]
    [InlineData("$.names.Count", "names")]
    [InlineData("$.openingHours.keys", "openingHours")]
    [InlineData("$.serbest.count", "serbest")]
    [InlineData("$.specialHours[0].ISARET7f3a9c", "specialHours.0")]
    public void SozluktekKesilir(string yol, string beklenen) => Assert.Equal(beklenen, BindingErrorPath.From(yol, typeof(Govde)));

    [Theory(DisplayName = "0029/AC-62: $, boş, null, tipte olmayan ilk segment ($.x-y, $.ISARET7f3a9c), gövde tipi bilinmiyor → yok")]
    [InlineData("$")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("$.x-y")]
    [InlineData("$.ISARET7f3a9c")]
    public void Yazilmaz(string? yol) => Assert.Null(BindingErrorPath.From(yol, typeof(Govde)));

    [Fact(DisplayName = "0029/AC-62: gövde tipi bilinmiyorsa field yok")]
    public void TipYok() => Assert.Null(BindingErrorPath.From("$.specialHours[0].from", null));

    [Fact(DisplayName = "0029/AC-62: 127 karakterlik yol yazılır, 129 karakterlik yol yok")]
    public void Uzunluk()
    {
        string Yol(int n) => "$" + string.Concat(Enumerable.Repeat(".a", n));
        Assert.Equal(127, BindingErrorPath.From(Yol(64), typeof(Govde))!.Length);
        Assert.Null(BindingErrorPath.From(Yol(65), typeof(Govde)));
    }
}
