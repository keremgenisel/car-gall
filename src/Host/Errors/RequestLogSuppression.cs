using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CarGallery.Host.Errors;

/// <summary>
/// `0029` AC-54 (AP-08, QA 2 BULGU-1) — çerçevenin istek günlüğü (`Microsoft.AspNetCore.Hosting.Diagnostics`,
/// "Request starting/finished") URL'yi SORGU DİZESİYLE yazar; talep formu anonimdir. Kategori her
/// sağlayıcı için Warning'e sabitlenir.
///
/// <para><b>Neden sağlayıcı başına:</b> günlük kuralı seçicisi önce sağlayıcısı eşleşen kuralları alır;
/// sağlayıcıya özgü TEK bir kural bile varsa (ör. `Logging:Console:LogLevel:Microsoft.AspNetCore`)
/// sağlayıcısız kod kuralı o sağlayıcı için hiç değerlendirilmez. Önceki `AddFilter` buna takılıyordu
/// (ölçüldü). Bu sınıf yapılandırma okunduktan SONRA koşar (post-configure) ve kendine özgü kuralı
/// olan her sağlayıcıya ve sağlayıcısız kümeye tam kategori kuralı ekler; en uzun kategori kazandığı için
/// hiçbir önek (`Microsoft`, `Microsoft.AspNetCore`) onu açamaz.</para>
///
/// <para><b>Bilinçli açma:</b> operatör bir sağlayıcı (ya da sağlayıcısız küme) için TAM kategori adıyla
/// kural yazdıysa ona dokunulmaz. Sonucu `docs/deploy.md`'de: kayıt sorgu dizesini taşır.</para>
/// </summary>
internal sealed class RequestLogSuppression : IPostConfigureOptions<LoggerFilterOptions>
{
    internal const string Category = "Microsoft.AspNetCore.Hosting.Diagnostics";

    public void PostConfigure(string? name, LoggerFilterOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        HashSet<string?> saglayicilar = [null, .. options.Rules.Select(rule => rule.ProviderName)];

        foreach (string? saglayici in saglayicilar)
        {
            bool bilincli = options.Rules.Any(rule =>
                string.Equals(rule.ProviderName, saglayici, StringComparison.Ordinal)
                && string.Equals(rule.CategoryName, Category, StringComparison.OrdinalIgnoreCase));

            if (!bilincli)
            {
                options.Rules.Add(new LoggerFilterRule(saglayici, Category, LogLevel.Warning, filter: null));
            }
        }
    }
}
