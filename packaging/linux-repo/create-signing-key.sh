#!/usr/bin/env bash
# Creates the key that signs the apt and dnf repository and stores it as GitHub secrets. Run once, by the repository
# owner, on their own machine. RSA 4096, because RHEL 9 rpm cannot verify Ed25519 signatures.
# Run (Git Bash on Windows has gpg): the private key goes straight to GitHub and is not kept.
#
# Usage: packaging/linux-repo/create-signing-key.sh [owner/repo]
set -euo pipefail
repo="${1:-masonlab-one/design-tokens}"
home=$(mktemp -d)
trap 'rm -rf "$home"' EXIT
export GNUPGHOME="$home"

gpg --batch --quiet --passphrase '' --quick-gen-key "MasonLab packages <masonlab-one@users.noreply.github.com>" rsa4096 sign 5y
id=$(gpg --list-keys --with-colons | awk -F: '/^fpr:/ { print $10; exit }')
gpg --batch --armor --export-secret-keys "$id" | gh secret set LINUX_REPO_SIGNING_KEY --repo "$repo"
gh secret set LINUX_REPO_SIGNING_KEY_ID --repo "$repo" --body "$id"
echo "Stored LINUX_REPO_SIGNING_KEY and LINUX_REPO_SIGNING_KEY_ID in $repo. Fingerprint: $id"
