using CarGallery.BuildingBlocks.Concurrency;
using CarGallery.Modules.VehicleReference.Application;
using CarGallery.Modules.VehicleReference.Endpoints;
using CarGallery.Tests.Shared;

namespace CarGallery.Modules.VehicleReference.Tests;

/// <summary>`0037` **AC-2** (D6) — <c>ReferenceProblems.From</c> ayrılmış üyeleri parametreye ezdirmez.</summary>
public sealed class ReferenceProblemYazicisiTests
{
    [Fact(DisplayName = "0037/AC-2: ReferenceProblems.From — status/type/errorCode parametreleri düşer, field yazılır (422)")]
    public Task Dogrulama() => ProblemYazicisiDenetimi.DogrulaAsync(ReferenceProblems.From, "test.0037_dogrulama", 422);

    [Fact(DisplayName = "0037/AC-2: ReferenceProblems.From — eşleme korunur (404, 409)")]
    public async Task Esleme()
    {
        await ProblemYazicisiDenetimi.DogrulaAsync(ReferenceProblems.From, ReferenceErrors.BrandNotFound, 404);
        await ProblemYazicisiDenetimi.DogrulaAsync(ReferenceProblems.From, ConcurrencyErrors.Lost, 409);
    }
}
