using System.CommandLine;
using System.Globalization;
using System.Text;
using MasonLab.CommandLine;
using MasonLab.DesignTokens.Application;
using MasonLab.DesignTokens.Domain;
using MasonLab.DesignTokens.SharedKernel;
using Spectre.Console;

namespace MasonLab.DesignTokens.Tool;

/// <summary>The design-tokens command line. Exit codes: 0 done, 1 stale outputs (check), 2 bad input or usage.</summary>
internal static class Cli
{
    /// <summary>Runs the command line.</summary>
    /// <param name="args">The arguments.</param>
    /// <param name="output">Where results go.</param>
    /// <param name="error">Where problems go.</param>
    /// <param name="picker">Asks for formats when <c>generate</c> names none; <see langword="null"/> when nobody can answer.</param>
    /// <returns>The exit code.</returns>
    public static int Run(string[] args, TextWriter output, TextWriter error, Func<IReadOnlyList<OutputFormat>, IReadOnlyList<string>>? picker = null) =>
        Commands(output, error, picker).Run(args, new CommandLineRunOptions { Output = output, Error = error, MessagePrefix = "[tokens] " }
            .Handle<DesignTokenException>(ExitCodes.Usage)
            .Handle<FormatException>(ExitCodes.Usage));

    /// <summary>The interactive format picker: a checklist grouped into token formats and UI-library themes.</summary>
    /// <param name="formats">The formats to offer.</param>
    /// <returns>The chosen format names.</returns>
    public static IReadOnlyList<string> Pick(IReadOnlyList<OutputFormat> formats)
    {
        var prompt = new MultiSelectionPrompt<string>()
            .Title("Which formats should [green]design-tokens[/] generate?")
            .InstructionsText("[grey](space to select, enter to generate)[/]")
            .PageSize(Math.Min(formats.Count + 2, 30))
            .Required()
            .UseConverter(name => formats.FirstOrDefault(f => f.Name == name) is { } f ? $"{f.Name,-14} [grey]{Markup.Escape(f.Description)}[/]" : name);
        prompt.AddChoiceGroup("Token formats", formats.Where(f => !f.IsTheme && f.Name != "ios-colorset").Select(f => f.Name));
        prompt.AddChoiceGroup("UI-library themes", formats.Where(f => f.IsTheme).Select(f => f.Name));
        return [.. AnsiConsole.Prompt(prompt).Where(name => formats.Any(f => f.Name == name))];
    }

    private static RootCommand Commands(TextWriter output, TextWriter error, Func<IReadOnlyList<OutputFormat>, IReadOnlyList<string>>? picker)
    {
        var config = ConfigOption();
        var checkConfig = ConfigOption();
        var folder = new Argument<string>("folder") { Description = "Where to create the files.", DefaultValueFactory = _ => "." };
        var color = new Argument<string>("color") { Description = "A hex color, such as #2563eb." };
        var first = new Argument<string>("first") { Description = "A hex color." };
        var second = new Argument<string>("second") { Description = "Another hex color." };

        return new RootCommand("design-tokens: generate code, CSS and UI-library themes from W3C design tokens (DTCG 2025.10).").With(
            new Command("build", "Write every output in design-tokens.json that differs from its tokens.")
                .With(config)
                .Does(r => Build(r.GetValue(config)!, check: false, output, error)),
            new Command("check", "Fail (exit 1) when an output is missing or differs from its tokens; for CI.")
                .With(checkConfig)
                .Does(r => Build(r.GetValue(checkConfig)!, check: true, output, error)),
            GenerateCommand(output, error, picker),
            new Command("formats", "List the output formats and the theme roles.")
                .Does(_ => Formats(output)),
            new Command("init", "Create tokens.json and design-tokens.json to start from.")
                .With(folder)
                .Does(r => Init(r.GetValue(folder)!, output)),
            new Command("ramp", "Print the 50-950 ramp of a color, with its contrast on white and black.")
                .With(color)
                .Does(r => Ramp(r.GetValue(color)!, output)),
            new Command("contrast", "Print the WCAG contrast ratio of two colors.")
                .With(first, second)
                .Does(r => Contrast(r.GetValue(first)!, r.GetValue(second)!, output)));
    }

    private static Option<string> ConfigOption() => new("--config", "-c")
    {
        Description = "The configuration file.",
        DefaultValueFactory = _ => TokenBuild.DefaultConfigFile,
    };

    private static Command GenerateCommand(TextWriter output, TextWriter error, Func<IReadOnlyList<OutputFormat>, IReadOnlyList<string>>? picker)
    {
        var tokens = new Argument<string[]>("tokens")
        {
            Description = "Token files, merged in order.",
            DefaultValueFactory = _ => ["tokens.json"],
        };
        var format = new Option<string[]>("--format", "-f")
        {
            Description = "Formats to write: several after one --format, repeated, or comma-separated. Leave out to pick from a list.",
            AllowMultipleArgumentsPerToken = true,
            HelpName = "format",
        }
            .Separated(',')
            .Must(
                names => names.All(TokenBuild.Formats.Contains),
                names => $"Unknown format '{names.First(n => !TokenBuild.Formats.Contains(n))}'. Formats: {string.Join(", ", TokenBuild.Formats)}.");
        var outFolder = new Option<string>("--out", "-o")
        {
            Description = "The folder to write to.",
            DefaultValueFactory = _ => "design-tokens",
        };
        var role = new Option<Dictionary<string, string>>("--role", "-r")
        {
            Description = "Map a theme role to a token, such as primary=color.button. Repeatable. See `design-tokens formats`.",
            HelpName = "role=path",
        }.Pairs();
        var save = new Option<bool>("--save-config")
        {
            Description = "Also write design-tokens.json with these outputs, to run `build` and `check` from then on.",
        };
        var dryRun = new Option<bool>("--dry-run") { Description = "List the files without writing them." };
        return new Command("generate", "Write chosen formats from token files, without a configuration file.")
            .With(tokens, format, outFolder, role, save, dryRun)
            .AlsoCalled("gen")
            .Does(r => Generate(
                r.GetValue(tokens)!, r.GetValue(format) ?? [], r.GetValue(outFolder)!, r.GetValue(role) ?? [], r.GetValue(save), r.GetValue(dryRun), output, error, picker));
    }

    private static int Generate(
        string[] tokens, string[] format, string outFolder, Dictionary<string, string> roles, bool save, bool dryRun,
        TextWriter output, TextWriter error, Func<IReadOnlyList<OutputFormat>, IReadOnlyList<string>>? picker)
    {
        var names = format.ToList();
        if (names.Count == 0)
        {
            if (picker is null)
            {
                error.WriteLine($"[tokens] Name the formats with --format (or run in a terminal to pick them). Formats: {string.Join(", ", TokenBuild.Formats)}.");
                return 2;
            }
            names = [.. picker(TokenBuild.OutputFormats)];
        }

        var result = TokenBuild.Generate(tokens, names, outFolder, roles);
        if (dryRun)
        {
            foreach (var file in result.Files)
            {
                output.WriteLine($"[tokens] would write {file.Path}");
            }
            return 0;
        }

        var written = result.Write();
        foreach (var file in written)
        {
            output.WriteLine($"[tokens] wrote {file.Path}");
        }
        output.WriteLine($"[tokens] {result.Files.Count} output(s), {written.Count} written.");
        if (!save)
        {
            return 0;
        }
        if (File.Exists(TokenBuild.DefaultConfigFile))
        {
            error.WriteLine($"[tokens] kept {TokenBuild.DefaultConfigFile} (already exists); not overwritten.");
            return 0;
        }

        File.WriteAllText(TokenBuild.DefaultConfigFile, result.Configuration, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        output.WriteLine($"[tokens] created {TokenBuild.DefaultConfigFile}; from now on run `design-tokens build`.");
        return 0;
    }

    private static int Formats(TextWriter output)
    {
        foreach (var group in TokenBuild.OutputFormats.GroupBy(f => f.IsTheme))
        {
            output.WriteLine(group.Key ? "\nUI-library themes (built from roles):" : "Token formats (every token):");
            foreach (var f in group)
            {
                output.WriteLine($"  {f.Name,-14} {f.Description}  [{f.DefaultFileName}]");
            }
        }
        output.WriteLine("\nTheme roles and where they are looked for (first match wins; dark scheme under dark.*):");
        foreach (var role in TokenBuild.ThemeRoles)
        {
            output.WriteLine($"  {role.Name,-14} {string.Join(", ", role.Paths)}");
        }
        output.WriteLine("Map a role elsewhere with --role primary=color.button, or \"roles\" in design-tokens.json.");
        return 0;
    }

    private static int Build(string config, bool check, TextWriter output, TextWriter error)
    {
        var build = TokenBuild.Load(config);
        if (!check)
        {
            var written = build.Write();
            foreach (var file in written)
            {
                output.WriteLine($"[tokens] wrote {file.Path}");
            }
            output.WriteLine($"[tokens] {build.Files.Count} output(s), {written.Count} written.");
            return 0;
        }

        var stale = build.FindStale();
        foreach (var file in stale)
        {
            error.WriteLine($"[tokens] STALE {file.Path}{(File.Exists(file.FullPath) ? string.Empty : " (missing)")}");
            foreach (var line in file.Differences())
            {
                error.WriteLine($"    {line}");
            }
        }
        if (stale.Count > 0)
        {
            error.WriteLine($"[tokens] {stale.Count} output(s) differ from their tokens. Change the tokens, not the outputs, then run `design-tokens build`.");
            return 1;
        }

        output.WriteLine($"[tokens] {build.Files.Count} output(s) match their tokens.");
        return 0;
    }

    private static int Init(string folder, TextWriter output)
    {
        Directory.CreateDirectory(folder);
        var created = 0;
        foreach (var (name, content) in new[] { ("tokens.json", Starter.Tokens), (TokenBuild.DefaultConfigFile, Starter.Config) })
        {
            var path = Path.Combine(folder, name);
            if (File.Exists(path))
            {
                output.WriteLine($"[tokens] kept {name} (already exists)");
                continue;
            }

            File.WriteAllText(path, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            output.WriteLine($"[tokens] created {name}");
            created++;
        }

        output.WriteLine(created > 0 ? "[tokens] next: edit tokens.json, then run `design-tokens build`." : "[tokens] nothing to create.");
        return 0;
    }

    private static int Ramp(string hex, TextWriter output)
    {
        var white = new TokenColor(255, 255, 255);
        var black = new TokenColor(0, 0, 0);
        foreach (var shade in ColorRamp.Generate(TokenColor.ParseHex(hex)))
        {
            output.WriteLine(string.Create(CultureInfo.InvariantCulture,
                $"{shade.Step,4}  {shade.Color.ToHex()}  on white {ColorContrast.Ratio(shade.Color, white),5:0.00}:1  on black {ColorContrast.Ratio(shade.Color, black),5:0.00}:1"));
        }
        return 0;
    }

    private static int Contrast(string first, string second, TextWriter output)
    {
        var ratio = ColorContrast.Ratio(TokenColor.ParseHex(first).WithoutAlpha(), TokenColor.ParseHex(second).WithoutAlpha());
        var verdict = "fails WCAG AA";
        if (ratio >= ColorContrast.TextAAA)
        {
            verdict = "AAA text";
        }
        else if (ratio >= ColorContrast.TextAA)
        {
            verdict = "AA text";
        }
        else if (ratio >= ColorContrast.GraphicsAA)
        {
            verdict = "AA large text and graphics only";
        }
        output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{ratio:0.00}:1  {verdict}"));
        return 0;
    }
}
