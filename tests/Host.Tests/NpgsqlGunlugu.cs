using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;

namespace CarGallery.Host.Tests;

/// <summary>
/// `0035` **D5** (QA 2 BULGU-1) — sürücü katmanının komut günlüğü. EF'in `Database.Command` kategorisi yalnız EF'in
/// yürüttüğü komutları görür; `GetDbConnection().CreateCommand()` ile yazılan ham ADO komutu oraya düşmez. EF'in bağlantı
/// dizesinden kurduğu veri kaynakları uygulamanın günlükleyicisini almaz (ölçüldü: Host testinde hiç `Npgsql*` kategorisi
/// yoktu). Bu yüzden test süreci, herhangi bir veri kaynağı kurulmadan önce (modül başlatıcısı) Npgsql'in genel
/// günlüğünü buraya bağlar. Yalnız `Npgsql.Command` kategorisi tutulur; kayda isteğin TraceId'si ortam
/// <see cref="Activity"/>'den yazılır (Host'un günlük kapsamı bu günlükleyiciye ulaşmaz). Parametre değerleri
/// günlüğe yazılmaz (Npgsql varsayılanı).
/// </summary>
internal static class NpgsqlGunlugu
{
    internal const string Kategori = "Npgsql.Command";

    internal static ConcurrentQueue<string> Kuyruk { get; } = new();

    [ModuleInitializer]
    internal static void Bagla() =>
        Npgsql.NpgsqlLoggingConfiguration.InitializeLogging(
            LoggerFactory.Create(builder => builder.SetMinimumLevel(LogLevel.Trace).AddProvider(new Saglayici())));

    private sealed class Saglayici : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName) => new Yazici(categoryName);

        public void Dispose()
        {
        }
    }

    private sealed class Yazici(string kategori) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => kategori == Kategori;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (kategori == Kategori && Activity.Current is { } etkinlik)
            {
                Kuyruk.Enqueue($"{logLevel} {kategori} {formatter(state, exception)} | TraceId:{etkinlik.TraceId.ToHexString()}");
            }
        }
    }
}
