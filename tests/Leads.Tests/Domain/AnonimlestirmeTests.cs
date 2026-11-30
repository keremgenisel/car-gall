using CarGallery.BuildingBlocks;
using CarGallery.Modules.Leads.Domain;

namespace CarGallery.Modules.Leads.Tests.Domain;

/// <summary>`0033` D2 — <c>Lead.Anonymize(staffId, now)</c>: kişisel alanlar silinir, kim/ne zaman yazılır.</summary>
public sealed class AnonimlestirmeTests
{
    private static readonly Guid Silen = Guid.Parse("0192c000-0000-7000-8000-0000000000aa");
    private static readonly DateTimeOffset An = new(2026, 11, 30, 10, 15, 0, TimeSpan.Zero);

    [Fact(DisplayName = "0033/AC-1: Anonymize(staffId, now) dört iletişim alanını null yapar, AnonymizedAt = now ve AnonymizedByStaffId = staffId yazar ve başarılı döner")]
    public void Siler_VeKimNeZamanYazar()
    {
        Lead talep = Dolu();

        Result sonuc = talep.Anonymize(Silen, An);

        Assert.True(sonuc.IsSuccess);
        Assert.Null(talep.Contact.FullName);
        Assert.Null(talep.Contact.Phone);
        Assert.Null(talep.Contact.Email);
        Assert.Null(talep.Contact.Message);
        Assert.Equal(An, talep.AnonymizedAt);
        Assert.Equal(Silen, talep.AnonymizedByStaffId);
        Assert.True(talep.IsAnonymized());
    }

    [Fact(DisplayName = "0033/AC-2: silinmiş talepte ikinci Anonymize lead.already_anonymized döner; AnonymizedAt ve AnonymizedByStaffId değişmez")]
    public void IkinciSilme_Reddedilir()
    {
        Lead talep = Dolu();
        Assert.True(talep.Anonymize(Silen, An).IsSuccess);

        Result ikinci = talep.Anonymize(Guid.NewGuid(), An.AddHours(1));

        Assert.True(ikinci.IsFailure);
        Assert.Equal("lead.already_anonymized", ikinci.Error.Code);
        Assert.Equal(An, talep.AnonymizedAt);
        Assert.Equal(Silen, talep.AnonymizedByStaffId);
    }

    [Fact(DisplayName = "0033/AC-3: silmeden sonra tip, durum, şube, dil, tarih, araç anlık görüntüsü, izin, aydınlatma metni durumu ve sürüm kimliği, idempotency anahtarı aynı")]
    public void IstatistikselAlanlar_Korunur()
    {
        Guid surum = Guid.NewGuid();
        Lead talep = Dolu(PrivacyNoticeLink.Published(surum));
        var once = (talep.Type, talep.Status, talep.BranchId, talep.SubmittedLocale.Code, talep.CapturedAt, talep.Vehicle,
            talep.ConsentGiven, talep.PrivacyNoticeStatus, talep.PrivacyNoticeVersionId, talep.IdempotencyKey);

        Assert.True(talep.Anonymize(Silen, An).IsSuccess);

        Assert.Equal(
            once,
            (talep.Type, talep.Status, talep.BranchId, talep.SubmittedLocale.Code, talep.CapturedAt, talep.Vehicle,
                talep.ConsentGiven, talep.PrivacyNoticeStatus, talep.PrivacyNoticeVersionId, talep.IdempotencyKey));
        Assert.Equal(surum, talep.PrivacyNoticeVersionId);
    }

    [Fact(DisplayName = "0033/AC-4: staffId Guid.Empty ise ArgumentException; hiçbir alan değişmez")]
    public void BosPersonel_Reddedilir()
    {
        Lead talep = Dolu();

        Assert.Throws<ArgumentException>(() => talep.Anonymize(Guid.Empty, An));

        Assert.Equal("Ayşe Yılmaz", talep.Contact.FullName);
        Assert.Equal("+905321112233", talep.Contact.Phone);
        Assert.Equal("ayse@ornek.com", talep.Contact.Email);
        Assert.Equal("Hafta sonu görebilir miyim?", talep.Contact.Message);
        Assert.Null(talep.AnonymizedAt);
        Assert.Null(talep.AnonymizedByStaffId);
    }

    private static Lead Dolu(PrivacyNoticeLink? aydinlatma = null)
    {
        LeadBuilder kurucu = new LeadBuilder()
            .Ad("Ayşe Yılmaz")
            .Telefon("+905321112233")
            .Eposta("ayse@ornek.com")
            .Mesaj("Hafta sonu görebilir miyim?")
            .IdempotentlikAnahtari("ac3-anahtar");
        if (aydinlatma is not null)
        {
            kurucu = kurucu.AydinlatmaMetni(aydinlatma.Value);
        }

        return kurucu.Olustur().Value;
    }
}
