using CarGallery.Modules.VehicleCatalog.Application.Vehicles;
using CarGallery.Modules.VehicleCatalog.Endpoints;
using CarGallery.Tests.Shared;

namespace CarGallery.Modules.VehicleCatalog.Tests.Endpoints;

/// <summary>`0037` **AC-2** (D6) — <c>CatalogProblems.From</c> ayrılmış üyeleri parametreye ezdirmez.</summary>
public sealed class CatalogProblemYazicisiTests
{
    [Fact(DisplayName = "0037/AC-2: CatalogProblems.From — status/type/errorCode parametreleri düşer, field yazılır (422)")]
    public Task Dogrulama() => ProblemYazicisiDenetimi.DogrulaAsync(CatalogProblems.From, "test.0037_dogrulama", 422);

    [Fact(DisplayName = "0037/AC-2: CatalogProblems.From — eşleme korunur (404, 409, 422)")]
    public async Task Esleme()
    {
        await ProblemYazicisiDenetimi.DogrulaAsync(CatalogProblems.From, VehicleErrors.NotFound, 404);
        await ProblemYazicisiDenetimi.DogrulaAsync(CatalogProblems.From, VehicleErrors.DuplicateVin, 409);
        await ProblemYazicisiDenetimi.DogrulaAsync(CatalogProblems.From, VehicleErrors.BranchClosed, 422);
    }
}
