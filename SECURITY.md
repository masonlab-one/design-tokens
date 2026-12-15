# Security policy

## Supported versions

Only the latest released version on nuget.org gets security fixes. Before 1.0.0, that is the latest 0.x release.

## Reporting a vulnerability

Please **don't** open a public issue. Report it privately through GitHub's
[private vulnerability reporting](https://github.com/masonlab-one/design-tokens/security/advisories/new).

Include what you found, how to reproduce it, and which version it affects. We aim to reply within 5 working days and to
agree a disclosure date with you.

## Scope

In scope: the `MasonLab.DesignTokens` and `MasonLab.DesignTokens.Tool` packages in this repository.

## What the tool touches

`design-tokens build` reads the token files named in `design-tokens.json` and writes only the output paths listed there,
relative to that file. Paths are not restricted to the folder, so review a configuration from someone else before you
run it, as you would a build script. The tool makes no network calls.
