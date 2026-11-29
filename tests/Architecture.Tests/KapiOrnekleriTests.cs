namespace CarGallery.Architecture.Tests;

/// <summary>
/// `0030` — iki kapının (<see cref="OkumaModeliKapisiTests"/>, <see cref="AyarYalitimiKapisiTests"/>)
/// algılayıcıları örnek kaynakla sınanır. Bugünkü depoda ihlal olmadığı için kapının yeşili, algılayıcı hiç
/// çalışmasa da yeşil olurdu; bu örnekler algılayıcının ihlali GÖRDÜĞÜNÜ ve yorumu saymadığını kalıcı
/// olarak gösterir. PR'daki negatif kanıtlar (AC-70, AC-83) gerçek dosyalarla ayrıca alınır.
/// </summary>
public sealed class KapiOrnekleriTests
{
    private const string Okuyucu = "src/Modules/VehicleCatalog/VehicleCatalog/Application/Showcase/ShowcaseListingQueries.cs";
    private const string Tanimlayan = "src/Modules/VehicleCatalog/VehicleCatalog/Infrastructure/ReadModel/ShowcaseListing.cs";

    [Theory(DisplayName = "0030/AC-35 (algılayıcı): izin listesi dışındaki okuyucu adı ve ham SQL ihlaldir; aynı satır yorumdayken değil")]
    [InlineData("class A { object B(ShowcaseListing r) => r.UnfilteredOptionalValues; }", true)]
    [InlineData("class A { object B(ShowcaseListing r) => r.UnfilteredPaintChangeMap; }", true)]
    [InlineData("class A { // r.UnfilteredOptionalValues\n }", false)]
    [InlineData("class A { /* r.UnfilteredPaintChangeMap */ }", false)]
    [InlineData("class A { void B() { var s = \"SELECT * FROM vehicle_catalog.showcase_listing_optional_values\"; } }", true)]
    [InlineData("class A { void B() { var s = $\"SELECT paint_change_map FROM {S}.showcase_listings\"; } }", true)]
    [InlineData("class A { void B() { var s = \"\"\"\n    SELECT l.paint_change_map\n    FROM vehicle_catalog.showcase_listings l\n    \"\"\"; } }", true)]
    [InlineData("class A { const string K = \"paint_change_map\"; }", false)]
    [InlineData("class A { // \"SELECT * FROM showcase_listing_optional_values\"\n }", false)]
    public void Okuyucu_Algilanir(string kaynak, bool ihlal)
    {
        Microsoft.CodeAnalysis.SyntaxNode kok = OkumaModeliKapisiTests.Ayristir(kaynak).GetRoot();

        bool bulundu = OkumaModeliKapisiTests.AdIhlalleri(Okuyucu, kok).Concat(OkumaModeliKapisiTests.SqlIhlalleri(Okuyucu, kok)).Any();

        Assert.Equal(ihlal, bulundu);
    }

    [Theory(DisplayName = "0030/AC-35 AP-08 (algılayıcı): tanımlayan dosyada üye tanımı serbest, aynı dosyada okuma ihlaldir")]
    [InlineData("class ShowcaseListing { internal int UnfilteredPaintChangeMap { get; set; } }", false)]
    [InlineData("class ShowcaseListing { internal int UnfilteredPaintChangeMap { get; set; } internal int X => UnfilteredPaintChangeMap; }", true)]
    [InlineData("class ShowcaseListing { internal string Ad = nameof(UnfilteredOptionalValues); }", true)]
    public void Tanimlayan_YalnizTanim(string kaynak, bool ihlal)
    {
        Assert.Equal(ihlal, OkumaModeliKapisiTests.AdIhlalleri(Tanimlayan, OkumaModeliKapisiTests.Ayristir(kaynak).GetRoot()).Any());
    }

    [Theory(DisplayName = "0030/AC-76 (algılayıcı): ayara yazıp finally'de ResetSettingsAsync çağırmayan dosya uygun değildir")]
    [InlineData("class T { async Task A() { ayar.FormState = x; await c.SaveChangesAsync(); } }", false)]
    [InlineData("class T { async Task A() { try { ayar.PublicVisibility = x; } finally { await database.ResetSettingsAsync(); } } }", true)]
    [InlineData("class T { void A() { c.VehicleFieldSettings.Add(new VehicleFieldSetting { FieldKey = \"x\" }); } }", false)]
    [InlineData("class T { Task A() => c.Database.ExecuteSqlRawAsync($\"UPDATE {S}.vehicle_field_settings SET form_state = 0\"); }", false)]
    [InlineData("class T { Task A() => db.Execute(\"DELETE FROM vehicle_catalog.vehicle_field_settings\"); void B() { try { } finally { ResetSettingsAsync(); } } }", true)]
    [InlineData("class T { void A() { var s = \"SELECT * FROM vehicle_catalog.vehicle_field_settings\"; } }", true)]
    [InlineData("class T { void A() { var x = \"CREATE DATABASE goc\"; ayar.FormState = y; } }", true)]
    [InlineData("class T { void A() { try { ayar.FormState = y; } finally { Other(); } } }", false)]
    public void Yalitim_Algilanir(string kaynak, bool uygun)
    {
        Assert.Equal(uygun, AyarYalitimiKapisiTests.Uygun(OkumaModeliKapisiTests.Ayristir(kaynak).GetRoot()));
    }

    [Theory(DisplayName = "0030/AC-83 (algılayıcı): field-settings'e PUT ya da vehicle_field_settings'e SQL yazan e2e metni algılanır; yalnız okuyan algılanmaz")]
    [InlineData("await request.put(`/api/admin/catalog/field-settings/paint_change_map`, { data })", true)]
    [InlineData("await page.request.fetch('/api/admin/catalog/field-settings/x', { method: 'PUT' })", true)]
    [InlineData("await sql(`UPDATE vehicle_catalog.vehicle_field_settings SET form_state = 0`)", true)]
    [InlineData("await page.route('**/api/catalog/field-settings', route => route.fulfill({ json }))", false)]
    [InlineData("const r = await request.get('/api/admin/catalog/field-settings')", false)]
    public void E2e_Algilanir(string metin, bool yazar)
    {
        Assert.Equal(yazar, AyarYalitimiKapisiTests.E2eAyarYazar(metin));
    }
}
