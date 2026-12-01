using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using CarGallery.Modules.Identity.Contracts;

namespace CarGallery.Host.Tests;

/// <summary>
/// `0035` **D6** — tanınmayan rol kodu `422 identity.invalid_role` (`field: role`); önceden `404
/// identity.staff_not_found` kılığındaydı. R9 (CLARIFY B4): personel eklemede bugünkü sıra korunur ve her ardışık
/// çift ölçülür (PM kararı: AC-20'nin ötesindeki yedi çift R9'un yazılı sırasını kilitler).
/// </summary>
public sealed class PersonelRolHatasiTests(BaglamaOrtami ortam) : IClassFixture<BaglamaOrtami>
{
    private const string Personel = $"{AdminSurface.RoutePrefix}/staff";

    private HttpClient Yonetici => ortam.Yonetici("Production");

    /// <summary>Personel ekleme satırı: gövde bozmaları ve beklenen yanıt.</summary>
    internal sealed record Satir(string No, string Aciklama, Action<JsonObject>[] Bozmalar, int Durum, string Kod, string? Alan);

    /// <summary>
    /// R9 personel ekleme sırası: görünen ad → giriş kimliği biçimi → giriş kimliği metin kuralı → rol → parola →
    /// tercih edilen dil → (veritabanı) şube varlığı → giriş kimliği tekilliği.
    /// </summary>
    internal static readonly IReadOnlyList<Satir> Ekleme =
    [
        new("AC-20", "tanınmayan rol", [RolBilinmeyen], 422, "identity.invalid_role", "role"),
        new("AC-20.sube", "tanınmayan rol + var olmayan şube", [RolBilinmeyen, SubeBilinmeyen], 422, "identity.invalid_role", "role"),
        new("R9.P1", "görünen ad NUL + giriş kimliği biçimsiz", [AdNul, KimlikBicimsiz], 422, "text.invalid_characters", "displayName"),
        new("R9.P2", "giriş kimliği hem biçimsiz hem NUL", [KimlikBicimsizNul], 422, "identity.invalid_login_id", "loginId"),
        new("R9.P3", "giriş kimliği NUL (biçimli) + tanınmayan rol", [KimlikNul, RolBilinmeyen], 422, "text.invalid_characters", "loginId"),
        new("R9.P4", "tanınmayan rol + kısa parola", [RolBilinmeyen, ParolaKisa], 422, "identity.invalid_role", "role"),
        new("R9.P5", "kısa parola + kapalı dil", [ParolaKisa, DilKapali], 422, "identity.password_too_short", "password"),
        new("R9.P6", "kapalı dil + var olmayan şube", [DilKapali, SubeBilinmeyen], 422, "identity.locale_not_enabled", "preferredLocale"),
        new("R9.P7", "var olmayan şube + alınmış giriş kimliği", [SubeBilinmeyen, KimlikAlinmis], 422, "identity.branch_not_found", "branchId"),
    ];

    public static TheoryData<string> EklemeNo => [.. Ekleme.Select(satir => satir.No)];

    [Theory(DisplayName = "0035/AC-20 ve R9 (CLARIFY B4): personel eklemede tanınmayan rol 422 identity.invalid_role field=role; her ardışık çiftte R9 sırasında önce gelen döner")]
    [MemberData(nameof(EklemeNo))]
    public async Task Ekleme_Satiri(string no)
    {
        Satir satir = Ekleme.Single(aday => aday.No == no);
        JsonObject govde = Gecerli();
        foreach (Action<JsonObject> bozma in satir.Bozmalar)
        {
            bozma(govde);
        }

        await BekleAsync($"{satir.No} ({satir.Aciklama})", await Yonetici.PostAsJsonAsync(Personel, govde), satir.Durum, satir.Kod, satir.Alan);
    }

    [Fact(DisplayName = "0035/AC-19: rol değiştirmede tanınmayan rol var olan ve var olmayan personelde 422 identity.invalid_role field=role")]
    public async Task RolDegistirme_TaninmayanRol()
    {
        await BekleAsync("AC-19 var", await RolAsync(await DanismanAsync(), "uzayli"), 422, "identity.invalid_role", "role");
        await BekleAsync("AC-19 yok", await RolAsync(Guid.CreateVersion7(), "uzayli"), 422, "identity.invalid_role", "role");
    }

    [Fact(DisplayName = "0035/AC-21 (var eşi): var olmayan personel + geçerli rol 404 identity.staff_not_found; var olan satış danışmanı + geçerli rol 204")]
    public async Task RolDegistirme_VarEsi()
    {
        await BekleAsync("AC-21 yok", await RolAsync(Guid.CreateVersion7(), "content_editor"), 404, "identity.staff_not_found", null);

        HttpResponseMessage gecerli = await RolAsync(await DanismanAsync(), "content_editor");
        Assert.True(gecerli.StatusCode == HttpStatusCode.NoContent, await gecerli.Content.ReadAsStringAsync());
    }

    private Task<HttpResponseMessage> RolAsync(Guid personel, string rol) =>
        Yonetici.PostAsJsonAsync($"{Personel}/{personel}/role", new { role = rol });

    private async Task<Guid> DanismanAsync()
    {
        HttpResponseMessage acildi = await Yonetici.PostAsJsonAsync(Personel, Gecerli());
        string metin = await acildi.Content.ReadAsStringAsync();
        Assert.True(acildi.StatusCode == HttpStatusCode.Created, metin);
        return JsonDocument.Parse(metin).RootElement.GetProperty("staffId").GetGuid();
    }

    private static async Task BekleAsync(string ad, HttpResponseMessage yanit, int durum, string kod, string? alan)
    {
        string metin = await yanit.Content.ReadAsStringAsync();
        string ozet = $"{ad}: {(int)yanit.StatusCode} {metin}";
        JsonElement kok = JsonDocument.Parse(metin).RootElement;

        Assert.True((int)yanit.StatusCode == durum, ozet);
        Assert.True(kok.TryGetProperty("errorCode", out JsonElement k) && k.GetString() == kod, ozet);
        Assert.True((kok.TryGetProperty("field", out JsonElement a) ? a.GetString() : null) == alan, ozet);
    }

    private static JsonObject Gecerli() => new()
    {
        ["displayName"] = "Sıra Personeli",
        ["loginId"] = $"sira-{Guid.NewGuid():N}@ornek.com",
        ["initialPassword"] = "ilk-parola-1234",
        ["role"] = "sales_advisor",
        ["preferredLocale"] = "tr",
        ["branchId"] = null,
    };

    private static void RolBilinmeyen(JsonObject govde) => govde["role"] = "uzayli";

    private static void SubeBilinmeyen(JsonObject govde) => govde["branchId"] = Guid.CreateVersion7();

    private static void AdNul(JsonObject govde) => govde["displayName"] = "Sıra\u0000Personeli";

    private static void KimlikBicimsiz(JsonObject govde) => govde["loginId"] = "bicimsiz";

    private static void KimlikBicimsizNul(JsonObject govde) => govde["loginId"] = "bicim\u0000siz";

    private static void KimlikNul(JsonObject govde) => govde["loginId"] = $"si\u0000ra-{Guid.NewGuid():N}@ornek.com";

    private static void ParolaKisa(JsonObject govde) => govde["initialPassword"] = "kisa";

    private static void DilKapali(JsonObject govde) => govde["preferredLocale"] = "xx";

    private static void KimlikAlinmis(JsonObject govde) => govde["loginId"] = IdentityTestSettings.SeedAdminLoginId;
}
