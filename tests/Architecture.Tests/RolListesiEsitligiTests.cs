using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CarGallery.Architecture.Tests;

/// <summary>
/// `0035` **AC-30** (şart (d)) — panelin rol seçenekleri (<c>STAFF_ROLES</c>) sunucunun rol kodu kümesine
/// (<c>StaffRoleCode</c>) eşittir. Bugünkü arayüz tanınmayan rolü gönderemez; kod ancak iki listenin ayrışmasıyla
/// doğar ve bu test onu kapatır. İki liste de boş olmayan küme olarak okunur; okunamazsa kırmızı.
/// </summary>
public sealed partial class RolListesiEsitligiTests
{
    private const string Panel = "frontend/src/shared/api/types.ts";
    private const string Sunucu = "src/Modules/Identity/Identity/Application/StaffRoleCode.cs";

    [Fact(DisplayName = "0035/AC-30: STAFF_ROLES ile StaffRoleCode'un anahtar kümesi eşit; iki liste de boş olmayan küme olarak okunur")]
    public void PanelVeSunucu_AyniRoller()
    {
        string[] panel = PaneldekiRoller(File.ReadAllText(Path.Combine(SolutionLayout.Root, Panel)));
        string[] sunucu = SunucudakiRoller(File.ReadAllText(Path.Combine(SolutionLayout.Root, Sunucu)));

        Assert.True(panel.Length > 0, $"{Panel}: STAFF_ROLES okunamadı.");
        Assert.True(sunucu.Length > 0, $"{Sunucu}: rol kodları okunamadı.");
        Assert.True(
            panel.Order(StringComparer.Ordinal).SequenceEqual(sunucu.Order(StringComparer.Ordinal)),
            $"Panel [{string.Join(", ", panel)}] ≠ sunucu [{string.Join(", ", sunucu)}]");
    }

    [Fact(DisplayName = "0035/AC-30 okuyucu kataloğu: S32 ('owner' eklenir) ayrışma verir; tek tırnak/çift tırnak ve as const okunur; boş dizi boş küme döner")]
    public void Okuyucu_Katalogu()
    {
        Assert.Equal(["manager", "owner"], PaneldekiRoller("export const STAFF_ROLES = ['manager', \"owner\"] as const"));
        Assert.Empty(PaneldekiRoller("export const STAFF_ROLES = [] as const"));
        Assert.Empty(PaneldekiRoller("export const ROLLER = ['manager'] as const"));
        Assert.Equal(
            ["manager", "x"],
            SunucudakiRoller("class C { static readonly Dictionary<string, int> ByCode = new() { [\"manager\"] = 1, [\"x\"] = 2 }; }"));
        Assert.Empty(SunucudakiRoller("class C { }"));
    }

    internal static string[] PaneldekiRoller(string metin)
    {
        Match dizi = StaffRoles().Match(metin);

        return dizi.Success ? [.. Deger().Matches(dizi.Groups["govde"].Value).Select(eslesme => eslesme.Groups["kod"].Value)] : [];
    }

    /// <summary><c>ByCode</c> sözlüğünün başlatıcısındaki <c>["kod"] = …</c> anahtarları.</summary>
    internal static string[] SunucudakiRoller(string metin) =>
    [
        .. CSharpSyntaxTree.ParseText(metin).GetRoot().DescendantNodes().OfType<VariableDeclaratorSyntax>()
            .Where(bildirim => bildirim.Identifier.Text == "ByCode" && bildirim.Initializer is not null)
            .SelectMany(bildirim => bildirim.Initializer!.DescendantNodes().OfType<ImplicitElementAccessSyntax>())
            .SelectMany(erisim => erisim.ArgumentList.Arguments)
            .Select(arguman => arguman.Expression)
            .OfType<LiteralExpressionSyntax>()
            .Where(sabit => sabit.IsKind(SyntaxKind.StringLiteralExpression))
            .Select(sabit => sabit.Token.ValueText),
    ];

    [GeneratedRegex(@"export\s+const\s+STAFF_ROLES\s*=\s*\[(?<govde>[^\]]*)\]")]
    private static partial Regex StaffRoles();

    [GeneratedRegex("""['"](?<kod>[^'"]+)['"]""")]
    private static partial Regex Deger();
}
