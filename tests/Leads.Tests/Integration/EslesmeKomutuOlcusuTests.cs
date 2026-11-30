// EF major upgrade'inde ilk kırılacak yer; kırılırsa ölçüyü yeniden kur, gevşetme.
//
// `0033` AC-24, AC-57 (Proje Yöneticisi şartı P3, P4) — eşleşme komutunun YAPISAL ölçüsü. EF'in iç API'si
// (`IQueryTranslationPostprocessorFactory`, `SelectExpression`) yalnız bu dosyada kullanılır; EF1001 uyarısı yalnız
// burada kapatılır.
#pragma warning disable EF1001

using System.Collections.Concurrent;
using System.Data.Common;
using System.Linq.Expressions;
using CarGallery.Modules.Leads.Application.Admin;
using CarGallery.Modules.Leads.Domain;
using CarGallery.Modules.Leads.Infrastructure;
using CarGallery.Modules.VehicleCatalog.Contracts.Listings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;
using Npgsql.EntityFrameworkCore.PostgreSQL.Query.Internal;

namespace CarGallery.Modules.Leads.Tests.Integration;

/// <summary>
/// `0033` D21 — eşleşme komutu kişisel kolonları YALNIZ KOŞULDA kullanır, hiçbir <c>SELECT</c> listesinde (en dıştaki
/// sorgu, türetilmiş tablo, skaler alt sorgu, <c>EXISTS</c>) seçmez; tek değer parametresi kaynak kimliğidir.
///
/// <para><b>Ölçü yapısaldır</b> (0030 dersi: dize araması olağan biçimi kaçırır). Ölçü bağlamında EF'in çeviri son
/// işlemcisi sarılır ve SON <c>SelectExpression</c> yakalanır; ağacın her <c>SelectExpression</c>'ının projeksiyonu
/// gezilir. Parametreler <c>DbCommandInterceptor</c> ile komutun kendisinden okunur.</para>
///
/// <para><b>Sessiz yeşil yok</b> (P3 (a)): sarmalayıcı kaç kez çağrıldığını sayar. Etiketli komut için çağrı sayısı 0
/// ise ölçü KIRMIZIDIR: EF sarmalayıcıyı çağırmayı bırakırsa (sürüm yükseltmesi) ölçü kendiliğinden yeşil kalmaz.
/// Sorgu önbelleği ölçüyü atlatmasın diye ölçü bağlamı iç hizmet sağlayıcısını önbelleğe almaz.</para>
/// </summary>
[Collection(LeadsDatabaseCollection.Name)]
public sealed class EslesmeKomutuOlcusuTests(LeadsDatabase database)
{
    private static readonly string[] KisiselKolonlar = ["full_name", "phone", "email", "message"];

    [Fact(DisplayName = "0033/AC-24, AC-57: gerçek eşleşme komutu kişisel kolonu hiçbir SELECT listesinde seçmez; tek Guid parametresi kaynak kimliği, dize parametresi yok, tamsayı parametreleri ≤ 20; ölçü komutu gerçekten gördü")]
    public async Task GercekKomut_Temiz()
    {
        await database.ResetAsync();
        Guid kaynak = await KaydetAsync("kaynak@ornek.com", "+905321110001");
        Guid ilgili = await KaydetAsync("KAYNAK@ornek.com", "+905321110002");

        Olcum olcum = new();
        LeadAdminDetailDto? detay;
        await using (LeadsDbContext context = OlcuBaglami(olcum))
        {
            detay = await new LeadAdminQueries(context, new AracYok()).FindAsync(kaynak, CancellationToken.None);
        }

        // Pozitif kontrol: eşleşme gerçekten koştu ve ilgili talebi buldu.
        Assert.NotNull(detay);
        Assert.Equal([ilgili], detay.RelatedLeads.Select(oge => oge.Id));

        Assert.Empty(olcum.ProjeksiyonBulgulari(LeadAdminQueries.RelatedLeadsTag));
        Assert.Empty(olcum.ParametreBulgulari(LeadAdminQueries.RelatedLeadsTag, kaynak));
    }

    /// <summary>
    /// P3 (c) — B9'un üç biçimi ve DEV'in üç biçimi: kırmızı beklenenler ölçüde bulgu üretir; yalnız koşulda kişisel
    /// kolon taşıyan biçim temiz.
    /// </summary>
    [Fact(DisplayName = "0033/AC-24 (pozitif kontrol, B9 + DEV, 19 biçim): türetilmiş tablo, en dış projeksiyon, skaler alt sorgu, CASE, fonksiyon, GROUP BY anahtarı, UNION, birleştirme, alt dize, COALESCE, MAX ve projeksiyonda karşılaştırma yakalanır; yalnız koşulda, sıralamada, JOIN ON'da ve sayımda email geçen komut temiz")]
    public async Task Projeksiyon_Bicimleri()
    {
        await database.ResetAsync();
        await KaydetAsync("bicim@ornek.com", "+905321110003");
        const string Etiket = "0033 olcu-bicim";

        (string Ad, bool Kirmizi, Func<LeadsDbContext, Task> Sorgu)[] bicimler =
        [
            ("B9-1 türetilmiş tabloda SELECT l0.email", true, c => c.Leads.Select(l => new { l.Id, l.Contact.Email }).Distinct().Select(x => x.Id).TagWith(Etiket).ToListAsync()),
            ("B9-2 en dış projeksiyonda email", true, c => c.Leads.Select(l => l.Contact.Email).TagWith(Etiket).ToListAsync()),
            ("B9-3 yalnız koşulda email (temiz)", false, c => c.Leads.Where(l => l.Contact.Email != null && l.Contact.Email.ToLower() == "bicim@ornek.com").Select(l => l.Id).TagWith(Etiket).ToListAsync()),
            ("DEV-1 skaler alt sorgu email seçer", true, c => c.Leads.Select(l => new { l.Id, Diger = c.Leads.Where(o => o.Id != l.Id).Select(o => o.Contact.Email).FirstOrDefault() }).TagWith(Etiket).ToListAsync()),
            ("DEV-2 CASE içinde telefon", true, c => c.Leads.Select(l => l.Contact.Phone == null ? "yok" : l.Contact.Phone).TagWith(Etiket).ToListAsync()),
            ("DEV-3 fonksiyon içinde ad (uzunluk)", true, c => c.Leads.Select(l => new { l.Id, Uzunluk = l.Contact.FullName!.Length }).TagWith(Etiket).ToListAsync()),
            ("DEV-4 türetilmiş tabloda mesaj, dışta yalnız kimlik", true, c => c.Leads.Select(l => new { l.Id, l.Contact.Message }).Distinct().OrderBy(x => x.Id).Select(x => x.Id).TagWith(Etiket).ToListAsync()),
            ("DEV-5 EXISTS koşulunda email (temiz)", false, c => c.Leads.Where(l => c.Leads.Any(o => o.Id != l.Id && o.Contact.Email == l.Contact.Email)).Select(l => l.Id).TagWith(Etiket).ToListAsync()),
            ("DEV-6 GROUP BY email, anahtar seçilir", true, c => c.Leads.GroupBy(l => l.Contact.Email).Select(g => g.Key).TagWith(Etiket).ToListAsync()),
            ("DEV-7 ORDER BY email, yalnız kimlik (temiz)", false, c => c.Leads.OrderBy(l => l.Contact.Email).Select(l => l.Id).TagWith(Etiket).ToListAsync()),
            ("DEV-8 projeksiyonda eşitlik karşılaştırması", true, c => c.Leads.Select(l => new { l.Id, Ayni = l.Contact.Email == "bicim@ornek.com" }).TagWith(Etiket).ToListAsync()),
            ("DEV-9 projeksiyonda IS NOT NULL", true, c => c.Leads.Select(l => new { l.Id, Var = l.Contact.Phone != null }).TagWith(Etiket).ToListAsync()),
            ("DEV-10 iki projeksiyonun birleşimi (UNION)", true, c => c.Leads.Select(l => l.Contact.Email).Union(c.Leads.Select(l => l.Contact.Phone)).TagWith(Etiket).ToListAsync()),
            ("DEV-11 JOIN ON email, yalnız kimlikler (temiz)", false, c => (from a in c.Leads join b in c.Leads on a.Contact.Email equals b.Contact.Email where a.Id != b.Id select new { A = a.Id, B = b.Id }).TagWith(Etiket).ToListAsync()),
            ("DEV-12 ad + telefon birleştirme", true, c => c.Leads.Select(l => l.Contact.FullName + " " + l.Contact.Phone).TagWith(Etiket).ToListAsync()),
            ("DEV-13 email'in alt dizesi", true, c => c.Leads.Select(l => l.Contact.Email!.Substring(0, 3)).TagWith(Etiket).ToListAsync()),
            ("DEV-14 COALESCE(phone, email)", true, c => c.Leads.Select(l => l.Contact.Phone ?? l.Contact.Email).TagWith(Etiket).ToListAsync()),
            ("DEV-15 email koşullu sayım (temiz)", false, c => c.Leads.TagWith(Etiket).CountAsync(l => l.Contact.Email != null && l.Contact.Email.ToLower() == "x")),
            ("DEV-16 MAX(email)", true, c => c.Leads.TagWith(Etiket).MaxAsync(l => l.Contact.Email)),
        ];

        foreach ((string ad, bool kirmizi, Func<LeadsDbContext, Task> sorgu) in bicimler)
        {
            Olcum olcum = new();
            await using (LeadsDbContext context = OlcuBaglami(olcum))
            {
                await sorgu(context);
            }

            string[] bulgular = [.. olcum.ProjeksiyonBulgulari(Etiket)];
            Assert.True(kirmizi == bulgular.Length > 0, $"{ad}: beklenen {(kirmizi ? "kırmızı" : "temiz")}; {string.Join(" / ", bulgular)}");
        }
    }

    /// <summary>
    /// QA 2 BULGU-2 — S0–S5: ham SQL'li biçimler (`FromSqlRaw`, `Database.SqlQuery`) "ölçülemiyor" diye kırmızı; LINQ
    /// biçimleri projeksiyonla, S5 ayrıca parametre kuralıyla kırmızı. Hepsi aynı ölçü bağlamı ve etiketle koşar.
    /// </summary>
    [Fact(DisplayName = "0033/AC-24, AC-57 (QA 2 S0–S5): en dış projeksiyonda email ve Contact (LINQ) kırmızı; SqlQuery, FromSqlRaw ve JOIN'li FromSqlRaw 'ham SQL ölçülemiyor' diye kırmızı; e-postayı parametre geçen SqlQuery parametre ölçüsünde de kırmızı")]
    public async Task HamSql_Bicimleri()
    {
        await database.ResetAsync();
        Guid kaynak = await KaydetAsync("ham@ornek.com", "+905321110006");
        const string Etiket = "0033 olcu-ham";
        string eposta = "ham@ornek.com";

        (string Ad, Func<LeadsDbContext, Task> Sorgu, bool ParametreKirmizi)[] bicimler =
        [
            ("S0 en dış projeksiyonda email (LINQ)", c => c.Leads.Select(l => l.Contact.Email).TagWith(Etiket).ToListAsync(), false),
            ("S1 Database.SqlQuery email seçer", c => c.Database.SqlQuery<HamSatir>($"SELECT l.id AS \"Id\", l.email AS \"Eposta\" FROM leads.leads l").TagWith(Etiket).ToListAsync(), false),
            ("S2 FromSqlRaw SELECT *, dışta kimlik", c => c.Leads.FromSqlRaw("SELECT * FROM leads.leads").Select(l => l.Id).TagWith(Etiket).ToListAsync(), false),
            ("S3 Contact bütünüyle seçilir (LINQ)", c => c.Leads.Select(l => l.Contact).TagWith(Etiket).ToListAsync(), false),
            ("S4 FromSqlRaw içinde türetilmiş tabloda email", c => c.Leads.FromSqlRaw("SELECT l.* FROM leads.leads l JOIN (SELECT id, email AS e FROM leads.leads) b ON b.id = l.id").Select(l => l.Id).TagWith(Etiket).ToListAsync(), false),
            ("S5 SqlQuery, e-posta parametre", c => c.Database.SqlQuery<Guid>($"SELECT id AS \"Value\" FROM leads.leads WHERE email = {eposta}").TagWith(Etiket).ToListAsync(), true),
        ];

        foreach ((string ad, Func<LeadsDbContext, Task> sorgu, bool parametreKirmizi) in bicimler)
        {
            Olcum olcum = new();
            await using (LeadsDbContext context = OlcuBaglami(olcum))
            {
                await sorgu(context);
            }

            string[] bulgular = [.. olcum.ProjeksiyonBulgulari(Etiket)];
            Assert.True(bulgular.Length > 0 && !bulgular.Any(b => b.Contains("görülmedi", StringComparison.Ordinal)), $"{ad}: beklenen kırmızı (görülerek); {string.Join(" / ", bulgular)}");
            if (parametreKirmizi)
            {
                Assert.Contains(olcum.ParametreBulgulari(Etiket, kaynak), b => b.Contains("izin verilmeyen parametre", StringComparison.Ordinal));
            }
        }
    }

    private sealed record HamSatir(Guid Id, string? Eposta);

    /// <summary>
    /// QA 2 yeniden denetim — V1–V3: kişisel kolonu kendi İÇİNDE seçen kaynaklar, kolonu başka adla (<c>k</c>) dışarı
    /// verir; projeksiyon ölçüsü adı tanımaz. Tablo kaynağı izin listesi onları "ölçülemiyor" diye kırmızı yapar. Görünüm
    /// ve fonksiyon veritabanında gerçekten vardır (komut koşar, e-posta belleğe okunur).
    /// </summary>
    [Fact(DisplayName = "0033/AC-24, AC-57 (QA 2 V1–V3): ToView görünümü, HasDbFunction tablo değerli fonksiyonu ve ToSqlQuery, e-postayı başka adla seçse de 'ölçülemiyor' diye kırmızı; yalnız leads.leads'e bakan eşi temiz")]
    public async Task TabloKaynagi_Bicimleri()
    {
        await database.ResetAsync();
        await KaydetAsync("kaynak-v@ornek.com", "+905321110007");
        const string Etiket = "0033 olcu-kaynak";
        await using (LeadsDbContext kur = database.CreateContext())
        {
            await kur.Database.ExecuteSqlRawAsync(
                "CREATE OR REPLACE VIEW leads.olcu_gorunum AS SELECT id, email AS k FROM leads.leads; "
                + "CREATE OR REPLACE FUNCTION leads.olcu_fonksiyon() RETURNS TABLE(id uuid, k text) LANGUAGE sql AS 'SELECT id, email FROM leads.leads';");
        }

        try
        {
            (string Ad, bool Kirmizi, Func<LeadsDbContext, Task> Sorgu)[] bicimler =
            [
                ("V1 ToView görünümü, e-posta k adıyla", true, c => c.Set<GorunumSatiri>().Select(g => g.K).TagWith(Etiket).ToListAsync()),
                ("V2 HasDbFunction tablo değerli fonksiyon", true, c => c.FromExpression(() => OlcuFonksiyonu()).Select(f => f.K).TagWith(Etiket).ToListAsync()),
                ("V3 ToSqlQuery", true, c => c.Set<SorguSatiri>().Select(q => q.K).TagWith(Etiket).ToListAsync()),
                ("yalnız leads.leads, kimlik (temiz)", false, c => c.Leads.Select(l => l.Id).TagWith(Etiket).ToListAsync()),
            ];

            foreach ((string ad, bool kirmizi, Func<LeadsDbContext, Task> sorgu) in bicimler)
            {
                Olcum olcum = new();
                await using (LeadsDbContext context = OlcuBaglami(olcum, genisModel: true))
                {
                    await sorgu(context);
                }

                string[] bulgular = [.. olcum.ProjeksiyonBulgulari(Etiket)];
                Assert.True(
                    kirmizi ? bulgular.Length > 0 && bulgular.All(b => b.Contains("ölçülemiyor", StringComparison.Ordinal)) : bulgular.Length == 0,
                    $"{ad}: beklenen {(kirmizi ? "kırmızı (ölçülemiyor)" : "temiz")}; {string.Join(" / ", bulgular)}");
            }
        }
        finally
        {
            await using LeadsDbContext sil = database.CreateContext();
            await sil.Database.ExecuteSqlRawAsync("DROP VIEW IF EXISTS leads.olcu_gorunum; DROP FUNCTION IF EXISTS leads.olcu_fonksiyon();");
        }
    }

    /// <summary>V2'nin fonksiyonu; yalnız sorgu ağacında anlamı var.</summary>
    public static IQueryable<FonksiyonSatiri> OlcuFonksiyonu() => throw new NotSupportedException();

    public sealed class GorunumSatiri
    {
        public Guid Id { get; set; }

        public string? K { get; set; }
    }

    public sealed class FonksiyonSatiri
    {
        public Guid Id { get; set; }

        public string? K { get; set; }
    }

    public sealed class SorguSatiri
    {
        public Guid Id { get; set; }

        public string? K { get; set; }
    }

    /// <summary>V1–V3 için ölçü bağlamının modeline üç kaynak ekler; düz modelin tabloları (izin listesi) değişmez.</summary>
    private sealed class GenisModel(ModelCustomizerDependencies bagimliliklar) : RelationalModelCustomizer(bagimliliklar)
    {
        public override void Customize(ModelBuilder modelBuilder, DbContext context)
        {
            base.Customize(modelBuilder, context);
            modelBuilder.Entity<GorunumSatiri>(e =>
            {
                e.HasNoKey().ToView("olcu_gorunum", "leads");
                e.Property(x => x.Id).HasColumnName("id");
                e.Property(x => x.K).HasColumnName("k");
            });
            modelBuilder.Entity<FonksiyonSatiri>(e =>
            {
                e.HasNoKey().ToTable((string?)null);
                e.Property(x => x.Id).HasColumnName("id");
                e.Property(x => x.K).HasColumnName("k");
            });
            modelBuilder.HasDbFunction(typeof(EslesmeKomutuOlcusuTests).GetMethod(nameof(OlcuFonksiyonu))!).HasName("olcu_fonksiyon").HasSchema("leads");
            modelBuilder.Entity<SorguSatiri>(e =>
            {
                e.HasNoKey().ToSqlQuery("SELECT id, email AS k FROM leads.leads");
                e.Property(x => x.Id).HasColumnName("id");
                e.Property(x => x.K).HasColumnName("k");
            });
        }
    }

    /// <summary>P4 — parametre kuralının pozitif kontrolü: dize parametresi ve yabancı Guid kırmızı; eşi temiz.</summary>
    [Fact(DisplayName = "0033/AC-57 (pozitif kontrol): e-postayı parametre olarak geçiren komut ve kaynak olmayan Guid parametresi yakalanır; yalnız kaynak kimliği ve 20'lik sınır taşıyan komut temiz")]
    public async Task Parametre_Bicimleri()
    {
        await database.ResetAsync();
        Guid kaynak = await KaydetAsync("param@ornek.com", "+905321110004");
        const string Etiket = "0033 olcu-param";
        string eposta = "param@ornek.com";
        Guid yabanci = Guid.NewGuid();
        LeadId kaynakKimligi = new(kaynak);
        LeadId yabanciKimlik = new(yabanci);

        (string Ad, bool Kirmizi, Func<LeadsDbContext, Task> Sorgu)[] bicimler =
        [
            ("e-posta parametre", true, c => c.Leads.Where(l => l.Contact.Email == eposta).Select(l => l.Id).TagWith(Etiket).ToListAsync()),
            ("kaynak olmayan Guid", true, c => c.Leads.Where(l => l.Id == yabanciKimlik).Select(l => l.Id).TagWith(Etiket).ToListAsync()),
            ("yalnız kaynak ve sınır (temiz)", false, c => c.Leads.Where(l => l.Id == kaynakKimligi).Select(l => l.Id).Take(20).TagWith(Etiket).ToListAsync()),
        ];

        foreach ((string ad, bool kirmizi, Func<LeadsDbContext, Task> sorgu) in bicimler)
        {
            Olcum olcum = new();
            await using (LeadsDbContext context = OlcuBaglami(olcum))
            {
                await sorgu(context);
            }

            string[] bulgular = [.. olcum.ParametreBulgulari(Etiket, kaynak)];
            Assert.True(kirmizi == bulgular.Length > 0, $"{ad}: beklenen {(kirmizi ? "kırmızı" : "temiz")}; {string.Join(" / ", bulgular)}");
        }
    }

    /// <summary>P3 (a) — etiketli komut hiç görülmezse ölçü kırmızıdır (silinmiş kaynakta eşleşme komutu çalışmaz: AC-23).</summary>
    [Fact(DisplayName = "0033/AC-23, AC-24 (P3 a): silinmiş kaynakta eşleşme komutu çalışmaz; ölçü bunu 'görülmedi' diye kırmızı bildirir, sessizce temiz demez")]
    public async Task Gorulmeyen_Kirmizi()
    {
        await database.ResetAsync();
        Guid kaynak = await KaydetAsync("silinen@ornek.com", "+905321110005");
        await using (LeadsDbContext silme = database.CreateContext())
        {
            Lead talep = await silme.Leads.SingleAsync(l => l.Id == new LeadId(kaynak));
            Assert.True(talep.Anonymize(Guid.NewGuid(), DateTimeOffset.UtcNow).IsSuccess);
            await silme.SaveChangesAsync();
        }

        Olcum olcum = new();
        await using (LeadsDbContext context = OlcuBaglami(olcum))
        {
            LeadAdminDetailDto? detay = await new LeadAdminQueries(context, new AracYok()).FindAsync(kaynak, CancellationToken.None);
            Assert.Empty(detay!.RelatedLeads);
        }

        Assert.Equal(0, olcum.CagriSayisi(LeadAdminQueries.RelatedLeadsTag));
        Assert.Contains(olcum.ProjeksiyonBulgulari(LeadAdminQueries.RelatedLeadsTag), bulgu => bulgu.Contains("görülmedi", StringComparison.Ordinal));
        Assert.Contains(olcum.ParametreBulgulari(LeadAdminQueries.RelatedLeadsTag, kaynak), bulgu => bulgu.Contains("görülmedi", StringComparison.Ordinal));
    }

    private LeadsDbContext OlcuBaglami(Olcum olcum, bool genisModel = false)
    {
        DbContextOptionsBuilder<LeadsDbContext> builder = new();
        if (genisModel)
        {
            builder.ReplaceService<IModelCustomizer, GenisModel>();
        }

        builder.UseNpgsql(database.ConnectionString, npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", LeadsDbContext.Schema))
            .ReplaceService<IQueryTranslationPostprocessorFactory, YakalayanSonIslemciFabrikasi>()
            .AddInterceptors(new KomutYakalayici(olcum))
            .EnableServiceProviderCaching(false)
            .ConfigureWarnings(uyari => uyari.Ignore(CoreEventId.ManyServiceProvidersCreatedWarning));
        Olcum.Gecerli.Value = olcum;
        return new LeadsDbContext(builder.Options);
    }

    private async Task<Guid> KaydetAsync(string eposta, string telefon)
    {
        Lead talep = new LeadBuilder()
            .Ad("Ölçü Adı")
            .Telefon(telefon)
            .Eposta(eposta)
            .Mesaj("ölçü")
            .IdempotentlikAnahtari(Guid.NewGuid().ToString("N"))
            .Olustur()
            .Value;
        await using LeadsDbContext context = database.CreateContext();
        context.Leads.Add(talep);
        await context.SaveChangesAsync();
        return talep.Id.Value;
    }

    /// <summary>Bir ölçünün kaydı: yakalanan son <c>SelectExpression</c>'lar ve komutlar (etiketiyle).</summary>
    private sealed class Olcum
    {
        internal static readonly AsyncLocal<Olcum?> Gecerli = new();

        internal ConcurrentQueue<SelectExpression> Secimler { get; } = new();

        internal ConcurrentQueue<(string Metin, (string Ad, object? Deger)[] Parametreler)> Komutlar { get; } = new();

        internal int CagriSayisi(string etiket) => Secimler.Count(secim => secim.Tags.Contains(etiket));

        internal IEnumerable<string> ProjeksiyonBulgulari(string etiket)
        {
            SelectExpression[] secimler = [.. Secimler.Where(secim => secim.Tags.Contains(etiket))];
            if (secimler.Length == 0)
            {
                return [$"'{etiket}' etiketli komut ölçüde görülmedi (çağrı sayısı 0): ölçü kanıt üretmedi"];
            }

            return secimler.SelectMany(ProjeksiyonGezgini.Bulgular);
        }

        internal IEnumerable<string> ParametreBulgulari(string etiket, Guid kaynak)
        {
            (string Metin, (string Ad, object? Deger)[] Parametreler)[] komutlar = [.. Komutlar.Where(komut => komut.Metin.Contains($"-- {etiket}", StringComparison.Ordinal))];
            if (komutlar.Length == 0)
            {
                return [$"'{etiket}' etiketli komut görülmedi (çağrı sayısı 0): ölçü kanıt üretmedi"];
            }

            List<string> bulgular = [];
            foreach ((_, (string Ad, object? Deger)[] parametreler) in komutlar)
            {
                (string Ad, object? Deger)[] guidler = [.. parametreler.Where(p => p.Deger is Guid)];
                if (guidler.Length != 1 || !Equals(guidler[0].Deger, kaynak))
                {
                    bulgular.Add($"Guid parametreleri yalnız kaynak kimliği olmalı: {string.Join(", ", guidler.Select(p => p.Ad))}");
                }

                bulgular.AddRange(parametreler
                    .Where(p => p.Deger is not Guid && !(p.Deger is int sayi && sayi <= LeadAdminQueries.RelatedLimit))
                    .Select(p => $"izin verilmeyen parametre {p.Ad} ({p.Deger?.GetType().Name ?? "null"})"));
            }

            return bulgular;
        }
    }

    /// <summary>Her <c>SelectExpression</c>'ın projeksiyonunda kişisel kolon arar; koşullar (WHERE, JOIN ON) serbest.</summary>
    private sealed class ProjeksiyonGezgini : ExpressionVisitor
    {
        /// <summary>Modülün gerçek tabloları; ölçü bağlamının (genişletilmiş olabilen) modelinden DEĞİL, düz bağlamdan.</summary>
        private static readonly Lazy<HashSet<(string?, string)>> IzinliTablolar = new(() =>
        {
            using LeadsDbContext duz = new(new DbContextOptionsBuilder<LeadsDbContext>().UseNpgsql("Host=olcu-baglanmaz").Options);
            return [.. duz.Model.GetRelationalModel().Tables.Select(tablo => (tablo.Schema, tablo.Name))];
        });

        private readonly List<string> bulgular = [];

        internal static IEnumerable<string> Bulgular(SelectExpression secim)
        {
            ProjeksiyonGezgini gezgin = new();
            gezgin.Visit(secim);
            return gezgin.bulgular;
        }

        protected override Expression VisitExtension(Expression node)
        {
            // QA 2 BULGU-2 — ham SQL'in projeksiyonu ağaçta görünmez (`FromSqlRaw`, `Database.SqlQuery`): ölçü onu
            // temiz SAYMAZ.
            // QA 2 yeniden denetim (V1–V3) — tablo kaynağı izin listesi: yalnız modülün GERÇEK tabloları (`leads.leads`,
            // `leads.outbox_messages`) gezilebilir. Görünüm (`ToView`), tablo değerli fonksiyon (`HasDbFunction`), ham SQL
            // (`FromSqlRaw`, `ToSqlQuery`) ve tanınmayan her kaynak kişisel kolonu kendi içinde seçebilir; ölçü onları
            // temiz SAYMAZ.
            switch (node)
            {
                case FromSqlExpression:
                    bulgular.Add("ham SQL ölçülemiyor (FromSqlExpression): projeksiyonu yapısal olarak gezilemez");
                    break;
                case TableValuedFunctionExpression fonksiyon:
                    bulgular.Add($"tablo değerli fonksiyon ölçülemiyor ({fonksiyon.Schema}.{fonksiyon.Name}): gövdesi yapısal olarak gezilemez");
                    break;
                case TableExpression tablo when !(tablo.Table is ITable && IzinliTablolar.Value.Contains((tablo.Table.Schema, tablo.Table.Name))):
                    bulgular.Add($"izin listesinde olmayan tablo kaynağı ölçülemiyor ({tablo.Table.GetType().Name} {tablo.Table.Schema}.{tablo.Table.Name})");
                    break;
                case TableExpressionBase kaynak when kaynak is not (SelectExpression or TableExpression or JoinExpressionBase or SetOperationBase):
                    bulgular.Add($"tanınmayan tablo kaynağı ölçülemiyor ({kaynak.GetType().Name})");
                    break;
            }

            if (node is SelectExpression secim)
            {
                foreach (ProjectionExpression projeksiyon in secim.Projection)
                {
                    foreach (ColumnExpression kolon in KolonToplayici.Topla(projeksiyon.Expression))
                    {
                        if (KisiselKolonlar.Contains(kolon.Name, StringComparer.Ordinal))
                        {
                            bulgular.Add($"SELECT listesinde kişisel kolon {kolon.TableAlias}.{kolon.Name} (projeksiyon '{projeksiyon.Alias}')");
                        }
                    }
                }
            }

            return base.VisitExtension(node);
        }
    }

    /// <summary>Bir projeksiyon ifadesindeki kolonlar; alt sorgunun İÇİNE girmez (onun projeksiyonu kendi yerinde ölçülür).</summary>
    private sealed class KolonToplayici : ExpressionVisitor
    {
        private readonly List<ColumnExpression> kolonlar = [];

        internal static IEnumerable<ColumnExpression> Topla(Expression ifade)
        {
            KolonToplayici toplayici = new();
            toplayici.Visit(ifade);
            return toplayici.kolonlar;
        }

        protected override Expression VisitExtension(Expression node)
        {
            switch (node)
            {
                case ColumnExpression kolon:
                    kolonlar.Add(kolon);
                    return node;
                case SelectExpression:
                    return node;
                default:
                    return base.VisitExtension(node);
            }
        }
    }

    /// <summary>Npgsql'in son işlemcisini sarar; her çağrıda sonucu geçerli ölçüye yazar.</summary>
    private sealed class YakalayanSonIslemciFabrikasi(
        QueryTranslationPostprocessorDependencies bagimliliklar,
        RelationalQueryTranslationPostprocessorDependencies iliskisel) : IQueryTranslationPostprocessorFactory
    {
        private readonly NpgsqlQueryTranslationPostprocessorFactory ic = new(bagimliliklar, iliskisel);

        public QueryTranslationPostprocessor Create(QueryCompilationContext queryCompilationContext) =>
            new Sarmalayici(bagimliliklar, queryCompilationContext, ic.Create(queryCompilationContext));

        private sealed class Sarmalayici(
            QueryTranslationPostprocessorDependencies bagimliliklar,
            QueryCompilationContext baglam,
            QueryTranslationPostprocessor ic) : QueryTranslationPostprocessor(bagimliliklar, baglam)
        {
            public override Expression Process(Expression query)
            {
                Expression sonuc = ic.Process(query);
                if (sonuc is ShapedQueryExpression { QueryExpression: SelectExpression secim })
                {
                    Olcum.Gecerli.Value?.Secimler.Enqueue(secim);
                }

                return sonuc;
            }
        }
    }

    private sealed class KomutYakalayici(Olcum olcum) : DbCommandInterceptor
    {
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            olcum.Komutlar.Enqueue((command.CommandText, [.. command.Parameters.Cast<DbParameter>().Select(p => (p.ParameterName, p.Value))]));
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }

    private sealed class AracYok : IListingVehicleQueries
    {
        public Task<Guid?> FindVehicleIdAsync(Guid listingId, CancellationToken cancellationToken) => Task.FromResult<Guid?>(null);
    }
}
