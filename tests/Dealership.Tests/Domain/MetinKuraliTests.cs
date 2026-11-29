using System.Diagnostics;
using CarGallery.BuildingBlocks.Text;
using Xunit.Abstractions;

namespace CarGallery.Modules.Dealership.Tests.Domain;

/// <summary>
/// `0029` **D2–D4**, **D7** — ortak metin kuralının saf işlevi (<see cref="TextRule"/>). Kural
/// `BuildingBlocks`'ta; ilk tüketicisi `Dealership` olduğu için testleri burada (`MoneyTests` deseni).
/// Modüllerin kapıları Host testlerinde gerçek uçla ölçülür (`PanelDogrulamaTests`).
/// </summary>
public sealed class MetinKuraliTests(ITestOutputHelper cikti)
{
    [Theory(DisplayName = "0029/AC-1, AC-2, AC-6, AC-7 (kural yarısı): NUL, C0, DEL, C1 (NEL dahil, kenarda da) ve eşleşmeyen yarım vekil iki sınıfta da text.invalid_characters")]
    [InlineData("Bağdat\u0000Cad. 1")]
    [InlineData("\u0001\u0002")]
    [InlineData("a\u007Fb")]
    [InlineData("a\u0085b")]
    [InlineData("\u0085kenar")]
    [InlineData("kenar\u000B")]
    [InlineData("a\u009Fb")]
    [InlineData("a\u001Bb")]
    public void Yasak(string deger)
    {
        Assert.Equal(TextRule.InvalidCharacters, TextRule.Check(deger, TextKind.SingleLine).Error);
        Assert.Equal(TextRule.InvalidCharacters, TextRule.Check(deger, TextKind.MultiLine).Error);
    }

    /// <summary>Yarım vekil teori verisinde serileşirken U+FFFD olur; bu yüzden ayrı bir Fact.</summary>
    [Fact(DisplayName = "0029/AC-6 (kural yarısı): eşleşmeyen yüksek ya da düşük yarım vekil (ortada ve sonda) iki sınıfta da text.invalid_characters; tam çift geçerli")]
    public void Yarim_vekil()
    {
        foreach (string deger in new[] { "Bağdat \uD800Cad.", "Bağdat \uDC00Cad.", "son\uD83D", "\uDE00baş" })
        {
            Assert.Equal(TextRule.InvalidCharacters, TextRule.Check(deger, TextKind.SingleLine).Error);
            Assert.Equal(TextRule.InvalidCharacters, TextRule.Check(deger, TextKind.MultiLine).Error);
        }

        Assert.True(TextRule.Check("ok\uD83D\uDE00", TextKind.SingleLine).IsValid);
    }

    [Fact(DisplayName = "0029/AC-3, AC-4, AC-63 (kural yarısı): tek satırlıda içerideki satır sonu/sekme/CR yasak, kenardakiler kırpılır; çok satırlıda serbest")]
    public void Satir_sinifi()
    {
        Assert.Equal(TextRule.InvalidCharacters, TextRule.Check("Kadıköy\nŞubesi", TextKind.SingleLine).Error);
        Assert.Equal(TextRule.InvalidCharacters, TextRule.Check("a\tb", TextKind.SingleLine).Error);
        Assert.Equal(TextRule.InvalidCharacters, TextRule.Check("a\rb", TextKind.SingleLine).Error);

        TextCheck kenar = TextRule.Check(" Kadıköy Şubesi\r\n", TextKind.SingleLine);
        Assert.True(kenar.IsValid);
        Assert.Equal("Kadıköy Şubesi", kenar.Trimmed);
        Assert.Equal("Kadıköy Şubesi", TextRule.Check("Kadıköy Şubesi\t", TextKind.SingleLine).Trimmed);

        TextCheck cok = TextRule.Check("Bağdat Cad.\nNo:5\t1", TextKind.MultiLine);
        Assert.True(cok.IsValid);
        Assert.Equal("Bağdat Cad.\nNo:5\t1", cok.Trimmed);
    }

    [Fact(DisplayName = "0029/AC-5, AC-11 (kural yarısı): CRLF ve tek CR → LF; uzunluk normalleştirilmiş ve kırpılmış değerle (UTF-16)")]
    public void Normallestirme()
    {
        TextCheck sonuc = TextRule.Check("Bağdat Cad.\r\nNo:5\rKat 2", TextKind.MultiLine);
        Assert.Equal("Bağdat Cad.\nNo:5\nKat 2", sonuc.Normalized);
        Assert.Equal("Bağdat Cad.\nNo:5\nKat 2", sonuc.Trimmed);

        string ham = new string('a', 150) + "\r\n" + new string('b', 149);
        Assert.Equal(301, ham.Length);
        Assert.Equal(300, TextRule.Check(ham, TextKind.MultiLine).Trimmed.Length);
        Assert.Equal(301, TextRule.Check(new string('a', 150) + "\n" + new string('b', 150), TextKind.MultiLine).Trimmed.Length);
    }

    [Fact(DisplayName = "0029/AC-64 (kural yarısı): Normalized kırpılmamış değerdir (Content'in bugünkü davranışı için), CR yoksa aynı örnek")]
    public void Kirpilmamis_deger()
    {
        const string Deger = " a ";
        TextCheck sonuc = TextRule.Check(Deger, TextKind.SingleLine);
        Assert.Same(Deger, sonuc.Normalized);
        Assert.Equal("a", sonuc.Trimmed);
        Assert.True(TextRule.Check("\t\n ", TextKind.MultiLine).IsEmpty);
        Assert.Equal(string.Empty, TextRule.Check("\t\n ", TextKind.MultiLine).Trimmed);
    }

    [Theory(DisplayName = "0029/AC-8, AC-9, AC-68: yalnız biçim, boşluk, Hangul doldurucusu ya da Braille boşluğu → boş, hata yok")]
    [InlineData("\u200F  \u200B")]
    [InlineData("\u200E")]
    [InlineData("\u3164")]
    [InlineData("\u115F")]
    [InlineData("\u1160")]
    [InlineData("\uFFA0")]
    [InlineData("\u2800")]
    [InlineData(" \u3164 \u2800\u00A0")]
    [InlineData("\uFEFF\u202A\u2066")]
    public void Bos(string deger)
    {
        TextCheck sonuc = TextRule.Check(deger, TextKind.SingleLine);
        Assert.True(sonuc.IsValid);
        Assert.True(sonuc.IsEmpty);
    }

    [Theory(DisplayName = "0029/AC-10, AC-68: Arapça ve yön işaretli metin, tek birleştirici işaret ve BMP dışı karakter görünür; değer aynen")]
    [InlineData("مكتب\u200Fالكويت")]
    [InlineData("́")]
    [InlineData("😀")]
    [InlineData("a\u200Db")]
    public void Gorunur(string deger)
    {
        TextCheck sonuc = TextRule.Check(deger, TextKind.SingleLine);
        Assert.True(sonuc.IsValid);
        Assert.False(sonuc.IsEmpty);
        Assert.Equal(deger, sonuc.Trimmed);
    }

    [Fact(DisplayName = "0029/AC-58 (PM şartı (d)): 4 000 000 karakter, son karakteri NUL → hata; ısınmadan sonra 3 tekrarın en küçüğü < 1 sn; 5 sn'de bitmeyen ölçü kırmızı")]
    public async Task Dogrusal()
    {
        string deger = new string('a', 3_999_999) + "\u0000";

        TextCheck sonuc = await SinirliOlcAsync(deger, "hata yolu");

        Assert.Equal(TextRule.InvalidCharacters, sonuc.Error);
    }

    [Fact(DisplayName = "0029/AC-58 (QA 2 notu, başarı yolu): 4 000 000 karakter, CRLF ve tek CR'li, yasaksız → geçerli ve CR'siz; ısınmadan sonra 3 tekrarın en küçüğü < 1 sn; 5 sn'de bitmeyen ölçü kırmızı")]
    public async Task Dogrusal_basari()
    {
        const string Parca = "Bağdat Cad.\r\nNo:5\rKat 2\t";
        string deger = string.Concat(Enumerable.Repeat(Parca, (4_000_000 / Parca.Length) + 1))[..4_000_000];

        TextCheck sonuc = await SinirliOlcAsync(deger, "başarı yolu");

        Assert.True(sonuc.IsValid);
        Assert.DoesNotContain('\r', sonuc.Normalized);
    }

    /// <summary>
    /// AC-58 ölçüsü (Proje Yöneticisi kararı 2026-11-29, AP-08; #151 yetmedi): <b>tek ölçüt, büyük girdide
    /// mutlak üst sınır.</b> Oran (2M / 1M) kaldırıldı: duvar saatiyle oran CI runner'ında sistematik olarak
    /// kırılgandı — en küçük değerle bile 2M çağrısı ~32 ms, 1M ~10 ms ölçüldü (3,1–3,2×); önbellek etkisi
    /// doğrusal kodun 2×'ini 3×'e çıkarıyordu. Doğrusal kural 4M'de CI'da ~40 ms sürer; O(n²) kural saatler
    /// sürer. Aradaki fark büyüklük mertebeleridir, gürültü kapatamaz.
    ///
    /// <para>Kuralın İLK çağrısı (sonucu döner ve testin doğruluk iddiası onu okur), ısınma ve ölçü ayrı bir
    /// görevde koşar; 5 sn'de bitmezse test kırmızı verir. O(n²) kod testi asılı bırakmaz (arka plandaki çağrı
    /// süreç sonunda biter). Doğruluk çağrısı görevin dışında kalsaydı O(n²) kod onu da beklerdi (ölçüldü:
    /// test başına ~4 dk 45 sn).</para>
    /// </summary>
    private async Task<TextCheck> SinirliOlcAsync(string deger, string yol)
    {
        Task<(TextCheck Sonuc, double Ilk, double Sure)> olcum = Task.Run(() =>
        {
            long ilkBas = Stopwatch.GetTimestamp();
            TextCheck ilk = TextRule.Check(deger, TextKind.MultiLine);
            double ilkSure = Stopwatch.GetElapsedTime(ilkBas).TotalMilliseconds;

            double enKucuk = double.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                // Önceki tekrarın ayırdığı büyük dize bu tekrarın ölçüsüne GC olarak girmesin (CI'da ölçüldü).
                GC.Collect();
                GC.WaitForPendingFinalizers();
                long once = Stopwatch.GetTimestamp();
                TextRule.Check(deger, TextKind.MultiLine);
                enKucuk = Math.Min(enKucuk, Stopwatch.GetElapsedTime(once).TotalMilliseconds);
            }

            return (ilk, ilkSure, enKucuk);
        });

        Task bitti = await Task.WhenAny(olcum, Task.Delay(TimeSpan.FromSeconds(5)));
        Assert.True(bitti == olcum, "4M karakterlik ölçü 5 sn'de bitmedi (doğrusal değil)");

        (TextCheck sonuc, double ilkSure, double sure) = await olcum;

        // Ölçülen değer CI'da trx'e girer (geçen testte de): sınırın payı oradan okunur.
        string satir = $"AC-58 {yol}: 4M ilk çağrı {ilkSure:F1} ms, 3 tekrarın en küçüğü {sure:F1} ms";
        cikti.WriteLine(satir);
        Assert.True(sure < 1000, satir);
        return sonuc;
    }

    [Fact(DisplayName = "0029 (QA 2 BULGU-4): istemci anahtarı alan anahtarına yalnız temizse girer — yasak karakter, kenar boşluğu ya da boş anahtarda genel alan")]
    public void Temiz_anahtar()
    {
        Assert.Equal("names.tr", TextRule.FieldKey("names", "tr"));
        Assert.Equal("names.xx", TextRule.FieldKey("names", "xx"));
        Assert.Equal("names", TextRule.FieldKey("names", "t\u0000r"));
        Assert.Equal("names", TextRule.FieldKey("names", "tr\t"));
        Assert.Equal("names", TextRule.FieldKey("names", "\uD800"));
        Assert.Equal("names", TextRule.FieldKey("names", string.Empty));
        Assert.Equal("names", TextRule.FieldKey("names", null));
        Assert.Equal("optionalValues", TextRule.KeyOr("damage\u0000", "optionalValues"));
        Assert.Equal("damage_record_amount", TextRule.KeyOr("damage_record_amount", "optionalValues"));
    }
}
