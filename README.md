<p align="center"><img src="https://raw.githubusercontent.com/masonlab-one/design-tokens/main/assets/logo.png" alt="MasonLab" width="96"></p>

# MasonLab.DesignTokens

[![CI](https://github.com/masonlab-one/design-tokens/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/masonlab-one/design-tokens/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/vpre/MasonLab.DesignTokens?label=NuGet)](https://www.nuget.org/packages/MasonLab.DesignTokens)
[![Tool](https://img.shields.io/nuget/vpre/MasonLab.DesignTokens.Tool?label=dotnet%20tool)](https://www.nuget.org/packages/MasonLab.DesignTokens.Tool)
[![.NET](https://img.shields.io/badge/.NET-10.0%20%7C%2011.0-512BD4)](https://dotnet.microsoft.com/)
[![License: MIT OR Apache-2.0](https://img.shields.io/badge/license-MIT%20OR%20Apache--2.0-blue)](https://github.com/masonlab-one/design-tokens#licence)
[![Docs](https://img.shields.io/badge/docs-docs.masonlab.one-2563EB)](https://docs.masonlab.one/packages/design-tokens/)

One `tokens.json` for your brand, and every file that needs it generated from it: CSS variables, Tailwind v3 and v4
themes, SCSS, C#, TypeScript, XAML, Flutter, Android and iOS colors, and ready-made themes for Bootstrap, shadcn/ui,
daisyUI, Material 3, MUI, Ant Design, Chakra UI, PrimeNG/PrimeVue/PrimeReact, Vuetify, Fluent UI (React and Blazor) and
MudBlazor. One self-contained binary per platform, no Node toolchain, and CI fails the day someone edits a generated file
by hand.

- **W3C Design Tokens.** Reads the [DTCG 2025.10](https://www.designtokens.org/tr/2025.10/) format: aliases,
  `$ref` pointers, `$root`, `$extends`, `$deprecated`, the new color and dimension objects, and the older string forms.
- **One hex, a whole ramp.** Mark a color and get its 50-950 shades, identical to what PrimeNG, PrimeVue and PrimeReact
  themes compute in the browser, so server-rendered pages match the SPA.
- **Contrast as a rule, not a review comment.** Say "brand 500, or darker until white text on it reaches 4.5:1" and the
  build picks the step. Change the brand color and the button stays accessible.
- **Themes for the UI library you already use.** Pick the formats from a list (or `--format bootstrap mui ...`) and get
  each library's own theme object, light and dark, from the same tokens.
- **A drift gate.** `design-tokens check` exits 1 and prints the differing lines when an output is stale.

## Install

| Platform | Command |
| --- | --- |
| macOS, Linux (Homebrew) | `brew install masonlab-one/tap/design-tokens` |
| Windows (winget) | `winget install MasonLab.DesignTokens` |
| Windows (Scoop) | `scoop bucket add masonlab https://github.com/masonlab-one/scoop-bucket` then `scoop install design-tokens` |
| Debian, Ubuntu, Mint (apt) | see [the package repository](https://docs.masonlab.one/design-tokens/): add its key and source once, then `sudo apt install design-tokens` |
| Fedora, RHEL, Rocky, Alma (dnf) | `sudo curl -fsSL -o /etc/yum.repos.d/design-tokens.repo https://docs.masonlab.one/design-tokens/rpm/design-tokens.repo` then `sudo dnf install design-tokens` |
| openSUSE (zypper) | `sudo zypper addrepo https://docs.masonlab.one/design-tokens/rpm/design-tokens.repo` then `sudo zypper install design-tokens` |
| Arch Linux (AUR) | `yay -S design-tokens-bin` (or any AUR helper) |
| Alpine | the `.apk` from [Releases](https://github.com/masonlab-one/design-tokens/releases), `apk add --allow-untrusted design-tokens_*.apk` |
| Docker | `docker run --rm -v "$PWD:/work" ghcr.io/masonlab-one/design-tokens build` |
| .NET SDK | `dotnet tool install --global MasonLab.DesignTokens.Tool` |
| Anything else | the archive for your OS and CPU (x64 or arm64; glibc or musl on Linux) from [Releases](https://github.com/masonlab-one/design-tokens/releases), checked against `SHA256SUMS` |

The apt and dnf repositories are signed and update with the rest of the system. The release binaries are native (ahead-of-time compiled) and need no .NET runtime. macOS may quarantine a binary
downloaded with a browser; Homebrew does not, or run `xattr -d com.apple.quarantine design-tokens`.

To read tokens from your own .NET code: `dotnet add package MasonLab.DesignTokens` (.NET 10 and 11; no package
dependencies; trim- and AOT-safe).

## Start

```bash
design-tokens init      # writes tokens.json and design-tokens.json
design-tokens build     # writes the outputs
design-tokens check     # in CI: exit 1 when an output is missing or stale
```

Or skip the configuration file and name the formats:

```bash
design-tokens generate tokens.json --format css bootstrap mui -o src/theme   # several after one --format
design-tokens generate tokens.json -f shadcn,daisyui -f tailwind3            # comma-separated or repeated
design-tokens generate tokens.json                                            # in a terminal: pick from a checklist
design-tokens generate tokens.json -f mui --save-config                       # also write design-tokens.json for build/check
design-tokens formats                                                         # every format and theme role
```

## Tokens

```json
{
  "color": {
    "$type": "color",
    "brand": {
      "$value": "#2563eb",
      "$extensions": { "one.masonlab.tokens": { "ramp": true } }
    },
    "onBrand": { "$value": "#ffffff" },
    "button": {
      "$value": "{color.brand.500}",
      "$extensions": { "one.masonlab.tokens": { "minContrast": 4.5, "against": "{color.onBrand}" } }
    }
  },
  "radius": {
    "$type": "dimension",
    "md": { "$value": { "value": 6, "unit": "px" } }
  }
}
```

- `"ramp": true` adds the tokens `color.brand.50` to `color.brand.950`. Step 500 is the color itself; lighter steps mix
  it with white, darker ones with black.
- `"minContrast"` with `"against"` (a hex color or an alias) on a color token:
  - when its value is an alias of a ramp step, the step moves along the ramp, away from the `against` color, until the
    WCAG contrast ratio is reached. The build fails if no step gets there.
  - otherwise the build fails when the color is below the ratio.
- `"after"` (an alias of another token) with `"steps"` (default 1) on an alias of a ramp step: the token sits that many
  steps past the step `after` ended on, toward 950 (negative steps go toward 50). A hover one step darker than a
  contrast-picked button stays one step darker whichever step the button lands on. With `minContrast` as well, the
  search starts from that step.

Use 4.5 for text, 3 for large text, icons and chart series.

## Outputs

`design-tokens.json` lists the token files (later files override earlier ones) and the outputs. Paths are relative to
it.

```json
{
  "tokens": "tokens.json",
  "outputs": [
    {
      "format": "css",
      "path": "wwwroot/css/tokens.css",
      "useVariables": true,
      "blocks": [
        { "selector": ":root", "exclude": "dark" },
        { "selector": ".dark", "include": "dark", "strip": "dark" }
      ]
    },
    { "format": "tailwind", "path": "web/tailwind.theme.css", "include": ["color", "radius"] },
    { "format": "csharp", "path": "src/MyApp/Theme/DesignTokens.cs", "namespace": "MyApp.Theme" },
    { "format": "typescript", "path": "web/src/tokens.ts" }
  ]
}
```

| Format | Writes | Options |
| --- | --- | --- |
| `css` | `--color-brand-500: #1f54c8;` in one or more selector blocks | `selector` (`:root`), `blocks` (each: `selector` and/or `media`, `prefix`, `include`, `exclude`, `strip`), `prefix`, `useVariables` |
| `tailwind` | the same in a Tailwind CSS v4 `@theme` block | as `css` |
| `tailwind3` | a Tailwind CSS v3 `theme.extend` object (colors, borderRadius, spacing, fontSize, fontFamily, fontWeight, boxShadow, transitions) for `tailwind.config` | |
| `scss` | `$color-brand-500: #1f54c8;` | `prefix` |
| `csharp` | a static class per group: `DesignTokens.Color.Brand500`; numbers as `double`, font weights as `int`, durations as `TimeSpan`, the rest as CSS strings | `namespace` (required), `className`, `accessibility`, `childNames` (groups that also get a `Names` list of their children) |
| `typescript` | an `as const` object and its type | `name` (`tokens`) |
| `xaml` | a `ResourceDictionary`: `Color` plus `SolidColorBrush`, `CornerRadius` for radius groups, doubles, font families | `flavor`: `maui` (default), `wpf`, `winui`, `avalonia` |
| `dart` | `Color`, `double` (rem × `remPixels`), `Duration`, `FontWeight` and font lists in one Flutter class, laid out as `dart format` lays it out | `className`, `remPixels` (16) |
| `android` | `res/values` color resources (color tokens only) | |
| `ios-colorset` | one asset-catalog `Contents.json` | `token` (required) |
| `json` | the tokens as DTCG again, aliases resolved and ramps written out, for other tools | |

Every output takes `include` and `exclude` (path patterns: `color` matches `color` and everything under it, `*` one part,
`**` any number) and `strip` (drop leading name parts, so `dark.color.surface` writes `--color-surface` in a `.dark`
block). With `useVariables`, an alias is written as `var(--target)` when the target is set under the same selector
and media query (in any block) or in a plain `:root` block. A block's `prefix` replaces the output's, so `--p-*` and
`--app-*` can share a file; a block with `media` is wrapped in `@media <query> { }`, its selector defaulting to
`:root`, for example
`{ "media": "(prefers-color-scheme: dark)", "include": "dark", "strip": "dark" }`.

Composite tokens (shadow, border, transition, gradient, typography) are written as CSS text by the CSS-based formats,
C# and TypeScript; `dart` and `android` ask you to exclude them. A gradient is written as its stops only, since DTCG
leaves the direction to you.

Outputs are LF-terminated and carry no timestamp, so building an unchanged source changes nothing. Leave generated
files out of your formatters, or `check` will report them. The `dart` output already matches `dart format`, so
formatting it changes nothing.

## Themes for UI libraries

These formats write a library's own theme from a handful of **roles** rather than from every token:

| Format | Writes | Options |
| --- | --- | --- |
| `bootstrap` | Bootstrap 5.3 Sass variables to import before Bootstrap (`$primary`, `$body-bg-dark`, `$border-radius`, ...); `mode: "css"` writes `--bs-*` properties and the primary button's properties for a prebuilt bootstrap.css | `mode` |
| `shadcn` | shadcn/ui variables for `:root` and `.dark` (`--primary`, `--muted`, `--ring`, ...) | `darkSelector` |
| `daisyui` | daisyUI 5 `@plugin "daisyui/theme"` blocks, a light theme and its dark twin | `name` |
| `material3` | Material 3 system properties: Material Web `--md-sys-*` or Angular Material `--mat-sys-*` | `prefix` (`md`, `mat`), `selector`, `darkSelector` |
| `mui` | MUI `createTheme` with light and dark `colorSchemes`, shape and typography | `name` |
| `antd` | Ant Design `lightTheme` and `darkTheme` (`ThemeConfig` with `darkAlgorithm`) | |
| `chakra` | Chakra UI v3 `createSystem` with a brand palette and its semantic tokens (`colorPalette="brand"`) | `palette`, `name` |
| `primeuix` | a PrimeNG / PrimeVue / PrimeReact preset: `definePreset` over Aura, Lara, Nora or Material | `preset`, `name`, `module`, `surface`, `chartSeries`, `presetExtend` |
| `vuetify` | Vuetify light and dark `ThemeDefinition`s | |
| `fluent-react` | Fluent UI React v9 `BrandVariants` and light and dark themes | `module` |
| `fluent-blazor` | Fluent UI Blazor `ThemeSettings` for `IThemeService.SetThemeAsync` | `namespace`, `className`, `exact`, `hueTorsion`, `vibrancy` |
| `mudblazor` | a MudBlazor `MudTheme` with light and dark palettes | `namespace`, `className`, `accessibility` |

Each role is looked for at a few conventional paths, first match wins:

| Role | Looked for at |
| --- | --- |
| `primary` (required) | `color.primary`, `color.brand`, `color.accent` |
| `onPrimary` | `color.onPrimary`, `color.onBrand`, ... (else black or white, whichever reads better) |
| `primaryHover`, `primaryActive` | `color.primaryHover`, `color.primaryActive` (and synonyms) |
| `secondary`, `success`, `warning`, `info` | `color.<role>` |
| `danger` | `color.danger`, `color.error`, `color.destructive` |
| `background`, `surface` | `color.background`, `color.surface` |
| `text`, `textMuted`, `border` | `color.text`, `color.textMuted`, `color.border` (and common synonyms) |
| `radius` | `radius.md`, `radius.base`, `radius.default`, `radius` |
| `fontFamily`, `monoFontFamily`, `fontSize` | `font.sans`, `font.mono`, `fontSize.base` (and common synonyms) |

`design-tokens formats` prints the full list. The dark scheme reads the same paths under `dark.` (`dark.color.surface`).
Brand and status colors carry over to the dark scheme when there is no dark token; neutrals (background, surface, text,
border) do not, so the library keeps its own dark defaults. Map a role anywhere with `"roles": { "primary":
"color.button" }` on the output or `--role primary=color.button` on the command line, and per scheme with
`"roles": { "light": { ... }, "dark": { ... } }`. `primaryHover` and `primaryActive` reach the libraries that have a
slot for them (PrimeUIX, Ant Design, Bootstrap CSS, Fluent React, MUI, MudBlazor).

Where a library derives shades itself (Fluent UI, Material 3 containers), the generated ramp is a close approximation
rather than that library's own algorithm.

## From code

```csharp
using MasonLab.DesignTokens.Application;   // TokenBuild
using MasonLab.DesignTokens.Domain;        // TokenSet, TokenColor, ColorRamp, ColorContrast

var tokens = TokenSet.Load("tokens.json");
TokenColor button = tokens["color.button"].GetColor();

var ramp = ColorRamp.Generate(TokenColor.ParseHex("#10b981"));
var ratio = ColorContrast.Ratio(ramp[6].Color, TokenColor.ParseHex("#ffffff"));

var build = TokenBuild.Load("design-tokens.json");
build.Write();
```

## Other commands

```text
$ design-tokens ramp '#2563eb'
  50  #f4f7fe  on white  1.07:1  on black 19.58:1
 ...
 600  #1f54c8  on white  6.64:1  on black  3.16:1

$ design-tokens contrast '#2563eb' '#ffffff'
5.17:1  AA text
```

## When to use something else

[Style Dictionary](https://styledictionary.com/) and [Terrazzo](https://terrazzo.app/) are the mature choices when your
build already runs on Node and you need their plugin ecosystems; this tool has no plugins. It is for teams that want
one native binary that themes several UI libraries from the same tokens, and for .NET repositories that would rather
not add a Node step to theme a backend, a Blazor or MAUI app, server-rendered emails and PDFs, or a mobile app.

## Licence

Licensed under either of [MIT](https://github.com/masonlab-one/design-tokens/blob/main/LICENSE-MIT) or
[Apache-2.0](https://github.com/masonlab-one/design-tokens/blob/main/LICENSE-APACHE), at your option. Contributions are
accepted under the same terms; see
[CONTRIBUTING.md](https://github.com/masonlab-one/design-tokens/blob/main/CONTRIBUTING.md).
