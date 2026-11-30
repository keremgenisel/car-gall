using System.Collections;
using System.Collections.Concurrent;
using System.Text;
using Microsoft.Extensions.Logging;

namespace CarGallery.Host.Tests;

/// <summary>
/// `0032` **D11** — kişisel verinin günlüğe girip girmediğini ÇALIŞMA ANINDA ölçen yakalayıcı. Bir kaydın her
/// yüzü metne çevrilir:
/// <list type="bullet">
///   <item>seviye, kategori ve olay kimliği (ADI dâhil: S18);</item>
///   <item>biçimlenmiş mesaj ve durum (şablon argümanları anahtar=değer olarak; S1–S5, S10);</item>
///   <item>kapsamlar (sözlük kapsamının içeriği dâhil: S7, S8);</item>
///   <item>istisna zinciri (<c>ToString</c> ve <c>Data</c>; S2, S15).</item>
/// </list>
///
/// <para><b>Nesne değerleri <c>ToString</c> ile</b> çevrilir; uygulamanın kendi sağlayıcıları da böyle yapar.
/// D25'in ezmesi bu yüzden savunmadır (S6, S11, S12 iki kez koşar).</para>
///
/// <para>Filtre KOYMAZ: hangi kaydın geleceğine Host'un üretim kuralları ve yapılandırma karar verir
/// (<see cref="BaglamaOrtami.GizlilikHostuAsync"/>, QA 1 B2).</para>
/// </summary>
internal sealed class GizlilikYakalayicisi : ILoggerProvider, ISupportExternalScope
{
    private IExternalScopeProvider kapsamlar = new LoggerExternalScopeProvider();

    internal ConcurrentQueue<Kayit> Kayitlar { get; } = new();

    public ILogger CreateLogger(string categoryName) => new Yazici(this, categoryName);

    public void SetScopeProvider(IExternalScopeProvider scopeProvider) => kapsamlar = scopeProvider;

    public void Dispose()
    {
    }

    /// <summary>
    /// Bir kaydın bütün yüzleri tek metinde (<see cref="Metin"/>). <see cref="YolsuzMetin"/> aynı metindir ama istek
    /// kapsamının <c>RequestPath</c> değeri çıkarılmıştır: yol yalnız kimlik taşır (C11) ve ASP.NET Core onu her kaydın
    /// kapsamına yazar (AC-105, AP-08).
    /// </summary>
    internal sealed record Kayit(LogLevel Seviye, string Kategori, EventId Olay, string Metin, string YolsuzMetin)
    {
        /// <summary>`0033` AC-18 — yapılandırılmış alanların adları (<c>{OriginalFormat}</c> hariç).</summary>
        internal IReadOnlyList<string> Anahtarlar { get; init; } = [];
    }

    internal static string Cevir(object? deger, int derinlik = 0)
    {
        if (deger is null || derinlik > 4)
        {
            return string.Empty;
        }

        return deger switch
        {
            string metin => metin,
            IEnumerable<KeyValuePair<string, object?>> ciftler => string.Join(", ", ciftler.Select(cift => $"{cift.Key}={Cevir(cift.Value, derinlik + 1)}")) + " " + deger,
            IDictionary sozluk => string.Join(", ", sozluk.Keys.Cast<object>().Select(anahtar => $"{anahtar}={Cevir(sozluk[anahtar], derinlik + 1)}")),
            IEnumerable dizi => string.Join(", ", dizi.Cast<object?>().Select(oge => Cevir(oge, derinlik + 1))),
            _ => deger.ToString() ?? string.Empty,
        };
    }

    private static string Istisna(Exception? hata)
    {
        StringBuilder metin = new();
        for (Exception? h = hata; h is not null; h = h.InnerException)
        {
            metin.Append(h).Append(" | ").Append(Cevir(h.Data)).Append(" | ");
        }

        return metin.ToString();
    }

    private sealed class Yazici(GizlilikYakalayicisi yakalayici, string kategori) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => yakalayici.kapsamlar.Push(state);

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            string govde = $"{logLevel} {kategori} [{eventId.Id}:{eventId.Name}] {formatter(state, exception)} | {Cevir(state)} | {Istisna(exception)}";
            StringBuilder kapsam = new();
            yakalayici.kapsamlar.ForEachScope((deger, yazilan) => yazilan.Append(" | kapsam ").Append(Cevir(deger)), kapsam);
            string kapsamMetni = kapsam.ToString();
            string yolsuz = System.Text.RegularExpressions.Regex.Replace(
                kapsamMetni, @"RequestPath[=:]\S+", "RequestPath=…", System.Text.RegularExpressions.RegexOptions.None, TimeSpan.FromSeconds(1));
            string[] anahtarlar = state is IEnumerable<KeyValuePair<string, object?>> ciftler
                ? [.. ciftler.Select(cift => cift.Key).Where(anahtar => anahtar != "{OriginalFormat}")]
                : [];
            yakalayici.Kayitlar.Enqueue(new Kayit(logLevel, kategori, eventId, govde + kapsamMetni, govde + yolsuz) { Anahtarlar = anahtarlar });
        }
    }
}
