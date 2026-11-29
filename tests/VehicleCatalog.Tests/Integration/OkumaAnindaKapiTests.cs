using CarGallery.BuildingBlocks;
using CarGallery.Modules.VehicleCatalog.Application.Detail;
using CarGallery.Modules.VehicleCatalog.Application.Projection;
using CarGallery.Modules.VehicleCatalog.Contracts.Detail;
using CarGallery.Modules.VehicleCatalog.Domain;
using CarGallery.Modules.VehicleCatalog.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CarGallery.Modules.VehicleCatalog.Tests.Integration;

/// <summary>
/// `0030` **D8.2** — okuma anında vitrin kapısı, `LocalizedText` kanalında (AC-32–34) ve D15 şart (d)'nin
/// ters sıra ölçüsü (AC-77). Ölçüler ilanı YENİDEN YANSITMADAN alınır: ayar değişir, ilan dokunulmaz.
/// Defterde `LocalizedText` tipli gerçek bir alan yok; test alanı yalnız ayar tablosuna ve yazma
/// modeline girer (`KarsilastirmaAlanAyariTests` deseni).
/// </summary>
[Collection(ShowcaseDatabaseCollection.Name)]
public sealed class OkumaAnindaKapiTests(ShowcaseDatabase database)
{
    private const string Alan = "okuma_kapisi_notu";
    private const string Metin = "Takasa açık";
    private static readonly DateTimeOffset Simdi = new(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);

    [Fact(DisplayName = "0030/AC-32, AC-33: LocalizedText alan Opsiyonel+Görünür iken attributes'ta; yeniden yansıtmadan Gizli'de ve Kapalı+Görünür'de yok; Opsiyonel+Görünür'e dönünce aynı metinle geri gelir")]
    public async Task Uygular_Gorunurlugu_OkumaAninda()
    {
        await database.ResetAsync();
        try
        {
            await AyarAsync(FieldFormState.Optional, FieldPublicVisibility.Visible, ekle: true);
            string slug = await YayinlaAsync(Alan);
            Assert.Equal(Metin, await DegerAsync(slug));

            await AyarAsync(FieldFormState.Optional, FieldPublicVisibility.Hidden);
            Assert.Null(await DegerAsync(slug));

            await AyarAsync(FieldFormState.Closed, FieldPublicVisibility.Visible);
            Assert.Null(await DegerAsync(slug));

            await AyarAsync(FieldFormState.Optional, FieldPublicVisibility.Visible);
            Assert.Equal(Metin, await DegerAsync(slug));
        }
        finally
        {
            await database.ResetSettingsAsync();
        }
    }

    [Fact(DisplayName = "0030/AC-34: ayar tablosunda satırı olmayan anahtarın okuma modelindeki değeri detay yanıtında yok")]
    public async Task Gizler_AyarSatiriOlmayani()
    {
        await database.ResetAsync();
        string slug = await YayinlaAsync("satiri_olmayan_alan");

        await using VehicleCatalogDbContext context = database.CreateContext();
        Assert.Contains(
            "satiri_olmayan_alan",
            await context.ShowcaseListings.AsNoTracking().Where(row => row.Slug == slug)
                .SelectMany(row => row.UnfilteredOptionalValues).Select(value => value.FieldKey).ToListAsync());
        Assert.DoesNotContain("satiri_olmayan_alan", await AnahtarlarAsync(slug));
    }

    /// <summary>
    /// D15 şart (d) — ters sıra. Önce ayarı değiştiren senaryo (tohuma dönüşüyle), ardından
    /// `VitrinTipKapisiTests`'in denetimi aynı ortak veritabanında. Negatif kanıt: senaryonun tohuma
    /// dönüşü kaldırılınca (<c>tohumaDon: false</c>) denetim `frontend_003_not`'u adıyla söyler.
    /// </summary>
    [Fact(DisplayName = "0030/AC-77: aynı veritabanında önce KarsilastirmaAlanAyariTests senaryosu (tohuma dönüşüyle), sonra VitrinTipKapisiTests denetimi — denetim yeşil")]
    public async Task TersSira_DenetimYesil()
    {
        await KarsilastirmaAlanAyariTests.SenaryoAsync(database);

        string[] sorunlular = await VitrinTipKapisiTests.SorunlularAsync(database);

        Assert.True(sorunlular.Length == 0, $"Tohuma dönmeyen alan(lar): {string.Join(", ", sorunlular)}");
    }

    private async Task AyarAsync(FieldFormState durum, FieldPublicVisibility gorunurluk, bool ekle = false)
    {
        await using VehicleCatalogDbContext context = database.CreateContext();
        if (ekle)
        {
            context.VehicleFieldSettings.Add(new VehicleFieldSetting
            {
                FieldKey = Alan,
                FormState = durum,
                PublicVisibility = gorunurluk,
                IsCore = false,
            });
        }
        else
        {
            VehicleFieldSetting ayar = await context.VehicleFieldSettings.SingleAsync(item => item.FieldKey == Alan);
            ayar.FormState = durum;
            ayar.PublicVisibility = gorunurluk;
        }

        await context.SaveChangesAsync();
    }

    /// <summary>Değer YAZMA MODELİNE yazılır ve ilan projektörden geçerek BİR KEZ yansıtılır.</summary>
    private async Task<string> YayinlaAsync(string alan)
    {
        Vehicle arac = new VehicleBuilder().Build();
        arac.SetOptionalFieldValue(
            alan,
            OptionalFieldValue.OfLocalizedText(LocalizedText.From([new(Locale.Create("tr").Value, Metin)])));
        Listing ilan = Listing.CreateDraft(arac.Id, showcaseSortWeight: 0);
        ListingSlug adres = ListingSlug.Create("Toyota Corolla", arac.ModelYear, ilan.Id).Value;
        ilan.Publish(adres, new FixedClock(Simdi));

        await using VehicleCatalogDbContext context = database.CreateContext();
        await new ShowcaseProjectionWriter(context, new SayanSubeSorgusu(), new FakeMediaAssetQueries())
            .ProjectAsync(arac, ilan, read: null, CancellationToken.None);
        await context.SaveChangesAsync();
        return adres.Value;
    }

    private async Task<ShowcaseListingDetailDto> DetayAsync(string slug)
    {
        await using VehicleCatalogDbContext context = database.CreateContext();
        ShowcaseListingDetailDto? detay = await new ShowcaseListingDetailQueries(
                context,
                new FakeModelNameResolver(),
                new FakeReferenceLabelResolver(),
                ShowcaseQueryHarness.Locales)
            .FindAsync(slug, "tr", CancellationToken.None);
        Assert.NotNull(detay);
        return detay;
    }

    private async Task<string?> DegerAsync(string slug) =>
        (await DetayAsync(slug)).Attributes.SingleOrDefault(item => item.Key == Alan)?.Value;

    private async Task<IReadOnlyList<string>> AnahtarlarAsync(string slug) =>
        [.. (await DetayAsync(slug)).Attributes.Select(item => item.Key)];
}
