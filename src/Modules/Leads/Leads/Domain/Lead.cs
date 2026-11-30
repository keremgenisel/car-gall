using CarGallery.BuildingBlocks;
using CarGallery.Modules.Leads.Domain.Events;

namespace CarGallery.Modules.Leads.Domain;

/// <summary>
/// Ziyaretçinin bıraktığı ilgi kaydı — sistemin ikinci çekirdek kavramı (docs/domain.md).
/// `Leads` bu verinin TEK yazma sahibidir (C1); aracın güncel fiyatına sahip değildir,
/// yalnız kendi kopyasına sahiptir.
///
/// Talep düştüğü anda üç şeyi KENDİ İÇİNDE taşır ve bunlar sonradan değişmez: hangi dilde
/// bırakıldığı (**L1**), o andaki araç bilgisi (**L2**) ve iletişim izni (**L7**).
/// Bu üçünün ortak özelliği sonradan telafi edilememeleridir — bu yüzden hiçbiri
/// opsiyonel, hiçbiri sonradan doldurulabilir değildir.
/// </summary>
internal sealed class Lead : AggregateRoot<LeadId>
{
    /// <summary>
    /// `leads.idempotency_key` kolonunun genişliği. Doğrulama bu sınırın ÖNÜNDE durur:
    /// aşan bir anahtar doğrudan veritabanına giderse PostgreSQL patlar, istisna tekil
    /// indeks çakışmasına benzemediği için yakalanmaz ve ziyaretçi sebebini öğrenemeden
    /// talebini kaybeder. Ad, e-posta ve mesaj sınırları zaten burada sayılıyordu;
    /// anahtar tek doğrulanmayan alandı.
    /// </summary>
    internal const int MaximumIdempotencyKeyLength = 100;

    private Lead(
        LeadId id,
        LeadType type,
        ContactDetails contact,
        VehicleSnapshot vehicle,
        Guid branchId,
        Locale submittedLocale,
        bool consentGiven,
        PrivacyNoticeLink privacyNotice,
        string idempotencyKey,
        DateTimeOffset capturedAt)
        : base(id)
    {
        Type = type;
        Contact = contact;
        Vehicle = vehicle;
        BranchId = branchId;
        SubmittedLocale = submittedLocale;
        ConsentGiven = consentGiven;
        PrivacyNoticeStatus = privacyNotice.Status;
        PrivacyNoticeVersionId = privacyNotice.VersionId;
        IdempotencyKey = idempotencyKey;
        CapturedAt = capturedAt;
        Status = LeadStatus.New;
    }

    /// <summary>
    /// EF Core'un okuma yolu. Karmaşık tipler (`Contact`, `Vehicle`) kurucuya BAĞLANAMAZ;
    /// EF onları özellik üzerinden yazar. İş kodu bu kurucuyu çağırmaz — talep yalnız
    /// <see cref="Capture"/> ile doğar ve doğrulamayı atlayan bir yol yoktur.
    /// </summary>
    private Lead()
        : base(default) => IdempotencyKey = string.Empty;

    internal LeadType Type { get; private set; }

    /// <summary>**L4** — her talep `Yeni` başlar; geçişler atama akışıyla gelir (X2).</summary>
    internal LeadStatus Status { get; private set; }

    /// <summary>KİŞİSEL alanlar (R13, **L6**). Boşaltılabilir; kayıt boşaltılamaz.</summary>
    internal ContactDetails Contact { get; private set; }

    /// <summary>İSTATİSTİKSEL alan: talep anındaki araç gerçeği (**L2**).</summary>
    internal VehicleSnapshot Vehicle { get; private set; }

    /// <summary>
    /// **L3** — talep, ilgilenilen aracın şubesine bağlanır. Modüller arası referans
    /// SOFT'tur: foreign key kısıtı yoktur (Yasak Listesi 2, docs/conventions.md § 9).
    /// </summary>
    internal Guid BranchId { get; private set; }

    /// <summary>**L1** — bırakıldığı dil. Bugün kaydedilmezse yarın geriye dönük üretilemez.</summary>
    internal Locale SubmittedLocale { get; private set; }

    /// <summary>**L7** — izin bir KAYITTIR; verilmemiş olması da kaydedilir (AC-25).</summary>
    internal bool ConsentGiven { get; private set; }

    /// <summary>
    /// `0019` **L8** — talep anında, bırakıldığı dilde KVKK aydınlatma metni yayında mıydı.
    /// İzinden bağımsızdır (D4), sonradan değişmez ve anonimleştirmede korunur (R11).
    /// </summary>
    internal PrivacyNoticeStatus PrivacyNoticeStatus { get; private set; }

    /// <summary>
    /// `0019` — talep anında yayındaki sürümün kimliği (`Content`'te). Modüller arası SOFT
    /// referans: foreign key yoktur (C2, Yasak Listesi 2).
    /// </summary>
    internal Guid? PrivacyNoticeVersionId { get; private set; }

    /// <summary>
    /// R17 — aynı anahtarla gelen ikinci istek yeni kayıt üretmez. Ağ hatası isteğin
    /// sunucuya ulaşmasından SONRA olduysa hız sınırı bunu yakalamaz: iki istek eşiğin
    /// çok altındadır (Bilinen tuzak 8).
    /// </summary>
    internal string IdempotencyKey { get; private set; }

    internal DateTimeOffset CapturedAt { get; private set; }

    /// <summary>`0033` D2, D3 — kişisel bilgilerin silindiği an; silinmemiş talepte <c>null</c>. Eşzamanlılık belirteci (D4).</summary>
    internal DateTimeOffset? AnonymizedAt { get; private set; }

    /// <summary>`0033` D2, D3 — silen personelin kimliği (Identity'ye SOFT referans; foreign key yok).</summary>
    internal Guid? AnonymizedByStaffId { get; private set; }

    /// <summary>
    /// R12/AC-8 — oluşan talep `Yeni` durumundadır. Takas TANINIR ama bu spec'te KABUL
    /// EDİLMEZ (R3, AC-10, Karar D3): ayrımı burada yapmak, tanınmayan bir tiple tanınan
    /// ama kabul edilmeyen bir tipin ziyaretçiye farklı karşılık vermesini mümkün kılar.
    /// </summary>
    internal static Result<Lead> Capture(
        LeadType type,
        ContactDetails contact,
        VehicleSnapshot vehicle,
        Guid branchId,
        Locale submittedLocale,
        bool consentGiven,
        PrivacyNoticeLink privacyNotice,
        string idempotencyKey,
        DateTimeOffset capturedAt)
    {
        if (!LeadTypePolicy.IsAccepted(type))
        {
            return Result.Failure<Lead>(LeadErrors.ForField(LeadErrors.TypeNotAccepted, "leadType"));
        }

        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return Result.Failure<Lead>(new Error(LeadErrors.MissingIdempotencyKey));
        }

        if (idempotencyKey.Trim().Length > MaximumIdempotencyKeyLength)
        {
            return Result.Failure<Lead>(new Error(LeadErrors.IdempotencyKeyTooLong));
        }

        Lead lead = new(
            LeadId.New(),
            type,
            contact,
            vehicle,
            branchId,
            submittedLocale,
            consentGiven,
            privacyNotice,
            idempotencyKey.Trim(),
            capturedAt);

        lead.Raise(new LeadWasCaptured(lead.Id));

        return Result.Success(lead);
    }

    /// <summary>
    /// R13/AC-29, docs/domain.md **L6**, `0033` D2 — kişisel alanlar boşaltılır; KAYIT SİLİNMEZ ve istatistiksel
    /// alanları (tip, durum, şube, locale, tarih, anlık görüntü, izin, aydınlatma metni) bozulmadan kalır. Kimin ve
    /// ne zaman sildiği agregatın içinde yazılır: kayıt silmeden ayrı düşemez.
    ///
    /// <para>Zaten silinmişse (<see cref="AnonymizedAt"/> dolu ya da iletişim zaten boş: D3'ten önce elle
    /// boşaltılmış satır) <c>lead.already_anonymized</c> döner ve hiçbir alan değişmez (AC-2, AC-5). Alan olayı ve
    /// entegrasyon olayı YOK (C2, D7): Notifications alıcıyı kaynaktan okur, kaynak boşalınca ileti kendiliğinden
    /// düşer.</para>
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="staffId"/> boş kılavuz (AC-4).</exception>
    internal Result Anonymize(Guid staffId, DateTimeOffset now)
    {
        if (staffId == Guid.Empty)
        {
            throw new ArgumentException("Silen personelin kimliği boş olamaz.", nameof(staffId));
        }

        if (AnonymizedAt is not null || Contact.IsErased())
        {
            return Result.Failure(new Error(LeadErrors.AlreadyAnonymized));
        }

        Contact = Contact.Erase();
        AnonymizedAt = now;
        AnonymizedByStaffId = staffId;
        return Result.Success();
    }

    internal bool IsAnonymized() => Contact.IsErased();
}
