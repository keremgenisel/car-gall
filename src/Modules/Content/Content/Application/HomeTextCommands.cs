using CarGallery.BuildingBlocks;
using CarGallery.BuildingBlocks.Concurrency;
using CarGallery.Modules.Content.Domain;
using CarGallery.Modules.Content.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CarGallery.Modules.Content.Application;

/// <summary>Bir dilin ana sayfa metinleri girdisi: alan anahtarı → değer; eksik anahtar boştur.</summary>
internal sealed record HomeTextInput(string Locale, IReadOnlyDictionary<string, string?> Values);

/// <summary>
/// `0022` — ana sayfa metinlerinin yazma yolu (C1). Kayıt bir sürüm taşır; okunan sürüm
/// güncel değilse ya da aynı sürümden paralel bir kayıt önce yazdıysa <c>concurrency.lost</c>
/// (R8 — `409`). Her alan opsiyoneldir; yalnız boşluktan oluşan değer boştur ve boş olmayan
/// değer kırpılmaz (R2, D14). Uzunluk kod noktasıyla sayılır (R4, D15). Bir alan bile
/// reddedilirse hiçbir dil yazılmaz.
/// </summary>
internal sealed class HomeTextCommands(ContentDbContext context, ContentLocaleOptions locales)
{
    /// <summary>Verilen dillerin altı alanını yazar; verilmeyen dil olduğu gibi kalır.</summary>
    internal async Task<Result<int>> SaveAsync(
        int version,
        IReadOnlyList<HomeTextInput> texts,
        CancellationToken cancellationToken)
    {
        // `0036` D1/D2 — dil ve altı alanın kuralları tamamen bellek içi: tekil satır okunmadan önce (H1).
        FieldErrors errors = Validate(texts);

        if (errors.Any)
        {
            return Result.Failure<int>(errors.ToError());
        }

        HomeTexts kayit = await context.HomeTexts.FirstAsync(item => item.Id == HomeTexts.SingletonId, cancellationToken);

        if (kayit.Version != version)
        {
            return Result.Failure<int>(new Error(ConcurrencyErrors.Lost));
        }

        foreach (HomeTextInput input in texts)
        {
            kayit.SetTexts(
                input.Locale,
                HomeTextField.All.ToDictionary(
                    alan => alan.Key,
                    alan => ContentRules.Normalize(input.Values.GetValueOrDefault(alan.Key), alan.Kind),
                    StringComparer.Ordinal));
        }

        kayit.Touch();

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Failure<int>(new Error(ConcurrencyErrors.Lost));
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Ölçüldü (AC-25'in paralel testi): dilin satırı henüz yokken aynı sürümden iki
            // kayıt İKİSİ DE satır ekler; ikincisi sürüm kontrolüne değil satırın birincil
            // anahtarına takılır. Sebep aynı — paralel kayıt kaybedildi — ve sonuç da aynı: `409`.
            return Result.Failure<int>(new Error(ConcurrencyErrors.Lost));
        }

        return Result.Success(kayit.Version);
    }

    private FieldErrors Validate(IReadOnlyList<HomeTextInput> texts)
    {
        FieldErrors errors = new();

        foreach (HomeTextInput input in texts)
        {
            if (!locales.IsEnabled(input.Locale))
            {
                // `0037` D3 (K8) — tanınmayan dil yanıta yansımaz: temel ad.
                errors.Add("locales", ContentErrors.LocaleNotEnabled);
                continue;
            }

            foreach (HomeTextField alan in HomeTextField.All)
            {
                string? ham = input.Values.GetValueOrDefault(alan.Key);
                string deger = ContentRules.Normalize(ham, alan.Kind);

                // `0029` D5 · D6 — metin kuralı önce; açıklamalar çok satırlı, başlıklar tek satırlı.
                if (ContentRules.TextError(ham, alan.Kind) is string invalid)
                {
                    errors.Add($"{input.Locale}.{alan.Key}", invalid);
                }
                else if (ContentRules.Length(deger) > alan.MaxLength)
                {
                    errors.Add($"{input.Locale}.{alan.Key}", alan.TooLongCode);
                }
            }
        }

        return errors;
    }
}
