# Contributing

Thanks for helping. A few rules keep the package small and dependable:

1. **No dependencies.** The library uses only what ships with .NET 10 and must stay trim- and AOT-safe. Open an issue
   before adding a package.
2. **Tests first.** Every behaviour change comes with a test in `tests/`, run on every target framework. A new output
   format needs a test that pins its exact text.
3. **Generated output is API.** Changing what an existing format writes changes every user's files and fails their
   drift check, so it is treated like a breaking change after 1.0.0.
4. **Public API.** The public surface is tracked in `src/*/PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt`. A
   build fails if you add, change or remove a public member without updating them (run
   `dotnet format analyzers src/MasonLab.DesignTokens --diagnostics RS0016` to add new entries). Removing or changing a
   shipped entry is a breaking change.
5. **Sample.** If you change the sample's tokens or a format it uses, run
   `dotnet run --project src/MasonLab.DesignTokens.Tool -f net10.0 -- build --config samples/basic/design-tokens.json`
   and commit the outputs; CI checks them.
6. **Changelog.** Add a line under `[Unreleased]` in `CHANGELOG.md`.
7. **Link the issue.** Write `For #16` on its own line in the pull request, not `Fixes #16`: an issue closes when the
   release with its fix is published, not at merge.

No contributor licence agreement is needed: contributions are accepted under the project's MIT OR Apache-2.0 licence.

## Reporting security issues

See [SECURITY.md](SECURITY.md). Please don't open a public issue.

## Build and test

You need the .NET 11 SDK (it builds the .NET 10 target too).

```sh
dotnet test
```

The build treats warnings as errors, and `dotnet format --verify-no-changes` must be clean.

## Releasing (maintainers)

The full release flow, with the checks each step runs, is in [RELEASING.md](https://github.com/masonlab-one/design-tokens/blob/main/RELEASING.md).

1. Move every line from `PublicAPI.Unshipped.txt` into `PublicAPI.Shipped.txt` (keep the `#nullable enable` header in
   both). Previews before 1.0.0 may keep them unshipped.
2. Rename `[Unreleased]` in `CHANGELOG.md` to the new version and date, and add a fresh `[Unreleased]` section.
3. Merge to `main`, then create a release with a tag `vX.Y.Z` on `main`. The `release` workflow tests, packs
   and builds everything, then publishes to nuget.org and the other channels after the `nuget` environment approval.
