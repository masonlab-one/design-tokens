# Changelog

All notable changes to this project are recorded here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow
[Semantic Versioning](https://semver.org/spec/v2.0.0.html). From 1.0.0 on, a breaking change to the public API (tracked
in `PublicAPI.*.txt`) or to generated output needs a new major version.

## [Unreleased]

## [0.4.0] - 2026-12-24

### Added
- Roles `primaryHover` and `primaryActive`, used by `primeuix`, `antd`, `bootstrap` (CSS mode), `fluent-react`, `mui`
  and `mudblazor`. They are never carried from light to dark.
- `roles.light` and `roles.dark` map roles for one scheme, so per-scheme picks made with `minContrast` and `after`
  reach the themes as they are.
- `csharp`: `childNames` gives the chosen groups a `Names` list of their children's names.

### Fixed
- `primeuix`: hover and active picks equal to a step of the primary ramp are written as `{primary.N}`; the dark scheme
  uses its own primary even when it equals the light one, and refers to the written ramp.
- Theme formats: a primary role that is itself a ramp step (`color.brand.600`) uses that ramp, not one computed from it.
- `css` with `useVariables`: an alias whose target is set in another block with the same selector and media query is
  written as `var()`, not as the literal value.

## [0.3.0] - 2026-12-23

### Added
- `"after"` and `"steps"` in `one.masonlab.tokens`: a ramp-step alias placed a number of steps past another token's
  pick, so hover and active states keep their distance from a contrast-picked color. With `minContrast`, the search
  starts there.
- `css` blocks: a `media` query wraps a block in `@media`, and a block's own `prefix` replaces the output's, so
  `--p-*` and `--app-*` can share one file.
- `primeuix`: `surface` writes light and dark surface ramps, `chartSeries` writes chart colors as
  `--p-chart-series-*` per scheme, and `presetExtend` merges any JSON into the preset.

### Changed
- `dart`: the output is laid out as `dart format` lays it out (a blank line between members, long lines split), so
  formatting it changes nothing.
- `css`: a block with an unknown option is an error.
- Release workflow: the `channels` job skips winget with a warning until the package is listed on winget, instead of
  failing the release.
- Release workflow: macOS builds and the Homebrew update moved to a workflow of their own, `release-macos`, so a missing
  macOS runner no longer delays or fails a release.

## [0.2.0] - 2026-12-23

### Added
- `primeuix`: a `module` option names the package the preset imports from (default `@primeuix/themes`), for a
  PrimeNG-compatible theme package published under another name.

## [0.1.1] - 2026-12-16

### Changed
- The apt and dnf/zypper repository is served from https://docs.masonlab.one/design-tokens.
- Dependencies: SonarAnalyzer.CSharp 10.38, xunit.v3 4.0.4, xunit.runner.visualstudio 4.0.2.

## [0.1.0] - 2026-12-16

### Added
- Namespaces follow layer folders: `MasonLab.DesignTokens.Domain` (`TokenSet`, `TokenColor`, `ColorRamp`,
  `ColorContrast`, ...), `MasonLab.DesignTokens.Application` (`TokenBuild`, `OutputFormat`, `ThemeRole`,
  `GeneratedFile`) and `MasonLab.DesignTokens.SharedKernel` (`DesignTokenException`). One type per file, checked in CI.
- `TokenSet`: reads DTCG 2025.10 token files: group `$type` inheritance, `{alias}` and `$ref` JSON pointer references
  (also inside composite values), `$root` tokens, group `$extends`, `$deprecated`, and several files layered in order.
  Accepts the 2025.10 object values (colors with `colorSpace`/`components`, dimensions and durations as
  `{ value, unit }`) and the older string forms (`"#2563eb"`, `"4px"`, `"0.2s"`).
- Color ramps: `"$extensions": { "one.masonlab.tokens": { "ramp": true } }` on a color derives `.50` to `.950`, matching
  PrimeUIX `palette()` shade for shade.
- Contrast rules: `minContrast` and `against` move an alias of a ramp step along its ramp until it reaches the ratio,
  or fail the build for any other color below it.
- `ColorRamp`, `ColorContrast` and `TokenColor` for use from code.
- `TokenBuild` and the `design-tokens` .NET tool (`build`, `check`, `init`, `ramp`, `contrast`) with outputs: css
  (several selector blocks, prefix, `var()` for aliases), tailwind (v4 `@theme`), scss, csharp, typescript, dart,
  android, ios-colorset and resolved json. Include, exclude and strip filters per output.
- UI-library theme formats built from roles (primary, danger, surface, text, radius, fontFamily, ...) found by name or
  mapped with `roles`, light and dark: bootstrap, shadcn, daisyui, material3, mui, antd, chakra, primeuix, vuetify,
  fluent-react, fluent-blazor and mudblazor. Token formats tailwind3 and xaml (MAUI, WPF, WinUI, Avalonia).
- `design-tokens generate` writes formats chosen with `--format` (several, repeated or comma-separated) or from an
  interactive checklist, without a configuration file; `--save-config` writes the equivalent `design-tokens.json`.
  `design-tokens formats` lists formats and roles. `TokenBuild.Generate`, `OutputFormats` and `ThemeRoles` from code.
- The command line is built on System.CommandLine through MasonLab.CommandLine (fluent commands, comma lists, `role=path` pairs, unknown formats refused before anything runs, fixed exit codes); the picker uses Spectre.Console.
- Native AOT binaries for Windows, macOS and Linux (glibc and musl; x64 and arm64), .deb/.rpm/.apk packages, a
  container image on ghcr.io, and Homebrew, Scoop and winget manifests, all built by the release workflow.
- A signed apt and dnf/yum/zypper repository on GitHub Pages and an AUR package (`design-tokens-bin`), updated by the
  release workflow.
- `check` fails with the differing lines when an output is missing or stale, for CI.
- Targets net10.0 and net11.0; the library is trim- and AOT-safe and has no package dependencies.
- Public API tracking (PublicApiAnalyzers), XML docs on every public member, Source Link, symbol packages (`.snupkg`),
  deterministic CI builds, package README and icon.

[Unreleased]: https://github.com/masonlab-one/design-tokens/compare/v0.4.0...HEAD
[0.4.0]: https://github.com/masonlab-one/design-tokens/compare/v0.3.0...v0.4.0
[0.3.0]: https://github.com/masonlab-one/design-tokens/compare/v0.2.0...v0.3.0
[0.2.0]: https://github.com/masonlab-one/design-tokens/compare/v0.1.1...v0.2.0
[0.1.1]: https://github.com/masonlab-one/design-tokens/compare/v0.1.0...v0.1.1
[0.1.0]: https://github.com/masonlab-one/design-tokens/releases/tag/v0.1.0
