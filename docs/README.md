# MasonLab.DesignTokens documentation

How the package works, from first install to every flow inside it. New here? Go to
[Getting started](getting-started.md). The project [README](https://github.com/masonlab-one/design-tokens#readme)
has the short pitch and quick reference.

## Reading order

New to the package? Read [Getting started](getting-started.md) first. It walks the whole journey and links each
step to its flow page; every page ends with links to the previous and next page in this order.

| Step | Page | What it covers |
| --- | --- | --- |
| 1 | [Getting started](getting-started.md) | Start here: install to first end-to-end use, one step at a time, with links to each flow. |
| 2 | [Read tokens](flows/read-tokens.md) | From DTCG JSON files to a resolved `TokenSet`: merging, `$extends`, aliases, `$ref`, types. |
| 3 | [Generate a color ramp](flows/color-ramp.md) | How one hex becomes steps 50 to 950. |
| 4 | [Enforce contrast](flows/enforce-contrast.md) | `minContrast` and `against`: moving along a ramp or failing the build. |
| 5 | [Build outputs](flows/build-outputs.md) | `design-tokens.json` to written files; `build` and `generate`. |
| 6 | [Theme a UI library](flows/theme-ui-library.md) | Roles, light and dark schemes, and the theme formats. |
| 7 | [Check for drift](flows/check-drift.md) | `design-tokens check` in CI. |
| 8 | [Architecture](architecture.md) | The two packages, their layers and how they depend on each other. |
| 9 | [Release a version](flows/release.md) | NuGet packages, native binaries, Linux packages, container image and install channels. |

How the package works, from first install to every flow inside it. New here? Go to
[Getting started](getting-started.md). The project [README](https://github.com/masonlab-one/design-tokens#readme)
has the short pitch and quick reference.

- **Token:** an object with `$value` in a DTCG file, addressed by its dotted path (`color.brand`).
- **Group:** an object without `$value`; it can set `$type` and `$deprecated` for the tokens inside.
- **Alias:** a value that is a whole reference, `{color.brand.500}`.
- **Ramp:** steps 50 to 950 derived from one opaque color.
- **Output:** one generated file, described in `design-tokens.json` by a format, a path and options.
- **Role:** a named slot a UI-library theme needs (`primary`, `surface`, `radius`), filled from a token.
