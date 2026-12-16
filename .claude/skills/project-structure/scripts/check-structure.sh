#!/usr/bin/env bash
# Checks VrBaseline's folder conventions. Read-only. Exit 1 if any issue is found.
# Usage: bash .claude/skills/project-structure/scripts/check-structure.sh

cd "$(git rev-parse --show-toplevel 2>/dev/null || pwd)" || exit 2
[ -d Assets ] || { echo "Run from inside the VrBaseline repo."; exit 2; }

ISSUES=0
report() { echo "  - $1"; ISSUES=$((ISSUES + 1)); }
section() { echo "$1"; }
TMP=$(mktemp)
trap 'rm -f "$TMP"' EXIT
# Print collected lines and add them to the issue count (runs in the main shell, not a pipe).
tally() { [ -s "$TMP" ] && { cat "$TMP"; ISSUES=$((ISSUES + $(grep -c . "$TMP"))); }; : > "$TMP"; }

MODULES="Core Player Experiences Behaviours Authoring Admin"
LAYERS="Core Player Behaviours Experiences Authoring"   # low -> high
LFS_LIMIT_KB=1024

layer_index() { i=0; for l in $LAYERS; do [ "$l" = "$1" ] && { echo $i; return; }; i=$((i + 1)); done; echo -1; }

section "Code outside Assets/_Project:"
find Assets -name "*.cs" \
  -not -path "Assets/_Project/*" -not -path "Assets/Samples/*" -not -path "Assets/TextMesh Pro/*" \
  | while read -r f; do echo "  - $f"; done > "$TMP"; tally

section "Unknown folders directly under Scripts/:"
if [ -d Assets/_Project/Scripts ]; then
  for d in Assets/_Project/Scripts/*/; do
    [ -d "$d" ] || continue
    name=$(basename "$d")
    case " $MODULES " in *" $name "*) ;; *) report "$d (allowed: $MODULES)";; esac
  done
  for f in Assets/_Project/Scripts/*.cs; do
    [ -f "$f" ] || continue
    [ "$(basename "$f")" = "AssemblyInfo.cs" ] || report "$f (loose script; put it in a module folder)"
  done
fi

section "Namespace / folder mismatch:"
for root in Scripts Editor Tests/EditMode; do
  base="Assets/_Project/$root"
  [ -d "$base" ] || continue
  case $root in
    Scripts) prefix="VrBaseline" ;;
    Editor) prefix="VrBaseline.Editor" ;;
    Tests/EditMode) prefix="VrBaseline.Tests" ;;
  esac
  find "$base" -name "*.cs" -not -name "AssemblyInfo.cs" | while read -r f; do
    rel=$(dirname "${f#"$base"/}")
    if [ "$rel" = "." ] || [ "$rel" = "$(dirname "$f")" ]; then expected="$prefix"; else expected="$prefix.$(echo "$rel" | tr '/' '.')"; fi
    ns=$(grep -m1 -E '^[[:space:]]*namespace[[:space:]]+' "$f" | sed -E 's/^[[:space:]]*namespace[[:space:]]+([A-Za-z0-9_.]+).*/\1/')
    [ "$ns" = "$expected" ] || echo "  - $f: '${ns:-<none>}' (expected '$expected')"
  done
done > "$TMP"; tally

section "Lower layer using a higher layer (Core <- Player <- Behaviours <- Experiences <- Authoring):"
if [ -d Assets/_Project/Scripts ]; then
  for mod in $LAYERS; do
    [ -d "Assets/_Project/Scripts/$mod" ] || continue
    mi=$(layer_index "$mod")
    for other in $LAYERS; do
      oi=$(layer_index "$other")
      [ "$oi" -gt "$mi" ] || continue
      grep -rlE "VrBaseline\.$other\b" "Assets/_Project/Scripts/$mod" --include="*.cs" 2>/dev/null \
        | while read -r f; do echo "  - $f references VrBaseline.$other"; done
    done
    grep -rlE "VrBaseline\.(Admin|Editor)\b" "Assets/_Project/Scripts/$mod" --include="*.cs" 2>/dev/null \
      | while read -r f; do echo "  - $f references Admin/Editor"; done
  done
fi > "$TMP"; tally

section "UnityEditor in runtime code (move it to _Project/Editor/):"
[ -d Assets/_Project/Scripts ] && grep -rlE "using[[:space:]]+UnityEditor|UnityEditor\." Assets/_Project/Scripts --include="*.cs" 2>/dev/null \
  | while read -r f; do echo "  - $f"; done > "$TMP"; tally

section "Dump folders (Utils/Helpers/Misc/Common/Managers):"
[ -d Assets/_Project ] && find Assets/_Project -type d \( -iname Utils -o -iname Utilities -o -iname Helpers -o -iname Misc -o -iname Common -o -iname Managers \) \
  | while read -r d; do echo "  - $d"; done > "$TMP"; tally

section "Missing .meta (not imported by Unity yet):"
find Assets/_Project Assets/StreamingAssets -mindepth 1 -not -name "*.meta" -not -name ".DS_Store" 2>/dev/null \
  | while read -r p; do [ -e "$p.meta" ] || echo "  - $p"; done > "$TMP"; tally

section "Orphan .meta (asset deleted or moved outside Unity):"
find Assets -name "*.meta" | while read -r m; do [ -e "${m%.meta}" ] || echo "  - $m"; done \
  > "$TMP"; tally

section "Binaries over ${LFS_LIMIT_KB} KB not tracked by Git LFS:"
find Assets -type f -size +${LFS_LIMIT_KB}k \
  \( -iname "*.fbx" -o -iname "*.obj" -o -iname "*.blend" -o -iname "*.png" -o -iname "*.jpg" -o -iname "*.jpeg" \
     -o -iname "*.tga" -o -iname "*.psd" -o -iname "*.exr" -o -iname "*.hdr" -o -iname "*.tif" -o -iname "*.wav" \
     -o -iname "*.mp3" -o -iname "*.ogg" -o -iname "*.mp4" -o -iname "*.mov" \) \
  | while read -r f; do
      git check-attr filter -- "$f" 2>/dev/null | grep -q "filter: lfs" || echo "  - $f"
    done > "$TMP"; tally

echo
if [ "$ISSUES" -eq 0 ]; then echo "OK: structure is clean."; exit 0; fi
echo "$ISSUES issue(s) found."
exit 1
