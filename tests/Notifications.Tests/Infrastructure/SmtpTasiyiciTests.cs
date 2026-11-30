using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using CarGallery.Modules.Notifications.Application;
using CarGallery.Modules.Notifications.Contracts.Setup;
using CarGallery.Modules.Notifications.Domain;
using CarGallery.Modules.Notifications.Infrastructure;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace CarGallery.Modules.Notifications.Tests.Infrastructure;

/// <summary>
/// Taşıyıcının SÖZLEŞMESİ: <see cref="INotificationTransport.SendAsync"/> bir
/// <see cref="SendResult"/> DÖNER — fırlatmaz. Sınıflandırma taşıyıcının işidir (R11) ve
/// sınıflandırılamayan bir hata, sınıflandırılmamış bir hatadır.
///
/// <para>Burada sunucuya hiç bağlanılmıyor: adres çözümü bağlantıdan ÖNCE yapılıyor ve
/// sınanan şey tam olarak o aşama.</para>
/// </summary>
public sealed class SmtpTasiyiciTests
{
    /// <summary>
    /// Bozuk alıcı adresi KALICI hatadır: yeniden denemek aynı adresi aynı şekilde
    /// reddedecektir.
    ///
    /// <para>Bu yol teorik değil: 0005'in <c>EmailAddress</c> doğrulaması bilinçli olarak
    /// dardır ve <c>&lt;@ornek.com</c> onu GEÇER — yani public talep formundan buraya
    /// gelebilir.</para>
    /// </summary>
    [Theory(DisplayName = "0009/AC-17: Kalıcı bir hatada — alıcı adresi reddedildiğinde — yeniden deneme yapılmaz; kayıt derhal başarısız işaretlenir")]
    [InlineData("<@ornek.com")]
    [InlineData("ziyaretci@")]
    [InlineData("iki adres@ornek.com, baska@ornek.com")]
    public async Task Doner_KaliciHata_BozukAliciAdresinde(string alici)
    {
        SmtpNotificationTransport tasiyici = new(Secenekler(), NullLogger<SmtpNotificationTransport>.Instance);

        SendResult sonuc = await tasiyici.SendAsync(
            new OutboundMessage(alici, "Konu", "Gövde"),
            CancellationToken.None);

        Assert.Equal(SendFailureKind.Permanent, sonuc.Failure);
        Assert.Equal(NotificationErrors.RecipientRejected, sonuc.Code);
    }

    /// <summary>
    /// `0033` D8, AC-28 — sağlayıcının <c>RCPT TO</c> reddi metni adresi taşır (<c>550 5.1.1 &lt;x@y&gt;: …</c>) ve
    /// MailKit bu metni istisnanın <c>Message</c>'ına koyar. Taşıyıcı istisna nesnesini günlüğe vermez: yakalanan
    /// günlükte (mesaj, şablon argümanları ve istisna zinciri) adres yoktur. Sonuç yine kalıcı başarısızlıktır.
    ///
    /// <para>Pozitif kontrol: aynı yakalayıcı taşıyıcının ret kaydını görür ve sahte sunucu adresi gerçekten
    /// reddetmiştir (sunucunun yazdığı metin adresi taşır).</para>
    /// </summary>
    [Fact(DisplayName = "0033/AC-28: sahte SMTP RCPT TO'yu metninde adres geçen 550 ile reddeder; ileti kalıcı başarısız (recipient_rejected), yakalanan günlükte adres yok")]
    public async Task Reddedilen_AliciAdresiGunlugeDusmez()
    {
        string adres = $"isaret{Guid.NewGuid():N}@ornek.com";
        await using ReddedenSmtp sunucu = ReddedenSmtp.Baslat();
        Yakalayici gunluk = new();
        SmtpNotificationTransport tasiyici = new(Secenekler(sunucu.Port), gunluk);

        SendResult sonuc = await tasiyici.SendAsync(new OutboundMessage(adres, "Konu", "Gövde"), CancellationToken.None);

        Assert.Equal(SendFailureKind.Permanent, sonuc.Failure);
        Assert.Equal(NotificationErrors.RecipientRejected, sonuc.Code);
        Assert.Contains(sunucu.Yazilanlar, satir => satir.Contains(adres, StringComparison.Ordinal));
        string kayit = Assert.Single(gunluk.Kayitlar, kayit => kayit.Contains("550", StringComparison.Ordinal));
        string[] sizan = [.. gunluk.Kayitlar.Where(metin => metin.Contains(adres.Split('@')[0], StringComparison.OrdinalIgnoreCase))];
        Assert.True(sizan.Length == 0, string.Join("\n---\n", sizan));
        Assert.DoesNotContain(adres.Split('@')[0], kayit, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>`0033` D8 — ayrıştırılamayan adres de günlüğe istisna nesnesiyle düşmez; yalnız konum yazılır.</summary>
    [Fact(DisplayName = "0033/D8: ayrıştırılamayan alıcı adresi günlüğe düşmez; kayıt yalnız kararlı alanları taşır")]
    public async Task AyristirilamayanAdres_GunlugeDusmez()
    {
        string isaret = $"isaret{Guid.NewGuid():N}";
        Yakalayici gunluk = new();
        SmtpNotificationTransport tasiyici = new(Secenekler(), gunluk);

        SendResult sonuc = await tasiyici.SendAsync(new OutboundMessage($"{isaret} <@ornek.com", "Konu", "Gövde"), CancellationToken.None);

        Assert.Equal(SendFailureKind.Permanent, sonuc.Failure);
        Assert.NotEmpty(gunluk.Kayitlar);
        Assert.DoesNotContain(gunluk.Kayitlar, metin => metin.Contains(isaret, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Kaydın bütün yüzleri tek metinde: biçimlenmiş mesaj, şablon argümanları, istisna zinciri.</summary>
    private sealed class Yakalayici : ILogger<SmtpNotificationTransport>
    {
        internal ConcurrentQueue<string> Kayitlar { get; } = new();

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            StringBuilder metin = new($"{logLevel} [{eventId.Id}:{eventId.Name}] {formatter(state, exception)} |");
            if (state is IEnumerable<KeyValuePair<string, object?>> ciftler)
            {
                foreach (KeyValuePair<string, object?> cift in ciftler)
                {
                    metin.Append(' ').Append(cift.Key).Append('=').Append(cift.Value);
                }
            }

            for (Exception? hata = exception; hata is not null; hata = hata.InnerException)
            {
                metin.Append(" | ").Append(hata);
            }

            Kayitlar.Enqueue(metin.ToString());
        }
    }

    /// <summary>
    /// Yalnız bu test için en küçük SMTP sunucusu: selamlar, <c>AUTH PLAIN</c>'i kabul eder, <c>RCPT TO</c>'yu
    /// adresi metninde taşıyan <c>550</c> ile reddeder (çoğu gerçek sağlayıcının biçimi).
    /// </summary>
    private sealed class ReddedenSmtp : IAsyncDisposable
    {
        private readonly TcpListener dinleyici = new(IPAddress.Loopback, 0);
        private readonly CancellationTokenSource iptal = new();
        private Task? dongu;

        internal ConcurrentQueue<string> Yazilanlar { get; } = new();

        internal int Port => ((IPEndPoint)dinleyici.LocalEndpoint).Port;

        internal static ReddedenSmtp Baslat()
        {
            ReddedenSmtp sunucu = new();
            sunucu.dinleyici.Start();
            sunucu.dongu = sunucu.DinleAsync();
            return sunucu;
        }

        private async Task DinleAsync()
        {
            try
            {
                using TcpClient istemci = await dinleyici.AcceptTcpClientAsync(iptal.Token);
                await using NetworkStream akis = istemci.GetStream();
                using StreamReader okuyucu = new(akis, Encoding.ASCII);
                await using StreamWriter yazici = new(akis, Encoding.ASCII) { NewLine = "\r\n", AutoFlush = true };

                await YazAsync(yazici, "220 sahte.ornek ESMTP");
                while (await okuyucu.ReadLineAsync(iptal.Token) is { } satir)
                {
                    string komut = satir.ToUpperInvariant();
                    if (komut.StartsWith("EHLO", StringComparison.Ordinal))
                    {
                        await YazAsync(yazici, "250-sahte.ornek");
                        await YazAsync(yazici, "250 AUTH PLAIN");
                    }
                    else if (komut.StartsWith("AUTH", StringComparison.Ordinal))
                    {
                        await YazAsync(yazici, "235 2.7.0 Authentication successful");
                    }
                    else if (komut.StartsWith("MAIL FROM", StringComparison.Ordinal))
                    {
                        await YazAsync(yazici, "250 2.1.0 Ok");
                    }
                    else if (komut.StartsWith("RCPT TO", StringComparison.Ordinal))
                    {
                        string alici = satir[(satir.IndexOf('<', StringComparison.Ordinal) + 1)..satir.IndexOf('>', StringComparison.Ordinal)];
                        await YazAsync(yazici, $"550 5.1.1 <{alici}>: Recipient address rejected: User unknown");
                    }
                    else if (komut.StartsWith("QUIT", StringComparison.Ordinal))
                    {
                        await YazAsync(yazici, "221 2.0.0 Bye");
                        return;
                    }
                    else
                    {
                        await YazAsync(yazici, "250 2.0.0 Ok");
                    }
                }
            }
            catch (Exception hata) when (hata is OperationCanceledException or IOException or SocketException)
            {
                // Taşıyıcı bağlantıyı kapattı ya da test bitti.
            }
        }

        private async Task YazAsync(StreamWriter yazici, string satir)
        {
            Yazilanlar.Enqueue(satir);
            await yazici.WriteLineAsync(satir);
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

    private static NotificationsOptions Secenekler(int port = 1) => NotificationsOptions.Create(new NotificationsSetup(
        ConnectionString: "yok",
        DefaultLocale: "tr",
        SetupNotificationAddress: "galeri@ornek.com",
        PublicBaseUrl: "https://ornek.com",
        SenderAddress: "bildirim@ornek.com",
        SmtpHost: "localhost",
        SmtpPort: port,
        SmtpUser: "kullanici",
        SmtpPassword: "sir",
        SmtpUseStartTls: false,
        MaximumAttempts: 3,
        RetryBaseSeconds: 10,
        SendTimeoutSeconds: 10)).Value;
}
