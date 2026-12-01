using System.Diagnostics;

namespace CarGallery.Architecture.Tests;

/// <summary>
/// `0034` D9 (A) — <see cref="YorumKurallari"/>'nın ölçüleri: bugünkü ağaç yeşil (AC-26), geçmiş kusurların yeniden
/// oynatılması kırmızı (AC-37, AC-38) ve sabotaj kataloğunun her biçimi kırmızı, temiz eşi yeşil (AC-25, AC-26).
/// </summary>
public sealed class YorumKurallariTests
{
    private const string Sorgular = "src/Modules/VehicleCatalog/VehicleCatalog/Application/Vehicles/VehicleAdminQueries.cs";
    private const string Uclar = "src/Modules/VehicleCatalog/VehicleCatalog/Endpoints/VehicleAdminEndpoints.cs";

    [Fact(DisplayName = "0034/AC-26: D9 (A) bugünkü src/ ve tests/ ağacında yeşil; iki liste de boş değil")]
    public void GercekAgac_Yesil()
    {
        IReadOnlyList<string> kaynak = SolutionLayout.SourceFiles();
        IReadOnlyList<string> testler = SolutionLayout.TestFiles();
        Assert.NotEmpty(kaynak);
        Assert.NotEmpty(testler);

        string[] bulgular = [.. kaynak.Concat(testler)
            .SelectMany(dosya => YorumKurallari.Denetle(SolutionLayout.Relative(dosya), File.ReadAllText(dosya)))];

        Assert.True(bulgular.Length == 0, "Doküman yorumu kuralları (docs/conventions.md § 13):" + Environment.NewLine + string.Join(Environment.NewLine, bulgular));
    }

    [Fact(DisplayName = "0034/AC-37: D9 (A) 004c44c'nin VehicleAdminEndpoints.cs'inde BulkListingBody'nin üstüne yığılmış özet için kırmızı; ileti dosyayı ve üyeyi adlandırır")]
    public void Gecmis_004c44c_Kirmizi()
    {
        IReadOnlyList<string> bulgular = YorumKurallari.Denetle(Uclar, GitGoster("004c44c", Uclar));

        Assert.Contains(bulgular, b => b.StartsWith(Uclar, StringComparison.Ordinal) && b.Contains("A1 'BulkListingBody'", StringComparison.Ordinal));
    }

    [Fact(DisplayName = "0034/AC-38: D9 (A) 0de4b09'un VehicleAdminQueries.cs'inde </summary> sonrası <para> için kırmızı (A2); bugünkü dosyada yeşil")]
    public void Gecmis_0de4b09_Kirmizi_Bugun_Yesil()
    {
        Assert.Contains(YorumKurallari.Denetle(Sorgular, GitGoster("0de4b09", Sorgular)), b => b.Contains("A2 'EksikBilgiVar'", StringComparison.Ordinal));
        Assert.Empty(YorumKurallari.Denetle(Sorgular, File.ReadAllText(Path.Combine(SolutionLayout.Root, Sorgular))));
    }

    public static TheoryData<string> Bicimler() => [.. YorumKurallariKatalogu.Bicimler.Select(b => b.No)];

    [Theory(DisplayName = "0034/AC-25, AC-26: D9 (A) sabotaj kataloğu — biçim kırmızı (beklenen kural), temiz eşi yeşil")]
    [MemberData(nameof(Bicimler))]
    public void Katalog(string no)
    {
        YorumKurallariKatalogu.Bicim bicim = YorumKurallariKatalogu.Bicimler.Single(b => b.No == no);

        IReadOnlyList<string> kirmizi = YorumKurallari.Denetle($"katalog/{no}.cs", bicim.Kusurlu);
        Assert.True(kirmizi.Any(b => b.Contains($"  {bicim.Kural} ", StringComparison.Ordinal)), $"{no} ({bicim.Aciklama}): {bicim.Kural} beklendi; bulgular: {string.Join(" / ", kirmizi)}");

        IReadOnlyList<string> temiz = YorumKurallari.Denetle($"katalog/{no}-temiz.cs", bicim.Temiz);
        Assert.True(temiz.Count == 0, $"{no} temiz eşi yeşil olmalı: {string.Join(" / ", temiz)}");
    }

    /// <summary>Geçmiş bir sürümü okur. Geçmiş yoksa (sığ klon) test KIRMIZI verir: sessizce atlanmaz.</summary>
    private static string GitGoster(string surum, string yol)
    {
        using Process git = Process.Start(new ProcessStartInfo("git", ["-C", SolutionLayout.Root, "show", $"{surum}:{yol}"])
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        })!;
        string cikti = git.StandardOutput.ReadToEnd();
        string hata = git.StandardError.ReadToEnd();
        git.WaitForExit();
        Assert.True(git.ExitCode == 0, $"git show {surum}:{yol} okunamadı (CI'da checkout fetch-depth: 0 olmalı): {hata}");
        return cikti;
    }
}
