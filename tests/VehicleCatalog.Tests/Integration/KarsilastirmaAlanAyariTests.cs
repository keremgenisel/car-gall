using CarGallery.BuildingBlocks;
using CarGallery.Modules.VehicleCatalog.Application.Detail;
using CarGallery.Modules.VehicleCatalog.Application.Projection;
using CarGallery.Modules.VehicleCatalog.Contracts.Detail;
using CarGallery.Modules.VehicleCatalog.Domain;
using CarGallery.Modules.VehicleCatalog.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CarGallery.Modules.VehicleCatalog.Tests.Integration;

/// <summary>
/// `frontend-003` **AC-55** (AP-08 revizyonu, Takım Yöneticisi kararı 2026-11-26) — karşılaştırma
/// ekranı her sütunu mevcut detay okumasıyla okur (D14) ve yalnız yanıttaki nitelikleri basar
/// (AC-54). Ayar burada veritabanında kapatılır (kurulum; `0030` D15 — davranış panel ucuyla Host
/// testlerinde ölçülür). Zincir GERÇEK: alan ayarı tablosu, yansıtma yazıcısı ve detay sorgusu
/// (`0030` D8: görünürlüğü okuma anında uygular), gerçek PostgreSQL'de.
///
/// <para>"Açıkken VAR" iddiası aynı testte: yalnız "yok" iddiası boş bir yanıtta da geçerdi.</para>
/// </summary>
[Collection(ShowcaseDatabaseCollection.Name)]
public sealed class KarsilastirmaAlanAyariTests(ShowcaseDatabase database)
{
    private const string Alan = "frontend_003_not";

    private static readonly DateTimeOffset Simdi = new(2026, 11, 26, 12, 0, 0, TimeSpan.Zero);

    [Fact(DisplayName = "frontend-003/AC-55 (a), 0030/D8: Alan açık ve public iken karşılaştırmanın okuduğu detay yanıtında nitelik VAR; alan veritabanında kapatılınca YOK, açılınca geri gelir — yeniden yansıtmadan da, yansıtınca da")]
    public Task Izler_AlanAyarini_DetayOkumasinda() => SenaryoAsync(database);

    /// <summary>
    /// Senaryonun kendisi; `0030` AC-77 aynı senaryoyu ortak veritabanında başka bir denetimden önce
    /// koşturur. <paramref name="tohumaDon"/> yalnız AC-77'nin negatif kanıtı için <c>false</c> olur.
    /// </summary>
    internal static async Task SenaryoAsync(ShowcaseDatabase database, bool tohumaDon = true)
    {
        await database.ResetAsync();
        try
        {
            await AyarAsync(database, FieldFormState.Optional, ekle: true);

            Vehicle arac = new VehicleBuilder().Build();
            arac.SetOptionalFieldValue(
                Alan,
                OptionalFieldValue.OfLocalizedText(LocalizedText.From([new(Locale.Create("tr").Value, "Takas kabul edilir")])));
            Listing ilan = Listing.CreateDraft(arac.Id, showcaseSortWeight: 0);
            ListingSlug adres = ListingSlug.Create("Toyota Corolla", arac.ModelYear, ilan.Id).Value;
            ilan.Publish(adres, new FixedClock(Simdi));

            await YansitAsync(database, arac, ilan);
            Assert.Contains(Alan, await AnahtarlarAsync(database, adres.Value));

            // `0030` D8 — yeniden yansıtmadan: kapatma hemen gizler (frontend-003 DEV açık konusu a).
            await AyarAsync(database, FieldFormState.Closed);
            Assert.DoesNotContain(Alan, await AnahtarlarAsync(database, adres.Value));
            await YansitAsync(database, arac, ilan);
            Assert.DoesNotContain(Alan, await AnahtarlarAsync(database, adres.Value));
            Assert.Contains("body_type", await AnahtarlarAsync(database, adres.Value));

            // ...ve açma hemen gösterir; yansıtma da sonucu değiştirmez.
            await AyarAsync(database, FieldFormState.Optional);
            Assert.Contains(Alan, await AnahtarlarAsync(database, adres.Value));
            await YansitAsync(database, arac, ilan);
            Assert.Contains(Alan, await AnahtarlarAsync(database, adres.Value));
        }
        finally
        {
            // D15 şart (d): eklenen `frontend_003_not` satırı silinir, ayarlar tohuma döner.
            if (tohumaDon)
            {
                await database.ResetSettingsAsync();
            }
        }
    }

    private static async Task AyarAsync(ShowcaseDatabase database, FieldFormState durum, bool ekle = false)
    {
        await using VehicleCatalogDbContext context = database.CreateContext();

        if (ekle)
        {
            context.VehicleFieldSettings.Add(new VehicleFieldSetting
            {
                FieldKey = Alan,
                FormState = durum,
                PublicVisibility = FieldPublicVisibility.Visible,
                IsCore = false,
            });
        }
        else
        {
            VehicleFieldSetting ayar = await context.VehicleFieldSettings.SingleAsync(item => item.FieldKey == Alan);
            ayar.FormState = durum;
        }

        await context.SaveChangesAsync();
    }

    private static async Task YansitAsync(ShowcaseDatabase database, Vehicle arac, Listing ilan)
    {
        await using VehicleCatalogDbContext context = database.CreateContext();
        await new ShowcaseProjectionWriter(context, new SayanSubeSorgusu(), new FakeMediaAssetQueries())
            .ProjectAsync(arac, ilan, read: null, CancellationToken.None);
        await context.SaveChangesAsync();
    }

    private static async Task<IReadOnlyList<string>> AnahtarlarAsync(ShowcaseDatabase database, string slug)
    {
        await using VehicleCatalogDbContext context = database.CreateContext();
        ShowcaseListingDetailDto? detay = await new ShowcaseListingDetailQueries(
                context,
                new FakeModelNameResolver(),
                new FakeReferenceLabelResolver(),
                ShowcaseQueryHarness.Locales)
            .FindAsync(slug, "tr", CancellationToken.None);

        Assert.NotNull(detay);
        return [.. detay.Attributes.Select(item => item.Key)];
    }
}
