namespace CarGallery.Modules.Leads.Application.Admin;

// `0032` D4, D5, D24 — panelin okuma sözleşmeleri. Her kayıt `ToString`'i ezer (D25): konumsal parametreler
// public özellik olur ve derleyicinin metni onları basardı. Kapı: `Leads.Tests` `KayitMetniKapisiTests`.

/// <summary>`0032` D4 — liste satırı, TAM OLARAK bu alanlar. Telefon, e-posta ve mesaj yok (SS2).</summary>
internal sealed record LeadAdminListItemDto(
    Guid Id,
    string Type,
    string Status,
    DateTimeOffset CapturedAt,
    Guid BranchId,
    string VehicleModelName,
    string? FullName,
    bool IsAnonymized)
{
    public override string ToString() => "LeadAdminListItemDto [gizli]";
}

/// <summary>`0032` D24 — Pano'nun dar satırı: ad, iletişim, şube ve durum YOK.</summary>
internal sealed record LeadAdminRecentItemDto(
    Guid Id,
    string Type,
    DateTimeOffset CapturedAt,
    string VehicleModelName)
{
    public override string ToString() => "LeadAdminRecentItemDto [gizli]";
}

/// <summary>`0032` D5 — iletişim alt kaydı; her alan <c>null</c> olabilir (anonim talep).</summary>
internal sealed record LeadAdminContactDto(string? FullName, string? Phone, string? Email, string? Message)
{
    public override string ToString() => "LeadAdminContactDto [gizli]";
}

/// <summary>`0032` D5 — talep anındaki fiyat görüntüsü.</summary>
internal sealed record LeadAdminPriceDto(bool OnRequest, decimal? Amount, string? CurrencyCode, int? MinorUnitExponent)
{
    public override string ToString() => "LeadAdminPriceDto [gizli]";
}

/// <summary>`0032` D5, D6 — talep anındaki araç; <c>VehicleId</c> ilan bulunamazsa <c>null</c>.</summary>
internal sealed record LeadAdminVehicleDto(Guid ListingId, Guid? VehicleId, string ModelName, LeadAdminPriceDto? Price)
{
    public override string ToString() => "LeadAdminVehicleDto [gizli]";
}

/// <summary>
/// `0033` D6 — aynı e-posta ya da telefonla bırakılmış diğer talep; TAM OLARAK bu dört alan. Ad, iletişim ve
/// <c>isAnonymized</c> yok (şart (a)).
/// </summary>
internal sealed record LeadAdminRelatedLeadDto(Guid Id, string Type, DateTimeOffset CapturedAt, string VehicleModelName)
{
    public override string ToString() => "LeadAdminRelatedLeadDto [gizli]";
}

/// <summary>
/// `0032` D5 — detay. <c>IdempotencyKey</c> ve <c>PrivacyNoticeVersionId</c> dönmez. `0033` D6 — silme anı
/// (<c>AnonymizedAt</c>) ve aynı iletişimle bırakılmış diğer talepler (<c>RelatedLeads</c>).
/// </summary>
internal sealed record LeadAdminDetailDto(
    Guid Id,
    string Type,
    string Status,
    DateTimeOffset CapturedAt,
    string SubmittedLocale,
    Guid BranchId,
    bool ConsentGiven,
    string PrivacyNoticeStatus,
    LeadAdminContactDto Contact,
    bool IsAnonymized,
    LeadAdminVehicleDto Vehicle,
    DateTimeOffset? AnonymizedAt,
    IReadOnlyList<LeadAdminRelatedLeadDto> RelatedLeads)
{
    public override string ToString() => "LeadAdminDetailDto [gizli]";
}

/// <summary>`0032` D4 — Leads'in SABİT sayfa sınırları; <c>AdminPaging</c> yapılandırması bunları değiştirmez (AC-101).</summary>
internal static class LeadAdminPaging
{
    internal const int DefaultPageSize = 25;
    internal const int MaxPageSize = 100;

    /// <summary>Sayı olmayan ya da 1'den küçük değer varsayılana döner; üst sınırı aşan değer kırpılır (C8).</summary>
    internal static (int Page, int PageSize) Normalize(string? page, string? pageSize)
    {
        int sayfa = int.TryParse(page, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int p) && p >= 1 ? p : 1;
        int boyut = int.TryParse(pageSize, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int s) && s >= 1
            ? Math.Min(s, MaxPageSize)
            : DefaultPageSize;
        return (sayfa, boyut);
    }
}

/// <summary>`0032` D4 — durum kodları; çevrilmiş ad dönmez (AC-19).</summary>
internal static class LeadStatusCode
{
    internal static string ToCode(Domain.LeadStatus status) => status switch
    {
        Domain.LeadStatus.New => "new",
        Domain.LeadStatus.Assigned => "assigned",
        Domain.LeadStatus.InContact => "in_contact",
        Domain.LeadStatus.Concluded => "concluded",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
    };
}
