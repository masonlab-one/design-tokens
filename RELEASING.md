# Releasing

One tag publishes the NuGet packages, native binaries for eight platforms, Linux packages, a container image and the
install channels. The tests and the Windows and Linux builds run first, then one approval releases to all of them. macOS
joins when its builds are done.

## Flow

```mermaid
flowchart TD
    T(["Maintainer creates release vX.Y.Z on main"]) --> V["verify<br/>tag on main, changelog, dotnet test,<br/>pack both packages"]
    V --> B["binaries (6 runners)<br/>linux x64/arm64 (glibc and musl),<br/>win x64/arm64:<br/>Native AOT publish, archive"]
    V --> BM["binaries-macos (2 runners)<br/>osx x64/arm64:<br/>Native AOT publish, archive"]
    B --> L["linux<br/>deb, rpm, apk with nfpm"]
    L --> N["nuget<br/>environment 'nuget' approval<br/>for the whole release,<br/>trusted publishing push"]
    N --> IS["issues<br/>comment the version on the fixed<br/>issues and close them"]
    N --> I["image<br/>ghcr.io/masonlab-one/design-tokens<br/>(musl binaries)"]
    N --> A["assets<br/>Windows and Linux files, SHA256SUMS,<br/>attach to the GitHub release"]
    N --> LR["linux-repo (stable only)<br/>signed apt and dnf repository<br/>on GitHub Pages"]
    A --> CH["channels (stable only)<br/>Scoop bucket, winget manifest"]
    A --> AUR["aur (stable only)<br/>design-tokens-bin"]
    A --> M["macos<br/>add macOS files, checksums and<br/>formula to the GitHub release"]
    BM --> M
    M --> HB["homebrew (stable only)<br/>Homebrew tap"]
```

## Rules

- **Tag on `main` only.** `verify` fails for any other commit, and for a version with no section in `CHANGELOG.md`.
- **Prereleases stay off the channels.** A version with `-` (such as `0.2.0-rc.1`) publishes NuGet packages, binaries,
  Linux packages and the image, but not the apt/dnf repository, AUR, Homebrew, Scoop or winget.
- **Optional jobs skip cleanly.** `linux-repo`, `aur`, `channels` and `homebrew` need their secrets (signing key, AUR key,
  channels token). Without them the job logs that it skipped and succeeds.
- **winget needs its first version merged.** `channels` updates winget only once microsoft/winget-pkgs lists
  `MasonLab.DesignTokens`. Until the first, hand-submitted version is merged, it skips winget with a warning and still
  updates Scoop.
- **One approval for the whole release.** The `nuget` environment asks for a maintainer's approval once the tests and
  the Windows and Linux builds pass. NuGet goes first, and every other channel waits for it to succeed. No API key is stored (trusted
  publishing trades the workflow's OIDC token for a short-lived key).
- **After NuGet, channels fail on their own.** `image`, `assets` and `linux-repo` do not wait for each other; `aur` and
  `channels` need `assets`. If one fails, use "Re-run failed jobs": NuGet is not published again.
- **Nothing waits for macOS.** Hosted macOS runners can queue for a long time. The approval and the other channels go
  ahead; `macos` and `homebrew` run once the macOS builds are done. Until then the GitHub release has no macOS files and
  Homebrew keeps the previous version. If a macOS build fails, the run is marked failed but the other channels are out.
- **Native builds.** glibc binaries build on Ubuntu 22.04 for wide compatibility; musl binaries build in the Alpine AOT
  SDK image. The tool keeps `InvariantGlobalization` on, so it needs no ICU on the target.
- **Issues close once NuGet has the packages.** The `issues` job starts the `issues` workflow right after `nuget`, which
  comments the version on every issue fixed in the tag and closes it. That workflow runs again when the whole run ends,
  so a failed `issues` job needs no action.

## Before tagging

1. Move `PublicAPI.Unshipped.txt` entries to `PublicAPI.Shipped.txt` for each package (previews may keep them).
2. Rename `[Unreleased]` in `CHANGELOG.md` to the version and date, and add a fresh `[Unreleased]`.
3. Merge that change to `main`, then create the GitHub release with tag `vX.Y.Z`.

A version on nuget.org cannot be deleted, only unlisted. Fix a bad release with a new version.
