using System.Globalization;
using System.Text;

namespace CarGallery.BuildingBlocks.Text;

/// <summary>`0029` **D6** — alanın sınıfı. Varsayılan tek satırdır (daha sıkı olan).</summary>
public enum TextKind
{
    /// <summary>İçeride sekme, satır sonu ve satır başı da yasak; kenardakiler kırpılır.</summary>
    SingleLine,

    /// <summary>Sekme, LF ve CR serbest; CR (ve CRLF) LF'ye çevrilir.</summary>
    MultiLine,
}

/// <summary>
/// <see cref="TextRule.Check"/>'in sonucu. <see cref="Error"/> doluysa değer reddedilir ve diğer alanlar
/// anlamsızdır.
/// </summary>
/// <param name="Normalized">CR → LF çevrilmiş, kırpılmamış değer (`Content` dolu değeri kırpmadan saklar).</param>
/// <param name="Trimmed">Normalleştirilmiş ve baştan/sondan kırpılmış değer; uzunluk bununla ölçülür.</param>
/// <param name="IsEmpty">Görünür hiçbir karakter yok (D4): zorunlu alanda "zorunlu", opsiyonelde "girilmemiş".</param>
public readonly record struct TextCheck(string Normalized, string Trimmed, bool IsEmpty, string? Error)
{
    public bool IsValid => Error is null;
}

/// <summary>
/// `0029` **D2–D4**, **D7** — panelin ve vitrin formlarının metin kuralı, TEK yerde. Alan adı, modül ya
/// da dil bilmez; her modül kendi kapısından çağırır ve hatayı kendi biçimiyle döner (D5).
///
/// <para><b>Yasak:</b> C0 denetim karakterleri (U+0000–U+001F), DEL (U+007F), C1 (U+0080–U+009F) ve
/// eşleşmeyen yarım vekil. Çok satırlı alanda sekme, LF ve CR serbesttir. Tek satırlı alanda bu üçü
/// yalnız KENARDA serbesttir ve kırpılır (CLARIFY B5). Biçim (<c>Cf</c>) ve ayraç karakterleri yasak
/// değildir (X3).</para>
///
/// <para><b>Kırpma kümesi</b> yalnız boşluk sınıfı ile sekme, CR ve LF'dir. NEL (U+0085), VT ve FF
/// <see cref="char.IsWhiteSpace(char)"/> olsa da yasaktır: <see cref="string.Trim()"/> onları kenarda
/// sessizce yutardı.</para>
///
/// <para><b>Tek geçiş, O(n)</b> (PM şartı (d)): yasak karakter, CR çevirisi, görünürlük ve kırpma
/// sınırları aynı döngüde bulunur. Düzenli ifade ve karakter başına dize kopyası yoktur.</para>
/// </summary>
public static class TextRule
{
    /// <summary>D5 — kararlı hata kodu. Hatalı karakter, konumu ve sayısı yanıtta yoktur.</summary>
    public const string InvalidCharacters = "text.invalid_characters";

    /// <summary>Kural `null`'a dokunmaz: alanın "yok" anlamı modülündür.</summary>
    public static TextCheck Check(string? value, TextKind kind)
    {
        if (string.IsNullOrEmpty(value))
        {
            return new TextCheck(string.Empty, string.Empty, true, null);
        }

        bool multiLine = kind == TextKind.MultiLine;
        bool hasCarriageReturn = false;

        // Kırpma sınırları kaynak dizide; görünür ilk ve son karakter de aynı geçişte.
        int firstKept = -1;
        int lastKept = -1;
        bool visible = false;

        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];

            if (char.IsHighSurrogate(c))
            {
                if (i + 1 >= value.Length || !char.IsLowSurrogate(value[i + 1]))
                {
                    return Invalid();
                }

                // Tam bir vekil çifti BMP dışı bir karakterdir: görünürlüğü kod noktasıyla ölçülür.
                int codePoint = char.ConvertToUtf32(c, value[i + 1]);
                visible |= IsVisible(codePoint);
                firstKept = firstKept < 0 ? i : firstKept;
                lastKept = i + 1;
                i++;
                continue;
            }

            if (char.IsLowSurrogate(c))
            {
                return Invalid();
            }

            if (IsTrimmable(c))
            {
                if (c == '\r')
                {
                    hasCarriageReturn = true;
                }

                // Kenarda kırpılır. İçeride: tek satırlıda boşluk dışındakiler yasak (aşağıda, sınır bilinince).
                continue;
            }

            if (IsForbidden(c))
            {
                return Invalid();
            }

            firstKept = firstKept < 0 ? i : firstKept;
            lastKept = i;
            visible |= IsVisible(c);
        }

        if (firstKept < 0)
        {
            // Yalnız kırpılabilir karakterler: boş.
            return new TextCheck(Normalize(value, hasCarriageReturn), string.Empty, true, null);
        }

        // Tek satırlı alanda İÇERİDEKİ sekme, LF ve CR yasaktır (kenardakiler kırpıldı).
        if (!multiLine)
        {
            for (int i = firstKept; i <= lastKept; i++)
            {
                if (value[i] is '\t' or '\n' or '\r')
                {
                    return Invalid();
                }
            }
        }

        string normalized = Normalize(value, hasCarriageReturn);
        string trimmed = hasCarriageReturn
            ? normalized.Trim(TrimCharacters)
            : value.Substring(firstKept, lastKept - firstKept + 1);

        return new TextCheck(normalized, trimmed, !visible, null);
    }

    /// <summary>
    /// D3 — CRLF ve tek başına CR → LF. CR yoksa aynı dize örneği döner. Tek geçiş ve tek ayırma (QA 2 notu,
    /// AC-58 başarı yolu): iki ardışık <c>Replace</c> büyük değerde iki tam kopya ayırıyordu.
    /// </summary>
    private static string Normalize(string value, bool hasCarriageReturn)
    {
        if (!hasCarriageReturn)
        {
            return value;
        }

        StringBuilder normalized = new(value.Length);

        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];

            if (c == '\r')
            {
                normalized.Append('\n');

                if (i + 1 < value.Length && value[i + 1] == '\n')
                {
                    i++;
                }

                continue;
            }

            normalized.Append(c);
        }

        return normalized.ToString();
    }

    private static readonly char[] TrimCharacters = [' ', '\t', '\n', '\r', '\u00A0', '\u1680', '\u2000', '\u2001', '\u2002', '\u2003', '\u2004', '\u2005', '\u2006', '\u2007', '\u2008', '\u2009', '\u200A', '\u2028', '\u2029', '\u202F', '\u205F', '\u3000'];

    /// <summary>Kenarda kırpılan karakterler: Unicode boşlukları ile sekme, CR ve LF. NEL, VT ve FF değil.</summary>
    private static bool IsTrimmable(char c) =>
        c is '\t' or '\n' or '\r' || (c > '\u009F' && char.IsWhiteSpace(c)) || c == ' ';

    /// <summary>D2 — C0, DEL ve C1. Sekme, LF ve CR burada sayılmaz: onlar <see cref="IsTrimmable"/>.</summary>
    private static bool IsForbidden(char c) => c < ' ' || (c >= '\u007F' && c <= '\u009F');

    /// <summary>
    /// D4 — görünür karakter: Unicode boşluğu, biçim karakteri (<c>Cf</c>) ve boş görünen harf/simgeler
    /// (Hangul doldurucuları, Braille boşluğu; CLARIFY B9) dışındaki her şey. Tek başına birleştirici işaret
    /// görünür sayılır (bilinçli sınır).
    /// </summary>
    private static bool IsVisible(int codePoint) =>
        codePoint switch
        {
            0x3164 or 0x115F or 0x1160 or 0xFFA0 or 0x2800 => false,
            _ when codePoint <= 0xFFFF && char.IsWhiteSpace((char)codePoint) => false,
            _ => CharUnicodeInfo.GetUnicodeCategory(codePoint) != UnicodeCategory.Format,
        };

    /// <summary>
    /// `0029` QA 2 BULGU-4 — istemciden gelen bir ANAHTAR (dil kodu, gün, alan anahtarı) yanıtın alan anahtarına
    /// yalnız temizse girer: boş değil, kuralı geçiyor ve kenarında kırpılacak karakter yok. Değilse yanıt genel
    /// alanı gösterir; yasak karakter kendi hata yanıtıyla geri dönmez.
    /// </summary>
    public static bool IsCleanKey(string? key) =>
        key is { Length: > 0 } && Check(key, TextKind.SingleLine) is { IsValid: true } check && check.Trimmed.Length == key.Length;

    /// <summary><c>names</c> + <c>tr</c> → <c>names.tr</c>; temiz olmayan anahtarda yalnız <paramref name="field"/>.</summary>
    public static string FieldKey(string field, string? key) => IsCleanKey(key) ? $"{field}.{key}" : field;

    /// <summary>Anahtarın kendisi alan adıysa: temizse anahtar, değilse <paramref name="fallback"/>.</summary>
    public static string KeyOr(string? key, string fallback) => IsCleanKey(key) ? key! : fallback;

    private static TextCheck Invalid() => new(string.Empty, string.Empty, false, InvalidCharacters);
}
