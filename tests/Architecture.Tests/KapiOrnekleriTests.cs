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

    [Theory(DisplayName = "0030/AC-35 (algılayıcı, QA 2 BULGU-3): izin listesi dışındaki okuyucu adı (dizede de), harfe duyarsız ham SQL ve showcase_listings'te yıldızlı seçim ihlaldir; aynı satır yorumdayken değil")]
    [InlineData("class A { object B(ShowcaseListing r) => r.UnfilteredOptionalValues; }", true)]
    [InlineData("class A { object B(ShowcaseListing r) => r.UnfilteredPaintChangeMap; }", true)]
    [InlineData("class A { // r.UnfilteredOptionalValues\n }", false)]
    [InlineData("class A { /* r.UnfilteredPaintChangeMap */ }", false)]
    [InlineData("class A { void B() { var s = \"SELECT * FROM vehicle_catalog.showcase_listing_optional_values\"; } }", true)]
    [InlineData("class A { void B() { var s = $\"SELECT paint_change_map FROM {S}.showcase_listings\"; } }", true)]
    [InlineData("class A { void B() { var s = \"\"\"\n    SELECT l.paint_change_map\n    FROM vehicle_catalog.showcase_listings l\n    \"\"\"; } }", true)]
    [InlineData("class A { const string K = \"paint_change_map\"; }", false)]
    [InlineData("class A { // \"SELECT * FROM showcase_listing_optional_values\"\n }", false)]
    // QA 2 BULGU-3: dizedeki üye adı, harfe duyarsız SQL ve yıldızlı seçim.
    [InlineData("class A { IQueryable<ShowcaseListing> B(C c) => c.ShowcaseListings.Include(\"UnfilteredOptionalValues\"); }", true)]
    [InlineData("class A { object B(C c) => c.ShowcaseListings.Select(l => EF.Property<object>(l, \"UnfilteredPaintChangeMap\")); }", true)]
    [InlineData("class A { const string S = \"SELECT * FROM VEHICLE_CATALOG.SHOWCASE_LISTING_OPTIONAL_VALUES\"; }", true)]
    [InlineData("class A { const string S = \"select PAINT_CHANGE_MAP from vehicle_catalog.Showcase_Listings\"; }", true)]
    [InlineData("class A { void B() { var s = \"SELECT * FROM vehicle_catalog.showcase_listings\"; } }", true)]
    [InlineData("class A { void B() { var s = \"SELECT l.* FROM vehicle_catalog.showcase_listings l\"; } }", true)]
    [InlineData("class A { void B() { var s = \"SELECT l.slug FROM vehicle_catalog.showcase_listings l\"; } }", false)]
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

    [Theory(DisplayName = "0030/AC-76 (algılayıcı, QA 2 BULGU-1): ayara her biçimde yazıp finally'de ResetSettingsAsync çağırmayan dosya uygun değildir; muafiyet yalnız adı belli yardımcının çağrısı")]
    [InlineData("class T { async Task A() { ayar.FormState = x; await c.SaveChangesAsync(); } }", false)]
    [InlineData("class T { async Task A() { try { ayar.PublicVisibility = x; } finally { await database.ResetSettingsAsync(); } } }", true)]
    [InlineData("class T { void A() { c.VehicleFieldSettings.Add(new VehicleFieldSetting { FieldKey = \"x\" }); } }", false)]
    [InlineData("class T { Task A() => c.Database.ExecuteSqlRawAsync($\"UPDATE {S}.vehicle_field_settings SET form_state = 0\"); }", false)]
    [InlineData("class T { Task A() => db.Execute(\"DELETE FROM vehicle_catalog.vehicle_field_settings\"); void B() { try { } finally { ResetSettingsAsync(); } } }", true)]
    [InlineData("class T { void A() { var s = \"SELECT * FROM vehicle_catalog.vehicle_field_settings\"; } }", true)]
    // QA 2 BULGU-1: dizede `CREATE DATABASE` geçmesi artık muaf saymaz; yalnız adı listede olan yardımcının çağrısı.
    [InlineData("class T { void A() { var x = \"CREATE DATABASE goc\"; ayar.FormState = y; } }", false)]
    [InlineData("class T { async Task A() { using var c = await TazeVeritabaniAsync(\"x\", null); ayar.FormState = y; } }", true)]
    [InlineData("class T { Task A() => c.VehicleFieldSettings.Where(s => s.FieldKey == k).ExecuteUpdateAsync(u => u.SetProperty(s => s.Version, 9)); }", false)]
    [InlineData("class T { Task A() => c.Set<VehicleFieldSetting>().Where(s => true).ExecuteDeleteAsync(); }", false)]
    [InlineData("class T { Task A() => y.PutAsJsonAsync(\"/api/admin/catalog/field-settings/paint_change_map\", g); }", false)]
    [InlineData("class T { Task A() => y.SendAsync(new HttpRequestMessage(HttpMethod.Put, $\"{K}/field-settings/x\")); }", false)]
    [InlineData("class T { void A(List<VehicleFieldSetting> l) { c.UpdateRange(l); c.SaveChanges(); } }", false)]
    [InlineData("class T { void A(VehicleFieldSetting s) { c.Entry(s).Property(\"Version\").CurrentValue = 7; } }", false)]
    [InlineData("class T { Task A() => y.GetAsync(\"/api/admin/catalog/field-settings\"); }", true)]
    [InlineData("class T { void A() { try { ayar.FormState = y; } finally { Other(); } } }", false)]
    public void Yalitim_Algilanir(string kaynak, bool uygun)
    {
        Assert.Equal(uygun, AyarYalitimiKapisiTests.Uygun(OkumaModeliKapisiTests.Ayristir(kaynak).GetRoot()));
    }

    [Theory(DisplayName = "0030/AC-83 (algılayıcı, QA 2 BULGU-2): field-settings'e PUT (harfe duyarsız, şablon dizgi dahil), vehicle_field_settings'e SQL ya da ortak-ayar/ayar içe aktaran e2e metni algılanır; yalnız okuyan algılanmaz")]
    [InlineData("await request.put(`/api/admin/catalog/field-settings/paint_change_map`, { data })", true)]
    [InlineData("await page.request.fetch('/api/admin/catalog/field-settings/x', { method: 'PUT' })", true)]
    [InlineData("await sql(`UPDATE vehicle_catalog.vehicle_field_settings SET form_state = 0`)", true)]
    [InlineData("await page.route('**/api/catalog/field-settings', route => route.fulfill({ json }))", false)]
    [InlineData("const r = await request.get('/api/admin/catalog/field-settings')", false)]
    // QA 2 BULGU-2: harfe duyarsız PUT, şablon dizgi ve ortak yardımcının içe aktarılması.
    [InlineData("await page.request.fetch('/api/admin/catalog/field-settings/x', { method: 'put' })", true)]
    [InlineData("await page.request.fetch(`/api/admin/catalog/field-settings/${k}`, { method: `PUT` })", true)]
    [InlineData("import { tohumaDonAsync } from './ortak-ayar/ayar'", true)]
    public void E2e_Algilanir(string metin, bool yazar)
    {
        Assert.Equal(yazar, AyarYalitimiKapisiTests.E2eAyarYazar(metin));
    }

    [Theory(DisplayName = "0030/AC-67 (algılayıcı, QA 2 BULGU-4): LocalizedText ve PartMap'i birlikte sayan or örüntüsü ve || ifadesi algılanır; tek tip ve yorum algılanmaz")]
    [InlineData("class T { bool A(FieldValueKind k) => k is FieldValueKind.LocalizedText or FieldValueKind.PartMap; }", true)]
    [InlineData("class T { bool A(FieldValueKind k) => k is not (FieldValueKind.PartMap or FieldValueKind.LocalizedText); }", true)]
    [InlineData("class T { bool A(FieldValueKind k) => k == FieldValueKind.LocalizedText || k == FieldValueKind.PartMap; }", true)]
    [InlineData("class T { bool A(FieldValueKind k) => k is FieldValueKind.LocalizedText; }", false)]
    [InlineData("class T { // k is FieldValueKind.LocalizedText or FieldValueKind.PartMap\n }", false)]
    public void VitrinKanali_Algilanir(string kaynak, bool ihlal)
    {
        Assert.Equal(ihlal, VitrinKanaliKapisiTests.Ihlaller("x.cs", kaynak).Any());
    }
}
