using System.Collections.Frozen;
using System.Diagnostics;

namespace CarGallery.BuildingBlocks.Errors;

/// <summary>
/// `0037` **D1** — modüllerin problem yazıcılarının TEK gövde kurucusu (RFC 7807 biçimi, <c>ProblemDetails</c>
/// tipi değil: `0006`). Sekiz yazıcı durum eşlemesini kendinde tutar, gövdeyi buradan alır.
///
/// <para>Parametreler önce yazılır, ayrılmış üyeler (<see cref="Reserved"/>) EN SON. Ayrılmış adlı parametre
/// hiç yazılmaz (R1): istemci girdisi ya da kodun kendisi <c>status</c>/<c>errorCode</c>'u ezemez. Düşme
/// sessiz değildir (D1a): <see cref="Activity.Current"/>'a <see cref="DroppedEvent"/> olayı eklenir,
/// etiketleri hata kodu ve parametrenin yalnız ADI (değeri asla); Host'un ara katmanı onu günlüğe yazar.</para>
///
/// <para><b>Bedel:</b> sıra, süzgecin yanında gereksiz ikinci savunma hattıdır (spec D1, AP-08).</para>
/// </summary>
public static class ProblemBody
{
    /// <summary>`0037` D1a — düşen parametrenin <see cref="Activity"/> olayının adı.</summary>
    public const string DroppedEvent = "problem.parameter_dropped";

    /// <summary>Olayın hata kodu etiketi.</summary>
    public const string ErrorCodeTag = "errorCode";

    /// <summary>Olayın parametre ADI etiketi.</summary>
    public const string ParameterTag = "parameter";

    /// <summary>Yazıcının kendi değerini taşıyan üyeler; sıradan (büyük/küçük harf duyarlı) karşılaştırma.</summary>
    public static readonly FrozenSet<string> Reserved =
        new[] { "type", "title", "status", "detail", "instance", "errorCode", "traceId" }.ToFrozenSet(StringComparer.Ordinal);

    /// <summary>Hata + yazıcının eşlediği durum → problem gövdesi.</summary>
    public static Dictionary<string, object?> Create(int status, Error error)
    {
        ArgumentNullException.ThrowIfNull(error);

        Dictionary<string, object?> body = new(StringComparer.Ordinal);

        foreach (KeyValuePair<string, string> parameter in error.Parameters ?? new Dictionary<string, string>())
        {
            if (Reserved.Contains(parameter.Key))
            {
                Activity.Current?.AddEvent(new ActivityEvent(
                    DroppedEvent,
                    tags: new ActivityTagsCollection { [ErrorCodeTag] = error.Code, [ParameterTag] = parameter.Key }));
                continue;
            }

            body[parameter.Key] = parameter.Value;
        }

        body["type"] = "about:blank";
        body["status"] = status;
        body["errorCode"] = error.Code;

        return body;
    }
}
