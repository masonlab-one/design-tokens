# Reference

_Step 8 of 9 in the [reading order](README.md#reading-order)._

The `design-tokens` commands, the configuration file, and the library types for reading tokens from .NET code. For how
each piece works step by step, follow the links to the flow pages.

## Commands

| Command | Does | Exit codes |
| --- | --- | --- |
| `init [folder]` | Writes a starter `tokens.json` and `design-tokens.json`; keeps files that already exist. | 0 |
| `build [-c file]` | Writes every output in the configuration that differs from its tokens. See [Build outputs](flows/build-outputs.md). | 0, 2 on a token or configuration error |
| `check [-c file]` | Fails when an output is missing or differs from its tokens, and prints the differing lines. See [Check for drift](flows/check-drift.md). | 0, 1 stale, 2 error |
| `generate [tokens...]` (`gen`) | Writes chosen formats without a configuration file. | 0, 2 |
| `formats` | Lists every output format and the theme roles. | 0 |
| `ramp <color>` | Prints the 50-950 ramp of a hex color with its contrast on white and black. See [Generate a color ramp](flows/color-ramp.md). | 0, 2 |
| `contrast <a> <b>` | Prints the WCAG contrast ratio of two hex colors. | 0, 2 |

Options of `generate`:

| Option | Default | Meaning |
| --- | --- | --- |
| `tokens...` | `tokens.json` | Token files, merged in order. |
| `-f`, `--format` | pick from a list | Formats to write: several after one `--format`, repeated, or comma-separated. |
| `-o`, `--out` | `design-tokens` | The folder to write to. |
| `-r`, `--role role=token` | found by name | Maps a [theme role](flows/theme-ui-library.md) to a token, such as `primary=color.button`. Repeatable. |
| `--save-config` | off | Also writes `design-tokens.json`, so `build` and `check` work from then on. |
| `--dry-run` | off | Lists the files without writing them. |

`build` and `check` take `-c`, `--config` (default `design-tokens.json`).

## Configuration file

```json
{
  "tokens": ["tokens.json", "tokens.brand.json"],
  "outputs": [
    { "format": "css", "path": "wwwroot/css/tokens.css", "include": ["color", "radius"] },
    { "format": "mui", "path": "web/src/theme.ts", "roles": { "primary": "color.button" } }
  ]
}
```

Paths are relative to the configuration file. Every output has `format` and `path`, may select tokens with `include`,
`exclude` and `strip`, and takes the options of its format. The formats and their options are listed in the
[README](https://github.com/masonlab-one/design-tokens#outputs) and by `design-tokens formats`; selecting tokens is
explained in [Build outputs](flows/build-outputs.md#selecting-tokens).

## Library types

Install `MasonLab.DesignTokens` to use the same engine from .NET code.

| Type | Namespace | What it is |
| --- | --- | --- |
| `TokenSet` | `MasonLab.DesignTokens.Domain` | Token files read and resolved: `Load(paths)`, `Parse(json)`, lookup by path. See [Read tokens](flows/read-tokens.md). |
| `DesignToken` | `MasonLab.DesignTokens.Domain` | One resolved token: path, type, value, description, deprecation. |
| `TokenColor`, `TokenMeasure` | `MasonLab.DesignTokens.Domain` | A color (`ParseHex`, `ToHex`) and a dimension or duration value. |
| `TokenTypes` | `MasonLab.DesignTokens.Domain` | The DTCG type names. |
| `ColorRamp`, `RampShade` | `MasonLab.DesignTokens.Domain` | `ColorRamp.Generate(color)` and its 50-950 shades. |
| `ColorContrast` | `MasonLab.DesignTokens.Domain` | WCAG contrast ratios. See [Enforce contrast](flows/enforce-contrast.md). |
| `TokenBuild` | `MasonLab.DesignTokens.Application` | A configuration file loaded: `Load`, `Generate`, `Write`, `FindStale`. |
| `OutputFormat`, `ThemeRole`, `GeneratedFile` | `MasonLab.DesignTokens.Application` | The format list, theme roles, and one generated file. |
| `DesignTokenException` | `MasonLab.DesignTokens.SharedKernel` | Every error in your tokens or configuration, naming the file, token or option. |

## Behaviour you can rely on

- **One source of truth.** Every output is a pure function of the token files and the output's options.
- **Deterministic files.** LF line endings, a final newline, no timestamps. Building unchanged tokens changes nothing,
  which is what makes drift checks possible. The `dart` output is already in `dart format` layout.
- **Fail with a reason.** Every mistake in tokens or configuration names the file, token path or option, as one line
  and exit code 2.
- **No runtime needed.** The release binaries are native and need no .NET installed.

---

<!-- nav -->
- Previous: [Check for drift](flows/check-drift.md)
- [Documentation home](README.md)
- Next: [Troubleshooting and FAQ](troubleshooting.md)
