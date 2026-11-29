using CarGallery.BuildingBlocks.Text;
using CarGallery.BuildingBlocks;

namespace CarGallery.Modules.Leads.Domain;

/// <summary>
/// Talebin KİŞİSEL alanları (R5, R13). Ayrı bir tip olmalarının tek nedeni budur: kayıt,
/// kişisel alanlarını istatistiksel alanlarından ayırt edecek biçimde durmak zorundadır
/// (docs/domain.md **L6**, AC-29). Dört alan da boşaltılabilir; boşaltma kaydı silmez.
///
/// Dördü de null olabilir. Bu, doğrulamanın gevşek olmasından değil, anonimleştirmenin
/// bir SONRAKİ hâl olmasından kaynaklanır: <see cref="Create"/> R4'ü dayatır,
/// <see cref="Erase"/> onu geri alır.
/// </summary>
internal readonly record struct ContactDetails
{
    internal const int MaximumNameLength = 120;
    internal const int MaximumMessageLength = 2000;

    private ContactDetails(string? fullName, string? phone, string? email, string? message)
    {
        FullName = fullName;
        Phone = phone;
        Email = email;
        Message = message;
    }

    internal string? FullName { get; init; }

    /// <summary>E.164 biçiminde (C8); doğrulaması <see cref="PhoneNumber"/>'dadır.</summary>
    internal string? Phone { get; init; }

    internal string? Email { get; init; }

    /// <summary>R5 — opsiyonel serbest metin; mesajsız talep kaydedilir (AC-7).</summary>
    internal string? Message { get; init; }

    /// <summary>
    /// R4 — ad zorunlu, telefon VEYA e-postadan en az biri zorunlu. Doğrulama sırası
    /// ziyaretçinin formu doldurma sırasını izler: önce ad, sonra kanallar, sonra mesaj.
    /// </summary>
    internal static Result<ContactDetails> Create(
        string? fullName,
        string? phone,
        string? email,
        string? message)
    {
        // `0029` D1 · D5 — talep formu da ortak metin kuralından geçer: ad tek satırlı, mesaj çok satırlı;
        // yasak karakter `text.invalid_characters` ve alanın tek hatası (AC-26). Telefon ve e-posta biçimli
        // alandır: önce kendi ayrıştırıcıları, kabul ettikleri değeri kural reddeder (P3).
        if (TextRule.Check(fullName, TextKind.SingleLine).Error is string nameInvalid)
        {
            return Result.Failure<ContactDetails>(LeadErrors.ForField(nameInvalid, "fullName"));
        }

        string? name = Normalize(fullName, TextKind.SingleLine);

        if (name is null)
        {
            return Result.Failure<ContactDetails>(LeadErrors.ForField(LeadErrors.MissingName, "fullName"));
        }

        if (name.Length > MaximumNameLength)
        {
            return Result.Failure<ContactDetails>(LeadErrors.ForField(LeadErrors.NameTooLong, "fullName"));
        }

        string? phoneInput = Normalize(phone, TextKind.SingleLine) ?? NonEmptyInvalid(phone);
        string? emailInput = Normalize(email, TextKind.SingleLine) ?? NonEmptyInvalid(email);

        if (phoneInput is null && emailInput is null)
        {
            return Result.Failure<ContactDetails>(
                LeadErrors.ForField(LeadErrors.MissingContactChannel, "phone"));
        }

        string? storedPhone = null;

        if (phoneInput is not null)
        {
            Result<PhoneNumber> parsed = PhoneNumber.Create(phoneInput);

            if (parsed.IsFailure)
            {
                return Result.Failure<ContactDetails>(LeadErrors.ForField(LeadErrors.InvalidPhone, "phone"));
            }

            if (TextRule.Check(phoneInput, TextKind.SingleLine).Error is string phoneInvalid)
            {
                return Result.Failure<ContactDetails>(LeadErrors.ForField(phoneInvalid, "phone"));
            }

            storedPhone = parsed.Value.Value;
        }

        string? storedEmail = null;

        if (emailInput is not null)
        {
            if (emailInput.Length > EmailAddress.MaximumLength)
            {
                return Result.Failure<ContactDetails>(LeadErrors.ForField(LeadErrors.EmailTooLong, "email"));
            }

            Result<EmailAddress> parsed = EmailAddress.Create(emailInput);

            if (parsed.IsFailure)
            {
                return Result.Failure<ContactDetails>(LeadErrors.ForField(LeadErrors.InvalidEmail, "email"));
            }

            if (TextRule.Check(emailInput, TextKind.SingleLine).Error is string emailInvalid)
            {
                return Result.Failure<ContactDetails>(LeadErrors.ForField(emailInvalid, "email"));
            }

            storedEmail = parsed.Value.Value;
        }

        if (TextRule.Check(message, TextKind.MultiLine).Error is string messageInvalid)
        {
            return Result.Failure<ContactDetails>(LeadErrors.ForField(messageInvalid, "message"));
        }

        string? storedMessage = Normalize(message, TextKind.MultiLine);

        if (storedMessage is { Length: > MaximumMessageLength })
        {
            return Result.Failure<ContactDetails>(LeadErrors.ForField(LeadErrors.MessageTooLong, "message"));
        }

        return Result.Success(new ContactDetails(name, storedPhone, storedEmail, storedMessage));
    }

    /// <summary>
    /// KVKK anonimleştirmesinin kişisel yarısı (**L6**, R13, AC-29). Yalnız bu dört alanı
    /// boşaltır; kaydın kendisi ve istatistiksel alanları ona hiç dokunmadan kalır.
    /// Eylemi çalıştıracak yönetim yüzeyi bu spec'te YOKTUR (X4) — burada duran yetenektir,
    /// çünkü AC-29 "boşaltıldığında" diyor ve bunu kanıtlayacak bir yol gerekir.
    /// </summary>
    internal ContactDetails Erase() => new(null, null, null, null);

    internal bool IsErased() =>
        FullName is null && Phone is null && Email is null && Message is null;

    /// <summary>`0029` D3 · D4 — kırpılmış ve normalleştirilmiş değer; görünmez değer boştur (<c>null</c>).</summary>
    private static string? Normalize(string? value, TextKind kind)
    {
        TextCheck check = TextRule.Check(value, kind);
        return !check.IsValid || check.IsEmpty ? null : check.Trimmed;
    }

    /// <summary>
    /// Yasak karakterli biçimli değer "boş" sayılmaz: ayrıştırıcıya kırpılmış ham hâliyle gider ve onun
    /// kodunu alır (P3); kanal zorunluluğu hatası yanlış alanı gösterirdi.
    /// </summary>
    private static string? NonEmptyInvalid(string? value) =>
        TextRule.Check(value, TextKind.SingleLine).IsValid ? null : value!.Trim();
}
