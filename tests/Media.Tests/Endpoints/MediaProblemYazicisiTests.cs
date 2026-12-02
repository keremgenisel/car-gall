using CarGallery.Modules.Media.Domain;
using CarGallery.Modules.Media.Endpoints;
using CarGallery.Tests.Shared;

namespace CarGallery.Media.Tests.Endpoints;

/// <summary>`0037` **AC-2** (D6) — <c>MediaProblems.From</c> ayrılmış üyeleri parametreye ezdirmez.</summary>
public sealed class MediaProblemYazicisiTests
{
    [Fact(DisplayName = "0037/AC-2: MediaProblems.From — status/type/errorCode parametreleri düşer, field yazılır (409)")]
    public Task Dogrulama() => ProblemYazicisiDenetimi.DogrulaAsync(MediaProblems.From, MediaErrors.NotRetryable, 409);

    [Fact(DisplayName = "0037/AC-2: MediaProblems.From — eşleme korunur (404, 413, 415, 422)")]
    public async Task Esleme()
    {
        await ProblemYazicisiDenetimi.DogrulaAsync(MediaProblems.From, MediaErrors.NotFound, 404);
        await ProblemYazicisiDenetimi.DogrulaAsync(MediaProblems.From, MediaErrors.TooLarge, 413);
        await ProblemYazicisiDenetimi.DogrulaAsync(MediaProblems.From, MediaErrors.UnsupportedType, 415);
        await ProblemYazicisiDenetimi.DogrulaAsync(MediaProblems.From, MediaErrors.Undecodable, 422);
    }
}
