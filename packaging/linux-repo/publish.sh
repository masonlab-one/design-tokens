#!/usr/bin/env bash
# Adds release packages to the signed apt and dnf/yum repository served from the gh-pages branch, and prunes old versions.
#
# Usage: publish.sh <folder with .deb and .rpm files> <site folder (gh-pages checkout)>
# Needs: dpkg-dev, apt-utils, createrepo-c, rpm, gnupg; the signing key imported, its id in SIGNING_KEY_ID.
# Keeps the newest KEEP_VERSIONS (default 5) versions of each architecture.
set -euo pipefail

packages=$(realpath "$1")
site=$(realpath "$2")
key="${SIGNING_KEY_ID:?SIGNING_KEY_ID is required}"
keep="${KEEP_VERSIONS:-5}"
url="${REPO_URL:-https://masonlab-one.github.io/design-tokens}"

prune() { # prune <folder> <glob>: delete all but the newest $keep files matching the glob
  local files
  mapfile -t files < <(cd "$1" && ls -1 $2 2>/dev/null | sort -V)
  local extra=$(( ${#files[@]} - keep ))
  for (( i = 0; i < extra; i++ )); do rm -f "$1/${files[$i]}"; done
}

# --- apt: deb [signed-by=/usr/share/keyrings/masonlab.gpg] <url>/apt stable main
apt="$site/apt"
mkdir -p "$apt/pool/main"
cp "$packages"/*.deb "$apt/pool/main/"
for arch in amd64 arm64; do
  prune "$apt/pool/main" "design-tokens_*_${arch}.deb"
  dir="$apt/dists/stable/main/binary-$arch"
  mkdir -p "$dir"
  (cd "$apt" && dpkg-scanpackages --arch "$arch" --multiversion pool/ > "dists/stable/main/binary-$arch/Packages")
  gzip -9nkf "$dir/Packages"
done
apt-ftparchive \
  -o APT::FTPArchive::Release::Origin=MasonLab \
  -o APT::FTPArchive::Release::Label=MasonLab \
  -o APT::FTPArchive::Release::Suite=stable \
  -o APT::FTPArchive::Release::Codename=stable \
  -o APT::FTPArchive::Release::Architectures="amd64 arm64" \
  -o APT::FTPArchive::Release::Components=main \
  release "$apt/dists/stable" > "$apt/dists/stable/Release.tmp"
mv "$apt/dists/stable/Release.tmp" "$apt/dists/stable/Release"
gpg --batch --yes --local-user "$key" --clearsign -o "$apt/dists/stable/InRelease" "$apt/dists/stable/Release"
gpg --batch --yes --local-user "$key" --armor --detach-sign -o "$apt/dists/stable/Release.gpg" "$apt/dists/stable/Release"

# --- dnf/yum/zypper: <url>/rpm/design-tokens.repo
rpm="$site/rpm"
mkdir -p "$rpm"
for file in "$packages"/*.rpm; do
  cp "$file" "$rpm/"
  rpmsign --define "_gpg_name $key" --addsign "$rpm/$(basename "$file")" > /dev/null
done
for arch in x86_64 aarch64; do prune "$rpm" "design-tokens-*.${arch}.rpm"; done
createrepo_c --update --quiet "$rpm"
gpg --batch --yes --local-user "$key" --armor --detach-sign -o "$rpm/repodata/repomd.xml.asc" "$rpm/repodata/repomd.xml"
cat > "$rpm/design-tokens.repo" <<REPO
[design-tokens]
name=design-tokens (MasonLab)
baseurl=$url/rpm
enabled=1
gpgcheck=1
repo_gpgcheck=1
gpgkey=$url/masonlab.asc
REPO

# --- the public key, armored for dnf and as a keyring for apt's signed-by
gpg --batch --yes --armor --export "$key" > "$site/masonlab.asc"
gpg --batch --yes --export "$key" > "$site/masonlab.gpg"
cp "$(dirname "$0")/index.html" "$site/index.html"
touch "$site/.nojekyll"
echo "repository updated in $site"
