"""Writes the Homebrew formula, Scoop manifest, winget manifests and AUR PKGBUILD for a release from the archives in dist/.

Usage: python3 packaging/render-channels.py <version> <dist folder> <output folder> [homebrew] [aur] [scoop] [winget]

Without a channel name it writes all four. Each channel needs only its own platforms' archives in the dist folder, so
the release can publish the others before the macOS builds are done.
"""
import hashlib
import json
import pathlib
import sys

REPO = "https://github.com/masonlab-one/design-tokens"
DESCRIPTION = "Generate CSS, Tailwind, Bootstrap, MUI, Chakra, PrimeNG, Fluent, MudBlazor and other themes and code from W3C design tokens."

version, dist, out = sys.argv[1], pathlib.Path(sys.argv[2]), pathlib.Path(sys.argv[3])
CHANNELS = ("homebrew", "aur", "scoop", "winget")
channels = sys.argv[4:] or CHANNELS
if unknown := set(channels) - set(CHANNELS):
    sys.exit(f"unknown channel: {', '.join(sorted(unknown))}")
out.mkdir(parents=True, exist_ok=True)


def asset(rid: str) -> tuple[str, str]:
    ext = "zip" if rid.startswith("win") else "tar.gz"
    name = f"design-tokens-{version}-{rid}.{ext}"
    digest = hashlib.sha256((dist / name).read_bytes()).hexdigest()
    return f"{REPO}/releases/download/v{version}/{name}", digest


def formula() -> str:
    parts = {rid: asset(rid) for rid in ["osx-arm64", "osx-x64", "linux-arm64", "linux-x64"]}

    def block(rid: str) -> str:
        url, digest = parts[rid]
        return f'      url "{url}"\n      sha256 "{digest}"\n'

    return (
        "class DesignTokens < Formula\n"
        f'  desc "{DESCRIPTION}"\n'
        f'  homepage "{REPO}"\n'
        f'  version "{version}"\n'
        '  license any_of: ["MIT", "Apache-2.0"]\n\n'
        "  on_macos do\n    on_arm do\n" + block("osx-arm64") + "    end\n    on_intel do\n" + block("osx-x64") + "    end\n  end\n\n"
        "  on_linux do\n    on_arm do\n" + block("linux-arm64") + "    end\n    on_intel do\n" + block("linux-x64") + "    end\n  end\n\n"
        '  def install\n    bin.install "design-tokens"\n  end\n\n'
        '  test do\n    assert_match version.to_s, shell_output("#{bin}/design-tokens --version")\n  end\nend\n'
    )


def scoop() -> str:
    x64, arm64 = asset("win-x64"), asset("win-arm64")
    url_pattern = f"{REPO}/releases/download/v$version/design-tokens-$version-"
    manifest = {
        "version": version,
        "description": DESCRIPTION,
        "homepage": REPO,
        "license": "MIT|Apache-2.0",
        "architecture": {
            "64bit": {"url": x64[0], "hash": x64[1]},
            "arm64": {"url": arm64[0], "hash": arm64[1]},
        },
        "bin": "design-tokens.exe",
        "checkver": "github",
        "autoupdate": {
            "architecture": {
                "64bit": {"url": url_pattern + "win-x64.zip"},
                "arm64": {"url": url_pattern + "win-arm64.zip"},
            }
        },
    }
    return json.dumps(manifest, indent=2) + "\n"


def winget() -> dict[str, str]:
    ident = "MasonLab.DesignTokens"
    header = f"PackageIdentifier: {ident}\nPackageVersion: {version}\n"
    installers = ""
    for rid, arch in [("win-x64", "x64"), ("win-arm64", "arm64")]:
        url, digest = asset(rid)
        installers += (
            f"  - Architecture: {arch}\n    InstallerUrl: {url}\n    InstallerSha256: {digest.upper()}\n"
        )
    return {
        f"{ident}.yaml": header + "DefaultLocale: en-US\nManifestType: version\nManifestVersion: 1.10.0\n",
        f"{ident}.installer.yaml": header
        + "InstallerType: zip\nNestedInstallerType: portable\nNestedInstallerFiles:\n"
        + "  - RelativeFilePath: design-tokens.exe\n    PortableCommandAlias: design-tokens\n"
        + "Installers:\n" + installers + "ManifestType: installer\nManifestVersion: 1.10.0\n",
        f"{ident}.locale.en-US.yaml": header
        + "PackageLocale: en-US\nPublisher: MasonLab\nPackageName: design-tokens\n"
        + f"License: MIT OR Apache-2.0\nShortDescription: {DESCRIPTION}\nPackageUrl: {REPO}\n"
        + "Tags:\n  - design-tokens\n  - css\n  - theming\n  - cli\nManifestType: defaultLocale\nManifestVersion: 1.10.0\n",
    }


def pkgbuild() -> str:
    x64, arm64 = asset("linux-x64"), asset("linux-arm64")
    base = f"{REPO}/releases/download/v$pkgver/design-tokens-$pkgver"
    return (
        "# Maintainer: MasonLab <masonlab-one at users dot noreply dot github dot com>\n"
        "pkgname=design-tokens-bin\n"
        f"pkgver={version}\n"
        "pkgrel=1\n"
        f'pkgdesc="{DESCRIPTION}"\n'
        "arch=('x86_64' 'aarch64')\n"
        f'url="{REPO}"\n'
        "license=('MIT OR Apache-2.0')\n"
        "depends=('glibc')\n"
        "provides=('design-tokens')\n"
        "conflicts=('design-tokens')\n"
        "options=('!strip' '!debug')\n"
        f'source_x86_64=("$pkgname-$pkgver-x86_64.tar.gz::{base}-linux-x64.tar.gz")\n'
        f'source_aarch64=("$pkgname-$pkgver-aarch64.tar.gz::{base}-linux-arm64.tar.gz")\n'
        f"sha256sums_x86_64=('{x64[1]}')\n"
        f"sha256sums_aarch64=('{arm64[1]}')\n\n"
        "package() {\n"
        '  install -Dm755 design-tokens "$pkgdir/usr/bin/design-tokens"\n'
        '  install -Dm644 LICENSE-MIT LICENSE-APACHE NOTICE -t "$pkgdir/usr/share/licenses/$pkgname"\n'
        "}\n"
    )


if "homebrew" in channels:
    (out / "design-tokens.rb").write_text(formula())
if "aur" in channels:
    aur_dir = out / "aur"
    aur_dir.mkdir(exist_ok=True)
    (aur_dir / "PKGBUILD").write_text(pkgbuild())
if "scoop" in channels:
    (out / "design-tokens.json").write_text(scoop())
if "winget" in channels:
    winget_dir = out / "winget"
    winget_dir.mkdir(exist_ok=True)
    for name, text in winget().items():
        (winget_dir / name).write_text(text)
print(f"wrote {', '.join(channels)} for {version} to {out}")
