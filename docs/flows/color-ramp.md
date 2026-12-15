# Generate a color ramp

_Step 3 of 9 in the [reading order](../README.md#reading-order)._

`ColorRamp.Generate(color)` derives eleven shades from one opaque color. The rule is the one PrimeUIX (the theming
engine behind PrimeNG, PrimeVue and PrimeReact) uses in the browser, so a server-rendered page and the single-page app
show the same shades.

## Flow

```mermaid
flowchart LR
    C["base color<br/>(opaque)"] --> L["steps 50 to 400:<br/>mix with white"]
    C --> S500["step 500 = the color"]
    C --> D["steps 600 to 950:<br/>mix with black"]
```

| Step | Mix | Weight of white or black |
| --- | --- | --- |
| 50 | white | 95% |
| 100 | white | 76% |
| 200 | white | 57% |
| 300 | white | 38% |
| 400 | white | 19% |
| 500 | none | 0% |
| 600 | black | 15% |
| 700 | black | 30% |
| 800 | black | 45% |
| 900 | black | 60% |
| 950 | black | 75% |

Each channel is `white_or_black * weight + color * (1 - weight)`, rounded half up like JavaScript's `Math.round`. A
transparent color throws.

## In token files

```json
{ "color": { "$type": "color", "brand": { "$value": "#2563eb",
  "$extensions": { "one.masonlab.tokens": { "ramp": true } } } } }
```

The reader adds `color.brand.50` to `color.brand.950` as color tokens. In outputs that flatten names they become
`brand-50` and so on. Step 500 is the color itself.

## From the command line

```text
design-tokens ramp '#2563eb'
```

prints every step with its contrast ratio on white and on black, which helps choose text colors.

---

<!-- nav -->
- Previous: [Read tokens](read-tokens.md)
- [Documentation home](../README.md)
- Next: [Enforce contrast](enforce-contrast.md)
