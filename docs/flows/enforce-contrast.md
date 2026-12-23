# Enforce contrast

_Step 4 of 9 in the [reading order](../README.md#reading-order)._

A color token can carry a contrast rule. The build then picks an accessible shade or fails, so changing the brand color
never silently breaks readability.

```json
"button": {
  "$value": "{color.brand.500}",
  "$extensions": { "one.masonlab.tokens": { "minContrast": 4.5, "against": "{color.onBrand}" } }
}
```

## Example

Button text must stay readable whatever the brand color is. The rule sits on the token:

```json
{
  "color": {
    "$type": "color",
    "brand": { "$value": "#60a5fa", "$extensions": { "one.masonlab.tokens": { "ramp": true } } },
    "onBrand": { "$value": "#ffffff" },
    "button": {
      "$value": "{color.brand.500}",
      "$extensions": { "one.masonlab.tokens": { "minContrast": 4.5, "against": "{color.onBrand}" } }
    }
  }
}
```

The build moves `color.button` to the first darker step that reaches 4.5:1, or fails if none does. To check by hand:
`design-tokens contrast "#ffffff" "#2563eb"`. From code:

```csharp
using MasonLab.DesignTokens.Domain;

var white = TokenColor.ParseHex("#ffffff");
var brand = TokenColor.ParseHex("#60a5fa");

Console.WriteLine($"brand.500 on white: {ColorContrast.Ratio(white, brand):0.00}:1");

// What the build does for minContrast: walk the ramp from the aliased step towards darker shades.
var ramp = ColorRamp.Generate(brand);
var shade = ColorRamp.FindContrasting(ramp, startStep: 500, white, minContrast: 4.5);

Console.WriteLine(shade is { } found
    ? $"use brand.{found.Step} {found.Color.ToHex()}: {ColorContrast.Ratio(white, found.Color):0.00}:1"
    : "no shade reaches 4.5:1; the build fails");
```

```text
brand.500 on white: 2.54:1
use brand.700 #4373af: 4.87:1
```

## Flow

```mermaid
flowchart TD
    S(["color token with minContrast"]) --> V{"color token, and ratio<br/>between 1 and 21?"}
    V -->|no| E1(["error"])
    V -->|yes| AG["resolve 'against': a hex color or an alias"]
    AG --> OP{"token color opaque?"}
    OP -->|no| E2(["error: needs an opaque color"])
    OP -->|yes| RS{"value is an alias of a ramp step?"}
    RS -->|yes| DIR{"'against' lighter than the step?"}
    DIR -->|yes| DK["walk toward 950 (darker)"]
    DIR -->|no| LT["walk toward 50 (lighter)"]
    DK --> F{"a step reaches the ratio?"}
    LT --> F
    F -->|yes| USE(["token becomes that step<br/>(alias now points at it)"])
    F -->|no| E3(["error: no step reaches the ratio"])
    RS -->|no| CHK{"ratio reached?"}
    CHK -->|yes| OK(["unchanged"])
    CHK -->|no| E4(["error: below the ratio"])
```

- The walk starts at the aliased step and stops at the first step that reaches the ratio, so the result stays as
  close to the design as possible.
- The ratio is WCAG 2's: `(L1 + 0.05) / (L2 + 0.05)` with relative luminance from sRGB (`ColorContrast.Ratio`).
- Use 4.5 for body text, 3 for large text, icons and chart series.

## Relative picks: `after` and `steps`

States such as hover and active should keep their distance from the color they belong to. When `minContrast` moves the
button to step 700, a hover written as `{color.brand.600}` would end up lighter than the button. `after` names the token
to follow and `steps` how far past it to go:

```json
{
  "color": {
    "$type": "color",
    "brand": { "$value": "#60a5fa", "$extensions": { "one.masonlab.tokens": { "ramp": true } } },
    "onBrand": { "$value": "#ffffff" },
    "button": {
      "$value": "{color.brand.500}",
      "$extensions": { "one.masonlab.tokens": { "minContrast": 4.5, "against": "{color.onBrand}" } }
    },
    "buttonHover": {
      "$value": "{color.brand.500}",
      "$extensions": { "one.masonlab.tokens": { "after": "{color.button}", "steps": 1 } }
    },
    "buttonActive": {
      "$value": "{color.brand.500}",
      "$extensions": { "one.masonlab.tokens": { "after": "{color.button}", "steps": 2 } }
    }
  }
}
```

```css
--color-button: var(--color-brand-700);
--color-button-hover: var(--color-brand-800);
--color-button-active: var(--color-brand-900);
```

```mermaid
flowchart TD
    S(["token with after"]) --> A{"value is an alias of a ramp step,<br/>and 'after' ended on a step of the same ramp?"}
    A -->|no| E1(["error: names the token"])
    A -->|yes| P["start = that step + steps<br/>(positive toward 950, negative toward 50)"]
    P --> R{"inside 50-950?"}
    R -->|no| E2(["error: outside the ramp"])
    R -->|yes| MC{"minContrast set too?"}
    MC -->|no| USE(["token becomes the start step"])
    MC -->|yes| W["walk from the start step as above"]
```

- `$value` must alias a step of the same ramp as the token `after` names; the step in it is replaced.
- `steps` is a whole number and defaults to 1. `"steps"` without `"after"` is an error.
- With `minContrast`, the contrast search starts at the placed step instead of the aliased one.

## Checking by hand

```text
design-tokens contrast '#2563eb' '#ffffff'
5.17:1  AA text
```

---

<!-- nav -->
- Previous: [Generate a color ramp](color-ramp.md)
- [Documentation home](../README.md)
- Next: [Build outputs](build-outputs.md)
