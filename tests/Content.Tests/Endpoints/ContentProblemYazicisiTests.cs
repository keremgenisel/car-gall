using CarGallery.BuildingBlocks.Concurrency;
using CarGallery.Modules.Content.Domain;
using CarGallery.Modules.Content.Endpoints;
using CarGallery.Tests.Shared;

namespace CarGallery.Modules.Content.Tests.Endpoints;

/// <summary>`0037` **AC-2** (D6) — <c>ContentProblems.From</c> ayrılmış üyeleri parametreye ezdirmez.</summary>
public sealed class ContentProblemYazicisiTests
{
    [Fact(DisplayName = "0037/AC-2: ContentProblems.From — status/type/errorCode parametreleri düşer, field yazılır (422)")]
    public Task Dogrulama() => ProblemYazicisiDenetimi.DogrulaAsync(ContentProblems.From, ContentErrors.ValidationFailed, 422);

    [Fact(DisplayName = "0037/AC-2: ContentProblems.From — eşleme korunur (404, 409)")]
    public async Task Esleme()
    {
        await ProblemYazicisiDenetimi.DogrulaAsync(ContentProblems.From, ContentErrors.PageNotFound, 404);
        await ProblemYazicisiDenetimi.DogrulaAsync(ContentProblems.From, ConcurrencyErrors.Lost, 409);
    }
}
