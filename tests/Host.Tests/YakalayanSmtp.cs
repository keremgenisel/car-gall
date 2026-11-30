using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace CarGallery.Host.Tests;

/// <summary>
/// `0033` AC-25, AC-26 — her iletiyi kabul eden ve kaydeden en küçük SMTP sunucusu. Taşıyıcı Host.Tests'e kapalı
/// (internal); ölçü onun yerine taşıyıcının GERÇEKTEN gönderdiğinde durur: alıcı (<c>RCPT TO</c>) ve gövde
/// (<c>DATA</c>). Ziyaretçi adresi alıcılarda yoksa taşıyıcı o ileti için çağrılmamıştır.
/// </summary>
internal sealed class YakalayanSmtp : IAsyncDisposable
{
    private readonly TcpListener dinleyici = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource iptal = new();
    private Task? dongu;

    internal ConcurrentQueue<string> Alicilar { get; } = new();

    internal ConcurrentQueue<string> Govdeler { get; } = new();

    internal int Port => ((IPEndPoint)dinleyici.LocalEndpoint).Port;

    internal static YakalayanSmtp Baslat()
    {
        YakalayanSmtp sunucu = new();
        sunucu.dinleyici.Start();
        sunucu.dongu = sunucu.KabulEtAsync();
        return sunucu;
    }

    private async Task KabulEtAsync()
    {
        List<Task> baglantilar = [];
        try
        {
            while (!iptal.IsCancellationRequested)
            {
                TcpClient istemci = await dinleyici.AcceptTcpClientAsync(iptal.Token);
                baglantilar.Add(KonusAsync(istemci));
            }
        }
        catch (OperationCanceledException)
        {
            // Test bitti.
        }

        await Task.WhenAll(baglantilar);
    }

    private async Task KonusAsync(TcpClient istemci)
    {
        try
        {
            using (istemci)
            {
                await using NetworkStream akis = istemci.GetStream();
                using StreamReader okuyucu = new(akis, Encoding.UTF8);
                await using StreamWriter yazici = new(akis, new UTF8Encoding(false)) { NewLine = "\r\n", AutoFlush = true };

                await yazici.WriteLineAsync("220 yakalayan.ornek ESMTP");
                while (await okuyucu.ReadLineAsync(iptal.Token) is { } satir)
                {
                    string komut = satir.ToUpperInvariant();
                    if (komut.StartsWith("EHLO", StringComparison.Ordinal))
                    {
                        await yazici.WriteLineAsync("250-yakalayan.ornek");
                        await yazici.WriteLineAsync("250-8BITMIME");
                        await yazici.WriteLineAsync("250 AUTH PLAIN");
                    }
                    else if (komut.StartsWith("AUTH", StringComparison.Ordinal))
                    {
                        await yazici.WriteLineAsync("235 2.7.0 Authentication successful");
                    }
                    else if (komut.StartsWith("RCPT TO", StringComparison.Ordinal))
                    {
                        Alicilar.Enqueue(satir);
                        await yazici.WriteLineAsync("250 2.1.5 Ok");
                    }
                    else if (komut == "DATA")
                    {
                        await yazici.WriteLineAsync("354 End data with <CR><LF>.<CR><LF>");
                        StringBuilder govde = new();
                        while (await okuyucu.ReadLineAsync(iptal.Token) is { } veri && veri != ".")
                        {
                            govde.AppendLine(veri);
                        }

                        Govdeler.Enqueue(govde.ToString());
                        await yazici.WriteLineAsync("250 2.0.0 Ok: queued");
                    }
                    else if (komut.StartsWith("QUIT", StringComparison.Ordinal))
                    {
                        await yazici.WriteLineAsync("221 2.0.0 Bye");
                        return;
                    }
                    else
                    {
                        await yazici.WriteLineAsync("250 2.0.0 Ok");
                    }
                }
            }
        }
        catch (Exception hata) when (hata is OperationCanceledException or IOException or SocketException)
        {
            // Bağlantı kapandı ya da test bitti.
        }
    }

    public async ValueTask DisposeAsync()
    {
        await iptal.CancelAsync();
        dinleyici.Stop();
        if (dongu is not null)
        {
            await dongu;
        }

        iptal.Dispose();
    }
}
