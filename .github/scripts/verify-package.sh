#!/usr/bin/env bash
# Checks the package that `dotnet pack` wrote to the folder given, the same way in CI and in the
# publish workflow, before anything is shipped: exactly one .nupkg, at the csproj version, holding
# the tool set to run on newer runtimes, with the MIT license, the commit it was built from, and the
# README and icon that nuget.org shows, and a README with no link that nuget.org would render
# pointing nowhere.
set -euo pipefail

DIST=${1:?usage: verify-package.sh <folder holding the .nupkg>}
CSPROJ=src/Elekto.XsltApply.csproj
ID=Elekto.XsltApply
TOOL=tools/net10.0/any

VERSION=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$CSPROJ" | head -1)

mapfile -t PACKAGES < <(find "$DIST" -maxdepth 1 -name '*.nupkg')
if [ "${#PACKAGES[@]}" -ne 1 ]; then
  echo "::error::Expected one .nupkg in ${DIST}, found ${#PACKAGES[@]}."
  exit 1
fi
NUPKG=${PACKAGES[0]}

if [ "$(basename "$NUPKG")" != "${ID}.${VERSION}.nupkg" ]; then
  echo "::error::Expected ${ID}.${VERSION}.nupkg, found $(basename "$NUPKG")."
  exit 1
fi

# Each part is extracted to a file before it is searched: grep -q on a pipe exits at the first
# match, and with pipefail the writer it leaves behind would fail the check
WORK=$(mktemp -d)
trap 'rm -rf "${WORK:?}"' EXIT

unzip -Z1 "$NUPKG" > "$WORK/files.txt"
for f in "$TOOL/$ID.dll" "$TOOL/DotnetToolSettings.xml" "$TOOL/$ID.runtimeconfig.json" README.md elekto_logo_sq.300x300.png; do
  grep -qxF "$f" "$WORK/files.txt" \
    || { echo "::error::The package lacks ${f}."; exit 1; }
done

unzip -p "$NUPKG" "$TOOL/DotnetToolSettings.xml" > "$WORK/settings.xml"
grep -qF 'Command Name="elekto-xslt-apply"' "$WORK/settings.xml" \
  || { echo "::error::The tool is not installed as the command elekto-xslt-apply."; cat "$WORK/settings.xml"; exit 1; }

unzip -p "$NUPKG" "$TOOL/$ID.runtimeconfig.json" > "$WORK/runtimeconfig.json"
grep -qE '"rollForward": *"Major"' "$WORK/runtimeconfig.json" \
  || { echo "::error::The tool does not roll forward to newer .NET runtimes."; cat "$WORK/runtimeconfig.json"; exit 1; }

unzip -p "$NUPKG" "$ID.nuspec" > "$WORK/package.nuspec"
grep -qF '<license type="expression">MIT</license>' "$WORK/package.nuspec" \
  || { echo "::error::The package does not declare the MIT license."; exit 1; }
grep -qE '<repository type="git" url="https://github.com/elekto-com-br/elekto-xslt-apply" (branch="[^"]*" )?commit="[0-9a-f]{40}"' "$WORK/package.nuspec" \
  || { echo "::error::The package does not name the repository and the commit it was built from."; grep -F '<repository' "$WORK/package.nuspec" || true; exit 1; }

# nuget.org empties the target of a relative link in the README it shows, so the README links
# only absolute URLs and anchors; this checks what was packed, outside fenced code
unzip -p "$NUPKG" README.md > "$WORK/README.md"
awk '/^ *(```|~~~)/ { fenced = !fenced; next } !fenced' "$WORK/README.md" > "$WORK/README.prose"
grep -oE '\]\([^)[:space:]]+' "$WORK/README.prose" | cut -c3- > "$WORK/targets.txt" || true
if grep -vE '^(https?://|mailto:|#)' "$WORK/targets.txt" > "$WORK/relative.txt"; then
  echo "::error::The packed README links paths in the repository, which nuget.org renders pointing nowhere:"
  cat "$WORK/relative.txt"; exit 1
fi

echo "Package ${ID} ${VERSION} holds the tool elekto-xslt-apply, rolls forward, is MIT, names its commit, and its README renders on nuget.org."
