# Getting started

_Step 1 of 9 in the [reading order](README.md#reading-order)._

Start here. This page takes a project from install to generated themes that CI keeps in sync, and links each step to
the page that explains it in depth. Read it top to bottom once; then use the flow pages as reference.

## Requirements

- The `design-tokens` tool: a native binary for Windows, macOS and Linux (x64 or arm64) that needs nothing else
  installed, or a .NET tool for .NET 10 and 11.
- To read tokens from .NET code: the `MasonLab.DesignTokens` package, .NET 10 or .NET 11.

## The journey

```mermaid
flowchart LR
    S1["1. Install"] --> S2["2. init"]
    S2 --> S3["3. Write tokens"]
    S3 --> S4["4. Choose outputs"]
    S4 --> S5["5. build"]
    S5 --> S6["6. check in CI"]
```

## 1. Install

Any channel from the [README](https://github.com/masonlab-one/design-tokens#install) works, for example:

```bash
dotnet tool install --global MasonLab.DesignTokens.Tool
```

## 2. Create the starting files

```bash
design-tokens init
```

This writes `tokens.json` and `design-tokens.json` in the current folder and keeps any that already exist.

## 3. Write your tokens

Edit `tokens.json` (DTCG 2025.10). Mark the brand color for a ramp and give the button a contrast rule:

```json
"brand": { "$value": "#2563eb", "$extensions": { "one.masonlab.tokens": { "ramp": true } } },
"button": { "$value": "{color.brand.500}",
  "$extensions": { "one.masonlab.tokens": { "minContrast": 4.5, "against": "{color.onBrand}" } } }
```

How files are read, merged and resolved: [Read tokens](flows/read-tokens.md). How the ramp and the contrast rule work:
[Generate a color ramp](flows/color-ramp.md) and [Enforce contrast](flows/enforce-contrast.md).

## 4. Choose the outputs

List them in `design-tokens.json`, or let the tool write the file for you:

```bash
design-tokens generate tokens.json -f css,mui -o src/theme --save-config
```

Token formats and selection rules: [Build outputs](flows/build-outputs.md). UI-library themes and roles:
[Theme a UI library](flows/theme-ui-library.md).

## 5. Build

```bash
design-tokens build
```

Only files that changed are written. Commit them.

## 6. Keep them in sync in CI

```yaml
- run: design-tokens check
```

Exit 1 and a diff when someone edits an output by hand or forgets to rebuild. Details:
[Check for drift](flows/check-drift.md).

## Where to go next

- Every public type in one place: [API reference](reference.md).

---

<!-- nav -->
- [Documentation home](README.md)
- Next: [Read tokens](flows/read-tokens.md)
