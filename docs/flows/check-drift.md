# Check for drift

_Step 7 of 9 in the [reading order](../README.md#reading-order)._

`design-tokens check` fails CI when a generated file no longer matches its tokens: someone edited it by hand, or
changed the tokens without rebuilding.

## Flow

```mermaid
sequenceDiagram
    autonumber
    participant CI as CI job
    participant CLI as design-tokens check
    participant TB as TokenBuild
    participant FS as Repository files

    CI->>CLI: check [-c design-tokens.json]
    CLI->>TB: Load(config): render every output in memory
    TB->>FS: read each output file (CRLF read as LF)
    TB-->>CLI: stale = missing or different files
    alt none stale
        CLI-->>CI: "[tokens] N output(s) match their tokens." exit 0
    else stale files
        loop each stale file
            CLI-->>CI: "[tokens] STALE path" (or "(missing)")
            CLI-->>CI: up to 16 differing lines
        end
        CLI-->>CI: "Change the tokens, not the outputs, then run design-tokens build." exit 1
    end
```

Nothing is written by `check`.

## In a workflow

```yaml
- run: design-tokens check
```

or with the container image:

```yaml
- run: docker run --rm -v "$PWD:/work" ghcr.io/masonlab-one/design-tokens check
```

## Keeping it green

- Outputs are deterministic (LF, final newline, no timestamps), so a clean build always passes.
- Exclude generated files from formatters such as Prettier or `dotnet format`; a reformatted file is stale.
- Line endings do not matter: files checked out with CRLF compare equal.

This repository's own CI runs `check` against `samples/basic`, so a change to any renderer that alters the sample's
outputs must update them in the same pull request.

---

<!-- nav -->
- Previous: [Theme a UI library](theme-ui-library.md)
- [Documentation home](../README.md)
- Next: [Architecture](../architecture.md)
