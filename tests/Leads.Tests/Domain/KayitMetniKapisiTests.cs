using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using CarGallery.Modules.Leads.Contracts.Notifications;
using CarGallery.Modules.Leads.Domain;
using Xunit.Abstractions;

namespace CarGallery.Modules.Leads.Tests.Domain;

/// <summary>
/// `0032` **D25** — kişisel veri taşıyan kayıtların <c>ToString</c>'i "[gizli]" basar. Kapı ÇALIŞMA ANINDA ve
/// ad bağımsız ölçer:
/// <list type="bullet">
///   <item><c>Leads</c> ve <c>Leads.Contracts</c> derlemelerindeki her kayıt türü yansımayla bulunur.</item>
///   <item>Başlatılmamış bir nesne kurulur; bütün dize alanlarına (özel destek alanları, <c>internal</c> üyeler
///   ve iç içe kayıt/yapı alanları dâhil) benzersiz işaretler yazılır ve <c>ToString()</c> çağrılır.</item>
///   <item>Hiçbir sonuç işaret taşımaz.</item>
/// </list>
///
/// <para><b>Kayıt türünün tanınması (plan P2, AP-08):</b> derleyicinin ürettiği <c>PrintMembers(StringBuilder)</c>
/// yöntemiyle. <c>EqualityContract</c> yalnız <c>record class</c>'ta var; <c>record struct</c> (K6) onunla kaçardı.</para>
///
/// <para><b>Yer:</b> <c>Architecture.Tests</c> proje referansı taşımıyor (kaynak metni okur); çalışma anı ölçüsü
/// derlemelerin kendisini ister. Bu yüzden kapı <c>Leads.Tests</c>'te.</para>
/// </summary>
public sealed class KayitMetniKapisiTests(ITestOutputHelper cikti)
{
    private static readonly Assembly[] Derlemeler = [typeof(Lead).Assembly, typeof(LeadNotificationDto).Assembly];

    /// <summary>`"<TürAdı> [gizli]"` dönmesi gereken, adıyla bilinen türler (AC-106).</summary>
    private static readonly string[] Gizliler =
    [
        "CaptureLeadRequest", "CaptureLeadCommand", "LeadNotificationDto", "EmailAddress",
        "LeadAdminListItemDto", "LeadAdminDetailDto", "LeadAdminContactDto", "LeadAdminRecentItemDto",
    ];

    [Fact(DisplayName = "0032/AC-106, AC-107: Leads ve Leads.Contracts'taki her kayıt türü, bütün dize alanları işaretliyken ToString()'te işaret taşımaz; en az 7 kayıt türü bulunur, aralarında record struct var")]
    public void KayitlarIsaretBasmaz()
    {
        Type[] turler = KayitTurleri();
        cikti.WriteLine($"kayıt türü: {turler.Length}");
        foreach (Type tur in turler)
        {
            cikti.WriteLine($"  {tur.FullName}");
        }

        Assert.True(turler.Length >= 7, $"yalnız {turler.Length} kayıt türü bulundu");
        Assert.Contains(turler, tur => tur.IsValueType);

        string[] bulgular = [.. turler.SelectMany(Sizintilar)];
        Assert.True(bulgular.Length == 0, string.Join('\n', bulgular));
    }

    [Fact(DisplayName = "0032/AC-106: adıyla bilinen sekiz tür ToString()'te tam olarak \"<TürAdı> [gizli]\" döner")]
    public void BilinenTurler_GizliDoner()
    {
        Type[] turler = KayitTurleri();
        foreach (string ad in Gizliler)
        {
            Type tur = Assert.Single(turler, t => t.Name == ad);
            Assert.Equal($"{ad} [gizli]", Kur(tur, []).ToString());
        }
    }

    [Fact(DisplayName = "0032/AC-44: işaret değerli ContactDetails'in ToString()'i işaretleri içermez")]
    public void ContactDetails_IsaretBasmaz()
    {
        Type tur = typeof(ContactDetails);
        Assert.Empty(Sizintilar(tur));
    }

    /// <summary>Pozitif kontrol: kapı gerçekten işaret basan bir kaydı yakalıyor (yerel, ezmesiz kayıt).</summary>
    [Fact(DisplayName = "0032/AC-107 (pozitif kontrol): ezmesiz kayıt, iç içe ezmesiz kayıt ve ezmesiz record struct yakalanır")]
    public void Kapi_Yakalar()
    {
        Assert.NotEmpty(Sizintilar(typeof(OrnekKayit)));
        Assert.NotEmpty(Sizintilar(typeof(OrnekYapi)));
        Assert.NotEmpty(Sizintilar(typeof(OrnekUst)));
        Assert.Empty(Sizintilar(typeof(OrnekEzilmis)));
        Assert.True(KayitMi(typeof(OrnekYapi)));
        Assert.False(KayitMi(typeof(string)));
    }

    /// <summary>
    /// QA 2 G0–G12 (BULGU-2): ezmesiz kayıtların üye türleri. Basanlar kırmızı, basmayanlar regresyon satırı olarak
    /// yeşil kalır. G10 (ToString'i ezen düz sınıf) kayıt değil, kapsam dışı (D25 notu).
    /// </summary>
    [Fact(DisplayName = "0032/AC-107 (QA 2 G0–G12): üye türü kapısı — string, generic, MailAddress, tuple, object, Error, PhoneNumber, KeyValuePair, Uri ve StringBuilder üyeli ezmesiz kayıt yakalanır; iç içe koleksiyon ve string[] basmaz")]
    public void UyeTurleri_Yakalanir()
    {
        (Type Tur, bool Basar)[] tablo =
        [
            (typeof(G0), true),
            (Kapat(typeof(G1Zarf<>))!, true),
            (typeof(G2), true),
            (typeof(G3), true),
            (typeof(G4), true),
            // G5 — QA 2 "temiz" dedi; o kapı `Error`'u doldurmuyordu. `Error.Code` bir dize ve D25 kişisel olmayan
            // dizeyi de kapsar: genişleyen kapıda kırmızı.
            (typeof(G5), true),
            (typeof(G6), true),
            (typeof(G7), true),
            (typeof(G8), true),
            (typeof(G9), false),
            (typeof(G11), true),
            (typeof(G12), false),
        ];

        foreach ((Type tur, bool basar) in tablo)
        {
            string[] sizinti = [.. Sizintilar(tur)];
            cikti.WriteLine($"{tur.Name}: {(sizinti.Length > 0 ? "basıyor" : "temiz")}");
            Assert.True(basar == sizinti.Length > 0, $"{tur.Name}: beklenen {(basar ? "basar" : "basmaz")}; {string.Join(" / ", sizinti)}");
        }

        Assert.False(KayitTanimi(typeof(G10)), "G10 bir kayıt değil (kapsam dışı)");
    }

    // ---------------------------------------------------------------- kapı

    /// <summary>
    /// İki derlemenin kayıt türleri. Generic kayıtlar (QA 2 G1) her tür parametresi <c>string</c> olarak kapatılır:
    /// açık tanım <c>ToString</c> çağrılamaz, kapalı hâli çağrılabilir.
    /// </summary>
    private static Type[] KayitTurleri() =>
        [
            .. Derlemeler.SelectMany(derleme => derleme.GetTypes())
                .Where(KayitTanimi)
                .Select(Kapat)
                .OfType<Type>()
                .OrderBy(tur => tur.FullName, StringComparer.Ordinal),
        ];

    private static bool KayitTanimi(Type tur) =>
        tur.GetMethod(
            "PrintMembers",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly,
            binder: null,
            [typeof(StringBuilder)],
            modifiers: null) is not null;

    private static Type? Kapat(Type tur)
    {
        if (!tur.IsGenericTypeDefinition)
        {
            return tur;
        }

        try
        {
            return tur.MakeGenericType([.. Enumerable.Repeat(typeof(string), tur.GetGenericArguments().Length)]);
        }
        catch (ArgumentException)
        {
            // Kısıt string'i kabul etmiyor: tanım kapatılamadı; kapı bunu da açıkça bildirir.
            return null;
        }
    }

    /// <summary>Derleyicinin her kayıt biçiminde ürettiği <c>PrintMembers(StringBuilder)</c>.</summary>
    private static bool KayitMi(Type tur) =>
        !tur.IsGenericTypeDefinition
        && tur.GetMethod(
            "PrintMembers",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly,
            binder: null,
            [typeof(StringBuilder)],
            modifiers: null) is not null;

    private static IEnumerable<string> Sizintilar(Type tur)
    {
        List<string> isaretler = [];
        string metin;
        try
        {
            metin = Kur(tur, isaretler).ToString() ?? string.Empty;
        }
        catch (Exception hata) when (hata is not Xunit.Sdk.XunitException)
        {
            return [$"{tur.FullName}: ToString() istisna attı ({hata.GetType().Name})"];
        }

        return isaretler.Where(isaret => metin.Contains(isaret, StringComparison.Ordinal))
            .Select(isaret => $"{tur.FullName}: ToString() işareti basıyor ({isaret}) → \"{metin}\"");
    }

    /// <summary>Başlatılmamış nesne; dize alanları işaretli, iç içe kayıt ve yapılar da kurulmuş (derinlik 4).</summary>
    private static object Kur(Type tur, List<string> isaretler, int derinlik = 0)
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
    /// Üyenin türüne göre işaretli değer (QA 2 BULGU-2). Tanınmayan tür boş kalmaz: dize, <c>object</c>,
    /// <c>StringBuilder</c>, <c>Uri</c>, <c>MailAddress</c>, dize dizisi ve dize koleksiyonu arayüzleri doğrudan; değer
    /// demetleri, <c>KeyValuePair</c>, iki derlemenin ve <c>BuildingBlocks</c>'un türleri (<c>PhoneNumber</c>, …) alan
    /// alan kurulur.
    /// </summary>
    private static object? Deger(Type alanTuru, List<string> isaretler, int derinlik)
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

        bool demet = gercek.IsGenericType
            && (gercek.FullName?.StartsWith("System.ValueTuple`", StringComparison.Ordinal) == true
                || gercek.GetGenericTypeDefinition() == typeof(KeyValuePair<,>));
        bool bizim = Derlemeler.Contains(gercek.Assembly)
            || gercek.Assembly == typeof(KayitMetniKapisiTests).Assembly
            || gercek.Assembly == typeof(CarGallery.BuildingBlocks.PhoneNumber).Assembly;
        if ((bizim || demet) && !gercek.IsEnum && !gercek.IsInterface && !gercek.IsAbstract && (gercek.IsValueType || gercek.IsClass))
        {
            return Kur(gercek, isaretler, derinlik + 1);
        }

        return null;
    }

    // ---------------------------------------------------------------- pozitif kontrol örnekleri

    private sealed record OrnekKayit(string Not);

    private readonly record struct OrnekYapi(string Not);

    private sealed record OrnekAlt(string Not);

    private sealed record OrnekUst(OrnekAlt Alt)
    {
        public override string ToString() => $"OrnekUst {Alt}";
    }

    private sealed record G0(string Not);

    private sealed record G1Zarf<T>(T Icerik, string Not);

    private sealed record G2(System.Net.Mail.MailAddress Adres);

    private sealed record G3((string Ad, string Tel) Kisi);

    private sealed record G4(object Deger);

    private sealed record G5(CarGallery.BuildingBlocks.Error Hata);

    private sealed record G6(CarGallery.BuildingBlocks.PhoneNumber Telefon);

    private sealed record G7(KeyValuePair<string, string> Cift);

    private sealed record G8(Uri Adres);

    private sealed record G9(List<List<string>> Satirlar);

    private sealed class G10(string not)
    {
        public override string ToString() => not;
    }

    private sealed record G11(StringBuilder Metin);

    private sealed record G12(string[] Satirlar);

    private sealed record OrnekEzilmis(string Not)
    {
        public override string ToString() => "OrnekEzilmis [gizli]";
    }
}
