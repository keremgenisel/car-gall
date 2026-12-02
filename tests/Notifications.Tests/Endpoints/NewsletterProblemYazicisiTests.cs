using CarGallery.Modules.Notifications.Domain;
using CarGallery.Modules.Notifications.Endpoints;
using CarGallery.Tests.Shared;

namespace CarGallery.Modules.Notifications.Tests.Endpoints;

/// <summary>`0037` **AC-2** (D6) — <c>NewsletterProblems.From</c> ayrılmış üyeleri parametreye ezdirmez.</summary>
public sealed class NewsletterProblemYazicisiTests
{
    [Fact(DisplayName = "0037/AC-2: NewsletterProblems.From — status/type/errorCode parametreleri düşer, field yazılır (422)")]
    public Task Dogrulama() => ProblemYazicisiDenetimi.DogrulaAsync(NewsletterProblems.From, "test.0037_dogrulama", 422);

    [Fact(DisplayName = "0037/AC-2: NewsletterProblems.From — eşleme korunur (404, 429)")]
    public async Task Esleme()
    {
        await ProblemYazicisiDenetimi.DogrulaAsync(NewsletterProblems.From, NotificationErrors.SubscriptionLinkInvalid, 404);
        await ProblemYazicisiDenetimi.DogrulaAsync(NewsletterProblems.From, NotificationErrors.SubscriptionRateLimited, 429);
    }
}
