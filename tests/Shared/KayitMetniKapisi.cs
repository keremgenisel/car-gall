using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;

namespace CarGallery.Tests.Shared;

/// <summary>
/// `0032` **D25**, `0033` **D9** — kayıt <c>ToString</c> kapısının ÇEKİRDEĞİ. Leads.Tests ve Notifications.Tests'e
/// bağlı dosya olarak derlenir (`0033` AC-68: "aynı kod, kopya değil"). Derlemeye özgü hiçbir liste taşımaz:
/// taranan derlemeleri, alan alan kurulabilecek derlemeleri ve adıyla bilinen türleri her projenin ince test
/// sınıfı verir (Proje Yöneticisi şartı, P2).
///
/// <para>Ölçü ÇALIŞMA ANINDA ve ad bağımsızdır: her kayıt türü yansımayla bulunur, başlatılmamış bir nesne kurulur,
/// bütün alanlara türüne göre benzersiz işaretler yazılır ve <c>ToString()</c> çağrılır. Hiçbir sonuç işaret
/// taşımamalıdır.</para>
///
/// <para><b>Kayıt türünün tanınması</b> (`0032` plan P2): derleyicinin ürettiği <c>PrintMembers(StringBuilder)</c>.
/// <c>EqualityContract</c> yalnız <c>record class</c>'ta var; <c>record struct</c> onunla kaçardı.</para>
///
/// <para><b>Ölçülemeyen temiz sayılmaz</b> (`0032` QA 2 BULGU-6): kapatılamayan generic tanım ve ne doldurulabilen
/// ne de izin listesinde olan üye türü bulgudur.</para>
/// </summary>
internal sealed class KayitMetniKapisi(IReadOnlyCollection<Assembly> taranan, IReadOnlyCollection<Assembly> kurulabilir)
{
    /// <summary>
    /// Taranan derlemelerin kayıt türleri; generic olanlar AÇIK tanımıyla döner. Kapatma <see cref="Sizintilar"/>'da yapılır:
    /// kapatılamayan tanım orada bulgu olur, sessizce atlanmaz (QA 2 BULGU-6a).
    /// </summary>
    internal Type[] KayitTurleri() =>
        [
            .. taranan.SelectMany(derleme => derleme.GetTypes())
                .Where(KayitTanimi)
                .OrderBy(tur => tur.FullName, StringComparer.Ordinal),
        ];

    internal static bool KayitTanimi(Type tur) =>
        tur.GetMethod(
            "PrintMembers",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly,
            binder: null,
            [typeof(StringBuilder)],
            modifiers: null) is not null;

    /// <summary>
    /// Generic kayıt tanımını kapatır (QA 2 G1, BULGU-6a): her tür parametresi <c>string</c>; <c>struct</c> kısıtlı
    /// parametre <c>int</c>. Kısıt bunları da kabul etmezse <c>null</c> döner ve çağıran bunu kırmızı sayar.
    /// </summary>
    internal static Type? Kapat(Type tur)
    {
        if (!tur.IsGenericTypeDefinition)
        {
            return tur;
        }

        Type[] argumanlar =
        [
            .. tur.GetGenericArguments().Select(parametre =>
                parametre.GenericParameterAttributes.HasFlag(GenericParameterAttributes.NotNullableValueTypeConstraint) ? typeof(int) : typeof(string)),
        ];
        try
        {
            return tur.MakeGenericType(argumanlar);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    /// <summary>Derleyicinin her kayıt biçiminde ürettiği <c>PrintMembers(StringBuilder)</c>.</summary>
    internal static bool KayitMi(Type tur) =>
        !tur.IsGenericTypeDefinition
        && tur.GetMethod(
            "PrintMembers",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly,
            binder: null,
            [typeof(StringBuilder)],
            modifiers: null) is not null;

    internal IEnumerable<string> Sizintilar(Type tanim)
    {
        if (Kapat(tanim) is not { } tur)
        {
            return [$"{tanim.FullName}: generic kayıt kapatılamadı (string/int kısıtı karşılamıyor); kapı bu türü ölçemiyor"];
        }

        List<string> isaretler = [];
        string metin;
        try
        {
            metin = Kur(tur, isaretler).ToString() ?? string.Empty;
        }
        catch (DoldurulamazException hata)
        {
            return [$"{tur.FullName}: {hata.Message}"];
        }
        catch (Exception hata) when (hata is not Xunit.Sdk.XunitException)
        {
            return [$"{tur.FullName}: ToString() istisna attı ({hata.GetType().Name})"];
        }

        return isaretler.Where(isaret => metin.Contains(isaret, StringComparison.Ordinal))
            .Select(isaret => $"{tur.FullName}: ToString() işareti basıyor ({isaret}) → \"{metin}\"");
    }

    /// <summary>Başlatılmamış nesne; dize alanları işaretli, iç içe kayıt ve yapılar da kurulmuş (derinlik 4).</summary>
    internal object Kur(Type tur, List<string> isaretler, int derinlik = 0)
    {
        object nesne = RuntimeHelpers.GetUninitializedObject(tur);
        if (derinlik > 4)
        {
            return nesne;
        }

        for (Type? t = tur; t is not null && t != typeof(object) && t != typeof(ValueType); t = t.BaseType)
        {
            foreach (FieldInfo alan in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                object? deger = Deger(alan.FieldType, isaretler, derinlik);
                if (deger is not null)
                {
                    alan.SetValue(nesne, deger);
                }
            }
        }

        return nesne;
    }

    /// <summary>
    /// Üyenin türüne göre işaretli değer (QA 2 BULGU-2, BULGU-6b):
    /// <list type="bullet">
    ///   <item>doğrudan doldurulanlar: dize, <c>object</c>, <c>StringBuilder</c>, <c>Uri</c>, <c>MailAddress</c>,
    ///   <c>JsonElement</c>, <c>Exception</c> ve dize alan alt türleri, <c>ReadOnlyMemory&lt;char&gt;</c>,
    ///   <c>Memory&lt;char&gt;</c>, <c>IPAddress</c>, dize dizisi ve dize koleksiyonu arayüzleri;</item>
    ///   <item>dizi ve diziden atanabilen koleksiyon arayüzleri (<c>IReadOnlyList&lt;T&gt;</c>, …): öğe türü aynı
    ///   kurallarla doldurulmuş tek öğeli dizi (`0033`);</item>
    ///   <item>alan alan kurulanlar: değer demetleri, <c>Tuple</c>, <c>KeyValuePair</c> ve çağıranın verdiği
    ///   kurulabilir derlemelerin türleri;</item>
    ///   <item>izin listesi (boş kalır): sayısal ilkel türler, <c>decimal</c>, <c>Guid</c>, tarih/saat türleri, enum ve
    ///   <c>ToString</c>'i ezmeyen türler (yalnız tür adını basar: <c>List&lt;T&gt;</c>, …).</item>
    /// </list>
    /// Bunların dışındaki bir üye türü kapıyı KIRMIZIYA düşürür: ölçülemeyen tür temiz sayılmaz.
    /// </summary>
    private object? Deger(Type alanTuru, List<string> isaretler, int derinlik)
    {
        string Yeni()
        {
            string isaret = $"ISARET{isaretler.Count:D3}ğ";
            isaretler.Add(isaret);
            return isaret;
        }

        string Ascii()
        {
            string isaret = $"isaret{isaretler.Count:D3}z";
            isaretler.Add(isaret);
            return isaret;
        }

        Type gercek = Nullable.GetUnderlyingType(alanTuru) ?? alanTuru;

        if (gercek == typeof(string) || gercek == typeof(object))
        {
            return Yeni();
        }

        // `0033` QA 2 BULGU-5 — dizenin atanabildiği arayüz (`IEnumerable<char>`, `IComparable<string>`, …): gerçek değer
        // çoğunlukla bir dizedir ve basılır. `char[]` ile doldurmak (tür adı basar) ölçüyü kör ederdi.
        if (gercek.IsInterface && gercek.IsAssignableFrom(typeof(string)))
        {
            return Yeni();
        }

        if (gercek == typeof(StringBuilder))
        {
            return new StringBuilder(Yeni());
        }

        if (gercek == typeof(Uri))
        {
            return new Uri($"mailto:{Ascii()}@ornek.com");
        }

        if (gercek == typeof(System.Net.Mail.MailAddress))
        {
            return new System.Net.Mail.MailAddress($"{Ascii()}@ornek.com");
        }

        if (gercek == typeof(string[]) || (gercek.IsInterface && gercek.IsAssignableFrom(typeof(string[]))))
        {
            return new[] { Yeni() };
        }

        // `0033` — dizi ve diziden atanabilen koleksiyon arayüzü: öğe türü aynı kurallarla (doldurulamayan öğe türü
        // yine kırmızı). Kayıt koleksiyonu tür adıyla basar; doldurmak ölçüyü gevşetmez, ölçemediğini söyler.
        if (OgeTuru(gercek) is { } oge)
        {
            Array dizi = Array.CreateInstance(oge, 1);
            if (Deger(oge, isaretler, derinlik + 1) is { } ogeDegeri)
            {
                dizi.SetValue(ogeDegeri, 0);
            }

            return dizi;
        }

        if (gercek == typeof(System.Text.Json.JsonElement))
        {
            using System.Text.Json.JsonDocument belge = System.Text.Json.JsonDocument.Parse(System.Text.Json.JsonSerializer.Serialize(Yeni()));
            return belge.RootElement.Clone();
        }

        if (typeof(Exception).IsAssignableFrom(gercek) && !gercek.IsAbstract && gercek.GetConstructor([typeof(string)]) is { } istisnaKurucu)
        {
            return istisnaKurucu.Invoke([Yeni()]);
        }

        if (gercek == typeof(ReadOnlyMemory<char>))
        {
            return new ReadOnlyMemory<char>(Yeni().ToCharArray());
        }

        if (gercek == typeof(Memory<char>))
        {
            return new Memory<char>(Yeni().ToCharArray());
        }

        if (gercek == typeof(System.Net.IPAddress))
        {
            System.Net.IPAddress adres = System.Net.IPAddress.Parse($"2001:db8::{isaretler.Count + 0x1000:x4}");
            isaretler.Add(adres.ToString());
            return adres;
        }

        bool demet = gercek.IsGenericType
            && (gercek.FullName?.StartsWith("System.ValueTuple`", StringComparison.Ordinal) == true
                || gercek.FullName?.StartsWith("System.Tuple`", StringComparison.Ordinal) == true
                || gercek.GetGenericTypeDefinition() == typeof(KeyValuePair<,>));
        bool bizim = kurulabilir.Contains(gercek.Assembly);
        if ((bizim || demet) && !gercek.IsEnum && !gercek.IsInterface && !gercek.IsAbstract && (gercek.IsValueType || gercek.IsClass))
        {
            return Kur(gercek, isaretler, derinlik + 1);
        }

        if (IzinListesinde(gercek))
        {
            return null;
        }

        throw new DoldurulamazException($"üye türü {gercek.FullName} doldurulamıyor ve izin listesinde değil (QA 2 BULGU-6b)");
    }

    /// <summary>Dizi ya da tek tür parametreli, diziden atanabilen arayüzse öğe türü.</summary>
    private static Type? OgeTuru(Type tur)
    {
        if (tur.IsArray)
        {
            return tur.GetElementType();
        }

        return tur.IsInterface && tur.IsGenericType && tur.GetGenericArguments() is [Type oge] && tur.IsAssignableFrom(oge.MakeArrayType())
            ? oge
            : null;
    }

    /// <summary>Kişisel değer taşıyamayan ya da yalnız tür adını basan üye türleri (BULGU-6b izin listesi).</summary>
    internal static bool IzinListesinde(Type tur) =>
        tur.IsPrimitive
        || tur.IsEnum
        || tur == typeof(decimal)
        || tur == typeof(Guid)
        || tur == typeof(DateTime)
        || tur == typeof(DateTimeOffset)
        || tur == typeof(DateOnly)
        || tur == typeof(TimeOnly)
        || tur == typeof(TimeSpan)
        || (!tur.IsInterface && !tur.IsAbstract && tur.GetMethod(nameof(ToString), Type.EmptyTypes)?.DeclaringType is { } bildiren
            && (bildiren == typeof(object) || bildiren == typeof(ValueType)));

    private sealed class DoldurulamazException(string mesaj) : Exception(mesaj);
}
