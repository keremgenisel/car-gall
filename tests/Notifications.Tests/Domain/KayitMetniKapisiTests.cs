using System.Reflection;
using CarGallery.Modules.Leads.Contracts.Notifications;
using CarGallery.Modules.Notifications.Application;
using CarGallery.Modules.Notifications.Contracts.Setup;
using CarGallery.Tests.Shared;
using Xunit.Abstractions;

namespace CarGallery.Modules.Notifications.Tests.Domain;

/// <summary>
/// `0033` **D9** — `0032` D25'in kayıt <c>ToString</c> kuralı Notifications'a genişler: <c>ToString</c>'i bir dize
/// basacak her kayıt <c>"&lt;TürAdı&gt; [gizli]"</c> döner. Kapının çekirdeği Leads'tekiyle AYNI dosyadır
/// (<c>tests/Shared/KayitMetniKapisi.cs</c>, AC-68); bu sınıf yalnız Notifications'ın derlemelerini ve adıyla
/// bilinen türlerini verir.
///
/// <para>QA 2'nin `0032` notu: <c>OutboundMessage(Recipient, Subject, Body)</c> ezmesizdi; bir <c>{Message}</c>
/// günlük çağrısı alıcıyı ve gövdeyi basardı.</para>
/// </summary>
public sealed class KayitMetniKapisiTests(ITestOutputHelper cikti)
{
    private static readonly Assembly[] Derlemeler = [typeof(OutboundMessage).Assembly, typeof(NotificationsSetup).Assembly];

    private static readonly KayitMetniKapisi Kapi = new(
        Derlemeler,
        [
            .. Derlemeler,
            typeof(KayitMetniKapisiTests).Assembly,
            typeof(CarGallery.BuildingBlocks.PhoneNumber).Assembly,
            typeof(LeadNotificationDto).Assembly,
        ]);

    /// <summary>`"<TürAdı> [gizli]"` dönmesi gereken, adıyla bilinen türler (AC-30, AC-78).</summary>
    private static readonly string[] Gizliler =
    [
        "OutboundMessage", "SendResult", "ResolvedTemplate", "Composition", "SubscribeCommand", "SubscriberEmail",
        "SubscribeRequest", "NewsletterTokenRequest", "SubscribeResponse", "NewsletterLinkResponse",
        "NotificationsSetup", "NewsletterSetup",
    ];

    [Fact(DisplayName = "0033/AC-30, AC-68: Notifications ve Notifications.Contracts'taki her kayıt türü, bütün alanları işaretliyken ToString()'te işaret taşımaz; kapı en az bir kayıt bulur ve sayıyı raporlar")]
    public void KayitlarIsaretBasmaz()
    {
        Type[] turler = Kapi.KayitTurleri();
        cikti.WriteLine($"kayıt türü: {turler.Length}");
        foreach (Type tur in turler)
        {
            cikti.WriteLine($"  {tur.FullName}");
        }

        Assert.NotEmpty(turler);

        string[] bulgular = [.. turler.SelectMany(Kapi.Sizintilar)];
        Assert.True(bulgular.Length == 0, string.Join('\n', bulgular));
    }

    [Fact(DisplayName = "0033/AC-30, AC-78: adıyla bilinen türler (OutboundMessage dâhil) ToString()'te tam olarak \"<TürAdı> [gizli]\" döner")]
    public void BilinenTurler_GizliDoner()
    {
        Type[] turler = Kapi.KayitTurleri();
        foreach (string ad in Gizliler)
        {
            Type tur = Assert.Single(turler, t => t.Name == ad);
            Assert.Equal($"{ad} [gizli]", Kapi.Kur(tur, []).ToString());
        }
    }

    /// <summary>Pozitif kontrol: aynı çekirdek bu derlemede ezmesiz bir kaydı yakalıyor; ezilmiş eşi temiz.</summary>
    [Fact(DisplayName = "0033/AC-68 (pozitif kontrol): Notifications.Tests'te ezmesiz kayıt ve ezmesiz record struct yakalanır; ezilmiş eşi temiz")]
    public void Kapi_Yakalar()
    {
        Assert.NotEmpty(Kapi.Sizintilar(typeof(OrnekIleti)));
        Assert.NotEmpty(Kapi.Sizintilar(typeof(OrnekYapi)));
        Assert.Empty(Kapi.Sizintilar(typeof(OrnekEzilmis)));
    }

    private sealed record OrnekIleti(string Recipient, string Subject, string Body);

    private readonly record struct OrnekYapi(string Address);

    private sealed record OrnekEzilmis(string Recipient)
    {
        public override string ToString() => "OrnekEzilmis [gizli]";
    }
}
