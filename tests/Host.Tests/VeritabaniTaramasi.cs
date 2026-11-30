using System.Text;
using Npgsql;

namespace CarGallery.Host.Tests;

/// <summary>
/// `0033` **D12** — "hiçbir yerde kalmaz" kapısının veritabanı yarısı. Tablo listesi ELLE YAZILMAZ: şema çalışma
/// anında <c>pg_catalog</c>'tan okunur, yarın eklenen bir tablo ya da şema kendiliğinden kapsanır (0030 dersi).
///
/// <para><b>Kolon seçimi tür adından değil temel türden</b> (B4): alan türü (<c>DOMAIN</c>) temel türüne, dizi öğe
/// türüne çözülür. Taranan: metin kategorisindeki türler (<c>text</c>, <c>varchar</c>, <c>citext</c>, …), <c>json</c>,
/// <c>jsonb</c>, bunların dizileri ve <c>bytea</c>. Metin benzeri olup taranmayan türler (<c>tsvector</c>,
/// <c>xml</c>) SAYILIR; sayı sıfır değilse kapı bunu raporlar.</para>
///
/// <para>Metin kolonu <c>::text</c> ile, büyük/küçük harf duyarsız aranır. <c>bytea</c> hem <c>encode(…, 'hex')</c>
/// hem <c>encode(…, 'escape')</c> ile taranır; ayrıca ham bayt dizileri (ör. SHA-256 özeti, 32 bayt) <c>position</c>
/// ile aranır (A27). Sayı kolonları (telefonun sayı olarak saklanması) yalnız rakam belirteçleriyle aranır. Tablolar
/// ve somutlaştırılmış görünümler taranır (DEV satırları).</para>
/// </summary>
internal static class VeritabaniTaramasi
{
    internal sealed record Sonuc(
        IReadOnlyList<(string Kolon, string Belirteç)> Eslesmeler,
        IReadOnlyList<string> Semalar,
        int TabloSayisi,
        int KolonSayisi,
        IReadOnlyList<string> Taranmayanlar);

    /// <summary>Bütün şemaları (sistem şemaları hariç) tarar.</summary>
    internal static async Task<Sonuc> TaraAsync(string baglanti, IReadOnlyCollection<string> belirtecler, IReadOnlyCollection<byte[]> hamBaytlar)
    {
        string[] rakamBelirtecleri = [.. belirtecler.Where(b => b.Length >= 7 && b.All(char.IsAsciiDigit)).Distinct(StringComparer.Ordinal)];

        // QA 2 BULGU-1 (a) — metin kolonunun YALNIZ RAKAMLARINDA telefon: gruplanmış ("+90 532 …") ve ulusal ("0532 …")
        // biçim. Son 10 hane aranır, 7 değil: bir değerin bütün rakamları birleşince (zaman damgası, kılavuz) rastgele
        // 7 haneli eşleşme olasılığı veritabanı ölçeğinde yüzde düzeyine çıkıyordu; 10 hanede ihmal edilebilir.
        string[] rakamsalTelefon = [.. belirtecler.Where(b => b.Length == 10 && b.All(char.IsAsciiDigit)).Distinct(StringComparer.Ordinal)];
        await using NpgsqlConnection db = new(baglanti);
        await db.OpenAsync();

        List<(string Sema, string Tablo, string Kolon, string Tur)> kolonlar = [];
        await using (NpgsqlCommand komut = new(KolonSorgusu, db))
        await using (NpgsqlDataReader okuyucu = await komut.ExecuteReaderAsync())
        {
            while (await okuyucu.ReadAsync())
            {
                kolonlar.Add((okuyucu.GetString(0), okuyucu.GetString(1), okuyucu.GetString(2), okuyucu.GetString(3)));
            }
        }

        string[] desenler = [.. belirtecler.Where(b => b.Length > 0).Distinct(StringComparer.Ordinal).Select(Desen)];
        string[] hexDesenler = [.. belirtecler.Where(b => b.Length > 0).Distinct(StringComparer.Ordinal).Select(b => Desen(Convert.ToHexStringLower(Encoding.UTF8.GetBytes(b))))];

        List<(string Kolon, string Belirteç)> eslesmeler = [];
        foreach ((string sema, string tablo, string kolon, string tur) in kolonlar.Where(k => k.Tur is "metin" or "bayt" or "sayi"))
        {
            string ad = $"{Tanim(sema)}.{Tanim(tablo)}";
            string sutun = Tanim(kolon);
            if (tur == "sayi")
            {
                if (rakamBelirtecleri.Length > 0)
                {
                    foreach (string belirtec in await BulAsync(db, $"SELECT {sutun}::text FROM {ad} WHERE {sutun}::text LIKE ANY(@d)", [.. rakamBelirtecleri.Select(Desen)], rakamBelirtecleri))
                    {
                        eslesmeler.Add(($"{sema}.{tablo}.{kolon}", $"{belirtec} (sayı)"));
                    }
                }
            }
            else if (tur == "metin")
            {
                foreach (string belirtec in await BulAsync(db, $"SELECT {sutun}::text FROM {ad} WHERE {sutun}::text ILIKE ANY(@d)", desenler, belirtecler))
                {
                    eslesmeler.Add(($"{sema}.{tablo}.{kolon}", belirtec));
                }

                if (rakamsalTelefon.Length > 0)
                {
                    foreach (string belirtec in await BulAsync(db, $"SELECT regexp_replace({sutun}::text, '\\D', '', 'g') FROM {ad} WHERE regexp_replace({sutun}::text, '\\D', '', 'g') LIKE ANY(@d)", [.. rakamsalTelefon.Select(Desen)], rakamsalTelefon))
                    {
                        eslesmeler.Add(($"{sema}.{tablo}.{kolon}", $"{belirtec} (yalnız rakamlar)"));
                    }
                }
            }
            else
            {
                foreach (string belirtec in await BulAsync(db, $"SELECT encode({sutun}, 'escape') FROM {ad} WHERE encode({sutun}, 'escape') ILIKE ANY(@d)", desenler, belirtecler))
                {
                    eslesmeler.Add(($"{sema}.{tablo}.{kolon}", $"{belirtec} (bytea escape)"));
                }

                foreach (string belirtec in await BulAsync(db, $"SELECT encode({sutun}, 'hex') FROM {ad} WHERE encode({sutun}, 'hex') ILIKE ANY(@d)", hexDesenler, belirtecler.Select(b => Convert.ToHexStringLower(Encoding.UTF8.GetBytes(b)))))
                {
                    eslesmeler.Add(($"{sema}.{tablo}.{kolon}", $"{belirtec} (bytea hex)"));
                }

                foreach (byte[] ham in hamBaytlar)
                {
                    await using NpgsqlCommand komut = new($"SELECT count(*) FROM {ad} WHERE position(@h in {sutun}) > 0", db);
                    komut.Parameters.AddWithValue("h", ham);
                    if ((long)(await komut.ExecuteScalarAsync())! > 0)
                    {
                        eslesmeler.Add(($"{sema}.{tablo}.{kolon}", $"{Convert.ToHexStringLower(ham)} (ham bayt)"));
                    }
                }
            }
        }

        return new Sonuc(
            eslesmeler,
            [.. kolonlar.Select(k => k.Sema).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)],
            kolonlar.Select(k => (k.Sema, k.Tablo)).Distinct().Count(),
            kolonlar.Count(k => k.Tur is "metin" or "bayt" or "sayi"),
            [.. kolonlar.Where(k => k.Tur == "taranmayan").Select(k => $"{k.Sema}.{k.Tablo}.{k.Kolon}")]);
    }

    /// <summary>
    /// Her kolonun temel türü: alan türü <c>typbasetype</c>'a, dizi <c>typelem</c>'e çözülür (iki düzey yeter: dizi
    /// alanı, alan dizisi). Sınıflar:
    /// <list type="bullet">
    ///   <item><c>metin</c>: S kategorisi, json, jsonb, bileşik türler (<c>::text</c> ile; QA 2 BULGU-1 b);</item>
    ///   <item><c>bayt</c>: bytea;</item>
    ///   <item><c>sayi</c>: 12 haneli telefonu taşıyabilen <c>bigint</c> ve <c>numeric</c>;</item>
    ///   <item><c>guvenli</c>: dize taşıyamayan türler (bool, küçük tam sayılar, kayan nokta, uuid, tarih/saat);</item>
    ///   <item><c>taranmayan</c>: geri kalan HER ŞEY (oid/büyük nesne, aralık, hstore, tsvector, xml, enum, bilinmeyen
    ///   uzantı türleri). Tarayıcı bunları temiz saymaz, listeler.</item>
    /// </list>
    /// </summary>
    private const string KolonSorgusu =
        """
        WITH kolon AS (
            SELECT n.nspname AS sema, c.relname AS tablo, a.attname AS kolon, a.atttypid AS tur
            FROM pg_attribute a
            JOIN pg_class c ON c.oid = a.attrelid
            JOIN pg_namespace n ON n.oid = c.relnamespace
            WHERE c.relkind IN ('r', 'p', 'm') AND a.attnum > 0 AND NOT a.attisdropped
              AND n.nspname NOT IN ('pg_catalog', 'information_schema') AND n.nspname NOT LIKE 'pg_toast%'
              AND n.nspname NOT LIKE 'pg_temp%'
        ),
        cozum1 AS (
            SELECT k.*, CASE WHEN t.typtype = 'd' THEN t.typbasetype ELSE k.tur END AS t1 FROM kolon k JOIN pg_type t ON t.oid = k.tur
        ),
        cozum2 AS (
            SELECT c.*, CASE WHEN t.typcategory = 'A' THEN t.typelem ELSE c.t1 END AS t2 FROM cozum1 c JOIN pg_type t ON t.oid = c.t1
        ),
        cozum3 AS (
            SELECT c.*, CASE WHEN t.typtype = 'd' THEN t.typbasetype ELSE c.t2 END AS t3 FROM cozum2 c JOIN pg_type t ON t.oid = c.t2
        )
        SELECT c.sema, c.tablo, c.kolon,
            CASE
                WHEN t.typcategory = 'S' OR t.typname IN ('json', 'jsonb') OR t.typtype = 'c' THEN 'metin'
                WHEN t.typname = 'bytea' THEN 'bayt'
                WHEN t.typname IN ('int8', 'numeric') THEN 'sayi'
                WHEN t.typname IN ('bool', 'int2', 'int4', 'float4', 'float8', 'uuid', 'timestamptz', 'timestamp', 'date', 'time', 'timetz', 'interval') THEN 'guvenli'
                ELSE 'taranmayan'
            END
        FROM cozum3 c JOIN pg_type t ON t.oid = c.t3
        ORDER BY 1, 2, 3
        """;

    /// <summary>Eşleşen satırların değerinde hangi belirteçlerin geçtiği (desenle bulunan satır, belirteçle adlandırılır).</summary>
    private static async Task<IEnumerable<string>> BulAsync(NpgsqlConnection db, string sql, string[] desenler, IEnumerable<string> belirtecler)
    {
        string[] liste = [.. belirtecler.Where(b => b.Length > 0).Distinct(StringComparer.Ordinal)];
        HashSet<string> bulunan = new(StringComparer.Ordinal);
        await using NpgsqlCommand komut = new(sql, db);
        komut.Parameters.AddWithValue("d", desenler);
        await using NpgsqlDataReader okuyucu = await komut.ExecuteReaderAsync();
        while (await okuyucu.ReadAsync())
        {
            string deger = okuyucu.IsDBNull(0) ? string.Empty : okuyucu.GetString(0);
            foreach (string belirtec in liste.Where(b => deger.Contains(b, StringComparison.OrdinalIgnoreCase)))
            {
                bulunan.Add(belirtec);
            }
        }

        return bulunan;
    }

    private static string Desen(string belirtec) =>
        "%" + belirtec.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("%", "\\%", StringComparison.Ordinal).Replace("_", "\\_", StringComparison.Ordinal) + "%";

    private static string Tanim(string ad) => "\"" + ad.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
}
