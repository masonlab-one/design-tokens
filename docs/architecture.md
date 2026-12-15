# Architecture

_Step 8 of 9 in the [reading order](README.md#reading-order)._

Two packages ship from this repository:

- **`MasonLab.DesignTokens`**: the library. No package dependencies, trim- and AOT-safe. Layer folders, and namespaces
  follow them.
- **`MasonLab.DesignTokens.Tool`**: the `design-tokens` command, built on System.CommandLine (through
  MasonLab.CommandLine) and Spectre.Console for the format picker. Published as a .NET tool and as native binaries.

```mermaid
flowchart TB
    subgraph Tool["MasonLab.DesignTokens.Tool (design-tokens)"]
        CLI["Cli: build, check, generate, formats,<br/>init, ramp, contrast"]
        ST["Starter: init templates"]
    end

    subgraph Lib["MasonLab.DesignTokens"]
        subgraph App["Application"]
            TB["TokenBuild<br/>Load, Generate, Write, FindStale"]
            BC["BuildConfig<br/>read/create design-tokens.json,<br/>format registry"]
            GF["GeneratedFile"]
            subgraph Fmt["Application/Formats"]
                OS["OutputSpec, TokenTree"]
                TF["Token formats: css, tailwind, tailwind3,<br/>scss, csharp, typescript, xaml, dart,<br/>android, ios-colorset, json"]
                TR["ThemeRoles"]
                TH["Theme formats: bootstrap, shadcn, daisyui,<br/>material3, mui, antd, chakra, primeuix,<br/>vuetify, fluent-react, fluent-blazor, mudblazor"]
            end
        end
        subgraph Dom["Domain"]
            TS["TokenSet"]
            RD["TokenReader (internal)"]
            DT["DesignToken, TokenTypes"]
            CR["ColorRamp, ColorContrast, TokenColor"]
            PP["PathPattern, TokenFilter"]
        end
        subgraph SK["SharedKernel"]
            EX["DesignTokenException"]
            LD["LineDiff"]
            NM["Names"]
        end
    end

    CLI --> TB
    CLI --> CR
    TB --> BC
    TB --> TS
    TB --> GF
    BC --> TF
    BC --> TH
    TH --> TR
    TF --> OS
    TS --> RD
    RD --> DT
    RD --> CR
    OS --> PP
    GF --> LD
```

## Layers

| Layer | Holds | May use |
| --- | --- | --- |
| `SharedKernel` | `DesignTokenException`, line diff, name casing helpers. | nothing |
| `Domain` | Tokens and their reading, types, colors, ramps, contrast, path patterns. | `SharedKernel` |
| `Application` | Build configuration, the format registry, every output format, generated files. | `Domain`, `SharedKernel` |
| Tool | Command line, picker, starter files. | the library |

A layering test fails the build if a lower layer references a higher one.

## Design rules

- **One source of truth.** Every output is a pure function of the token files and the output's options.
- **Deterministic files.** LF line endings, a final newline, no timestamps. Building unchanged sources changes nothing,
  which is what makes [drift checks](flows/check-drift.md) possible.
- **Fail with a reason.** Every user error is a `DesignTokenException` naming the file, token path or option. The tool
  turns it into one line and exit code 2.
- **Native first.** The tool keeps `InvariantGlobalization` on and has no reflection, so it publishes as a native
  binary for eight platforms.

---

<!-- nav -->
- Previous: [Check for drift](flows/check-drift.md)
- [Documentation home](README.md)
- Next: [Release a version](flows/release.md)
