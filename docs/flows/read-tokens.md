# Read tokens

_Step 2 of 9 in the [reading order](../README.md#reading-order)._

`TokenSet.Load(paths)` (or `TokenSet.Parse(json)`) turns DTCG 2025.10 documents into a list of resolved tokens. Reading
happens in the steps below, so you can tell which rule a token file broke.

## Example

Reading a token file from code: aliases are resolved, ramps derived, and every value is typed.

```csharp
using MasonLab.DesignTokens.Domain;
using MasonLab.DesignTokens.SharedKernel;

const string json = """
{
  "color": {
    "$type": "color",
    "brand": { "$value": "#2563eb", "$extensions": { "one.masonlab.tokens": { "ramp": true } } },
    "button": { "$value": "{color.brand.600}", "$description": "Button fill." }
  },
  "radius": { "$type": "dimension", "md": { "$value": { "value": 6, "unit": "px" } } },
  "font": { "$type": "fontFamily", "sans": { "$value": ["Inter", "system-ui", "sans-serif"] } }
}
""";

TokenSet tokens;
try
{
    tokens = TokenSet.Parse(json);           // or TokenSet.Load("tokens.json", "brand.json") to merge files in order
}
catch (DesignTokenException ex)
{
    Console.Error.WriteLine(ex.Message);     // names the file, the token path and the rule it broke
    return 1;
}

Console.WriteLine($"{tokens.Count} tokens");

var button = tokens["color.button"];
Console.WriteLine($"{button.Path}: {button.GetColor().ToHex()} (alias of {button.AliasOf}) - {button.Description}");
Console.WriteLine($"radius.md: {tokens["radius.md"].GetDimension()}");
Console.WriteLine($"font.sans: {string.Join(", ", tokens["font.sans"].GetFontFamily())}");

if (tokens.TryGet("color.brand.50", out var lightest))
{
    Console.WriteLine($"{lightest!.Path}: {lightest.GetColor().ToHex()} (derived: {lightest.IsDerived})");
}

foreach (var token in tokens.Where(t => t.Type == "color" && !t.IsDerived))
{
    Console.WriteLine($"{token.Path,-14} {token.GetColor().ToHex()}");
}

return 0;
```

```text
15 tokens
color.button: #1f54c8 (alias of color.brand.600) - Button fill.
radius.md: 6px
font.sans: Inter, system-ui, sans-serif
color.brand.50: #f4f7fe (derived: True)
color.brand    #2563eb
color.button   #1f54c8
```

## Flow

```mermaid
flowchart TD
    A["token files, in order"] --> P["1. Parse each as JSON<br/>(comments and trailing commas allowed)"]
    P --> M["2. Merge into one tree:<br/>later files win path by path"]
    M --> E["3. Expand $extends:<br/>copy the named group, then apply local overrides"]
    E --> W["4. Walk the tree:<br/>collect tokens, inherit $type and $deprecated,<br/>add ramp steps"]
    W --> R["5. Resolve each token in document order:<br/>aliases, $ref pointers, embedded references,<br/>type checks, ramps, contrast"]
    R --> T(["TokenSet<br/>lookup by path"])
```

## 1 and 2: parse and merge

- Each document must be a JSON object.
- Groups merge recursively. A token (an object with `$value`) replaces whatever was at its path, so a later file can
  override a single token without repeating its group.

## 3: `$extends`

```mermaid
sequenceDiagram
    participant G as Group "theme.dark"
    participant R as Reader
    participant T as Target "theme.light"

    G->>R: "$extends": "{theme.light}"
    R->>R: guard against cycles (a extends b extends a)
    R->>T: expand the target first (it may extend too)
    R->>R: copy the target, merge the group's own members over it
    R->>G: replace the group's contents with the result
```

The target must be a group, not a token.

## 4: walk

- Names cannot contain `{`, `}` or `.`.
- A member that is neither a token nor a group is an error.
- `$type` and `$deprecated` on a group apply to everything inside unless a token sets its own.
- `$root` is a token that takes its group's path (`color.brand.$root` is `color.brand`).
- A token with `"$extensions": { "one.masonlab.tokens": { "ramp": true } }` also adds eleven tokens, one per
  [ramp step](color-ramp.md): `color.brand.50` to `color.brand.950`.
- A path defined twice is an error.

## 5: resolve

```mermaid
flowchart TD
    V{"$value is"} -->|"{path} alias"| AL["resolve the target first;<br/>copy its value and type;<br/>types must match"]
    V -->|"{ $ref: '#/a/b/$value/...' }"| RF["JSON pointer into the merged tree;<br/>whole token, or a part of its value"]
    V -->|"anything else"| LIT["literal; references inside<br/>composite values are substituted"]
    AL --> TY
    RF --> TY
    LIT --> TY
    TY{"$type known?<br/>(own or inherited)"} -->|no| ERR(["error: no $type, or not a DTCG type"])
    TY -->|yes| VAL["validate the value for the type"]
    VAL --> CO{"minContrast set?"}
    CO -->|yes| CT["enforce contrast"]
    CO -->|no| DONE([DesignToken])
    CT --> DONE
```

- Resolution is depth-first and memoised. A token that refers back to one still being resolved is an alias loop, and
  the error lists the chain.
- A ramp step resolves its source first; the source must be an opaque color.
- Colors accept the DTCG 2025.10 color object and older hex strings; dimensions accept `{ "value", "unit" }` and older
  strings such as `"6px"`.
- Contrast is described in [Enforce contrast](enforce-contrast.md).

## Errors

Every problem throws `DesignTokenException` with the file or token path, for example
`'color.button' is a color token but aliases the dimension token 'radius.md'.` The tool prints it after `[tokens]`
and exits 2.

---

<!-- nav -->
- Previous: [Getting started](../getting-started.md)
- [Documentation home](../README.md)
- Next: [Generate a color ramp](color-ramp.md)
