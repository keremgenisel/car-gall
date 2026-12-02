namespace CarGallery.Host.Tests;

/// <summary>
/// `0035` **D5** — <see cref="SemaSayaci"/>'nın kendi kataloğu (konteynersiz; günlük kaydının biçimi
/// <see cref="BaglamaOrtami.Gunluk"/>'unkidir). PM kararı (c): veritabanında düşen komut da sayılır; kategoride
/// bilinmeyen bir kayıt, öneksiz ve çok önekli komut kırmızı verir.
/// </summary>
public sealed class SemaSayaciTests
{
    private const string Iz = "4bf92f3577b34da6a3ce929d0e0e4736";
    private const string BaskaIz = "0af7651916cd43dd8448eb211c80319c";

    private static string Kayit(string ileti, string iz = Iz) =>
        $"Information {SemaSayaci.Kategori} {ileti} | SpanId:00f067aa0ba902b7, TraceId:{iz}, ParentId:0000000000000000 | RequestPath:/api/admin/vehicles/x/media";

    [Fact(DisplayName = "0035/D5 sayaç: Executed ve Failed executing sayılır (düşen komut > 0); yaşam döngüsü kayıtları ve başka TraceId sayılmaz; tırnaklı önek tanınır")]
    public void Sayar()
    {
        IReadOnlyDictionary<string, int> sayi = SemaSayaci.Say(
        [
            Kayit("Executed DbCommand (2ms) [Parameters=[@p0='?' (DbType = Guid)], CommandType='Text', CommandTimeout='30']\nSELECT v.id FROM vehicle_catalog.vehicles AS v WHERE v.id = @p0"),
            Kayit("Failed executing DbCommand (5ms) [Parameters=[], CommandType='Text', CommandTimeout='30']\nSELECT b.id FROM dealership.branches AS b"),
            Kayit("Executed DbCommand (1ms) [Parameters=[], CommandType='Text', CommandTimeout='30']\nSELECT a.id FROM \"media\".\"assets\" AS a"),
            Kayit("Executed DbCommand (1ms) [Parameters=[], CommandType='Text', CommandTimeout='30']\nSELECT p.id FROM content.pages AS p"),
            Kayit("Executing DbCommand [Parameters=[], CommandType='Text', CommandTimeout='30']\nSELECT v.id FROM vehicle_catalog.vehicles AS v"),
            Kayit("Creating DbCommand for 'ExecuteReader'."),
            Kayit("Closing data reader to 'cargallery' on server 'tcp://localhost:5432'."),
            Kayit("A data reader for 'cargallery' on server 'tcp://localhost:5432' is being disposed after spending 1ms reading results."),
            Kayit("Executed DbCommand (1ms) [Parameters=[], CommandType='Text', CommandTimeout='30']\nSELECT m.id FROM vehicle_reference.vehicle_models AS m", BaskaIz),
            $"Information Microsoft.AspNetCore.Hosting.Diagnostics Request finished vehicle_reference.x | TraceId:{Iz}",
        ],
        Iz);

        Assert.Equal(1, sayi["vehicle_catalog"]);
        Assert.Equal(1, sayi["dealership"]);
        Assert.Equal(1, sayi["media"]);
        Assert.Equal(1, sayi["content"]);
        Assert.Equal(0, sayi["vehicle_reference"]);
        Assert.Equal(0, sayi["identity"]);
    }

    public static TheoryData<string> SemaAdlari => new(SemaSayaci.Semalar);

    [Theory(DisplayName = "0036/AC-15 (CLARIFY B4): Semalar'daki her ad iki katmanda kendi şemasına sınıflanır (liste ile desen ayrı yaşamaz; content dahil)")]
    [MemberData(nameof(SemaAdlari))]
    public void Semalar_Siniflanir(string sema)
    {
        IReadOnlyDictionary<string, int> ef = SemaSayaci.Say(
            [Kayit($"Executed DbCommand (1ms) [Parameters=[], CommandType='Text', CommandTimeout='30']\nSELECT x.id FROM {sema}.tablo AS x")],
            Iz);
        IReadOnlyDictionary<string, int> npgsql = SemaSayaci.SayNpgsql([NpgsqlKaydi($"Executing command: SELECT x.id FROM \"{sema}\".\"tablo\" AS x")], Iz);

        Assert.Equal(1, ef[sema]);
        Assert.Equal(1, npgsql[sema]);
        Assert.Equal(1, ef.Values.Sum());
        Assert.Equal(1, npgsql.Values.Sum());
    }

    [Fact(DisplayName = "0036/AC-15: content şeması sayılır (> 0); hiçbir şemaya uymayan satır bugünkü gibi kırmızı")]
    public void Content_SayilirBilinmeyenKirmizi()
    {
        Assert.True(SemaSayaci.Say([Kayit("Executed DbCommand (1ms) [Parameters=[]]\nSELECT f.id FROM content.faq_entries AS f")], Iz)["content"] > 0);
        Assert.Throws<InvalidOperationException>(() => SemaSayaci.Say([Kayit("Executed DbCommand (1ms) [Parameters=[]]\nSELECT x FROM reporting.daily")], Iz));
    }

    public static TheoryData<string, string> Kirmizilar => new()
    {
        { "kategoride bilinmeyen kayıt", "Some new EF event about vehicle_catalog.vehicles" },
        { "öneksiz komut", "Executed DbCommand (1ms) [Parameters=[]]\nSELECT 1" },
        { "sözcük içindeki önek sayılmaz", "Executed DbCommand (1ms) [Parameters=[]]\nSELECT x FROM social_media.posts" },
        { "çok önekli komut", "Executed DbCommand (1ms) [Parameters=[]]\nSELECT v.id FROM vehicle_catalog.vehicles AS v JOIN dealership.branches AS b ON true" },
    };

    [Theory(DisplayName = "0035/D5 sayaç: bilinmeyen kayıt, öneksiz, sözcük içi önek ve çok önekli komut sayılmadan kırmızı verir; ileti kaydın metnini basmaz")]
    [MemberData(nameof(Kirmizilar))]
    public void Kirmizi(string ad, string ileti)
    {
        InvalidOperationException hata = Assert.Throws<InvalidOperationException>(() => SemaSayaci.Say([Kayit(ileti)], Iz));

        Assert.DoesNotContain("SELECT", hata.Message, StringComparison.Ordinal);
        Assert.False(string.IsNullOrEmpty(ad));
    }

    private static string NpgsqlKaydi(string ileti, string iz = Iz) => $"Debug {NpgsqlGunlugu.Kategori} {ileti} | TraceId:{iz}";

    [Fact(DisplayName = "0035/D5 sürücü katmanı (QA 2 BULGU-1): Executing command/batch sayılır (düşen komut da, tamamlanma kaydı gelmese bile); tamamlanma, okuyucu temizliği ve SAVEPOINT/RELEASE sayılmaz; başka TraceId sayılmaz")]
    public void Npgsql_Sayar()
    {
        IReadOnlyDictionary<string, int> sayi = SemaSayaci.SayNpgsql(
        [
            NpgsqlKaydi("Executing command: SELECT count(*) FROM vehicle_catalog.vehicles"),
            NpgsqlKaydi("Cleaning up reader"),
            NpgsqlKaydi("Command execution completed (duration=0ms): SELECT count(*) FROM vehicle_catalog.vehicles"),
            NpgsqlKaydi("Executing command: SELECT b.id FROM dealership.branches AS b WHERE 1/0 = 1"),
            NpgsqlKaydi("Executing batch: [INSERT INTO media.assets (id) VALUES ($1), INSERT INTO media.outbox_messages (id) VALUES ($1)]"),
            NpgsqlKaydi("Batch execution completed (duration=1ms): [INSERT INTO media.assets (id) VALUES ($1)]"),
            NpgsqlKaydi("Executing command: SAVEPOINT __EFSavePoint"),
            NpgsqlKaydi("Executing command: RELEASE SAVEPOINT __EFSavePoint"),
            NpgsqlKaydi("Executing command: SELECT m.id FROM vehicle_reference.vehicle_models AS m", BaskaIz),
        ],
        Iz);

        Assert.Equal(1, sayi["vehicle_catalog"]);
        Assert.Equal(1, sayi["dealership"]);
        Assert.Equal(1, sayi["media"]);
        Assert.Equal(0, sayi["vehicle_reference"]);
    }

    public static TheoryData<string, string> NpgsqlKirmizilar => new()
    {
        { "kategoride bilinmeyen kayıt", "Some new Npgsql event about vehicle_catalog.vehicles" },
        { "öneksiz komut", "Executing command: SELECT 1" },
        { "çok önekli batch", "Executing batch: [SELECT 1 FROM vehicle_catalog.vehicles, SELECT 1 FROM dealership.branches]" },
    };

    [Theory(DisplayName = "0035/D5 sürücü katmanı: bilinmeyen kayıt, öneksiz ve çok önekli komut sayılmadan kırmızı verir")]
    [MemberData(nameof(NpgsqlKirmizilar))]
    public void Npgsql_Kirmizi(string ad, string ileti)
    {
        InvalidOperationException hata = Assert.Throws<InvalidOperationException>(() => SemaSayaci.SayNpgsql([NpgsqlKaydi(ileti)], Iz));

        Assert.DoesNotContain("SELECT", hata.Message, StringComparison.Ordinal);
        Assert.False(string.IsNullOrEmpty(ad));
    }
}
