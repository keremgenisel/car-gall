using System.Diagnostics;
using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;

namespace CarGallery.Host.Errors;

/// <summary>
/// `0029` **D8** — bağlama hatalarının TEK çevirisi: <c>/api/</c> altında <c>StatusCode == 400</c> olan
/// <see cref="BadHttpRequestException"/> (bozuk JSON, yanlış tip, eksik gövde, sayı yerine metin…)
/// panelin diğer doğrulama hatalarıyla aynı biçimde <c>422</c> alır. Modülün hata biçimini bilmez.
///
/// <para><b>Gövde:</b> <c>{type, status, errorCode: request.invalid_body, field?, traceId}</c>. Bilgi
/// taşıyan alanlar yalnız <c>errorCode</c> ve <c>field</c>dır (PM şartı (a)); istisna metni, tip adı ve
/// gelen değerin hiçbir parçası yoktur (C3). <c>field</c> yalnız iç istisna <see cref="JsonException"/>
/// iken ve <see cref="BindingErrorPath"/>'in kalıbına uyuyorsa yazılır: sorgu, rota ve başlık
/// parametresinde ve yolu belirsiz her durumda yoktur; ileti hiç ayrıştırılmaz (CLARIFY B2).</para>
///
/// <para><b>Günlük:</b> yalnız uç (yöntem ve yol şablonu) ve <c>field</c>. İstisna, mesajı, sorgu dizesi
/// ve gövde yazılmaz (talep formu anonim kişisel veri taşır). Çerçevenin kendi kaydı
/// (<c>ExceptionHandlerMiddleware</c>) bu istisna için <c>Program.cs</c>'teki
/// <c>SuppressDiagnosticsCallback</c> ile bastırılır (P0-3).</para>
///
/// <para>Diğer durum kodlu <see cref="BadHttpRequestException"/>'lar ve <c>/api/</c> dışındaki yollar
/// işlenmez (`415`, `413`, yönlendirme `404` değişmez; X5, X6).</para>
/// </summary>
internal sealed partial class BindingErrorHandler(ILogger<BindingErrorHandler> logger) : IExceptionHandler
{
    internal const string InvalidBody = "request.invalid_body";

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (!Handles(httpContext, exception))
        {
            return false;
        }

        // İşleyici çağrılmadan önce ara katman ucu temizler; asıl uç özellikte durur.
        Endpoint? endpoint = httpContext.Features.Get<IExceptionHandlerFeature>()?.Endpoint ?? httpContext.GetEndpoint();
        // QA 2 BULGU-2 — yol gövdenin tipiyle yürünür; sözlük anahtarı (istemciden) yazılmaz.
        Type? bodyType = endpoint?.Metadata.GetMetadata<Microsoft.AspNetCore.Http.Metadata.IAcceptsMetadata>()?.RequestType;
        string? field = BindingErrorPath.From(ConversionPath(exception), bodyType);
        string route = (endpoint as RouteEndpoint)?.RoutePattern.RawText ?? "-";
        Log.BindingFailed(logger, httpContext.Request.Method, route, field ?? "-");

        Dictionary<string, object?> body = new(StringComparer.Ordinal)
        {
            ["type"] = "about:blank",
            ["status"] = StatusCodes.Status422UnprocessableEntity,
            ["errorCode"] = InvalidBody,
        };

        if (field is not null)
        {
            body["field"] = field;
        }

        // Bugünkü `ProblemDetails`'in `traceId`'siyle aynı kaynak.
        body["traceId"] = Activity.Current?.Id ?? httpContext.TraceIdentifier;

        httpContext.Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
        await httpContext.Response.WriteAsJsonAsync(body, (JsonSerializerOptions?)null, "application/problem+json", cancellationToken);
        return true;
    }

    /// <summary>
    /// Yalnız TİP dönüştürme hatasının yolu. Sözdizimi hatası (bozuk ya da yarım JSON) da yollu bir
    /// <see cref="JsonException"/> olarak gelir ama içinde okuyucunun kendi <see cref="JsonException"/>'ı
    /// vardır: o durumda yol değerin yerini değil okuyucunun durduğu yeri gösterir ve <c>field</c> yazılmaz
    /// (AC-33, AC-53).
    /// </summary>
    private static string? ConversionPath(Exception exception) =>
        exception.InnerException is JsonException { InnerException: not JsonException } conversion ? conversion.Path : null;

    /// <summary>Çerçevenin tanılama kaydını bastıran geri çağrı da aynı koşulu okur.</summary>
    internal static bool Handles(HttpContext httpContext, Exception exception) =>
        exception is BadHttpRequestException { StatusCode: StatusCodes.Status400BadRequest }
        && httpContext.Request.Path.StartsWithSegments("/api", StringComparison.Ordinal);

    private static partial class Log
    {
        [LoggerMessage(EventId = 2901, Level = LogLevel.Information, Message = "Okunamayan gövde: {Method} {Route} alan {Field}")]
        internal static partial void BindingFailed(ILogger logger, string method, string route, string field);
    }
}
