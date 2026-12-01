namespace CarGallery.Architecture.Tests;

/// <summary>
/// `0034` D9 (A) sabotaj kataloğu: spec § Sabotaj kataloglarının (A) biçimleri (K…) ve DEV'in kendi biçimleri (O…).
/// Her biçimin beklenen kuralı ve aynı yapının doğru yazılmış temiz eşi var.
///
/// <para>Kaynaklarda doküman yorumu <c>%%</c> ile yazılır ve çalışma anında <c>///</c>'e çevrilir: bu dosyanın
/// kendisi de yorum kapılarının taradığı ağaçta ve satır sezgili eski kapı dize içindeki <c>///</c>'i yorum sanırdı.</para>
/// </summary>
internal static class YorumKurallariKatalogu
{
    internal sealed record Bicim(string No, string Aciklama, string Kural, string Kusurlu, string Temiz);

    internal static readonly IReadOnlyList<Bicim> Bicimler =
    [
        new("K01", "kendi özetiyle yeni kayıt, eski yorum ile sahibinin arasına (0012c)", "A1",
            Sinif("""
            %% <summary>Eski.</summary>
            %% <summary>Yeni.</summary>
            public sealed record Yeni(int A);
            public int Eski;
            """),
            Sinif("""
            %% <summary>Yeni.</summary>
            public sealed record Yeni(int A);
            %% <summary>Eski.</summary>
            public int Eski;
            """)),
        new("K02", "üç yığılmış özet (0012b)", "A1",
            Sinif("""
            %% <summary>Bir.</summary>
            %% <summary>İki.</summary>
            %% <summary>Üç.</summary>
            public int Uc;
            """),
            Sinif("""
            %% <summary>Üç.</summary>
            public int Uc;
            """)),
        new("K04", "yorum ile üye arasında boş satır", "A4",
            Sinif("""
            %% <summary>A.</summary>

            public int A;
            """),
            Sinif("""
            %% <summary>A.</summary>
            public int A;
            """)),
        new("K07", "yorum ile üye arasında #region", "A4",
            Sinif("""
            %% <summary>A.</summary>
            #region Alanlar
            public int A;
            #endregion
            """),
            Sinif("""
            #region Alanlar
            %% <summary>A.</summary>
            public int A;
            #endregion
            """)),
        new("K08", "yorum ile üye arasında #if", "A4",
            Sinif("""
            %% <summary>A.</summary>
            #if !HIC
            public int A;
            #endif
            """),
            Sinif("""
            #if !HIC
            %% <summary>A.</summary>
            public int A;
            #endif
            """)),
        new("K09", "</summary>, boş ///, <para> (0026)", "A2",
            Sinif("""
            %% <summary>A.</summary>
            %%
            %% <para>Ayrıntı.</para>
            public int A;
            """),
            Sinif("""
            %% <summary>A.
            %%
            %% <para>Ayrıntı.</para></summary>
            public int A;
            """)),
        new("K10", "</summary> hemen sonrası <para> (VehicleAdminQueries:332)", "A2",
            Sinif("""
            %% <summary>A.</summary>
            %% <para>Ayrıntı.</para>
            public bool A() => true;
            """),
            Sinif("""
            %% <summary>A.</summary>
            %% <remarks><para>Ayrıntı.</para></remarks>
            public bool A() => true;
            """)),
        new("K16", "tests/ altında test yöntemi, kendi özetiyle yığılmış (0013)", "A1",
            Sinif("""
            %% <summary>Eski test.</summary>
            %% <summary>Yeni test.</summary>
            [Fact]
            public void Yeni() { }
            """),
            Sinif("""
            %% <summary>Yeni test.</summary>
            [Fact]
            public void Yeni() { }
            """)),
        new("K17", "/** */ biçimli yorum /// yorumla yığılmış", "A1",
            Sinif("""
            /** <summary>Bir.</summary> */
            %% <summary>İki.</summary>
            public int A;
            """),
            Sinif("""
            /** <summary>Bir.</summary> */
            public int A;
            """)),
        new("K18", "<inheritdoc/> + <summary> yığını", "A1",
            Sinif("""
            %% <inheritdoc />
            %% <summary>A.</summary>
            public override string ToString() => "";
            """),
            Sinif("""
            %% <inheritdoc />
            public override string ToString() => "";
            """)),
        new("K22", "artık olmayan parametreyi adlandıran <param>", "A5",
            Sinif("""
            %% <summary>A.</summary>
            %% <param name="eski">Eski.</param>
            public void A(int yeni) { }
            """),
            Sinif("""
            %% <summary>A.</summary>
            %% <param name="yeni">Yeni.</param>
            public void A(int yeni) { }
            """)),
        new("K23", "doküman yorumu bir ifadenin üstünde", "A3",
            Sinif("""
            %% <summary>A.</summary>
            public void A()
            {
                %% <summary>Ara.</summary>
                int x = 1;
                _ = x;
            }
            """),
            Sinif("""
            %% <summary>A.</summary>
            public void A()
            {
                // Ara.
                int x = 1;
                _ = x;
            }
            """)),
        new("O01", "doküman yorumu yerel işlevde", "A3",
            Sinif("""
            %% <summary>A.</summary>
            public int A()
            {
                %% <summary>Yerel.</summary>
                static int Yerel() => 1;
                return Yerel();
            }
            """),
            Sinif("""
            %% <summary>A.</summary>
            public int A()
            {
                // Yerel.
                static int Yerel() => 1;
                return Yerel();
            }
            """)),
        new("O02", "doküman yorumu erişimcide", "A3",
            Sinif("""
            %% <summary>A.</summary>
            public int A
            {
                %% <summary>Okur.</summary>
                get => 1;
            }
            """),
            Sinif("""
            %% <summary>A; okur.</summary>
            public int A
            {
                get => 1;
            }
            """)),
        new("O03", "doküman yorumu ad alanında", "A3",
            """
            %% <summary>Ad alanı.</summary>
            namespace N
            {
                public sealed class C { }
            }
            """.Replace("%%", "///", StringComparison.Ordinal),
            """
            namespace N
            {
                %% <summary>Sınıf.</summary>
                public sealed class C { }
            }
            """.Replace("%%", "///", StringComparison.Ordinal)),
        new("O04", "K02'nin CRLF satır sonlu hâli", "A1",
            Sinif("""
            %% <summary>Bir.</summary>
            %% <summary>İki.</summary>
            public int A;
            """).ReplaceLineEndings("\r\n"),
            Sinif("""
            %% <summary>İki.</summary>
            public int A;
            """).ReplaceLineEndings("\r\n")),
        new("O05", "konumsal kayıt parametresinde başka parametreyi adlandıran <param> (A5 daraltmasının eşi: kendini adlandıran temiz)", "A5",
            """
            %% <summary>K.</summary>
            public sealed record K(
                int Bir,
                %% <param name="Bir">Yanlış ad.</param>
                int Iki);
            """.Replace("%%", "///", StringComparison.Ordinal),
            """
            %% <summary>K.</summary>
            public sealed record K(
                int Bir,
                %% <param name="Iki">Kendi adı.</param>
                int Iki);
            """.Replace("%%", "///", StringComparison.Ordinal)),
        new("O06", "parametresiz üyede <param>", "A5",
            Sinif("""
            %% <summary>A.</summary>
            %% <param name="x">Yok.</param>
            public int A;
            """),
            Sinif("""
            %% <summary>A.</summary>
            public int A;
            """)),
        new("O07", "iki doküman bloğu arasında boş satır", "A4",
            Sinif("""
            %% <summary>A.</summary>

            %% <remarks>Not.</remarks>
            public int A;
            """),
            Sinif("""
            %% <summary>A.</summary>
            %% <remarks>Not.</remarks>
            public int A;
            """)),
        new("O08", "/** */ içinde üst düzey <para>", "A2",
            Sinif("""
            /**
             * <summary>A.</summary>
             * <para>Ayrıntı.</para>
             */
            public int A;
            """),
            Sinif("""
            /**
             * <summary>A. <para>Ayrıntı.</para></summary>
             */
            public int A;
            """)),
        new("O09", "enum üyesi kendi özetiyle eski üyenin yorumunun altına", "A1",
            """
            public enum E
            {
                %% <summary>Eski.</summary>
                %% <summary>Yeni.</summary>
                Yeni,
                Eski,
            }
            """.Replace("%%", "///", StringComparison.Ordinal),
            """
            public enum E
            {
                %% <summary>Yeni.</summary>
                Yeni,
                %% <summary>Eski.</summary>
                Eski,
            }
            """.Replace("%%", "///", StringComparison.Ordinal)),
        new("O10", "yorum ile üye arasında #pragma", "A4",
            Sinif("""
            %% <summary>A.</summary>
            #pragma warning disable CA1051
            public int A;
            #pragma warning restore CA1051
            """),
            Sinif("""
            #pragma warning disable CA1051
            %% <summary>A.</summary>
            public int A;
            #pragma warning restore CA1051
            """)),
        new("O11", "yorum, boş satır, öznitelik, üye (temiz eşi: yorum → öznitelik → üye)", "A4",
            Sinif("""
            %% <summary>A.</summary>

            [Obsolete("x")]
            public int A;
            """),
            Sinif("""
            %% <summary>A.</summary>
            [Obsolete("x")]
            public int A;
            """)),
        new("O12", "yorum, // notu, boş satır, üye (temiz eşi: aradaki // notu boş satırsız)", "A4",
            Sinif("""
            %% <summary>A.</summary>
            // Not.

            public int A;
            """),
            Sinif("""
            %% <summary>A.</summary>
            // Not.
            public int A;
            """)),
    ];

    private static string Sinif(string govde) =>
        ("public sealed class C\n{\n"
            + string.Join('\n', govde.Split('\n').Select(satir => "    " + satir))
            + "\n}\n").Replace("%%", "///", StringComparison.Ordinal);
}
