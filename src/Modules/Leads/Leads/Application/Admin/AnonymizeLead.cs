using CarGallery.BuildingBlocks;
using CarGallery.Modules.Leads.Domain;
using CarGallery.Modules.Leads.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CarGallery.Modules.Leads.Application.Admin;

/// <summary>
/// `0033` D1, D2, D4 — talebin kişisel bilgilerini siler. Agregatın kendi yönteminden geçer; agregatı atlayan
/// <c>ExecuteUpdate</c> yok (C1).
///
/// <para><b>Eşzamanlılık</b> (D4): <c>anonymized_at</c> eşzamanlılık belirteci. Aynı talebi aynı anda okuyan iki
/// istekten ikincisinin <c>SaveChanges</c>'ı <see cref="DbUpdateConcurrencyException"/> alır ve
/// <c>lead.already_anonymized</c> döner. <c>FOR UPDATE</c> yok (`0007` AC-9).</para>
/// </summary>
internal sealed class AnonymizeLead(LeadsDbContext context, IClock clock)
{
    internal async Task<Result> HandleAsync(Guid leadId, Guid staffId, CancellationToken cancellationToken)
    {
        LeadId id = new(leadId);
        Lead? lead = await context.Leads.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (lead is null)
        {
            return Result.Failure(new Error(LeadErrors.NotFound));
        }

        Result result = lead.Anonymize(staffId, clock.UtcNow);
        if (result.IsFailure)
        {
            return result;
        }

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // D4 — öbür istek önce yazdı; bu istek silmiş sayılmaz ve günlük satırı yazmaz (D5).
            return Result.Failure(new Error(LeadErrors.AlreadyAnonymized));
        }

        return Result.Success();
    }
}
