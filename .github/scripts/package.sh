#!/usr/bin/env bash
# Packages a Release build of BetterUIX as the mod zip and checks it.
#
# Usage: package.sh <build-output-dir> <dest-dir>
#   <build-output-dir>  the BetterUIX OutputPath for Release: BetterUIX/bin/Release/Mods/betteruix
#   <dest-dir>          where betteruix_<version>.zip is written
# Run from the repository root (reads BetterUIX/modinfo.json, LICENSE, THIRD-PARTY-NOTICES.md).
#
# The zip holds an allowlist only (the same as build.ps1): BetterUIX.dll, BetterUIX.pdb, modinfo.json,
# modicon.png (when present), LICENSE, THIRD-PARTY-NOTICES.md and the assets/ folder. The
# BetterUIX.Controls sources are compiled into BetterUIX.dll, and BetterMods' early-load hook needs
# exactly ONE .dll at the mod root.
#
# Fails when an expected file is missing, when the zip root does not hold exactly one .dll, when a
# built binary carries a local absolute path (i.e. the Release PathMap did not apply), or when
# BetterUIX.dll lacks one of the embedded Lucene.NET dependency resources.
#
# Writes to GITHUB_OUTPUT (when set): version, zip-name, zip-path, artifact-name.
set -euo pipefail

out="${1:?usage: package.sh <build-output-dir> <dest-dir>}"
dest="${2:?usage: package.sh <build-output-dir> <dest-dir>}"

fail() {
  echo "::error::$*"
  exit 1
}

modinfo=BetterUIX/modinfo.json
version="$(jq -er '.version' "$modinfo")"
[[ "$version" =~ ^[0-9]+\.[0-9]+\.[0-9]+(-[0-9A-Za-z.]+)?$ ]] \
  || fail "$modinfo version '$version' is not x.y.z or x.y.z-suffix"
zip_name="betteruix_${version}.zip"

build_files=(BetterUIX.dll BetterUIX.pdb modinfo.json)
optional_build_files=(modicon.png)
repo_files=(LICENSE THIRD-PARTY-NOTICES.md)

[ -d "$out" ] || fail "Build output folder '$out' does not exist"
[ -d "$out/assets" ] || fail "Missing from the build output: $out/assets/"

for f in "${build_files[@]}"; do
  [ -f "$out/$f" ] || fail "Missing from the build output: $out/$f"
done
for f in "${repo_files[@]}"; do
  [ -f "$f" ] || fail "Missing from the repository root: $f"
done
cmp -s "$out/modinfo.json" "$modinfo" || fail "$out/modinfo.json differs from $modinfo - stale build output?"

# PathMap check. NUL bytes are dropped first so UTF-16 strings (the user-string heap) are matched
# as well as UTF-8 ones (the PDB path in the debug directory).
needles=(-e '/home/runner' -e 'C:\Users')
if [ -n "${GITHUB_WORKSPACE:-}" ]; then needles+=(-e "$GITHUB_WORKSPACE"); fi
for f in BetterUIX.dll BetterUIX.pdb; do
  hits="$(LC_ALL=C tr -d '\000' < "$out/$f" | LC_ALL=C grep -a -o -i -F "${needles[@]}" | sort -u || true)"
  [ -z "$hits" ] || fail "$f contains local absolute paths (PathMap did not apply): $(printf '%s' "$hits" | tr '\n' ' ')"
done

# The handbook search's Lucene.NET dlls are embedded in BetterUIX.dll as resources BetterUIX.Deps.<file>.dll (BetterUIX.csproj
# target BetterUixEmbedDependencies), never shipped as files. Their names sit in the metadata string heap (UTF-8).
for dep in J2N Lucene.Net Lucene.Net.Analysis.Common Microsoft.Extensions.Configuration.Abstractions Microsoft.Extensions.Primitives; do
  LC_ALL=C grep -a -q -F "BetterUIX.Deps.${dep}.dll" "$out/BetterUIX.dll" \
    || fail "BetterUIX.dll does not embed BetterUIX.Deps.${dep}.dll"
done

mkdir -p "$dest"
dest_abs="$(cd "$dest" && pwd)"
zip_path="$dest/$zip_name"
zip_abs="$dest_abs/$zip_name"
rm -f "$zip_abs"

# Stage the allowlist so the zip root is the mod root and assets/ keeps its folder structure.
stage="$(mktemp -d "${RUNNER_TEMP:-/tmp}/betteruix-pkg.XXXXXX")"
trap 'rm -rf "$stage"' EXIT
for f in "${build_files[@]}"; do cp "$out/$f" "$stage/"; done
for f in "${optional_build_files[@]}"; do
  if [ -f "$out/$f" ]; then cp "$out/$f" "$stage/"; fi
done
for f in "${repo_files[@]}"; do cp "$f" "$stage/"; done
cp -R "$out/assets" "$stage/assets"

# -r: recurse into assets/; -X: no extra file attributes; -D: no directory entries.
(cd "$stage" && zip -q -r -X -D "$zip_abs" .)

# Exactly one .dll at the zip root (BetterMods' early-load contract), and it is BetterUIX.dll.
root_dlls="$(unzip -Z1 "$zip_abs" | grep -v '/' | grep -i '\.dll$' || true)"
[ "$root_dlls" = "BetterUIX.dll" ] \
  || fail "The zip root must hold exactly one .dll (BetterUIX.dll), found: $(printf '%s' "$root_dlls" | tr '\n' ' ')"

# Nothing outside the allowlist at the zip root.
unexpected="$(unzip -Z1 "$zip_abs" | grep -v '^assets/' \
  | grep -v -x -F -e BetterUIX.dll -e BetterUIX.pdb -e modinfo.json -e modicon.png \
      -e LICENSE -e THIRD-PARTY-NOTICES.md || true)"
[ -z "$unexpected" ] || fail "Unexpected zip contents: $(printf '%s' "$unexpected" | tr '\n' ' ')"

echo "Packaged $zip_path:"
unzip -l "$zip_abs"

if [ -n "${GITHUB_OUTPUT:-}" ]; then
  {
    echo "version=$version"
    echo "zip-name=$zip_name"
    echo "zip-path=$zip_path"
    echo "artifact-name=betteruix_${version}"
  } >> "$GITHUB_OUTPUT"
fi
