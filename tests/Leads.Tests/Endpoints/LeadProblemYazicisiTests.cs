using CarGallery.Modules.Leads.Domain;
using CarGallery.Modules.Leads.Endpoints;
using CarGallery.Tests.Shared;

namespace CarGallery.Modules.Leads.Tests.Endpoints;

/// <summary>`0037` **AC-2** (D6) — <c>LeadProblems.From</c> ayrılmış üyeleri parametreye ezdirmez.</summary>
public sealed class LeadProblemYazicisiTests
{
    [Fact(DisplayName = "0037/AC-2: LeadProblems.From — status/type/errorCode parametreleri düşer, field yazılır (422)")]
    public Task Dogrulama() => ProblemYazicisiDenetimi.DogrulaAsync(LeadProblems.From, "test.0037_dogrulama", 422);

    [Fact(DisplayName = "0037/AC-2: LeadProblems.From — eşleme korunur (404, 409, 429)")]
    public async Task Esleme()
    {
        await ProblemYazicisiDenetimi.DogrulaAsync(LeadProblems.From, LeadErrors.NotFound, 404);
        await ProblemYazicisiDenetimi.DogrulaAsync(LeadProblems.From, LeadErrors.AlreadyAnonymized, 409);
        await ProblemYazicisiDenetimi.DogrulaAsync(LeadProblems.From, LeadErrors.RateLimited, 429);
    }
}
