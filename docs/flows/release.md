# Release a version

_Step 9 of 9 in the [reading order](../README.md#reading-order)._

One tag publishes the NuGet packages, native binaries for eight platforms, Linux packages, a container image and the
install channels. Every publishing job waits for the tag to pass the same checks.

## Flow

```mermaid
flowchart TD
    T(["Maintainer creates release vX.Y.Z on main"]) --> V["verify<br/>tag on main, version, dotnet test"]
    V --> N["nuget<br/>environment 'nuget' approval,<br/>pack both packages, trusted publishing push"]
    V --> B["binaries (8 runners)<br/>linux x64/arm64 (glibc and musl),<br/>osx x64/arm64, win x64/arm64:<br/>Native AOT publish, archive"]
    B --> L["linux<br/>deb, rpm, apk with nfpm"]
    B --> I["image<br/>ghcr.io/masonlab-one/design-tokens<br/>(musl binaries)"]
    B --> A["assets<br/>SHA256SUMS, channel manifests,<br/>attach to the GitHub release"]
    L --> A
    L --> LR["linux-repo (stable only)<br/>signed apt and dnf repository<br/>on GitHub Pages"]
    A --> CH["channels (stable only)<br/>Homebrew tap, Scoop bucket,<br/>winget manifest"]
    A --> AUR["aur (stable only)<br/>design-tokens-bin"]
```

## Rules

- **Tag on `main` only.** `verify` fails for any other commit.
- **Prereleases stay off the channels.** A version with `-` (such as `0.2.0-rc.1`) publishes NuGet packages, binaries,
  Linux packages and the image, but not the apt/dnf repository, AUR, Homebrew, Scoop or winget.
- **Optional jobs skip cleanly.** `linux-repo`, `aur` and `channels` need their secrets (signing key, AUR key,
  channels token). Without them the job logs that it skipped and succeeds.
- **NuGet waits for a person.** The `nuget` environment requires a maintainer's approval; no API key is stored
  (trusted publishing trades the workflow's OIDC token for a short-lived key).
- **Native builds.** glibc binaries build on Ubuntu 22.04 for wide compatibility; musl binaries build in the Alpine AOT
  SDK image. The tool keeps `InvariantGlobalization` on, so it needs no ICU on the target.

## Before tagging

1. Move `PublicAPI.Unshipped.txt` entries to `PublicAPI.Shipped.txt` for each package (previews may keep them).
2. Rename `[Unreleased]` in `CHANGELOG.md` to the version and date, and add a fresh `[Unreleased]`.
3. Merge that change to `main`, then create the GitHub release with tag `vX.Y.Z`.

A version on nuget.org cannot be deleted, only unlisted. Fix a bad release with a new version.

---

<!-- nav -->
- Previous: [Architecture](../architecture.md)
- [Documentation home](../README.md)
