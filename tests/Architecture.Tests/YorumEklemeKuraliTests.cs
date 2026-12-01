using Xunit.Abstractions;

namespace CarGallery.Architecture.Tests;

/// <summary>
/// `0034` D9 (B) — değişiklik kuralının ölçüleri. Fikstürlerin farkını GERÇEK git üretir (`git diff --no-index`,
/// <see cref="YorumEklemeKurali.FarkAyarlari"/> ile); kural git'in gösterdiği hizalamayla beslenir.
/// </summary>
public sealed class YorumEklemeKuraliTests(ITestOutputHelper cikti)
{
    public static TheoryData<string> Bicimler() => [.. YorumEklemeKatalogu.Bicimler.Select(b => b.No)];

    [Theory(DisplayName = "0034/AC-28, D9 (B) sabotaj kataloğu — kusurlu ekleme kırmızı, temiz eşi yeşil")]
    [MemberData(nameof(Bicimler))]
    public void Katalog(string no)
    {
        YorumEklemeKatalogu.Bicim bicim = YorumEklemeKatalogu.Bicimler.Single(b => b.No == no);

        IReadOnlyList<string> kirmizi = Fikstur(bicim.Taban, bicim.Kusurlu);
        Assert.True(kirmizi.Count > 0, $"{no} ({bicim.Aciklama}): B beklendi, yeşil kaldı");

        IReadOnlyList<string> temiz = Fikstur(bicim.Taban, bicim.Temiz);
        Assert.True(temiz.Count == 0, $"{no} temiz eşi yeşil olmalı: {string.Join(" / ", temiz)}");
    }

    public static TheoryData<string> VarKumesi() => [.. YorumEklemeKatalogu.Var.Select(b => b.No)];

    [Theory(DisplayName = "0034/AC-44: D9 (B) 'var' kümesi yeşil — bölüm başlığının altına üye, yorumuyla taşınan üye, kaydırmalı ekleme")]
    [MemberData(nameof(VarKumesi))]
    public void Var(string no)
    {
        YorumEklemeKatalogu.Bicim bicim = YorumEklemeKatalogu.Var.Single(b => b.No == no);
        IReadOnlyList<string> bulgular = Fikstur(bicim.Taban, bicim.Kusurlu);
        Assert.True(bulgular.Count == 0, $"{no} ({bicim.Aciklama}) yeşil olmalı: {string.Join(" / ", bulgular)}");
    }

    [Fact(DisplayName = "0034/AC-44 (QA 1 N2): kopyala-yapıştır kaydırması — --no-indent-heuristic farkı bloğu KUSUR biçiminde gösterir (eski yorum ile eski üye arasında); kapı iki ayarla da yeşil")]
    public void Kaydirma_IkiAyarlaDaYesil()
    {
        string taban = Sinif("/// <summary>A</summary>\npublic int A;");
        string bas = Sinif("/// <summary>A</summary>\npublic int B;\n/// <summary>A</summary>\npublic int A;");

        // Fikstürün ölçtüğü şey gerçekten var: sezgi kapalıyken git eklemeyi eski yorumun ALTINA koyar.
        IReadOnlyList<YorumEklemeKurali.Parca> kapali = Parcalar(taban, bas, sezgi: false);
        YorumEklemeKurali.Parca parca = Assert.Single(kapali);
        string[] tabanSatir = taban.Split('\n');
        Assert.Equal("/// <summary>A</summary>", tabanSatir[parca.EskiBas - 1].Trim());
        Assert.Equal("public int A;", tabanSatir[parca.EskiBas].Trim());

        Assert.Empty(YorumEklemeKurali.Denetle("kaydirma.cs", taban, bas, kapali));
        Assert.Empty(YorumEklemeKurali.Denetle("kaydirma.cs", taban, bas, Parcalar(taban, bas, sezgi: true)));
    }

    [Fact(DisplayName = "0034/AC-28: yorumsuz üye var olan yorumla sahibinin arasına — (B) kırmızı, aynı başta (A) yeşil (bugünkü kapının kör noktası)")]
    public void KorNokta_A_Yesil_B_Kirmizi()
    {
        string taban = Sinif("/// <summary>A'nın yorumu.</summary>\npublic int A;");
        string bas = Sinif("/// <summary>A'nın yorumu.</summary>\npublic int B;\npublic int A;");

        Assert.Empty(YorumKurallari.Denetle("kor.cs", bas));
        Assert.Contains(Fikstur(taban, bas), b => b.Contains("'A' üyesinin yorumu", StringComparison.Ordinal) && b.Contains('B', StringComparison.Ordinal));
    }

    [Fact(DisplayName = "0034/AC-27: D9 (B) 004c44c'nin kendi farkında (004c44c^..004c44c) BulkListingBody eklemesini işaretler")]
    public void Gecmis_004c44c()
    {
        IReadOnlyList<string> bulgular = YorumEklemeKurali.AraligiDenetle(SolutionLayout.Root, "004c44c^", "004c44c");
        foreach (string b in bulgular)
        {
            cikti.WriteLine(b);
        }

        Assert.Contains(bulgular, b => b.Contains("VehicleAdminEndpoints.cs", StringComparison.Ordinal) && b.Contains("BulkListingBody", StringComparison.Ordinal));
    }

    /// <summary>
    /// AC-44/AC-45 — "altı değişmemiş üye" şartının ölçüsü GERÇEK bir farkla: 0031'de (3d91092) üye kendisi de değişti
    /// ve git eski kaydı yeni bir satırla eşledi; eklenmiş blok yorumun içinde görünür ama yorum kendi üyesinden
    /// ayrılmadı. Yapay bir fikstür bu hizalamayı üretmedi (ölçüldü), bu yüzden geçmiş commit kullanılır.
    /// </summary>
    [Fact(DisplayName = "0034/AC-44: D9 (B) 3d91092'de (0031) yeşil — üye de değiştiğinde git'in eşleştirmesi kusur sayılmaz")]
    public void Gecmis_3d91092_Yesil()
    {
        Assert.Empty(YorumEklemeKurali.AraligiDenetle(SolutionLayout.Root, "3d91092^", "3d91092"));
    }

    /// <summary>
    /// QA 2 BULGU-2'nin karışık parça kuralının yanlış pozitif ölçüsü GERÇEK bir farkla: 0018'de (4f8edb4)
    /// <c>ConsumedQueryImplementations</c>'ın özeti yeniden yazıldı ve üstüne <c>ConsumedInterfaces</c> eklendi. Git tabanın
    /// <c>/// &lt;summary&gt;</c> satırını yeni üyeye eşledi; üye kendi yeni özetini aldığı için kusur yok. Kuralın ilk hâli
    /// bunu işaretledi (geçmiş tekrarı), bu yüzden kalıcı test.
    /// </summary>
    [Fact(DisplayName = "0034 QA 2 BULGU-2: D9 (B) 4f8edb4'te (0018) yeşil — özet yeniden yazılıp üstüne yorumlu üye eklenince git'in ortak satır eşlemesi kusur sayılmaz")]
    public void Gecmis_4f8edb4_Yesil()
    {
        Assert.Empty(YorumEklemeKurali.AraligiDenetle(SolutionLayout.Root, "4f8edb4^", "4f8edb4"));
    }

    /// <summary>
    /// CI'ın `pull_request` adımı: <c>YORUM_KAPISI_TABAN</c> (ör. <c>origin/main</c>) verildiğinde PR'ın farkı denetlenir.
    /// Değişken yoksa (olağan tam koşu) ölçü yapılmaz; CI adımı testin koştuğunu ayrıca doğrular. Taban okunamazsa
    /// KIRMIZI: sessiz atlama yok (PM şartı).
    /// </summary>
    [Fact(DisplayName = "0034/AC-29: D9 (B) PR farkı (yalnız YORUM_KAPISI_TABAN verilince)")]
    public void PrFarki()
    {
        string? taban = Environment.GetEnvironmentVariable("YORUM_KAPISI_TABAN");
        if (string.IsNullOrWhiteSpace(taban))
        {
            return;
        }

        cikti.WriteLine($"YORUM_KAPISI_TABAN={taban}");
        IReadOnlyList<string> bulgular = YorumEklemeKurali.AraligiDenetle(SolutionLayout.Root, taban, "HEAD");
        Assert.True(bulgular.Count == 0, "Bir üyenin yorumu ile kendisinin arasına üye eklenmiş (docs/conventions.md § 13):" + Environment.NewLine + string.Join(Environment.NewLine, bulgular));
    }

    /// <summary>
    /// AC-45 — main'in 2026-10-12'den bu yanaki commit'leri üzerinde ardışık yeniden oynatma. Yalnız
    /// <c>YORUM_KAPISI_TEKRAR=1</c> ile koşar (yerel ölçü); işaretler çıktıya basılır, PR'a yazılır.
    /// </summary>
    [Fact(DisplayName = "0034/AC-45: D9 (B) geçmiş üzerinde yeniden oynatma (yalnız YORUM_KAPISI_TEKRAR=1)")]
    public void GecmisTekrar()
    {
        if (Environment.GetEnvironmentVariable("YORUM_KAPISI_TEKRAR") != "1")
        {
            return;
        }

        (int kod, string liste, string hata) = YorumEklemeKurali.Git(SolutionLayout.Root, "rev-list", "--first-parent", "--reverse", "--since=2026-10-12T00:00:00Z", "origin/main");
        Assert.True(kod == 0, hata);
        string[] commitler = liste.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        cikti.WriteLine($"commit sayısı: {commitler.Length}");
        foreach (string commit in commitler)
        {
            (int pk, _, _) = YorumEklemeKurali.Git(SolutionLayout.Root, "rev-parse", "--verify", "--quiet", $"{commit}^");
            if (pk != 0)
            {
                continue;
            }

            foreach (string b in YorumEklemeKurali.AraligiDenetle(SolutionLayout.Root, $"{commit}^", commit))
            {
                (_, string ozet, _) = YorumEklemeKurali.Git(SolutionLayout.Root, "log", "-1", "--format=%h %s", commit);
                cikti.WriteLine($"İŞARET {ozet.Trim()} :: {b}");
            }
        }
    }

    [Theory(DisplayName = "0034 QA 2 BULGU-3: git mv + yorum ile sahibinin arasına üye — eski yol taban alınır, kırmızı; temiz eşi yeşil")]
    [InlineData(true)]
    [InlineData(false)]
    public void YenidenAdlandirma(bool kusurlu)
    {
        string depo = Directory.CreateTempSubdirectory("yorum-ad-").FullName;
        try
        {
            string[] kimlik = ["-c", "user.name=test", "-c", "user.email=test@ornek.com", "-c", "commit.gpgsign=false"];
            Calistir(depo, "init", "-q", "-b", "ana");
            string govde = string.Join('\n', Enumerable.Range(1, 12).Select(i => $"/// <summary>Ü{i}.</summary>\npublic int U{i};"));
            File.WriteAllText(Path.Combine(depo, "Eski.cs"), Sinif($"{govde}\n/// <summary>A'nın yorumu.</summary>\npublic int A;"));
            Calistir(depo, "add", "-A");
            Calistir(depo, [.. kimlik, "commit", "-q", "-m", "taban"]);

            Calistir(depo, "mv", "Eski.cs", "Yeni.cs");
            string bas = kusurlu
                ? $"{govde}\n/// <summary>A'nın yorumu.</summary>\npublic int B;\npublic int A;"
                : $"{govde}\npublic int B;\n/// <summary>A'nın yorumu.</summary>\npublic int A;";
            File.WriteAllText(Path.Combine(depo, "Yeni.cs"), Sinif(bas));
            Calistir(depo, "add", "-A");
            Calistir(depo, [.. kimlik, "commit", "-q", "-m", "ad"]);

            IReadOnlyList<string> bulgular = YorumEklemeKurali.AraligiDenetle(depo, "HEAD~1", "HEAD");
            cikti.WriteLine(string.Join("\n", bulgular));
            Assert.Equal(kusurlu ? 1 : 0, bulgular.Count);
        }
        finally
        {
            Directory.Delete(depo, recursive: true);
        }

        static void Calistir(string dizin, params string[] arguman)
        {
            (int kod, _, string hata) = YorumEklemeKurali.Git(dizin, arguman);
            Assert.True(kod == 0, $"git {string.Join(' ', arguman)}: {hata}");
        }
    }

    // ---------------------------------------------------------------- yardımcılar

    internal static string Sinif(string govde) =>
        "public sealed class C\n{\n" + string.Join('\n', govde.Split('\n').Select(s => "    " + s)) + "\n}\n";

    private static IReadOnlyList<string> Fikstur(string taban, string bas) =>
        YorumEklemeKurali.Denetle("fikstur.cs", taban, bas, Parcalar(taban, bas, sezgi: true));

    private static IReadOnlyList<YorumEklemeKurali.Parca> Parcalar(string taban, string bas, bool sezgi)
    {
        string dizin = Directory.CreateTempSubdirectory("yorum-ekleme-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(dizin, "taban.cs"), taban);
            File.WriteAllText(Path.Combine(dizin, "bas.cs"), bas);
            string[] ayarlar = [.. YorumEklemeKurali.FarkAyarlari.Select(a => !sezgi && a == "--indent-heuristic" ? "--no-indent-heuristic" : a)];
            (int kod, string fark, string hata) = YorumEklemeKurali.Git(dizin, [.. ayarlar, "--no-index", "taban.cs", "bas.cs"]);
            Assert.True(kod is 0 or 1, hata);
            return YorumEklemeKurali.FarkiCoz(fark).SingleOrDefault()?.Parcalar ?? [];
        }
        finally
        {
            Directory.Delete(dizin, recursive: true);
        }
    }
}
