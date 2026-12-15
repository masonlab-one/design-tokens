using MasonLab.DesignTokens.Tool;

namespace MasonLab.DesignTokens.Tests;

public class BuildTests
{
    [Fact]
    public void The_sample_outputs_match_its_tokens()
    {
        var build = TokenBuild.Load(Path.Combine(AppContext.BaseDirectory, "samples", "basic", "design-tokens.json"));

        Assert.Empty(build.FindStale().Select(f => f.Path));
    }

    [Fact]
    public void The_generated_sample_csharp_compiles_and_holds_the_values()
    {
        Assert.Equal("#2563eb", MyApp.Theme.DesignTokens.Color.Brand);
        Assert.Equal("#1f54c8", MyApp.Theme.DesignTokens.Color.Brand600);
        Assert.Equal(TimeSpan.FromMilliseconds(200), MyApp.Theme.DesignTokens.Motion.Fast);
    }

    [Fact]
    public void Init_writes_the_sample()
    {
        var sample = Path.Combine(AppContext.BaseDirectory, "samples", "basic");

        Assert.Equal(Starter.Tokens, File.ReadAllText(Path.Combine(sample, "tokens.json")).ReplaceLineEndings("\n"));
        Assert.Equal(Starter.Config, File.ReadAllText(Path.Combine(sample, "design-tokens.json")).ReplaceLineEndings("\n"));
    }

    [Fact]
    public void Build_then_check_then_drift()
    {
        using var folder = new TempFolder();
        var output = new StringWriter();
        var error = new StringWriter();
        var config = Path.Combine(folder.Path, "design-tokens.json");

        Assert.Equal(0, Cli.Run(["init", folder.Path], output, error));
        Assert.Equal(1, Cli.Run(["check", "--config", config], output, error));
        Assert.Contains("STALE out/tokens.css (missing)", error.ToString(), StringComparison.Ordinal);

        Assert.Equal(0, Cli.Run(["build", "--config", config], output, error));
        Assert.Contains("6 output(s), 6 written.", output.ToString(), StringComparison.Ordinal);
        Assert.Equal(0, Cli.Run(["check", "--config", config], output, error));
        Assert.Contains("6 output(s) match their tokens.", output.ToString(), StringComparison.Ordinal);

        folder.Write("tokens.json", folder.Read("tokens.json").Replace("#2563eb", "#7c3aed", StringComparison.Ordinal));
        error.GetStringBuilder().Clear();
        Assert.Equal(1, Cli.Run(["check", "--config", config], output, error));
        Assert.Contains("- line 7:   --color-brand: #2563eb;", error.ToString(), StringComparison.Ordinal);
        Assert.Contains("+ line 7:   --color-brand: #7c3aed;", error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Building_twice_writes_nothing_the_second_time()
    {
        using var folder = new TempFolder();
        Cli.Run(["init", folder.Path], TextWriter.Null, TextWriter.Null);
        var build = TokenBuild.Load(Path.Combine(folder.Path, "design-tokens.json"));

        Assert.Equal(6, build.Write().Count);
        Assert.Empty(TokenBuild.Load(Path.Combine(folder.Path, "design-tokens.json")).Write());
    }

    [Fact]
    public void Init_keeps_existing_files()
    {
        using var folder = new TempFolder();
        folder.Write("tokens.json", "{}");
        var output = new StringWriter();

        Cli.Run(["init", folder.Path], output, TextWriter.Null);

        Assert.Equal("{}", folder.Read("tokens.json"));
        Assert.Contains("kept tokens.json", output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Bad_tokens_exit_2_with_one_line()
    {
        using var folder = new TempFolder();
        folder.Write("tokens.json", """{ "a": { "$value": "#fff" } }""");
        var config = folder.Write("design-tokens.json", """{ "outputs": [ { "format": "css", "path": "a.css" } ] }""");
        var error = new StringWriter();

        Assert.Equal(2, Cli.Run(["build", "--config", config], TextWriter.Null, error));
        Assert.Equal("[tokens] 'a' has no $type: set it on the token or an enclosing group.", error.ToString().Trim());
    }

    [Fact]
    public void Ramp_and_contrast_commands_print_results()
    {
        var output = new StringWriter();

        Assert.Equal(0, Cli.Run(["ramp", "#2563eb"], output, TextWriter.Null));
        Assert.Equal(0, Cli.Run(["contrast", "#2563eb", "#ffffff"], output, TextWriter.Null));

        Assert.Contains(" 600  #1f54c8  on white  6.64:1", output.ToString(), StringComparison.Ordinal);
        Assert.Contains("5.17:1  AA text", output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Unknown_commands_print_usage_and_exit_2()
    {
        var error = new StringWriter();

        Assert.Equal(2, Cli.Run(["deploy"], TextWriter.Null, error));
        Assert.Contains("--help' for usage.", error.ToString(), StringComparison.Ordinal);
    }
}
