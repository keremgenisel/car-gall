using CarGallery.BuildingBlocks;
using CarGallery.BuildingBlocks.Concurrency;
using CarGallery.BuildingBlocks.Outbox;
using CarGallery.Modules.Dealership.Application;
using CarGallery.Modules.Dealership.Domain;
using CarGallery.Modules.Dealership.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CarGallery.Modules.Dealership.Tests.Integration;

/// <summary>
/// `0036` **AC-25**, **AC-26** (D4, şart (c)) — şube ve galeri kaydetmede ikinci geçiş, GERÇEK komuttan (sürüm,
/// varlık, kapalılık, iki geçiş; <c>Parse</c> doğrudan çağrılmaz). Kayıtlı geçersiz bir değer (etkin olmayan dilde
/// 121 karakterlik ad, SQL ile) ancak birleştirilmiş haritada görünür: hata aşama 4'te, sürümden ve kapalılıktan sonra.
///
/// <para><b>Kendi veritabanı</b> (`SubeYonetimiKomutTests`'in gerekçesi): testler şemadaki bütün şubeleri siler.</para>
/// </summary>
public sealed class IkinciGecisTests : IAsyncLifetime
{
    private static readonly Locale Tr = Locale.Create("tr").Value;
    private static readonly Locale Ar = Locale.Create("ar").Value;
    private static readonly Locale En = Locale.Create("en").Value;

    /// <summary>Uygulamanın etkin dilleri; <c>de</c> etkin değildir (Host'taki matrisle aynı kapalı dil).</summary>
    private static readonly DealershipLocales Diller = new(Tr, [Tr, Ar, En]);

    private static readonly string Gecersiz = new('d', DealershipLimits.BranchName + 1);
    private static readonly string Gecerli = new('d', DealershipLimits.BranchName);

    private readonly DealershipDatabase database = new();

    public Task InitializeAsync() => database.InitializeAsync();

    public Task DisposeAsync() => database.DisposeAsync();

    [Fact(DisplayName = "0036/AC-25: yapılandırmadan kaldırılmış bir dilde kayıtlı adı olan şube, etkin dillerle geçerli bir kaydetmeden sonra o dildeki adını korur")]
    public async Task Korunur_KaldirilmisDildekiAd()
    {
        Guid sube = await AcikSubeAsync("ikinci-gecis-korunur");
        await KaydetBasariliAsync(sube, Form("ikinci-gecis-korunur", ("tr", "Kadıköy"), ("en", "Kadikoy Branch")), Diller);

        // `en` artık etkin değil: form yalnız tr ve ar gönderir.
        DealershipLocales enYok = new(Tr, [Tr, Ar]);
        await KaydetBasariliAsync(sube, Form("ikinci-gecis-korunur", ("tr", "Kadıköy Yeni")), enYok);

        Dictionary<string, string> adlar = (await SubeAsync(sube)).Names.ToDictionary();
        Assert.Equal("Kadikoy Branch", adlar["en"]);
        Assert.Equal("Kadıköy Yeni", adlar["tr"]);
    }

    [Fact(DisplayName = "0036/AC-26 (i): kayıtlı `de` adı 121 karakter — doğru sürüm + geçerli gövde 422 name.de=branch.name_too_long (bugünkü gibi), eski sürüm 409 concurrency.lost")]
    public async Task IkinciGecis_SubeKayitliGecersizAd()
    {
        Guid sube = await AcikSubeAsync("ikinci-gecis-sube");
        await KayitliDeAdiAsync(sube, Gecersiz);
        int surum = await SurumAsync(sube);

        Result<int> dogru = await KomutAsync(komut => komut.UpdateAsync(sube, surum, Form("ikinci-gecis-sube", ("tr", "Kadıköy")), CancellationToken.None));
        Result<int> eski = await KomutAsync(komut => komut.UpdateAsync(sube, surum + 98, Form("ikinci-gecis-sube", ("tr", "Kadıköy")), CancellationToken.None));

        Assert.True(dogru.IsFailure);
        Assert.Equal(FieldErrors.ValidationFailed, dogru.Error.Code);
        Assert.Equal(BranchDraft.NameTooLong, dogru.Error.Parameters!["name.de"]);
        Assert.True(eski.IsFailure);
        Assert.Equal(ConcurrencyErrors.Lost, eski.Error.Code);
        Assert.Equal(surum, await SurumAsync(sube));
    }

    [Fact(DisplayName = "0036/AC-26 (iii): aynı kayıtlı geçersiz `de` adıyla kapatılmış şube + doğru sürüm + geçerli gövde 409 branch.closed_read_only (kapalılık ikinci geçişten önce)")]
    public async Task IkinciGecis_KapaliSubeOnce()
    {
        Guid sube = await AcikSubeAsync("ikinci-gecis-kapali");
        await AcikSubeAsync("ikinci-gecis-acik-kalan", temizle: false);
        await KayitliDeAdiAsync(sube, Gecersiz);
        Result<int> kapatma = await KomutAsync(async komut => await komut.CloseAsync(sube, await SurumAsync(sube), CancellationToken.None));
        Assert.True(kapatma.IsSuccess, kapatma.IsFailure ? kapatma.Error.Code : null);
        int surum = await SurumAsync(sube);

        Result<int> sonuc = await KomutAsync(komut => komut.UpdateAsync(sube, surum, Form("ikinci-gecis-kapali", ("tr", "Kadıköy")), CancellationToken.None));

        Assert.True(sonuc.IsFailure);
        Assert.Equal(Branch.ClosedReadOnly, sonuc.Error.Code);
    }

    [Fact(DisplayName = "0036/AC-26 var eşi: kayıtlı `de` adı 120 karakter (geçerli) — doğru sürümle kaydetme başarılı ve `de` adı korunur")]
    public async Task IkinciGecis_GecerliKayitliAdKorunur()
    {
        Guid sube = await AcikSubeAsync("ikinci-gecis-gecerli");
        await KayitliDeAdiAsync(sube, Gecerli);

        await KaydetBasariliAsync(sube, Form("ikinci-gecis-gecerli", ("tr", "Kadıköy Yeni")), Diller);

        Dictionary<string, string> adlar = (await SubeAsync(sube)).Names.ToDictionary();
        Assert.Equal(Gecerli, adlar["de"]);
        Assert.Equal("Kadıköy Yeni", adlar["tr"]);
    }

    [Fact(DisplayName = "0036/AC-26 (ii): kayıtlı galeri `de` görünen adı 121 karakter — doğru sürüm 422 displayName.de=gallery.display_name_too_long, eski sürüm 409; kayıt geri alınır")]
    public async Task IkinciGecis_GaleriKayitliGecersizAd()
    {
        await using (DealershipDbContext hazirlik = database.CreateContext())
        {
            await hazirlik.Database.ExecuteSqlRawAsync(
                "UPDATE dealership.galleries SET display_names = jsonb_build_object('tr', 'Oto', 'de', {0}::text)",
                [Gecersiz]);
        }

        try
        {
            int surum = await GaleriSurumuAsync();

            Result<int> dogru = await GaleriKaydetAsync(surum);
            Result<int> eski = await GaleriKaydetAsync(surum + 98);

            Assert.True(dogru.IsFailure);
            Assert.Equal(FieldErrors.ValidationFailed, dogru.Error.Code);
            Assert.Equal(Gallery.DisplayNameTooLong, dogru.Error.Parameters!["displayName.de"]);
            Assert.True(eski.IsFailure);
            Assert.Equal(ConcurrencyErrors.Lost, eski.Error.Code);
            Assert.Equal(surum, await GaleriSurumuAsync());
        }
        finally
        {
            await using DealershipDbContext geriAl = database.CreateContext();
            await geriAl.Database.ExecuteSqlRawAsync("UPDATE dealership.galleries SET display_names = jsonb_build_object('tr', 'Oto')");
        }
    }

    [Fact(DisplayName = "0036/AC-26 (ii) var eşi: kayıtlı galeri `de` görünen adı 120 karakter — doğru sürümle kaydetme başarılı ve `de` adı korunur")]
    public async Task IkinciGecis_GaleriGecerliKayitliAdKorunur()
    {
        await using (DealershipDbContext hazirlik = database.CreateContext())
        {
            await hazirlik.Database.ExecuteSqlRawAsync(
                "UPDATE dealership.galleries SET display_names = jsonb_build_object('tr', 'Oto', 'de', {0}::text)",
                [Gecerli]);
        }

        try
        {
            Result<int> sonuc = await GaleriKaydetAsync(await GaleriSurumuAsync());

            Assert.True(sonuc.IsSuccess, sonuc.IsFailure ? sonuc.Error.Code : null);
            await using DealershipDbContext okuma = database.CreateContext();
            Assert.Equal(Gecerli, (await okuma.Galleries.AsNoTracking().SingleAsync()).DisplayNames.ToDictionary()["de"]);
        }
        finally
        {
            await using DealershipDbContext geriAl = database.CreateContext();
            await geriAl.Database.ExecuteSqlRawAsync("UPDATE dealership.galleries SET display_names = jsonb_build_object('tr', 'Oto')");
        }
    }

    // ================================================================ kurulum

    private async Task KayitliDeAdiAsync(Guid sube, string ad)
    {
        await using DealershipDbContext context = database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(
            "UPDATE dealership.branches SET names = names || jsonb_build_object('de', {0}::text) WHERE id = {1}",
            [ad, sube]);
    }

    private async Task<Guid> AcikSubeAsync(string kisaltma, bool temizle = true)
    {
        if (temizle)
        {
            await using DealershipDbContext context = database.CreateContext();
            await context.Database.ExecuteSqlRawAsync("DELETE FROM dealership.branches");
            await context.Database.ExecuteSqlRawAsync("DELETE FROM dealership.outbox_messages");
        }

        Result<(Guid Id, int Version)> sonuc = await KomutAsync(komut => komut.OpenAsync(Form(kisaltma, ("tr", "Kadıköy Şubesi")), CancellationToken.None));
        Assert.True(sonuc.IsSuccess, sonuc.IsFailure ? sonuc.Error.Code : null);
        return sonuc.Value.Id;
    }

    private async Task KaydetBasariliAsync(Guid sube, BranchFormInput form, DealershipLocales diller)
    {
        Result<int> sonuc = await KomutAsync(async komut => await komut.UpdateAsync(sube, await SurumAsync(sube), form, CancellationToken.None), diller);
        Assert.True(sonuc.IsSuccess, sonuc.IsFailure ? $"{sonuc.Error.Code} {string.Join(", ", sonuc.Error.Parameters ?? new Dictionary<string, string>())}" : null);
    }

    private async Task<T> KomutAsync<T>(Func<BranchCommands, Task<T>> islem, DealershipLocales? diller = null)
    {
        await using DealershipDbContext context = database.CreateContext();
        TestSaati saat = new(DateTimeOffset.UtcNow);

        BranchCommands komutlar = new(
            context,
            new DealershipUnitOfWork(context, new OutboxWriter<DealershipDbContext>(context, saat), saat),
            InvariantGuardOptions<DealershipDbContext>.Default,
            diller ?? Diller);

        return await islem(komutlar);
    }

    private async Task<Result<int>> GaleriKaydetAsync(int surum)
    {
        await using DealershipDbContext context = database.CreateContext();

        return await new GalleryCommands(context, Diller).UpdateProfileAsync(
            surum,
            new GalleryProfileInput("Oto Galeri", null, null, new Dictionary<string, string?> { ["tr"] = "Oto" }),
            CancellationToken.None);
    }

    private async Task<int> GaleriSurumuAsync()
    {
        await using DealershipDbContext context = database.CreateContext();
        return (await context.Galleries.AsNoTracking().SingleAsync()).Version;
    }

    private async Task<Branch> SubeAsync(Guid sube)
    {
        await using DealershipDbContext context = database.CreateContext();
        return await context.Branches.AsNoTracking().SingleAsync(item => item.Id == new BranchId(sube));
    }

    private async Task<int> SurumAsync(Guid sube) => (await SubeAsync(sube)).Version;

    private static BranchFormInput Form(string kisaltma, params (string Dil, string? Deger)[] adlar) => new(
        adlar.ToDictionary(item => item.Dil, item => item.Deger),
        new Dictionary<string, string?> { ["tr"] = "Bağdat Caddesi 1" },
        "+902165554433",
        null,
        null,
        "Europe/Istanbul",
        kisaltma,
        null,
        null);
}
