using System.Security.Claims;
using CarGallery.BuildingBlocks;
using CarGallery.Modules.Identity.Contracts;
using CarGallery.Modules.VehicleCatalog.Application.FieldSettings;
using CarGallery.Modules.VehicleCatalog.Contracts.Admin;
using CarGallery.Modules.VehicleCatalog.Contracts.FieldSettings;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace CarGallery.Modules.VehicleCatalog.Endpoints;

internal static class FieldSettingsEndpoints
{
    /// <summary>`0030` **D4** — panel yüzeyinin kökü.</summary>
    internal const string AdminRoute = $"{AdminSurface.RoutePrefix}/catalog/field-settings";

    internal static void MapFieldSettingsEndpoints(this IEndpointRouteBuilder builder)
    {
        // Şekil DEĞİŞMEZ (D4); yalnız `no-store` (D9).
        builder.MapGet("/api/catalog/field-settings", GetFieldSettingsAsync)
            .WithName("GetFieldSettings")
            .WithNoStore()
            .Produces<FieldSettingsDto>(StatusCodes.Status200OK);

        // `0030` **D5** — iki uç da yalnız Yönetici (SS4, C2).
        RouteGroupBuilder admin = builder
            .MapGroup(AdminRoute)
            .RequireAuthorization(AdminSurface.ManagerPolicy);

        admin.MapGet("/", ListAdminAsync)
            .WithName("ListFieldSettingsAdmin")
            .WithNoStore()
            .Produces<FieldSettingsAdminDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status403Forbidden);

        admin.MapPut("/{fieldKey}", SaveAsync)
            .WithName("SaveFieldSetting")
            .Produces<FieldSettingAdminDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status422UnprocessableEntity);
    }

    private static async Task<Ok<FieldSettingsDto>> GetFieldSettingsAsync(
        IFieldSettingsQueries queries,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await queries.GetAsync(cancellationToken));

    private static async Task<Ok<FieldSettingsAdminDto>> ListAdminAsync(
        FieldSettingAdminCommands commands,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await commands.ListAsync(cancellationToken));

    /// <summary>
    /// Gövde bağlanamazsa (tip uyuşmazlığı, bozuk JSON) bu işleyici hiç çağrılmaz: `0029` **D8**
    /// `422 request.invalid_body` döner (D6.1, AC-80). `isFilterable` gövdede gelse de bağlanmaz (D2).
    /// </summary>
    private static async Task<IResult> SaveAsync(
        string fieldKey,
        FieldSettingBody body,
        HttpContext httpContext,
        FieldSettingAdminCommands commands,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(body);

        if (!Guid.TryParse(httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier), out Guid staffId))
        {
            return TypedResults.Unauthorized();
        }

        Result<FieldSettingAdminDto> sonuc = await commands.SaveAsync(
            new FieldSettingChange(fieldKey, body.FormState, body.PublicVisibility, body.Version, staffId),
            cancellationToken);

        return sonuc.IsFailure ? CatalogProblems.From(sonuc.Error) : TypedResults.Ok(sonuc.Value);
    }
}

/// <summary>
/// Kodlar `string?` bağlanır: `"Closed"` bağlanır ve kural kapısında `422 invalid_form_state`
/// olur, `42` bağlamada düşer ve `request.invalid_body` olur (AC-16, AC-18).
/// </summary>
internal sealed record FieldSettingBody(string? FormState, string? PublicVisibility, int? Version);
