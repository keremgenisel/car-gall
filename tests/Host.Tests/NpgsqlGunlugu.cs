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
/// <para>
/// PM kararı (2026-12-01): genel günlük bütün Host takımında açık olduğu için hiçbir şey kurulu bir ölçüm dışında
/// saklanmaz. <see cref="Kur"/> ölçülecek isteklerin TraceId'lerini kurar; yazıcı yalnız kurulu bir TraceId'nin kaydını
/// o ölçümün kuyruğuna koyar, ölçüm bırakılınca (<see cref="Olcum.Dispose"/>) kuyruğu da gider. Kilitsiz
/// (<see cref="ConcurrentDictionary{TKey,TValue}"/> okuması ve <see cref="Interlocked"/>). Süreç sonunda bekleyen ölçüm
/// ve kayıt sayısı ile en yüksek eşzamanlı kayıt sayısı bir kez <see cref="RaporYolu"/>na yazılır (<see cref="Rapor"/>).
/// </para>
/// </summary>
internal static class NpgsqlGunlugu
{
    internal const string Kategori = "Npgsql.Command";

    private static readonly ConcurrentDictionary<string, ConcurrentQueue<string>> Kurulu = new(StringComparer.Ordinal);

    private static int saklanan;
    private static int enYuksek;

    /// <summary>Şu an saklanan kayıt sayısı: kurulu ölçümlerin kuyruklarından sayılır (sayaçtan değil).</summary>
    internal static int Saklanan => Kurulu.Values.Distinct().Sum(kuyruk => kuyruk.Count);

    /// <summary>Kurulu ölçüm (TraceId) sayısı.</summary>
    internal static int KuruluIz => Kurulu.Count;

    /// <summary>Süreç boyunca aynı anda saklanan en yüksek kayıt sayısı.</summary>
    internal static int EnYuksek => Volatile.Read(ref enYuksek);

    internal static string Rapor() => $"NpgsqlGunlugu: kurulu iz {KuruluIz}, saklanan kayıt {Saklanan}, en yüksek eşzamanlı kayıt {EnYuksek}";

    [ModuleInitializer]
    internal static void Bagla()
    {
        Npgsql.NpgsqlLoggingConfiguration.InitializeLogging(
            LoggerFactory.Create(builder => builder.SetMinimumLevel(LogLevel.Trace).AddProvider(new Saglayici())));
        // Test sürecinin çıkıştaki stderr'i `dotnet test` çıktısına ulaşmaz; rapor derleme klasörüne yazılır.
        AppDomain.CurrentDomain.ProcessExit += (_, _) => File.WriteAllText(RaporYolu, Rapor() + Environment.NewLine);
    }

    internal static string RaporYolu => Path.Combine(AppContext.BaseDirectory, "npgsql-gunlugu-rapor.txt");

    /// <summary>Verilen TraceId'lerin sürücü kayıtlarını toplamaya başlar; bırakılınca kayıtlar silinir.</summary>
    internal static Olcum Kur(params string[] izler)
    {
        Olcum olcum = new(izler);
        foreach (string iz in izler)
        {
            if (!Kurulu.TryAdd(iz, olcum.Kuyruk))
            {
                olcum.Dispose();
                throw new InvalidOperationException($"TraceId {iz} zaten kurulu bir ölçümde.");
            }
        }

        return olcum;
    }

    internal sealed class Olcum(string[] izler) : IDisposable
    {
        internal ConcurrentQueue<string> Kuyruk { get; } = new();

        public void Dispose()
        {
            foreach (string iz in izler)
            {
                ((ICollection<KeyValuePair<string, ConcurrentQueue<string>>>)Kurulu).Remove(new(iz, Kuyruk));
            }

            int adet = 0;
            while (Kuyruk.TryDequeue(out _))
            {
                adet++;
            }

            Interlocked.Add(ref saklanan, -adet);
        }
    }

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
            if (kategori != Kategori || Activity.Current is not { } etkinlik)
            {
                return;
            }

            string iz = etkinlik.TraceId.ToHexString();
            if (!Kurulu.TryGetValue(iz, out ConcurrentQueue<string>? kuyruk))
            {
                return;
            }

            kuyruk.Enqueue($"{logLevel} {kategori} {formatter(state, exception)} | TraceId:{iz}");
            int simdi = Interlocked.Increment(ref saklanan);
            int onceki = Volatile.Read(ref enYuksek);
            while (simdi > onceki)
            {
                int gorulen = Interlocked.CompareExchange(ref enYuksek, simdi, onceki);
                if (gorulen == onceki)
                {
                    break;
                }

                onceki = gorulen;
            }
        }
    }
}
