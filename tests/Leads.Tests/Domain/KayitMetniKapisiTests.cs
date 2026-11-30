using System.Reflection;
using System.Text;
using CarGallery.Modules.Leads.Contracts.Notifications;
using CarGallery.Modules.Leads.Domain;
using CarGallery.Tests.Shared;
using Xunit.Abstractions;

namespace CarGallery.Modules.Leads.Tests.Domain;

/// <summary>
/// `0032` **D25** — kişisel veri taşıyan kayıtların <c>ToString</c>'i "[gizli]" basar. Kapının çekirdeği
/// <c>tests/Shared/KayitMetniKapisi.cs</c>'te (`0033` AC-68); bu sınıf Leads'in derlemelerini ve adıyla bilinen
/// türlerini verir. Kapı ÇALIŞMA ANINDA ve ad bağımsız ölçer:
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

    private static readonly KayitMetniKapisi Kapi = new(
        Derlemeler,
        [.. Derlemeler, typeof(KayitMetniKapisiTests).Assembly, typeof(CarGallery.BuildingBlocks.PhoneNumber).Assembly]);

    /// <summary>`"<TürAdı> [gizli]"` dönmesi gereken, adıyla bilinen türler (AC-106).</summary>
    private static readonly string[] Gizliler =
    [
        "CaptureLeadRequest", "CaptureLeadCommand", "LeadNotificationDto", "EmailAddress",
        "LeadAdminListItemDto", "LeadAdminDetailDto", "LeadAdminContactDto", "LeadAdminRecentItemDto",
        // `0033` D6 — ilgili talep öğesi.
        "LeadAdminRelatedLeadDto",
    ];

    [Fact(DisplayName = "0032/AC-106, AC-107: Leads ve Leads.Contracts'taki her kayıt türü, bütün dize alanları işaretliyken ToString()'te işaret taşımaz; en az 7 kayıt türü bulunur, aralarında record struct var")]
    public void KayitlarIsaretBasmaz()
    {
        Type[] turler = Kapi.KayitTurleri();
        cikti.WriteLine($"kayıt türü: {turler.Length}");
        foreach (Type tur in turler)
        {
            cikti.WriteLine($"  {tur.FullName}");
        }

        Assert.True(turler.Length >= 7, $"yalnız {turler.Length} kayıt türü bulundu");
        Assert.Contains(turler, tur => tur.IsValueType);

        string[] bulgular = [.. turler.SelectMany(Kapi.Sizintilar)];
        Assert.True(bulgular.Length == 0, string.Join('\n', bulgular));
    }

    [Fact(DisplayName = "0032/AC-106, 0033/D6: adıyla bilinen dokuz tür ToString()'te tam olarak \"<TürAdı> [gizli]\" döner")]
    public void BilinenTurler_GizliDoner()
    {
        Type[] turler = Kapi.KayitTurleri();
        foreach (string ad in Gizliler)
        {
            Type tur = Assert.Single(turler, t => t.Name == ad);
            Assert.Equal($"{ad} [gizli]", Kapi.Kur(tur, []).ToString());
        }
    }

    [Fact(DisplayName = "0032/AC-44: işaret değerli ContactDetails'in ToString()'i işaretleri içermez")]
    public void ContactDetails_IsaretBasmaz()
    {
        Type tur = typeof(ContactDetails);
        Assert.Empty(Kapi.Sizintilar(tur));
    }

    /// <summary>Pozitif kontrol: kapı gerçekten işaret basan bir kaydı yakalıyor (yerel, ezmesiz kayıt).</summary>
    [Fact(DisplayName = "0032/AC-107 (pozitif kontrol): ezmesiz kayıt, iç içe ezmesiz kayıt ve ezmesiz record struct yakalanır")]
    public void Kapi_Yakalar()
    {
        Assert.NotEmpty(Kapi.Sizintilar(typeof(OrnekKayit)));
        Assert.NotEmpty(Kapi.Sizintilar(typeof(OrnekYapi)));
        Assert.NotEmpty(Kapi.Sizintilar(typeof(OrnekUst)));
        Assert.Empty(Kapi.Sizintilar(typeof(OrnekEzilmis)));
        Assert.True(KayitMetniKapisi.KayitMi(typeof(OrnekYapi)));
        Assert.False(KayitMetniKapisi.KayitMi(typeof(string)));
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
            (KayitMetniKapisi.Kapat(typeof(G1Zarf<>))!, true),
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
            string[] sizinti = [.. Kapi.Sizintilar(tur)];
            cikti.WriteLine($"{tur.Name}: {(sizinti.Length > 0 ? "basıyor" : "temiz")}");
            Assert.True(basar == sizinti.Length > 0, $"{tur.Name}: beklenen {(basar ? "basar" : "basmaz")}; {string.Join(" / ", sizinti)}");
        }

        Assert.False(KayitMetniKapisi.KayitTanimi(typeof(G10)), "G10 bir kayıt değil (kapsam dışı)");
    }

    /// <summary>
    /// QA 2 son tur H1–H6 (BULGU-6): yeni doldurulan üye türleri ve struct kısıtlı generic kayıt. Hepsi kırmızı.
    /// </summary>
    [Fact(DisplayName = "0032/AC-107 (QA 2 H1–H6), 0033 QA 2 QaK1: Tuple, JsonElement, Exception, struct kısıtlı generic, ReadOnlyMemory<char>, IPAddress, IEnumerable<char> ve IComparable<string> üyeli ezmesiz kayıt yakalanır")]
    public void YeniUyeTurleri_Yakalanir()
    {
        foreach (Type tur in new[] { typeof(QaH1), typeof(QaH2), typeof(QaH3), typeof(QaH4<>), typeof(QaH5), typeof(QaH6), typeof(QaK1), typeof(QaK2) })
        {
            string[] sizinti = [.. Kapi.Sizintilar(tur)];
            cikti.WriteLine($"{tur.Name}: {string.Join(" / ", sizinti)}");
            Assert.True(sizinti.Length > 0 && sizinti.All(bulgu => bulgu.Contains("işareti basıyor", StringComparison.Ordinal)), $"{tur.Name}: beklenen basar; {string.Join(" / ", sizinti)}");
        }
    }

    /// <summary>
    /// QA 2 BULGU-6a ve 6b — kapı ölçemediği türü temiz saymaz: kapatılamayan generic tanım ve izin listesinde olmayan,
    /// doldurulamayan üye türü kırmızı. Eşi: izin listesindeki türler (sayı, tarih, liste) temiz.
    /// </summary>
    [Fact(DisplayName = "0032/AC-107 (QA 2 BULGU-6): kapatılamayan generic kayıt ve doldurulamayan üye türü kırmızı; izin listesindeki üyeler temiz")]
    public void Olculemeyen_Kirmizi()
    {
        Assert.Contains(Kapi.Sizintilar(typeof(KapanmazKayit<>)), bulgu => bulgu.Contains("kapatılamadı", StringComparison.Ordinal));
        Assert.Contains(Kapi.Sizintilar(typeof(BilinmeyenUyeli)), bulgu => bulgu.Contains("izin listesinde değil", StringComparison.Ordinal));
        Assert.Empty(Kapi.Sizintilar(typeof(IzinliUyeli)));
    }

    // ---------------------------------------------------------------- kapı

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

    private sealed record QaH1(Tuple<string, string> Kisi);

    private sealed record QaH2(System.Text.Json.JsonElement Govde);

    private sealed record QaH3(Exception Hata);

    private sealed record QaH4<T>(T Deger, string Eposta)
        where T : struct;

    private sealed record QaH5(ReadOnlyMemory<char> Telefon);

    private sealed record QaH6(System.Net.IPAddress Adres);

    private sealed record QaK1(IEnumerable<char> Alici);

    private sealed record QaK2(IComparable<string> Anahtar);

    private sealed record KapanmazKayit<T>(T Deger)
        where T : IDisposable;

    private sealed record BilinmeyenUyeli(Version Surum);

    private sealed record IzinliUyeli(int Sayi, DateTimeOffset An, Guid Kimlik, List<int> Liste, DayOfWeek Gun);

    private sealed record OrnekEzilmis(string Not)
    {
        public override string ToString() => "OrnekEzilmis [gizli]";
    }
}
