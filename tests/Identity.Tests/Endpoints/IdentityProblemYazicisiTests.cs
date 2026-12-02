using CarGallery.Modules.Identity.Domain;
using CarGallery.Modules.Identity.Endpoints;
using CarGallery.Tests.Shared;

namespace CarGallery.Modules.Identity.Tests.Endpoints;

/// <summary>`0037` **AC-2** (D6) — <c>IdentityProblems.From</c> ayrılmış üyeleri parametreye ezdirmez.</summary>
public sealed class IdentityProblemYazicisiTests
{
    [Fact(DisplayName = "0037/AC-2: IdentityProblems.From — status/type/errorCode parametreleri düşer, field yazılır (422)")]
    public Task Dogrulama() => ProblemYazicisiDenetimi.DogrulaAsync(IdentityProblems.From, "test.0037_dogrulama", 422);

    [Fact(DisplayName = "0037/AC-2: IdentityProblems.From — eşleme korunur (401, 403, 404, 409, 429)")]
    public async Task Esleme()
    {
        await ProblemYazicisiDenetimi.DogrulaAsync(IdentityProblems.From, IdentityErrors.StaffNotFound, 404);
        await ProblemYazicisiDenetimi.DogrulaAsync(IdentityProblems.From, IdentityErrors.InvalidCredentials, 401);
        await ProblemYazicisiDenetimi.DogrulaAsync(IdentityProblems.From, IdentityErrors.PasswordChangeRequired, 403);
        await ProblemYazicisiDenetimi.DogrulaAsync(IdentityProblems.From, IdentityErrors.LastActiveManager, 409);
        await ProblemYazicisiDenetimi.DogrulaAsync(IdentityProblems.From, IdentityErrors.RateLimited, 429);
    }
}
