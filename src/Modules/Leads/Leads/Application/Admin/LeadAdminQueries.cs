using CarGallery.BuildingBlocks;
using CarGallery.Modules.Leads.Domain;
using CarGallery.Modules.Leads.Infrastructure;
using CarGallery.Modules.VehicleCatalog.Contracts.Listings;
using Microsoft.EntityFrameworkCore;

namespace CarGallery.Modules.Leads.Application.Admin;

/// <summary>
/// `0032` D4, D5, D24 — panelin talep okumaları. Projeksiyon SORGUYA yazılır (`0009` D1, C5): bütün agrega
/// belleğe inmez. Liste ve Pano okuması telefon, e-posta ve mesajın DEĞERLERİNİ seçmez; liste anonimliği
/// yalnız <c>IS NULL</c> sınamasıyla bilir.
/// </summary>
internal sealed class LeadAdminQueries(LeadsDbContext context, IListingVehicleQueries vehicles)
{
    /// <summary>D24 — Pano'nun dar okuması: sabit 5 satır.</summary>
    internal const int RecentCount = 5;

    /// <summary>D4 — en yeni üstte, eşitlikte kimlik azalan. İki komut: sayım + sayfa.</summary>
    internal async Task<PagedResult<LeadAdminListItemDto>> ListAsync(int page, int pageSize, CancellationToken cancellationToken)
    {
        int totalCount = await context.Leads.AsNoTracking().CountAsync(cancellationToken);

        // QA 2 BULGU-3 — `page=2147483647` ile `int` çarpımı taşıyordu (`500`). Ofset `long`; sonun ötesi sorgusuz
        // boş liste (AC-14).
        long offset = (page - 1L) * pageSize;
        if (offset >= totalCount)
        {
            return new PagedResult<LeadAdminListItemDto>([], page, pageSize, totalCount);
        }

        var rows = await Sirali()
            .Skip((int)offset)
            .Take(pageSize)
            .Select(lead => new
            {
                lead.Id,
                lead.Type,
                lead.Status,
                lead.CapturedAt,
                lead.BranchId,
                ModelName = lead.Vehicle.CanonicalModelName,
                lead.Contact.FullName,
                // `Contact.IsErased()` ile aynı tanım; değerler seçilmez, yalnız `IS NULL` sınanır.
                IsAnonymized = lead.Contact.FullName == null
                    && lead.Contact.Phone == null
                    && lead.Contact.Email == null
                    && lead.Contact.Message == null,
            })
            .ToListAsync(cancellationToken);

        LeadAdminListItemDto[] items =
        [
            .. rows.Select(row => new LeadAdminListItemDto(
                row.Id.Value,
                LeadTypeCode.ToCode(row.Type),
                LeadStatusCode.ToCode(row.Status),
                row.CapturedAt,
                row.BranchId,
                row.ModelName,
                row.IsAnonymized ? null : row.FullName,
                row.IsAnonymized)),
        ];

        return new PagedResult<LeadAdminListItemDto>(items, page, pageSize, totalCount);
    }

    /// <summary>D24 — tek komut; ad, iletişim, şube ve durum seçilmez.</summary>
    internal async Task<IReadOnlyList<LeadAdminRecentItemDto>> RecentAsync(CancellationToken cancellationToken)
    {
        var rows = await Sirali()
            .Take(RecentCount)
            .Select(lead => new { lead.Id, lead.Type, lead.CapturedAt, ModelName = lead.Vehicle.CanonicalModelName })
            .ToListAsync(cancellationToken);

        return [.. rows.Select(row => new LeadAdminRecentItemDto(row.Id.Value, LeadTypeCode.ToCode(row.Type), row.CapturedAt, row.ModelName))];
    }

    /// <summary>D5, D6 — <c>leads</c>'te 1, <c>vehicle_catalog</c>'ta en çok 1 komut.</summary>
    internal async Task<LeadAdminDetailDto?> FindAsync(Guid leadId, CancellationToken cancellationToken)
    {
        LeadId id = new(leadId);
        var row = await context.Leads
            .AsNoTracking()
            .Where(lead => lead.Id == id)
            .Select(lead => new
            {
                lead.Type,
                lead.Status,
                lead.CapturedAt,
                lead.SubmittedLocale,
                lead.BranchId,
                lead.ConsentGiven,
                lead.PrivacyNoticeStatus,
                lead.Contact.FullName,
                lead.Contact.Phone,
                lead.Contact.Email,
                lead.Contact.Message,
                lead.Vehicle.ListingId,
                ModelName = lead.Vehicle.CanonicalModelName,
                lead.Vehicle.PriceOnRequest,
                lead.Vehicle.PriceAmount,
                lead.Vehicle.PriceCurrencyCode,
                lead.Vehicle.PriceMinorUnitExponent,
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return null;
        }

        Guid? vehicleId = await vehicles.FindVehicleIdAsync(row.ListingId, cancellationToken);
        bool anonim = row.FullName is null && row.Phone is null && row.Email is null && row.Message is null;
        LeadAdminPriceDto? fiyat = row.PriceOnRequest || row.PriceAmount is not null
            ? new LeadAdminPriceDto(
                row.PriceOnRequest,
                // AC-27 — kolon `decimal(19,4)`; tutar para biriminin üssüyle döner (KWD `1250.500`).
                row.PriceAmount is { } tutar && row.PriceMinorUnitExponent is { } us ? decimal.Round(tutar, us) : row.PriceAmount,
                row.PriceCurrencyCode,
                row.PriceMinorUnitExponent)
            : null;

        return new LeadAdminDetailDto(
            leadId,
            LeadTypeCode.ToCode(row.Type),
            LeadStatusCode.ToCode(row.Status),
            row.CapturedAt,
            row.SubmittedLocale.Code,
            row.BranchId,
            row.ConsentGiven,
            PrivacyNoticeStatusCodes.ToCode(row.PrivacyNoticeStatus),
            new LeadAdminContactDto(row.FullName, row.Phone, row.Email, row.Message),
            anonim,
            new LeadAdminVehicleDto(row.ListingId, vehicleId, row.ModelName, fiyat));
    }

    private IQueryable<Lead> Sirali() =>
        context.Leads.AsNoTracking().OrderByDescending(lead => lead.CapturedAt).ThenByDescending(lead => lead.Id);
}
