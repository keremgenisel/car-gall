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
///
/// <para><b>İkinci katman (QA 2 BULGU-1):</b> EF'in kategorisi ham ADO komutunu (`GetDbConnection().CreateCommand()`)
/// görmez. <see cref="SayNpgsql"/> aynı sınıflama ve kırmızı kurallarıyla sürücünün <see cref="NpgsqlGunlugu"/>
/// kayıtlarını sayar: sayılan "Executing command:" ve "Executing batch:" (komut gönderilmeden önce yazılır; düşen komut
/// da sayılır); bilinen ve sayılmayan "Cleaning up reader", "Command execution completed", "Batch execution completed"
/// ile veriye dokunmayan işlem denetimi (`SAVEPOINT`, `RELEASE`, `ROLLBACK TO`). Bellek içi red iki katmanda da 0,
/// veritabanına bağlı red iki katmanda da &gt; 0 olmalıdır.</para>
/// </summary>
internal static class SemaSayaci
{
    internal const string Kategori = "Microsoft.EntityFrameworkCore.Database.Command";

    internal static readonly string[] Semalar = ["identity", "vehicle_catalog", "vehicle_reference", "dealership", "media", "content"];

    /// <summary>
    /// `0036` **D6** (CLARIFY B4) — şema öneki deseni <see cref="Semalar"/>'dan kurulur: şema adları tek yerde yaşar,
    /// listeye eklenen şema kendiliğinden sınıflanır.
    /// </summary>
    private static readonly Regex OnekDeseni = new(
        $$"""(?<![\w"])"?(?<sema>{{string.Join("|", Semalar.Select(Regex.Escape))}})"?\.""",
        RegexOptions.CultureInvariant);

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

    private static readonly string[] NpgsqlSayilan = ["Executing command:", "Executing batch:"];

    private static readonly string[] NpgsqlYasamDongusu = ["Cleaning up reader", "Command execution completed", "Batch execution completed"];

    private static readonly string[] IslemDenetimi = ["SAVEPOINT", "RELEASE", "ROLLBACK TO"];

    /// <summary>İki katmanın şema başına sayıları.</summary>
    internal sealed record Sayim(IReadOnlyDictionary<string, int> Ef, IReadOnlyDictionary<string, int> Npgsql)
    {
        /// <summary>Verilen şemaların hepsi iki katmanda da 0 mı.</summary>
        internal bool Sifir(IEnumerable<string> semalar) => semalar.All(sema => Ef[sema] == 0 && Npgsql[sema] == 0);

        /// <summary>Şema iki katmanda da &gt; 0 mı.</summary>
        internal bool Pozitif(string sema) => Ef[sema] > 0 && Npgsql[sema] > 0;

        public override string ToString() =>
            string.Join(", ", Semalar.Select(sema => $"{sema}=ef {Ef[sema]}/npgsql {Npgsql[sema]}"));
    }

    /// <summary>İki katman birlikte (<see cref="Say"/> ve <see cref="SayNpgsql"/>).</summary>
    internal static Sayim IkiKatman(IEnumerable<string> efKayitlari, IEnumerable<string> npgsqlKayitlari, string iz) =>
        new(Say(efKayitlari, iz), SayNpgsql(npgsqlKayitlari, iz));

    /// <summary>Sürücü katmanı: isteğin (<paramref name="iz"/>) <c>Npgsql.Command</c> kayıtlarının şema başına sayısı.</summary>
    internal static IReadOnlyDictionary<string, int> SayNpgsql(IEnumerable<string> kayitlar, string iz)
    {
        Dictionary<string, int> sayilar = Semalar.ToDictionary(sema => sema, _ => 0, StringComparer.Ordinal);
        int sira = 0;

        foreach (string kayit in kayitlar.Where(kayit => BaglamaOrtami.IstegeAit(kayit, iz) && Ileti(kayit, NpgsqlGunlugu.Kategori) is not null))
        {
            sira++;
            string ileti = Ileti(kayit, NpgsqlGunlugu.Kategori)!;
            string? sayilan = NpgsqlSayilan.FirstOrDefault(onek => ileti.StartsWith(onek, StringComparison.Ordinal));

            if (sayilan is null)
            {
                if (NpgsqlYasamDongusu.Any(onek => ileti.StartsWith(onek, StringComparison.Ordinal)))
                {
                    continue;
                }

                throw new InvalidOperationException($"{NpgsqlGunlugu.Kategori} kategorisinde tanınmayan kayıt #{sira}.");
            }

            string komut = ileti[sayilan.Length..].TrimStart(' ', '[');
            if (IslemDenetimi.Any(onek => komut.StartsWith(onek, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            sayilar[Sinifla(kayit, sira)]++;
        }

        return sayilar;
    }

    /// <summary>İsteğin (<paramref name="iz"/>) komutlarının şema başına sayısı; <see cref="Semalar"/>'ın her biri anahtar olarak var.</summary>
    internal static IReadOnlyDictionary<string, int> Say(IEnumerable<string> kayitlar, string iz)
    {
        Dictionary<string, int> sayilar = Semalar.ToDictionary(sema => sema, _ => 0, StringComparer.Ordinal);
        int sira = 0;

        foreach (string kayit in kayitlar.Where(kayit => BaglamaOrtami.IstegeAit(kayit, iz) && Ileti(kayit, Kategori) is not null))
        {
            sira++;
            string ileti = Ileti(kayit, Kategori)!;

            if (!Sayilan.Any(onek => ileti.StartsWith(onek, StringComparison.Ordinal)))
            {
                if (YasamDongusu.Any(onek => ileti.StartsWith(onek, StringComparison.Ordinal)))
                {
                    continue;
                }

                throw new InvalidOperationException($"{Kategori} kategorisinde tanınmayan kayıt #{sira} (yürütme ya da bilinen yaşam döngüsü değil).");
            }

            sayilar[Sinifla(kayit, sira)]++;
        }

        return sayilar;
    }

    /// <summary>Kaydın tek şeması; öneksiz ya da çok önekli kayıt sayılmadan kırmızı verir.</summary>
    private static string Sinifla(string kayit, int sira)
    {
        string[] bulunan = [.. Onek().Matches(kayit).Select(eslesme => eslesme.Groups["sema"].Value).Distinct(StringComparer.Ordinal)];

        return bulunan.Length == 1
            ? bulunan[0]
            : throw new InvalidOperationException($"Sınıflanamayan komut kaydı #{sira} ({(bulunan.Length == 0 ? "önek yok" : "birden çok önek")}).");
    }

    /// <summary>Kayıt verilen kategoriye aitse iletisi (kategori adından sonrası), değilse <c>null</c>.</summary>
    private static string? Ileti(string kayit, string kategori)
    {
        string[] parcalar = kayit.Split(' ', 3);

        return parcalar.Length == 3 && parcalar[1] == kategori ? parcalar[2] : null;
    }

    private static Regex Onek() => OnekDeseni;
}
