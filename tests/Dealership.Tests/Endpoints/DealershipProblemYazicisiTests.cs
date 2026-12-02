using CarGallery.Modules.Dealership.Application;
using CarGallery.Modules.Dealership.Domain;
using CarGallery.Modules.Dealership.Endpoints;
using CarGallery.Tests.Shared;

namespace CarGallery.Modules.Dealership.Tests.Endpoints;

/// <summary>`0037` **AC-2** (D6) — <c>DealershipProblems.From</c> ayrılmış üyeleri parametreye ezdirmez.</summary>
public sealed class DealershipProblemYazicisiTests
{
    [Fact(DisplayName = "0037/AC-2: DealershipProblems.From — status/type/errorCode parametreleri düşer, field yazılır (422)")]
    public Task Dogrulama() => ProblemYazicisiDenetimi.DogrulaAsync(DealershipProblems.From, "test.0037_dogrulama", 422);

    [Fact(DisplayName = "0037/AC-2: DealershipProblems.From — eşleme korunur (404, 409)")]
    public async Task Esleme()
    {
        await ProblemYazicisiDenetimi.DogrulaAsync(DealershipProblems.From, BranchCommands.BranchNotFound, 404);
        await ProblemYazicisiDenetimi.DogrulaAsync(DealershipProblems.From, Gallery.NotFound, 404);
        await ProblemYazicisiDenetimi.DogrulaAsync(DealershipProblems.From, Branch.LastActiveBranch, 409);
    }
}
