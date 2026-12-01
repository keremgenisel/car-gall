using CarGallery.BuildingBlocks;
using CarGallery.Modules.VehicleCatalog.Domain;

namespace CarGallery.Modules.VehicleCatalog.Tests.Integration;

/// <summary>
/// `0034` D5 — paylaşılan veritabanına ilan yazan testlerin ilan adresi. Ad her çağrıda artan bir sayaçla
/// benzersizdir (`Test 1`, `Test 2`…), yani önek de benzersizdir: iki adres ancak aynı önekte çakışabileceği için
/// çakışma yapısal olarak imkânsızdır. Sabit adla sonek kimliğin son 24 biti ve koleksiyon boyunca biriken
/// satırlarla çakışma olasılıktı (0012c AC-41, `23505 ux_listings_slug`).
///
/// <para>Ad içeriğini ölçen testler (önek `toyota-corolla-2019-`) adı kendileri verir; bu yardımcıyı kullanmaz.</para>
/// </summary>
internal static class TestIlanAdresi
{
    private static int sayac;

    internal static Result<ListingSlug> Olustur(int modelYili, ListingId ilanKimligi) =>
        ListingSlug.Create($"Test {Interlocked.Increment(ref sayac)}", modelYili, ilanKimligi);
}
