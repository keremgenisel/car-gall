using System.Text.RegularExpressions;

namespace CarGallery.Host.Tests;

/// <summary>
/// `0035` **D5** (CLARIFY B1, PM kararı (c)) — bir isteğin veritabanı komutlarını ŞEMA başına sayar. Tek mekanizma
/// günlük yoludur (`0031` AC-68'in yöntemi): <see cref="BaglamaOrtami.Izli"/> isteğe bir TraceId verir,
/// <see cref="BaglamaOrtami.IstegeAit"/> o isteğin kayıtlarını seçer. `DbCommandInterceptor` kullanılmaz; yalnız kendi
/// `DbContext`'ini görür, oysa model araması `VehicleReferenceDbContext`'ten, şube araması `DealershipDbContext`'ten
/// geçer.
///
/// <para><b>Sayılan:</b> `Microsoft.EntityFrameworkCore.Database.Command` kategorisinde "Executed DbCommand" ve
/// "Failed executing DbCommand" kayıtları (veritabanında düşen komut da veritabanına gitmiştir). Kategorinin
/// bilinen yaşam döngüsü kayıtları (oluşturma, başlatma, yürütülüyor, okuyucunun kapanması) sayılmaz; kategoride
/// bunların DIŞINDA bir kayıt sayılmadan <b>kırmızı</b> verir: görülmemiş bir yapı sessizce 0 saymasın.</para>
///
/// <para><b>Sınıflama:</b> her sayılan kayıt içerdiği şema önekine göre sınıflanır (tırnaklı ya da tırnaksız,
/// sözcük içinde değil). Hiçbir öneki taşımayan ya da birden çok önek taşıyan kayıt sayılmadan <b>kırmızı</b>
/// verir; ileti kaydın metnini değil, yalnız sırasını ve nedenini söyler.</para>
/// </summary>
internal static partial class SemaSayaci
{
    internal const string Kategori = "Microsoft.EntityFrameworkCore.Database.Command";

    internal static readonly string[] Semalar = ["identity", "vehicle_catalog", "vehicle_reference", "dealership", "media"];

    private static readonly string[] Sayilan = ["Executed DbCommand", "Failed executing DbCommand"];

    /// <summary>Kategorinin komut yürütmeyen, bilinen yaşam döngüsü kayıtları (EF Core olay iletilerinin başı).</summary>
    private static readonly string[] YasamDongusu =
    [
        "Creating DbCommand",
        "Created DbCommand",
        "Initialized DbCommand",
        "Executing DbCommand",
        "Closing data reader",
        "A data reader for",
    ];

    /// <summary>İsteğin (<paramref name="iz"/>) komutlarının şema başına sayısı; beş şemanın her biri anahtar olarak var.</summary>
    internal static IReadOnlyDictionary<string, int> Say(IEnumerable<string> kayitlar, string iz)
    {
        Dictionary<string, int> sayilar = Semalar.ToDictionary(sema => sema, _ => 0, StringComparer.Ordinal);
        int sira = 0;

        foreach (string kayit in kayitlar.Where(kayit => BaglamaOrtami.IstegeAit(kayit, iz) && KategoriIleti(kayit) is not null))
        {
            sira++;
            string ileti = KategoriIleti(kayit)!;

            if (!Sayilan.Any(onek => ileti.StartsWith(onek, StringComparison.Ordinal)))
            {
                if (YasamDongusu.Any(onek => ileti.StartsWith(onek, StringComparison.Ordinal)))
                {
                    continue;
                }

                throw new InvalidOperationException($"{Kategori} kategorisinde tanınmayan kayıt #{sira} (yürütme ya da bilinen yaşam döngüsü değil).");
            }

            string[] bulunan = [.. Onek().Matches(kayit).Select(eslesme => eslesme.Groups["sema"].Value).Distinct(StringComparer.Ordinal)];

            if (bulunan.Length != 1)
            {
                throw new InvalidOperationException($"Sınıflanamayan komut kaydı #{sira} ({(bulunan.Length == 0 ? "önek yok" : "birden çok önek")}).");
            }

            sayilar[bulunan[0]]++;
        }

        return sayilar;
    }

    /// <summary>Kayıt bu kategoriye aitse iletisi (kategori adından sonrası), değilse <c>null</c>.</summary>
    private static string? KategoriIleti(string kayit)
    {
        string[] parcalar = kayit.Split(' ', 3);

        return parcalar.Length == 3 && parcalar[1] == Kategori ? parcalar[2] : null;
    }

    [GeneratedRegex("""(?<![\w"])"?(?<sema>identity|vehicle_catalog|vehicle_reference|dealership|media)"?\.""")]
    private static partial Regex Onek();
}
