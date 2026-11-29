using CarGallery.Modules.VehicleCatalog.Domain;
using CarGallery.Modules.VehicleCatalog.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CarGallery.Modules.VehicleCatalog.Tests.Integration;

/// <summary>
/// 0010b **D28**'in tripwire'ı.
///
/// <para>Vitrin okuma modeli locale → METİN tutuyor ve projektör yalnız `locale'li metin`
/// tipini oraya taşıyor; tutar, tarih, tam sayı, evet/hayır ve seçenek tiplerinin metin
/// hâli LOCALE'E BAĞLI ve biçimlendirme uçta yapılır (`docs/conventions.md` § 7).</para>
///
/// <para><b>Bugün bedel sıfır</b>: public opsiyonel alan yok. Bu test birisi bir para
/// alanını public yaptığında sessiz kalmamak için var — o gün değer vitrine HİÇ
/// gitmezdi ve kimse fark etmezdi.</para>
///
/// <para>`0016a` **D26** — parça haritası (`PartMap`) public ve kendi TİPLİ kanalı var:
/// okuma modelinin `paint_change_map` kolonu (`ShowcaseListingProjector.PaintChangeRowsOf`).
/// Kapı onu bu yüzden tanıyor; kanalın gerçekten dolduğunu `ParcaHaritasiYansitmaTests`
/// ölçüyor — kanalı olmayan bir tip burada sessizce geçemez.</para>
/// </summary>
[Collection(ShowcaseDatabaseCollection.Name)]
public sealed class VitrinTipKapisiTests(ShowcaseDatabase database)
{
    [Fact(DisplayName = "0010b/D28, 0030/AC-67: vitrine taşınamayan tipte açık + görünür opsiyonel alan yoktur; kanal kararı D3'ün tek fonksiyonundan")]
    public async Task Yoktur_VitrineTasinamayanTipteBirPublicAlan()
    {
        string[] sorunlular = await SorunlularAsync(database);

        Assert.True(
            sorunlular.Length == 0,
            $"""
             Vitrine açılmış ama okuma modeline taşınamayan alan(lar): {string.Join(", ", sorunlular)}.
             Okuma modeli locale → metin tutuyor; bu tiplerin metin hâli locale'e bağlı ve
             biçimlendirme uçta yapılıyor. Doğru çözüm okuma modeline tipli bir kanal açmak
             (0002'nin sözleşmesi genişler) — alanı sessizce public bırakmak değil.
             """);
    }

    /// <summary>
    /// Denetimin kendisi; `0030` AC-77 aynı denetimi başka bir senaryodan sonra çağırır. Kanal
    /// kararı `VehicleFieldDefinitions.HasShowcaseChannel`'dadır (`0030` D3) — yazma ucu da onu
    /// çağırır; burada tipleri elle saymak iki karar yeri doğururdu.
    /// </summary>
    internal static async Task<string[]> SorunlularAsync(ShowcaseDatabase database)
    {
        await using VehicleCatalogDbContext context = database.CreateContext();

        List<VehicleFieldSetting> ayarlar = await context.VehicleFieldSettings
            .AsNoTracking()
            .ToListAsync();

        return
        [
            .. ayarlar
                .Where(setting => !setting.IsCore && setting.IsOpen && setting.IsPublic)
                .Where(setting =>
                    !VehicleFieldDefinitions.TryGet(setting.FieldKey, out VehicleFieldDefinition tanim)
                    || !VehicleFieldDefinitions.HasShowcaseChannel(tanim.Kind))
                .Select(setting => setting.FieldKey)
        ];
    }
}
