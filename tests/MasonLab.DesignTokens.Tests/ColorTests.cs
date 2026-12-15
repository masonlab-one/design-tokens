namespace MasonLab.DesignTokens.Tests;

public class ColorTests
{
    // Expected ramps produced by palette() from @primeuix/styled 1.2.0 (node), the function PrimeNG/PrimeVue themes use.
    [Theory]
    [InlineData("#2563eb", "#f4f7fe,#cbdafa,#a1bcf6,#789ef3,#4e81ef,#2563eb,#1f54c8,#1a45a5,#143681,#0f285e,#09193b")]
    [InlineData("#10b981", "#f3fcf9,#c6eee1,#98e1c9,#6bd4b1,#3dc699,#10b981,#0e9d6e,#0b825a,#096647,#064a34,#042e20")]
    [InlineData("#f59e0b", "#fffaf3,#fde8c4,#fbd596,#f9c368,#f7b039,#f59e0b,#d08609,#ac6f08,#875706,#623f04,#3d2803")]
    [InlineData("#000000", "#f2f2f2,#c2c2c2,#919191,#616161,#303030,#000000,#000000,#000000,#000000,#000000,#000000")]
    [InlineData("#ffffff", "#ffffff,#ffffff,#ffffff,#ffffff,#ffffff,#ffffff,#d9d9d9,#b3b3b3,#8c8c8c,#666666,#404040")]
    [InlineData("#3ddc97", "#f5fdfa,#d0f7e6,#acf0d2,#87e9bf,#62e3ab,#3ddc97,#34bb80,#2b9a6a,#227953,#18583c,#0f3726")]
    [InlineData("#d4a017", "#fdfaf3,#f5e8c7,#edd69b,#e4c46f,#dcb243,#d4a017,#b48814,#947010,#75580d,#554009,#352806")]
    [InlineData("#808080", "#f9f9f9,#e1e1e1,#c8c8c8,#b0b0b0,#989898,#808080,#6d6d6d,#5a5a5a,#464646,#333333,#202020")]
    [InlineData("#0ea5e9", "#f3fbfe,#c5e9fa,#97d8f6,#6ac7f1,#3cb6ed,#0ea5e9,#0c8cc6,#0a73a3,#085b80,#06425d,#04293a")]
    [InlineData("#abc", "#fbfcfc,#ebeff3,#dae2e9,#cad5df,#bac8d6,#aabbcc,#919fad,#77838f,#5e6770,#444b52,#2b2f33")]
    public void Ramp_matches_PrimeUIX_palette(string color, string expected)
    {
        var ramp = ColorRamp.Generate(TokenColor.ParseHex(color));

        Assert.Equal(expected.Split(','), ramp.Select(s => s.Color.ToHex()));
        Assert.Equal(ColorRamp.Steps, ramp.Select(s => s.Step));
    }

    [Fact]
    public void Ramp_refuses_a_translucent_color() =>
        Assert.Throws<ArgumentException>(() => ColorRamp.Generate(TokenColor.ParseHex("#2563eb80")));

    [Theory]
    [InlineData("#ffffff", "#000000", 21)]
    [InlineData("#2563eb", "#ffffff", 5.17)]
    [InlineData("#777777", "#ffffff", 4.48)]
    [InlineData("#ffffff", "#ffffff", 1)]
    public void Contrast_matches_WCAG(string first, string second, double expected) =>
        Assert.Equal(expected, ColorContrast.Ratio(TokenColor.ParseHex(first), TokenColor.ParseHex(second)), 2);

    [Fact]
    public void FindContrasting_walks_darker_against_light_text()
    {
        var ramp = ColorRamp.Generate(TokenColor.ParseHex("#10b981"));

        var shade = ColorRamp.FindContrasting(ramp, 500, TokenColor.ParseHex("#ffffff"), ColorContrast.TextAA);

        Assert.Equal(700, shade?.Step);
    }

    [Fact]
    public void FindContrasting_walks_lighter_against_a_dark_surface()
    {
        var ramp = ColorRamp.Generate(TokenColor.ParseHex("#2563eb"));

        var shade = ColorRamp.FindContrasting(ramp, 500, TokenColor.ParseHex("#18181b"), ColorContrast.TextAA);

        Assert.Equal(400, shade?.Step);
    }

    [Fact]
    public void FindContrasting_returns_null_when_no_step_is_enough()
    {
        var ramp = ColorRamp.Generate(TokenColor.ParseHex("#808080"));

        Assert.Null(ColorRamp.FindContrasting(ramp, 950, TokenColor.ParseHex("#000000"), 21));
    }

    [Theory]
    [InlineData("#abc", 0xaa, 0xbb, 0xcc, 1)]
    [InlineData("#AABBCC", 0xaa, 0xbb, 0xcc, 1)]
    [InlineData("#00000080", 0, 0, 0, 0.502)]
    [InlineData("#0008", 0, 0, 0, 0.5333)]
    public void ParseHex_reads_every_hex_form(string hex, int r, int g, int b, double alpha)
    {
        var color = TokenColor.ParseHex(hex);

        Assert.Equal((r, g, b), (color.R, color.G, color.B));
        Assert.Equal(alpha, color.Alpha, 3);
    }

    [Theory]
    [InlineData("2563eb")]
    [InlineData("#12345")]
    [InlineData("#zzzzzz")]
    [InlineData("")]
    public void ParseHex_rejects_anything_else(string hex) =>
        Assert.False(TokenColor.TryParseHex(hex, out _));

    [Fact]
    public void ToHex_writes_alpha_only_when_translucent()
    {
        Assert.Equal("#2563eb", new TokenColor(0x25, 0x63, 0xeb).ToHex());
        Assert.Equal("#2563eb80", new TokenColor(0x25, 0x63, 0xeb, 0.5).ToHex());
    }
}
