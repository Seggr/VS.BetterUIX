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
# built binary carries a local absolute path (i.e. the Release PathMap did not apply), or when the dll's
# Vintage Story references do not match the game in VINTAGE_STORY (and VS_GAME_VERSION, when set) or do
# not fit modinfo.json's dependencies.game (check-game-refs.ps1, needs pwsh; the zip is then deleted).
#
# Environment: VINTAGE_STORY (required; the game folder the build used), VS_GAME_VERSION and
# VS_LIB_FALLBACK (optional; set by the CI workflow and the setup-vintagestory action).
#
# Writes to GITHUB_OUTPUT (when set): version, zip-name, zip-path, artifact-name.
set -euo pipefail

out="${1:?usage: package.sh <build-output-dir> <dest-dir>}"
dest="${2:?usage: package.sh <build-output-dir> <dest-dir>}"
: "${VINTAGE_STORY:?VINTAGE_STORY must name the game folder the build compiled against}"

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

# The game build the packaged dll references (build.ps1 -Package's checks, see check-game-refs.ps1): its Vintage
# Story references must match the game in VINTAGE_STORY (VS_GAME_VERSION when set; 1.22.0 gives 1.0.0.0) and fit
# the packaged modinfo.json's dependencies.game. On failure the zip is deleted.
check="$stage/.check"
mkdir -p "$check"
unzip -p "$zip_abs" BetterUIX.dll > "$check/BetterUIX.dll"
unzip -p "$zip_abs" modinfo.json > "$check/modinfo.json"
if ! pwsh -NoLogo -NoProfile -NonInteractive -File .github/scripts/check-game-refs.ps1 \
    -Dll "$check/BetterUIX.dll" -Modinfo "$check/modinfo.json" -GameDir "$VINTAGE_STORY" \
    -GameVersion "${VS_GAME_VERSION:-}" -LibFallback "${VS_LIB_FALLBACK:-}" \
    -Label 'BetterUIX (release package)' \
    -Hint 'build against the game modinfo.json declares (VS_GAME_VERSION in .github/workflows/ci.yml)'; then
  rm -f "$zip_abs"
  echo "Zip deleted: $zip_path"
  exit 1
fi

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
