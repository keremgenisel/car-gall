namespace CarGallery.Architecture.Tests;

/// <summary>
/// `0034` D9 (B) sabotaj kataloğu: spec § Sabotaj kataloglarının (B) biçimleri (E…) ve DEV'in kendi biçimleri (F…).
/// Her biçim bir taban, kusurlu bir baş (üye yorumla sahibinin arasına) ve temiz bir baş (aynı üye yorumun üstüne)
/// taşır. G… biçimleri QA 2 BULGU-2'nin karışık parçalarıdır: yorum düzenlenir VE üye eklenir; H… biçimleri BULGU-7'ninkiler (sahibe yalnız `//` kalır, silinenlerde boş satır). <see cref="Var"/> kümesi kuralın yeşil kalması gereken meşru değişikliklerdir (AC-44).
///
/// <para>Doküman yorumu <c>%%</c> ile yazılır, çalışma anında <c>///</c>'e çevrilir (bkz. <see cref="YorumKurallariKatalogu"/>).</para>
/// </summary>
internal static class YorumEklemeKatalogu
{
    internal sealed record Bicim(string No, string Aciklama, string Taban, string Kusurlu, string Temiz);

    private const string YorumluA = "%% <summary>A'nın yorumu.</summary>\npublic int A;";

    internal static readonly IReadOnlyList<Bicim> Bicimler =
    [
        B("E01", "kendi özetiyle yeni kayıt (0012c)", YorumluA,
            "%% <summary>A'nın yorumu.</summary>\n%% <summary>Yeni.</summary>\npublic sealed record Yeni(int X);\npublic int A;",
            "%% <summary>Yeni.</summary>\npublic sealed record Yeni(int X);\n%% <summary>A'nın yorumu.</summary>\npublic int A;"),
        B("E03", "yorumsuz üye", YorumluA,
            "%% <summary>A'nın yorumu.</summary>\npublic int B;\npublic int A;",
            "public int B;\n%% <summary>A'nın yorumu.</summary>\npublic int A;"),
        B("E04", "yorumsuz üye + boş satır", YorumluA,
            "%% <summary>A'nın yorumu.</summary>\npublic int B;\n\npublic int A;",
            "public int B;\n\n%% <summary>A'nın yorumu.</summary>\npublic int A;"),
        B("E05", "// bloğu ile alan arasına alan", "// a'nın notu.\nprivate int a;",
            "// a'nın notu.\nprivate int b;\nprivate int a;",
            "private int b;\n// a'nın notu.\nprivate int a;"),
        B("E06", "öznitelikli üyenin üstüne [Fact]'lı üye", "%% <summary>A testi.</summary>\n[Fact]\npublic void A() { }",
            "%% <summary>A testi.</summary>\n[Fact]\npublic void B() { }\n\n[Fact]\npublic void A() { }",
            "[Fact]\npublic void B() { }\n\n%% <summary>A testi.</summary>\n[Fact]\npublic void A() { }"),
        B("E11", "yöntem üstüne const", "%% <summary>M.</summary>\npublic void M() { }",
            "%% <summary>M.</summary>\nprivate const int K = 1;\npublic void M() { }",
            "private const int K = 1;\n%% <summary>M.</summary>\npublic void M() { }"),
        Ham("E12", "enum üyesi", "public enum E\n{\n    %% <summary>A.</summary>\n    A,\n}\n",
            "public enum E\n{\n    %% <summary>A.</summary>\n    B,\n    A,\n}\n",
            "public enum E\n{\n    B,\n    %% <summary>A.</summary>\n    A,\n}\n"),
        Ham("E13", "kayıt gövdesinde özellik", "public sealed record R\n{\n    %% <summary>A.</summary>\n    public int A { get; init; }\n}\n",
            "public sealed record R\n{\n    %% <summary>A.</summary>\n    public int B { get; init; }\n    public int A { get; init; }\n}\n",
            "public sealed record R\n{\n    public int B { get; init; }\n    %% <summary>A.</summary>\n    public int A { get; init; }\n}\n"),
        Ham("E14", "konumsal kayıt parametresi", "public sealed record R(\n    int X,\n    %% <param name=\"A\">A.</param>\n    int A);\n",
            "public sealed record R(\n    int X,\n    %% <param name=\"A\">A.</param>\n    int B,\n    int A);\n",
            "public sealed record R(\n    int X,\n    int B,\n    %% <param name=\"A\">A.</param>\n    int A);\n"),
        B("E15", "iç içe tip", YorumluA,
            "%% <summary>A'nın yorumu.</summary>\npublic sealed class Ic { }\npublic int A;",
            "public sealed class Ic { }\n%% <summary>A'nın yorumu.</summary>\npublic int A;"),
        B("E19", "yalnız <remarks> taşıyan yorumun altına özetli üye", "%% <remarks>A'nın notu.</remarks>\npublic int A;",
            "%% <remarks>A'nın notu.</remarks>\n%% <summary>B.</summary>\npublic int B;\npublic int A;",
            "%% <summary>B.</summary>\npublic int B;\n%% <remarks>A'nın notu.</remarks>\npublic int A;"),
        B("E20", "satırlara bölünmüş ifade gövdeli üye", "%% <summary>A.</summary>\npublic int A => 1;",
            "%% <summary>A.</summary>\npublic int B =>\n    1 + 2;\npublic int A => 1;",
            "public int B =>\n    1 + 2;\n%% <summary>A.</summary>\npublic int A => 1;"),
        new("E21", "E03'ün CRLF hâli",
            Sinif(YorumluA).ReplaceLineEndings("\r\n"),
            Sinif("%% <summary>A'nın yorumu.</summary>\npublic int B;\npublic int A;").ReplaceLineEndings("\r\n"),
            Sinif("public int B;\n%% <summary>A'nın yorumu.</summary>\npublic int A;").ReplaceLineEndings("\r\n")),
        B("F01", "çok satırlı // bloğunun ortasına üye", "// Bir.\n// İki.\nprivate int a;",
            "// Bir.\nprivate int b;\n// İki.\nprivate int a;",
            "private int b;\n// Bir.\n// İki.\nprivate int a;"),
        B("F02", "kendi FARKLI yorumuyla üye (yorumlu ekleme de kusur)", YorumluA,
            "%% <summary>A'nın yorumu.</summary>\n%% <remarks>B'nin notu.</remarks>\npublic int B;\npublic int A;",
            "%% <remarks>B'nin notu.</remarks>\npublic int B;\n%% <summary>A'nın yorumu.</summary>\npublic int A;"),
        Ham("F03", "arayüz üyesi", "public interface I\n{\n    %% <summary>A.</summary>\n    void A();\n}\n",
            "public interface I\n{\n    %% <summary>A.</summary>\n    void B();\n    void A();\n}\n",
            "public interface I\n{\n    void B();\n    %% <summary>A.</summary>\n    void A();\n}\n"),
        B("F04", "kurucunun yorumu ile kurucu arasına alan", "%% <summary>Kurar.</summary>\npublic C() { }",
            "%% <summary>Kurar.</summary>\nprivate readonly int x;\npublic C() { }",
            "private readonly int x;\n%% <summary>Kurar.</summary>\npublic C() { }"),
        B("F05", "olay alanı", YorumluA,
            "%% <summary>A'nın yorumu.</summary>\npublic event EventHandler? Oldu;\npublic int A;",
            "public event EventHandler? Oldu;\n%% <summary>A'nın yorumu.</summary>\npublic int A;"),
        B("F06", "öznitelik ile üye arasına üye", "%% <summary>A testi.</summary>\n[Fact]\npublic void A() { }",
            "%% <summary>A testi.</summary>\n[Fact]\npublic void B() { }\npublic void A() { }",
            "public void B() { }\n%% <summary>A testi.</summary>\n[Fact]\npublic void A() { }"),
        B("F07", "iki üye birden", YorumluA,
            "%% <summary>A'nın yorumu.</summary>\npublic int B;\npublic int D;\npublic int A;",
            "public int B;\npublic int D;\n%% <summary>A'nın yorumu.</summary>\npublic int A;"),
        B("G01", "tek satırlık özet düzenlendi + araya üye (QA 2 BULGU-2)", YorumluA,
            "%% <summary>Yeni metin.</summary>\npublic int B;\npublic int A;",
            "public int B;\n%% <summary>Yeni metin.</summary>\npublic int A;"),
        B("G02", "iki satırlık özetin son satırı düzenlendi + araya üye (üstte yorum kalır)",
            "%% <summary>A'nın yorumu,\n%% iki satır.</summary>\npublic int A;",
            "%% <summary>A'nın yorumu,\n%% iki satır, düzenlendi.</summary>\npublic int B;\npublic int A;",
            "public int B;\n%% <summary>A'nın yorumu,\n%% iki satır, düzenlendi.</summary>\npublic int A;"),
        B("G03", "// notu düzenlendi + araya alan", "// a'nın notu.\nprivate int a;",
            "// a'nın yeni notu.\nprivate int b;\nprivate int a;",
            "private int b;\n// a'nın yeni notu.\nprivate int a;"),
        B("H01", "özet düzenlendi + araya üye + sahibe yalnız // notu (QA 2 BULGU-7, K1; blok yorumla biter)", YorumluA,
            "%% <summary>Yeni metin.</summary>\npublic int B;\n// not\npublic int A;",
            "public int B;\n// not\n%% <summary>Yeni metin.</summary>\npublic int A;"),
        B("H02", "üstteki boş satır ve özet silindi + yeni özetli üye (QA 2 BULGU-7, K2)",
            "public int X;\n\n%% <summary>A'nın yorumu.</summary>\npublic int A;",
            "public int X;\n%% <summary>Yeni.</summary>\npublic int B;\npublic int A;",
            "public int X;\npublic int B;\n%% <summary>Yeni.</summary>\npublic int A;"),
        B("H03", "üstteki boş satır ve özet silindi + yeni özetli üye + sahibe yalnız // notu (QA 2 BULGU-7, K8)",
            "public int X;\n\n%% <summary>A'nın yorumu.</summary>\npublic int A;",
            "public int X;\n%% <summary>Yeni.</summary>\npublic int B;\n// not\npublic int A;",
            "public int X;\npublic int B;\n// not\n%% <summary>Yeni.</summary>\npublic int A;"),
        B("H05", "üstteki boş satır ve iki satırlık özetin ilk satırı silindi + üye + // notu (git ortak satırı tutar: saf ekleme kuralı)",
            "public int X;\n\n%% <summary>A'nın yorumu,\n%% iki satır.</summary>\npublic int A;",
            "public int X;\n%% <summary>Yeni,\n%% iki satır.</summary>\npublic int B;\n// not\npublic int A;",
            "public int X;\npublic int B;\n// not\n%% <summary>Yeni,\n%% iki satır.</summary>\npublic int A;"),
        B("H04", "üstteki boş satır silindi, özet düzenlendi + araya üye (blok üyeyle biter)",
            "public int X;\n\n%% <summary>A'nın yorumu.</summary>\npublic int A;",
            "public int X;\n%% <summary>A'nın düzenlenmiş yorumu.</summary>\npublic int B;\npublic int A;",
            "public int X;\npublic int B;\n%% <summary>A'nın düzenlenmiş yorumu.</summary>\npublic int A;"),
    ];

    internal static readonly IReadOnlyList<Bicim> Var =
    [
        B("V1", "bölüm başlığının (arkasında boş satır) altına üye", "// Okumalar\n\npublic int A;",
            "// Okumalar\npublic int B;\n\npublic int A;", ""),
        B("V2", "yorumuyla birlikte iki üye arasına taşınan üye",
            "%% <summary>X.</summary>\npublic int X;\n\n%% <summary>Y.</summary>\npublic int Y;\n\n%% <summary>Z.</summary>\npublic int Z;",
            "%% <summary>X.</summary>\npublic int X;\n\n%% <summary>Z.</summary>\npublic int Z;\n\n%% <summary>Y.</summary>\npublic int Y;", ""),
        B("V3", "kaydırmalı ekleme (yorumlu yeni üye, yorumlu eski üyenin önüne, aynı özet)", "%% <summary>A</summary>\npublic int A;",
            "%% <summary>A</summary>\npublic int B;\n%% <summary>A</summary>\npublic int A;", ""),
        B("V4", "yorum ile üye arasına yalnız yorum satırı (üye bildirimi yok)", YorumluA,
            "%% <summary>A'nın yorumu.</summary>\n// Ek not.\npublic int A;", ""),
        B("V5", "yorumlu yeni üye, yorumlu eski üyenin önüne (farklı özet)", YorumluA,
            "%% <summary>B.</summary>\npublic int B;\n\n%% <summary>A'nın yorumu.</summary>\npublic int A;", ""),
        B("V6", "yalnız yorum düzenlendi (karışık parça, üye bildirimi yok)", YorumluA,
            "%% <summary>A'nın düzenlenmiş yorumu.</summary>\npublic int A;", ""),
        B("V7", "yorum düzenlendi, yeni üye kendi yorumuyla üstte (karışık parça yorumla biter)", YorumluA,
            "%% <summary>B.</summary>\npublic int B;\n%% <summary>A'nın düzenlenmiş yorumu.</summary>\npublic int A;", ""),
        B("V8", "üstteki boş satır ve özet birlikte düzenlendi (üye bildirimi yok)",
            "public int X;\n\n%% <summary>A'nın yorumu.</summary>\npublic int A;",
            "public int X;\n%% <summary>A'nın düzenlenmiş yorumu.</summary>\npublic int A;", ""),
        B("V9", "// notlu taban: not düzenlendi, yeni üye kendi notuyla üstte (blok // ile biter)", "// a'nın notu.\nprivate int a;",
            "// b'nin notu.\nprivate int b;\n// a'nın yeni notu.\nprivate int a;", ""),
    ];

    private static Bicim B(string no, string aciklama, string taban, string kusurlu, string temiz) =>
        new(no, aciklama, Sinif(taban), Sinif(kusurlu), Sinif(temiz));

    private static Bicim Ham(string no, string aciklama, string taban, string kusurlu, string temiz) =>
        new(no, aciklama, Cevir(taban), Cevir(kusurlu), Cevir(temiz));

    private static string Sinif(string govde) => Cevir(YorumEklemeKuraliTests.Sinif(govde));

    private static string Cevir(string metin) => metin.Replace("%%", "///", StringComparison.Ordinal);
}
