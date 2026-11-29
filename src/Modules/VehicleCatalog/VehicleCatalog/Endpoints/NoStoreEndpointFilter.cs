using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;

namespace CarGallery.Modules.VehicleCatalog.Endpoints;

/// <summary>
/// `0030` **D9** — alan ayarına bağlı yanıtlar kenarda önbelleğe alınmaz: ayar değişikliği bir
/// sonraki istekte görünmeli (R6). Uygulamada önbellek katmanı yok; geciktirebilecek tek şey
/// öndeki bir ters vekil ya da CDN (`docs/deploy.md` madde 7). ETag yok.
/// </summary>
internal static class NoStoreEndpointFilter
{
    internal static TBuilder WithNoStore<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder =>
        builder.AddEndpointFilter(static (context, next) =>
        {
            context.HttpContext.Response.Headers[HeaderNames.CacheControl] = "no-store";
            return next(context);
        });
}
