using CarGallery.BuildingBlocks;
using CarGallery.Modules.Notifications.Domain;
using CarGallery.Modules.Notifications.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CarGallery.Modules.Notifications.Application.Newsletter;

/// <summary>`0032` D8 — iki sayı; abone adresi bu yüzeyde hiç yok (X5).</summary>
internal sealed record NewsletterSummaryDto(int ActiveCount, int PendingCount);

/// <summary>
/// `0032` D8 — etkin abone ve teyit bekleyen. TEK komut: koşullu iki sayım.
/// <list type="bullet">
///   <item><c>ActiveCount</c> = <c>Active</c>; bülten yalnız ona gider.</item>
///   <item><c>PendingCount</c> = <c>PendingConfirmation</c> ve bağlantı süresi HÂLÂ geçerli (saat <see cref="IClock"/>).
///   Süresi geçmiş bağlantıyı kimse teyit edemez; o "bekleyen" değildir.</item>
///   <item><c>Unsubscribed</c> hiçbir sayıya girmez: "onaylanmış" ≠ "etkin".</item>
/// </list>
/// </summary>
internal sealed class NewsletterSummaryQueries(NotificationsDbContext context, IClock clock)
{
    internal async Task<NewsletterSummaryDto> GetAsync(CancellationToken cancellationToken)
    {
        DateTimeOffset simdi = clock.UtcNow;

        var sayilar = await context.Subscriptions
            .AsNoTracking()
            .GroupBy(_ => 1)
            .Select(grup => new
            {
                Active = grup.Count(abone => abone.Status == SubscriptionStatus.Active),
                Pending = grup.Count(abone => abone.Status == SubscriptionStatus.PendingConfirmation
                    && abone.ConfirmationExpiresAt > simdi),
            })
            .SingleOrDefaultAsync(cancellationToken);

        return sayilar is null ? new NewsletterSummaryDto(0, 0) : new NewsletterSummaryDto(sayilar.Active, sayilar.Pending);
    }
}
