using System.Diagnostics;
using CarGallery.BuildingBlocks.Errors;
using Microsoft.AspNetCore.Http.Features;

namespace CarGallery.Host.Errors;

/// <summary>
/// `0037` **D1a** (PM şartı (a)) — <see cref="ProblemBody"/>'nin düşürdüğü ayrılmış adlı parametre sessiz kalmaz.
/// Gövde kurucusu <c>BuildingBlocks</c>'ta ve günlükçüsü yok; düşmeyi isteğin <see cref="Activity"/>'sine
/// <see cref="ProblemBody.DroppedEvent"/> olayı olarak ekler. Bu ara katman <c>next()</c>'ten SONRA, <c>finally</c>
/// içinde o olayları okur ve her biri için bir <c>Warning</c> yazar: hata kodu ve parametrenin yalnız ADI. Değer
/// olayda da günlükte de yoktur.
///
/// <para><b>Yer:</b> <c>Program.cs</c>'te <c>UseExceptionHandler()</c>'ın hemen arkası (CLARIFY B5): aşağıda istisna
/// fırlarsa da okuma <c>finally</c>'de olur.</para>
///
/// <para><b>Bedel (B5 iii):</b> isteğin kök etkinliği (<see cref="IHttpActivityFeature"/>) okunur. Yazıcı bir ALT
/// etkinlik içindeyse olay orada kalır ve satır yazılmaz; bugün uç kodunda alt etkinlik yok. Kök etkinlik yoksa
/// (çerçeve oluşturmadıysa) satır da yoktur; düşme yine olur.</para>
/// </summary>
internal sealed partial class ProblemParameterDropLogging(RequestDelegate next, ILoggerFactory loggerFactory)
{
    /// <summary>Günlük kategorisi (spec D1a; sınıfın tam adı değil, sabit).</summary>
    internal const string Category = "CarGallery.Host.Errors.ProblemParameterDrop";

    private readonly ILogger logger = loggerFactory.CreateLogger(Category);

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        finally
        {
            if (context.Features.Get<IHttpActivityFeature>()?.Activity is { } activity)
            {
                foreach (ActivityEvent olay in activity.Events)
                {
                    if (olay.Name != ProblemBody.DroppedEvent)
                    {
                        continue;
                    }

                    string? errorCode = null;
                    string? parameter = null;
                    foreach (KeyValuePair<string, object?> etiket in olay.Tags)
                    {
                        switch (etiket.Key)
                        {
                            case ProblemBody.ErrorCodeTag:
                                errorCode = etiket.Value as string;
                                break;
                            case ProblemBody.ParameterTag:
                                parameter = etiket.Value as string;
                                break;
                        }
                    }

                    Dropped(logger, errorCode, parameter);
                }
            }
        }
    }

    [LoggerMessage(EventId = 3701, Level = LogLevel.Warning, Message = "Problem parametresi düştü: {ErrorCode} {ParameterName}")]
    private static partial void Dropped(ILogger logger, string? errorCode, string? parameterName);
}
