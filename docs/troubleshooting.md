# Troubleshooting and FAQ

_Step 9 of 9 in the [reading order](README.md#reading-order)._

Answers to the problems people hit first. Each links to the page with the full detail.

## `check` fails, but nobody changed the tokens

A generated file was edited by hand or reformatted. Run `design-tokens build` and commit the result. Exclude generated
files from formatters such as Prettier or `dotnet format`; a reformatted file counts as stale. Line endings do not
matter. See [Check for drift](flows/check-drift.md#keeping-it-green).

## "[tokens] ... is a color token but aliases the dimension token ..."

Every mistake in a token file is reported as one line naming the file or token path, with exit code 2. Fix the token
it names; aliases must point to a token of the same type. See [Read tokens](flows/read-tokens.md#errors).

## "no step reaches the ratio"

A contrast rule asks for a ratio that no shade of the ramp reaches against that background. Lower the ratio (4.5 is
the WCAG level for body text, 3 for large text and icons), pick another background, or start the ramp from a darker or
lighter color. See [Enforce contrast](flows/enforce-contrast.md).

## A theme format says the primary color is missing

Theme formats look for `color.primary`, `color.brand` or `color.accent`. Name your token one of those, or map it:
`"roles": { "primary": "color.button" }` in the configuration, or `--role primary=color.button` with `generate`.
`design-tokens formats` lists every role and the names it looks for. See
[Theme a UI library](flows/theme-ui-library.md#mapping-a-role-yourself).

## "Unknown format"

The name is not one of the formats `design-tokens formats` lists. Names are lower case, such as `tailwind3` or
`fluent-react`.

## `generate` stops and asks me to name the formats

Without `--format`, `generate` shows a picker, which needs an interactive terminal. In scripts and CI, pass
`--format`, or save a configuration once with `--save-config` and run `build`.

## macOS refuses to run the downloaded binary

macOS quarantines files downloaded with a browser. Install with Homebrew, or run
`xattr -d com.apple.quarantine design-tokens` once.

## Does the shade ramp match PrimeNG's?

Yes, step for step, so server-rendered pages match a PrimeNG, PrimeVue or PrimeReact app. Libraries that derive shades
themselves (Fluent UI, Material 3 containers) get a close approximation. See [Generate a color ramp](flows/color-ramp.md).

---

<!-- nav -->
- Previous: [Reference](reference.md)
- [Documentation home](README.md)
