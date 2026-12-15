# Build outputs

_Step 5 of 9 in the [reading order](../README.md#reading-order)._

How `design-tokens build` (and `TokenBuild.Load(...).Write()` from code) turns a configuration file into files.

## Flow

```mermaid
sequenceDiagram
    autonumber
    actor U as You or CI
    participant CLI as design-tokens build
    participant TB as TokenBuild
    participant BC as BuildConfig
    participant TS as TokenSet
    participant F as Format renderers
    participant FS as File system

    U->>CLI: build [--config design-tokens.json]
    CLI->>TB: Load(config)
    TB->>BC: Read(json): token files and output specs
    BC-->>TB: validated specs (format known, options valid)
    TB->>TS: Load(token files, relative to the config)
    loop each output spec
        TB->>F: Render(tokens, spec)
        F-->>TB: text
        TB->>TB: normalise: LF line endings, final newline
    end
    TB->>FS: compare each file with its content
    TB->>FS: write only files that differ (UTF-8, no BOM)
    CLI-->>U: "[tokens] wrote <path>" per file, then a count
```

## The configuration

```json
{
  "tokens": ["tokens.json", "tokens.brand.json"],
  "outputs": [
    { "format": "css", "path": "wwwroot/css/tokens.css", "include": ["color", "radius"] },
    { "format": "mui", "path": "web/src/theme.ts", "roles": { "primary": "color.button" } }
  ]
}
```

- `tokens` is one file or a list; later files override earlier ones ([Read tokens](read-tokens.md)).
- Paths are relative to the configuration file.
- Every output has `format` and `path`, and may have `include`, `exclude` and `strip`.

## Selecting tokens

```mermaid
flowchart LR
    ALL["every token"] --> INC{"include set?"}
    INC -->|yes| KEEP["keep matching paths"]
    INC -->|no| KEEPALL["keep all"]
    KEEP --> EXC{"exclude set?"}
    KEEPALL --> EXC
    EXC -->|yes| DROP["drop matching paths"]
    EXC -->|no| STRIP
    DROP --> STRIP["strip: drop leading name parts<br/>(dark.color.surface becomes color.surface)"]
    STRIP --> R["render"]
```

Path patterns: `color` matches `color` and everything under it, `*` matches one part, `**` any number of parts.

## `generate` without a configuration

```mermaid
flowchart TD
    G["design-tokens generate tokens.json -f css,mui -o out"] --> F{"formats given?"}
    F -->|no, in a terminal| PK["checklist picker (Spectre.Console)"]
    F -->|no, not a terminal| E(["exit 2: name the formats"])
    F -->|yes| V{"all known?"}
    PK --> C
    V -->|no| E2(["parse error, exit 2"])
    V -->|yes| C["BuildConfig.Create: one output per format,<br/>default file names in the out folder,<br/>--role mappings, dark blocks if dark.* tokens exist"]
    C --> B["same build as above"]
    B --> D{"--dry-run?"}
    D -->|yes| L(["list files, write nothing"])
    D -->|no| W(["write files"])
    W --> SC{"--save-config and no design-tokens.json yet?"}
    SC -->|yes| SV(["write design-tokens.json for build and check"])
```

## Commands and exit codes

| Command | Does | Exit codes |
| --- | --- | --- |
| `init [folder]` | Writes a starter `tokens.json` and `design-tokens.json`; keeps existing files. | 0 |
| `build [-c file]` | Writes outputs that differ. | 0, or 2 on a token or config error |
| `check [-c file]` | See [Check for drift](check-drift.md). | 0, 1 stale, 2 error |
| `generate` (`gen`) | Builds chosen formats without a configuration. | 0, 2 |
| `formats` | Lists formats and theme roles. | 0 |
| `ramp <color>` | Prints a [ramp](color-ramp.md) with contrast ratios. | 0, 2 |
| `contrast <a> <b>` | Prints a WCAG ratio. | 0, 2 |

---

<!-- nav -->
- Previous: [Enforce contrast](enforce-contrast.md)
- [Documentation home](../README.md)
- Next: [Theme a UI library](theme-ui-library.md)
