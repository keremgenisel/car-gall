using CarGallery.BuildingBlocks;
using CarGallery.BuildingBlocks.Errors;
using CarGallery.Modules.Media.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CarGallery.Modules.Media.Endpoints;

/// <summary>
/// `Result`'ın hatasını RFC 7807 gövdesine çevirir. Gövde KARARLI bir `errorCode` ve
/// gerekirse yapısal parametre taşır; çevrilmiş metin taşımaz — uç kendi kataloğundan
/// çevirir (C7, Yasak Listesi 23).
///
/// <para>`title` ve `detail` bilerek yok ve `TypedResults.Problem` bilerek kullanılmıyor:
/// o, gövdeye durum kodundan türetilmiş İngilizce bir `title` koyar ("Unprocessable
/// Content") ve uçta yanlışlıkla basılabilecek bir metin bırakır. `0005`, `0006` ve `0010a`
/// aynı kararı verdi; dördüncü bir dialekt açmıyoruz.</para>
/// </summary>
internal static class MediaProblems
{
    internal static JsonHttpResult<Dictionary<string, object?>> From(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);

        int status = error.Code switch
        {
            // İstek geçerli, hedef yok.
            MediaErrors.NotFound => StatusCodes.Status404NotFound,
            // AC-3 / AC-6 — `415` ve `413` AYRI AYRI. `docs/conventions.md` § 5'e `0011`
            // ile eklendiler ve gerekçe orada yazılı: istemcinin yapacağı şey farklı —
            // biri BAŞKA BİR DOSYA seçmek, diğeri AYNI dosyayı küçültmek. Bir önceki
            // turda ikisini `422`'de toplamıştım; donmuş kriter bunu reddediyor.
            MediaErrors.UnsupportedType => StatusCodes.Status415UnsupportedMediaType,
            MediaErrors.TooLarge => StatusCodes.Status413PayloadTooLarge,
            // AC-14 — `başarısız` olmayan bir varlık tekrar denenemez: durum çakışması.
            MediaErrors.NotRetryable => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status422UnprocessableEntity,
        };

        // `0037` D1 — gövde tek kurucudan: ayrılmış üyeler parametreye ezdirilmez.
        return TypedResults.Json(ProblemBody.Create(status, error), contentType: "application/problem+json", statusCode: status);
    }
}
