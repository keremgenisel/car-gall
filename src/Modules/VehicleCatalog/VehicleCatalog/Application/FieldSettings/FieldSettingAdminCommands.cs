using CarGallery.BuildingBlocks;
using CarGallery.BuildingBlocks.Concurrency;
using CarGallery.Modules.VehicleCatalog.Contracts.Admin;
using CarGallery.Modules.VehicleCatalog.Domain;
using CarGallery.Modules.VehicleCatalog.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CarGallery.Modules.VehicleCatalog.Application.FieldSettings;

/// <summary>`0030` **D4**, **D6** — yazma ucunun hata kodları.</summary>
internal static class FieldSettingErrors
{
    internal const string NotFound = "field_setting.not_found";
    internal const string InvalidFormState = "field_setting.invalid_form_state";
    internal const string InvalidVisibility = "field_setting.invalid_visibility";
    internal const string PublicUnsupported = "field_setting.public_unsupported";
}

internal sealed record FieldSettingChange(
    string FieldKey,
    string? FormState,
    string? PublicVisibility,
    int? Version,
    Guid StaffId);

/// <summary>
/// `0030` — panelden alan ayarı okuma ve yazma. Ayarlanabilir alanlar kod defterinden gelir
/// (**D1**): çekirdek alanlar listede yok, defterde olmayan anahtar `404`'tür.
///
/// <para><b>Kapı sırası (D6)</b>, ilk düşen kazanır: gövde bağlama (çerçeve, işleyiciden önce)
/// → defter (bellekte) → `formState` → `publicVisibility` → vitrin kanalı → sürüm (ilk veritabanı
/// kapısı, değer karşılaştırmasından ÖNCE — B9) → "değişiklik yok".</para>
///
/// <para><b>Olay yok, günlük var (D10):</b> abonesi olmayan olay ölü kod olurdu.</para>
/// </summary>
internal sealed partial class FieldSettingAdminCommands(
    VehicleCatalogDbContext context,
    ILogger<FieldSettingAdminCommands> logger)
{
    internal async Task<FieldSettingsAdminDto> ListAsync(CancellationToken cancellationToken)
    {
        string[] anahtarlar = [.. VehicleFieldDefinitions.All.Select(tanim => tanim.FieldKey)];

        List<VehicleFieldSetting> ayarlar = await context.VehicleFieldSettings
            .AsNoTracking()
            .Where(setting => anahtarlar.Contains(setting.FieldKey))
            .ToListAsync(cancellationToken);

        // Arşivdekiler dahil (D4): kapatma onların verisini de gizler.
        Dictionary<string, int> sayilar = await context.Vehicles
            .AsNoTracking()
            .SelectMany(vehicle => vehicle.OptionalFieldValues)
            .GroupBy(value => value.FieldKey)
            .Select(grup => new { grup.Key, Count = grup.Count() })
            .ToDictionaryAsync(grup => grup.Key, grup => grup.Count, StringComparer.Ordinal, cancellationToken);

        return new FieldSettingsAdminDto(
        [
            .. ayarlar
                .OrderBy(setting => setting.FieldKey, StringComparer.Ordinal)
                .Select(setting => ToDto(setting, sayilar.GetValueOrDefault(setting.FieldKey)))
        ]);
    }

    internal async Task<Result<FieldSettingAdminDto>> SaveAsync(
        FieldSettingChange change,
        CancellationToken cancellationToken)
    {
        // D6.2 — bellekte, veritabanından önce (AC-15). Denetim karakterli anahtar da buraya düşer.
        if (!VehicleFieldDefinitions.TryGet(change.FieldKey, out VehicleFieldDefinition tanim))
        {
            return Result.Failure<FieldSettingAdminDto>(new Error(FieldSettingErrors.NotFound));
        }

        if (!TryParseFormState(change.FormState, out FieldFormState formState))
        {
            return Result.Failure<FieldSettingAdminDto>(
                Error.With(FieldSettingErrors.InvalidFormState, "field", "formState"));
        }

        if (!TryParseVisibility(change.PublicVisibility, out FieldPublicVisibility visibility))
        {
            return Result.Failure<FieldSettingAdminDto>(
                Error.With(FieldSettingErrors.InvalidVisibility, "field", "publicVisibility"));
        }

        // D3 — kural form durumundan bağımsız (AC-20).
        if (visibility is FieldPublicVisibility.Visible && !VehicleFieldDefinitions.HasShowcaseChannel(tanim.Kind))
        {
            return Result.Failure<FieldSettingAdminDto>(
                Error.With(FieldSettingErrors.PublicUnsupported, "field", "publicVisibility"));
        }

        VehicleFieldSetting? ayar = await context.VehicleFieldSettings
            .SingleOrDefaultAsync(setting => setting.FieldKey == change.FieldKey, cancellationToken);
        if (ayar is null)
        {
            return Result.Failure<FieldSettingAdminDto>(new Error(FieldSettingErrors.NotFound));
        }

        // D6.6 — sürüm kapısı değer karşılaştırmasından ÖNCE; yoksa 0 sayılır (AC-26, AC-82).
        if (ayar.Version != (change.Version ?? 0))
        {
            return Result.Failure<FieldSettingAdminDto>(new Error(ConcurrencyErrors.Lost));
        }

        int sayi = await SayAsync(change.FieldKey, cancellationToken);

        // D7 — değişiklik yok: sürüm artmaz, günlük yazılmaz (AC-9).
        if (ayar.FormState == formState && ayar.PublicVisibility == visibility)
        {
            return Result.Success(ToDto(ayar, sayi));
        }

        FieldFormState eskiForm = ayar.FormState;
        FieldPublicVisibility eskiGorunurluk = ayar.PublicVisibility;
        ayar.FormState = formState;
        ayar.PublicVisibility = visibility;
        ayar.Version++;

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // D7 — okuma ile yazma arasında yarışan iki istekten kaybeden (AC-27).
            return Result.Failure<FieldSettingAdminDto>(new Error(ConcurrencyErrors.Lost));
        }

        LogChanged(
            logger,
            ayar.FieldKey,
            FormStateCode(eskiForm),
            VisibilityCode(eskiGorunurluk),
            FormStateCode(formState),
            VisibilityCode(visibility),
            change.StaffId);

        return Result.Success(ToDto(ayar, sayi));
    }

    private Task<int> SayAsync(string fieldKey, CancellationToken cancellationToken) =>
        context.Vehicles
            .AsNoTracking()
            .SelectMany(vehicle => vehicle.OptionalFieldValues)
            .CountAsync(value => value.FieldKey == fieldKey, cancellationToken);

    private static FieldSettingAdminDto ToDto(VehicleFieldSetting setting, int vehiclesWithValue)
    {
        VehicleFieldDefinitions.TryGet(setting.FieldKey, out VehicleFieldDefinition tanim);

        return new FieldSettingAdminDto(
            setting.FieldKey,
            tanim.Kind.ToString(),
            FormStateCode(setting.FormState),
            VisibilityCode(setting.PublicVisibility),
            VehicleFieldDefinitions.HasShowcaseChannel(tanim.Kind),
            vehiclesWithValue,
            setting.Version);
    }

    // Harfe duyarlı, ordinal (D4): `Closed` ve `kapali` geçersiz (AC-16).
    private static bool TryParseFormState(string? code, out FieldFormState state)
    {
        (bool ok, state) = code switch
        {
            "closed" => (true, FieldFormState.Closed),
            "optional" => (true, FieldFormState.Optional),
            "required" => (true, FieldFormState.Required),
            _ => (false, default),
        };

        return ok;
    }

    private static bool TryParseVisibility(string? code, out FieldPublicVisibility visibility)
    {
        (bool ok, visibility) = code switch
        {
            "hidden" => (true, FieldPublicVisibility.Hidden),
            "visible" => (true, FieldPublicVisibility.Visible),
            _ => (false, default),
        };

        return ok;
    }

    private static string FormStateCode(FieldFormState state) => state switch
    {
        FieldFormState.Closed => "closed",
        FieldFormState.Optional => "optional",
        FieldFormState.Required => "required",
        _ => throw new ArgumentOutOfRangeException(nameof(state)),
    };

    private static string VisibilityCode(FieldPublicVisibility visibility) => visibility switch
    {
        FieldPublicVisibility.Hidden => "hidden",
        FieldPublicVisibility.Visible => "visible",
        _ => throw new ArgumentOutOfRangeException(nameof(visibility)),
    };

    // D10 — kişisel veri yok; değer kod, kimlik personel kimliği.
    [LoggerMessage(Level = LogLevel.Information, Message = "Alan ayarı değişti: {FieldKey} {OldFormState}/{OldVisibility} → {NewFormState}/{NewVisibility} (personel {StaffId})")]
    private static partial void LogChanged(
        ILogger logger,
        string fieldKey,
        string oldFormState,
        string oldVisibility,
        string newFormState,
        string newVisibility,
        Guid staffId);
}
