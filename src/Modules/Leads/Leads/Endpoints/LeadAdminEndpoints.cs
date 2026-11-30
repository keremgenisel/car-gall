using System.Security.Claims;
using CarGallery.BuildingBlocks;
using CarGallery.Modules.Identity.Contracts;
using CarGallery.Modules.Leads.Application.Admin;
using CarGallery.Modules.Leads.Domain;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;

namespace CarGallery.Modules.Leads.Endpoints;

/// <summary>
/// `0032` D1 — panelin talep okuma yüzeyi: liste, Pano'nun dar okuması ve detay; hepsi
/// <see cref="AdminSurface.LeadsPolicy"/> taşır (D2). `0033` D1 — tek yazma ucu kişisel bilgileri silmedir ve
/// <see cref="AdminSurface.ManagerPolicy"/> taşır. <c>no-store</c> işleyicide yazılır (D9).
///
/// <para><b>Rota kısıtı yok</b> (D5): <c>{id}</c> dize olarak bağlanır. <c>{id:guid}</c> olsaydı kılavuz olmayan
/// kimlik yönlendirmede eşleşmez ve yetkisiz role de <c>404</c> dönerdi; politika her durumda işleyiciden önce
/// çalışmalı (AC-102).</para>
///
/// <para>Sınıf statik değil: erişim kaydının kategorisi bu sınıfın adıdır (D12).</para>
/// </summary>
internal sealed partial class LeadAdminEndpoints
{
    private LeadAdminEndpoints()
    {
    }

    private static readonly string[] ListeParametreleri = ["page", "pageSize"];

    internal static void Map(IEndpointRouteBuilder builder)
    {
        RouteGroupBuilder leads = builder.MapGroup($"{AdminSurface.RoutePrefix}/leads")
            .RequireAuthorization(AdminSurface.LeadsPolicy);

        // Liste grubun dışında: grup içinde boş şablon `/api/admin/leads/` desenini üretir (AC-6).
        builder.MapGet($"{AdminSurface.RoutePrefix}/leads", ListAsync)
            .RequireAuthorization(AdminSurface.LeadsPolicy)
            .WithName("ListLeads")
            .Produces<PagedResult<LeadAdminListItemDto>>()
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        // Sabit parça parametreli rotadan önce eşleşir (ASP.NET Core rota önceliği): `recent` bir kimlik olamaz.
        leads.MapGet("/recent", RecentAsync)
            .WithName("RecentLeads")
            .Produces<IReadOnlyList<LeadAdminRecentItemDto>>()
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        leads.MapGet("/{id}", FindAsync)
            .WithName("FindLead")
            .Produces<LeadAdminDetailDto>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        // `0033` D1 — yalnız Yönetici. Grup politikası (LeadsPolicy) da çalışır; ManagerPolicy onu daraltır.
        // Politika işleyiciden önce: yetkisiz rol her kimlikte aynı gövdesiz `403`'ü alır (`0032` D5).
        leads.MapPost("/{id}/anonymize", AnonymizeAsync)
            .RequireAuthorization(AdminSurface.ManagerPolicy)
            .WithName("AnonymizeLead")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }

    private static async Task<IResult> ListAsync(HttpContext httpContext, LeadAdminQueries queries, CancellationToken cancellationToken)
    {
        NoStore(httpContext);
        if (TaninmayanParametre(httpContext.Request.Query, ListeParametreleri))
        {
            return LeadProblems.From(new Error(LeadErrors.UnknownQueryParameter));
        }

        (int page, int pageSize) = LeadAdminPaging.Normalize(
            Deger(httpContext.Request.Query, "page"),
            Deger(httpContext.Request.Query, "pageSize"));

        return TypedResults.Ok(await queries.ListAsync(page, pageSize, cancellationToken));
    }

    private static async Task<IResult> RecentAsync(HttpContext httpContext, LeadAdminQueries queries, CancellationToken cancellationToken)
    {
        NoStore(httpContext);
        if (TaninmayanParametre(httpContext.Request.Query, []))
        {
            return LeadProblems.From(new Error(LeadErrors.UnknownQueryParameter));
        }

        return TypedResults.Ok(await queries.RecentAsync(cancellationToken));
    }

    private static async Task<IResult> FindAsync(
        string id,
        HttpContext httpContext,
        LeadAdminQueries queries,
        ILogger<LeadAdminEndpoints> logger,
        CancellationToken cancellationToken)
    {
        NoStore(httpContext);
        if (TaninmayanParametre(httpContext.Request.Query, []))
        {
            return LeadProblems.From(new Error(LeadErrors.UnknownQueryParameter));
        }

        // D5 — ayrıştırma sorgudan önce durur: kılavuz olmayan kimlikte EF komutu çalışmaz; gövde ve günlük
        // kimliği yansıtmaz.
        if (!Guid.TryParse(id, out Guid leadId))
        {
            return LeadProblems.From(new Error(LeadErrors.NotFound));
        }

        LeadAdminDetailDto? detail = await queries.FindAsync(leadId, cancellationToken);
        if (detail is null)
        {
            return LeadProblems.From(new Error(LeadErrors.NotFound));
        }

        // D12 — yanıt nesnesi kurulduktan SONRA, dönüşten hemen önce: kayıt gerçekten gösterilen talebi anlatır.
        LogDetailViewed(logger, leadId, httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown");
        return TypedResults.Ok(detail);
    }

    /// <summary>
    /// `0033` D1 — kişisel bilgileri siler. Gövde OKUNMAZ (C5); içerik türü ve uzunluk sınanmaz. Kimlik ayrıştırması
    /// sorgudan önce durur. Günlük satırı yalnız kaydı yazan istekte, <c>SaveChanges</c>'tan sonra (D5).
    /// </summary>
    private static async Task<IResult> AnonymizeAsync(
        string id,
        HttpContext httpContext,
        AnonymizeLead anonymize,
        ILogger<LeadAdminEndpoints> logger,
        CancellationToken cancellationToken)
    {
        NoStore(httpContext);
        if (TaninmayanParametre(httpContext.Request.Query, []))
        {
            return LeadProblems.From(new Error(LeadErrors.UnknownQueryParameter));
        }

        if (!Guid.TryParse(id, out Guid leadId))
        {
            return LeadProblems.From(new Error(LeadErrors.NotFound));
        }

        // D2 — silen personel oturumun kimliğidir (`0032` D12 ile aynı kaynak). Yönetici politikası kimliği olan
        // bir personel oturumu ister; kimliği okunamayan oturum silemez.
        if (!Guid.TryParse(httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier), out Guid staffId) || staffId == Guid.Empty)
        {
            return TypedResults.StatusCode(StatusCodes.Status403Forbidden);
        }

        Result result = await anonymize.HandleAsync(leadId, staffId, cancellationToken);
        if (result.IsFailure)
        {
            return LeadProblems.From(result.Error);
        }

        LogAnonymized(logger, leadId, staffId);
        return TypedResults.NoContent();
    }

    /// <summary>D9 — kişisel veri öndeki bir önbellekte durmaz (C6).</summary>
    private static void NoStore(HttpContext httpContext) => httpContext.Response.Headers.CacheControl = "no-store";

    /// <summary>
    /// D23 — tanınmayan herhangi bir ad (değeri boş olsa bile) ya da yinelenen tanınan ad. Ad karşılaştırması
    /// büyük/küçük harf duyarsız (<c>Page</c>, <c>PAGESIZE</c> geçerli).
    /// </summary>
    private static bool TaninmayanParametre(IQueryCollection query, IReadOnlyCollection<string> taninan) =>
        query.Any(parametre =>
            !taninan.Contains(parametre.Key, StringComparer.OrdinalIgnoreCase) || parametre.Value.Count > 1);

    private static string? Deger(IQueryCollection query, string ad) =>
        query.TryGetValue(ad, out StringValues deger) ? deger.ToString() : null;

    [LoggerMessage(EventId = 3201, EventName = "lead.detail_viewed", Level = LogLevel.Information, Message = "lead.detail_viewed: talep {LeadId}, personel {StaffId}")]
    private static partial void LogDetailViewed(ILogger logger, Guid leadId, string staffId);

    /// <summary>
    /// `0033` D5 — silme kaydı: yalnız talep ve personel kimliği. Silinen değeri taşımaz (R4). Yedekten geri
    /// yüklemede hangi taleplerin yeniden silineceğini söyleyen tek kaynak bu satırdır (D10).
    /// </summary>
    [LoggerMessage(EventId = 3202, EventName = "lead.anonymized", Level = LogLevel.Information, Message = "lead.anonymized: talep {LeadId}, personel {StaffId}")]
    private static partial void LogAnonymized(ILogger logger, Guid leadId, Guid staffId);
}

/// <summary>`0032` — <see cref="LeadAdminEndpoints"/>'in kayıt uzantısı (uzantı yöntemi statik sınıf ister).</summary>
internal static class LeadAdminEndpointRoutes
{
    internal static void MapLeadAdminEndpoints(this IEndpointRouteBuilder builder) => LeadAdminEndpoints.Map(builder);
}
