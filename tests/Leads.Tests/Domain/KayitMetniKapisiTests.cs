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

    // ---------------------------------------------------------------- kapı

    private static Type[] KayitTurleri() =>
        [.. Derlemeler.SelectMany(derleme => derleme.GetTypes()).Where(KayitMi).OrderBy(tur => tur.FullName, StringComparer.Ordinal)];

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

    private static object? Deger(Type alanTuru, List<string> isaretler, int derinlik)
    {
        if (alanTuru == typeof(string))
        {
            string isaret = $"ISARET{isaretler.Count:D3}ğ";
            isaretler.Add(isaret);
            return isaret;
        }

        Type gercek = Nullable.GetUnderlyingType(alanTuru) ?? alanTuru;
        bool bizim = Derlemeler.Contains(gercek.Assembly) || gercek.Assembly == typeof(KayitMetniKapisiTests).Assembly;
        if (bizim && !gercek.IsEnum && !gercek.IsInterface && !gercek.IsAbstract && (gercek.IsValueType || gercek.IsClass))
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

    private sealed record OrnekEzilmis(string Not)
    {
        public override string ToString() => "OrnekEzilmis [gizli]";
    }
}
