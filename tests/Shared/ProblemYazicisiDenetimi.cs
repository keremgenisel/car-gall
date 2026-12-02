using System.Text.Json;
using CarGallery.BuildingBlocks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace CarGallery.Tests.Shared;

/// <summary>
/// `0037` **D6** · **AC-2** — sekiz problem yazıcısının ORTAK ölçüsü. Her modülün test projesine bağlı dosya
/// olarak derlenir (aynı kod, kopya değil); modülün ince test sınıfı kendi <c>XProblems.From</c>'unu ve eşlediği
/// durumu verir.
///
/// <para>Yazıcıya <c>status</c>, <c>type</c>, <c>errorCode</c> adlı parametreler ve ayrılmış olmayan <c>field</c>
/// verilir. Yanıt GERÇEKTEN yazılır (<see cref="IResult.ExecuteAsync"/>, bellek içi gövde) ve JSON okunur:
/// sözlüğün kendisi değil, istemcinin gördüğü bayt ölçülür.</para>
/// </summary>
internal static class ProblemYazicisiDenetimi
{
    /// <summary>Ayrılmış adlı üç parametre + <c>field</c>; değerler ayırt edici işaret.</summary>
    internal static Error Hata(string kod) => new(kod, new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["status"] = "ISARET0037STATUS",
        ["type"] = "ISARET0037TYPE",
        ["errorCode"] = "ISARET0037KOD",
        ["field"] = "ISARET0037ALAN",
    });

    /// <summary>Yazıcının yanıtını yazar; durum, içerik türü ve gövde döner.</summary>
    internal static async Task<(int Durum, string? Tur, JsonElement Govde)> YazAsync(IResult sonuc)
    {
        DefaultHttpContext baglam = new()
        {
            RequestServices = new ServiceCollection()
                .AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance)
                .AddSingleton(typeof(ILogger<>), typeof(NullLogger<>))
                .BuildServiceProvider(),
        };
        using MemoryStream akis = new();
        baglam.Response.Body = akis;

        await sonuc.ExecuteAsync(baglam);

        return (baglam.Response.StatusCode, baglam.Response.ContentType, JsonDocument.Parse(akis.ToArray()).RootElement.Clone());
    }

    /// <summary>AC-2: <c>status</c> yazıcının tamsayısı, <c>type</c> = about:blank, <c>errorCode</c> = kod, <c>field</c> yazılmış.</summary>
    internal static async Task DogrulaAsync(Func<Error, IResult> yazici, string kod, int beklenenDurum)
    {
        Assert.IsAssignableFrom<IStatusCodeHttpResult>(yazici(new Error(kod)));

        (int durum, string? tur, JsonElement govde) = await YazAsync(yazici(Hata(kod)));

        Assert.Equal(beklenenDurum, durum);
        Assert.Equal("application/problem+json", tur?.Split(';')[0]);
        Assert.Equal(JsonValueKind.Number, govde.GetProperty("status").ValueKind);
        Assert.Equal(beklenenDurum, govde.GetProperty("status").GetInt32());
        Assert.Equal("about:blank", govde.GetProperty("type").GetString());
        Assert.Equal(kod, govde.GetProperty("errorCode").GetString());
        Assert.Equal("ISARET0037ALAN", govde.GetProperty("field").GetString());
        Assert.DoesNotContain("ISARET0037STATUS", govde.GetRawText(), StringComparison.Ordinal);
        Assert.DoesNotContain("ISARET0037TYPE", govde.GetRawText(), StringComparison.Ordinal);
        Assert.DoesNotContain("ISARET0037KOD", govde.GetRawText(), StringComparison.Ordinal);
    }
}
