# Theme a UI library

_Step 6 of 9 in the [reading order](../README.md#reading-order)._

Token formats write every selected token. Theme formats instead fill a UI library's own theme from a few **roles**,
for a light and a dark scheme.

## Flow

```mermaid
sequenceDiagram
    autonumber
    participant B as TokenBuild
    participant R as ThemeRoles.Resolve
    participant TS as TokenSet
    participant F as Theme format (e.g. mui)

    B->>R: Resolve(tokens, output spec)
    R->>R: read "roles" mappings (or --role) and validate names
    loop each role
        R->>TS: first existing candidate path (or the mapped path)
        R->>R: type must match the role (color, dimension, fontFamily...)
        R->>TS: same path under "dark." for the dark scheme
        alt dark token found
            R->>R: dark = that token
        else brand or status color
            R->>R: dark = light token (carried over)
        else neutral (background, surface, text, border)
            R->>R: no dark value: the library keeps its own dark default
        end
    end
    R->>R: primary is required
    R-->>F: light and dark schemes
    F->>F: derive missing pieces (onPrimary by contrast, ramps)
    F-->>B: the library's theme file
```

## Roles

| Role | Looked for at (first match wins) |
| --- | --- |
| `primary` (required) | `color.primary`, `color.brand`, `color.accent` |
| `onPrimary` | `color.onPrimary`, `color.onBrand`, `color.primaryForeground`, `color.primaryContrast` |
| `secondary`, `success`, `warning`, `info` | `color.<role>` |
| `danger` | `color.danger`, `color.error`, `color.destructive` |
| `background`, `surface` | `color.background`, `color.surface` |
| `text`, `textMuted`, `border` | `color.text`, `color.textMuted`, `color.border`, and common synonyms |
| `radius` | `radius.md`, `radius.base`, `radius.default`, `radius` |
| `fontFamily`, `monoFontFamily`, `fontSize` | `font.sans`, `font.mono`, `fontSize.base`, and common synonyms |

`design-tokens formats` prints the full candidate lists. When `onPrimary` is missing, the format picks black or white,
whichever has the higher contrast on the primary color.

## Mapping a role yourself

```json
{ "format": "bootstrap", "path": "scss/_theme.scss", "roles": { "primary": "color.button" } }
```

or `--role primary=color.button` with `generate`. A mapped role must name an existing token of the right type; an
unknown role name is an error. `darkPrefix` changes `dark` to another prefix.

## What each format writes

| Format | Output |
| --- | --- |
| `bootstrap` | Sass variables before Bootstrap 5.3, or `--bs-*` properties with `mode: "css"`. |
| `shadcn` | shadcn/ui variables for `:root` and the dark selector. |
| `daisyui` | daisyUI 5 theme blocks, light and dark. |
| `material3` | Material Web `--md-sys-*` or Angular Material `--mat-sys-*` properties. |
| `mui` | `createTheme` with light and dark color schemes. |
| `antd` | Ant Design light and dark `ThemeConfig`. |
| `chakra` | Chakra UI v3 `createSystem` with a brand palette. |
| `primeuix` | A PrimeNG, PrimeVue or PrimeReact preset over Aura, Lara, Nora or Material. |
| `vuetify` | Light and dark `ThemeDefinition`s. |
| `fluent-react` | Fluent UI React v9 brand variants and themes. |
| `fluent-blazor` | Fluent UI Blazor `ThemeSettings`. |
| `mudblazor` | A MudBlazor `MudTheme`. |

Where a library derives shades with its own algorithm (Fluent UI, Material 3 containers), the generated values are a
close approximation.

---

<!-- nav -->
- Previous: [Build outputs](build-outputs.md)
- [Documentation home](../README.md)
- Next: [Check for drift](check-drift.md)
