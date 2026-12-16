---
name: surgical-search
description: >-
  Prevents token waste from reading large Unity YAML/generated files, package
  samples or whole scripts. Use when searching the codebase, inspecting
  unfamiliar files, or gathering context before editing.
---

# Surgical Search

Follow this workflow to keep context small during code research.

## Rules

1. **Never `Read` noisy or huge Unity files**
   - Skip `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `Build/`, `_PackageBackup/`, generated `*.csproj` / `*.slnx`.
   - Never open `.meta`, `.unity`, `.prefab`, or `.asset` YAML with `Read`. For scene/prefab state use `unity-mcp`; for a single setting in `ProjectSettings/` or `Assets/XR/` use a targeted `rg -n "<key>"`.
   - `Assets/Samples/` (XRI Starter Assets) and `Library/PackageCache/` are reference only: search them for a specific symbol, don't browse them.

2. **Locate first, then read a narrow range**
   - Project code lives in `Assets/_Project/` (see the `project-structure` skill for the map). Start there: `rg -n "<symbol>" Assets/_Project/`.
   - For XRI / OpenXR API questions, search the package source: `rg -n "<symbol>" Library/PackageCache/com.unity.xr.interaction.toolkit*/Runtime/`.
   - For a quick lookup, read only the relevant block with `offset` / `limit`. Read the whole script when you need to understand or edit it as a unit.
   - Do not re-read lines already in context unless the file changed.

3. **Stop exploring once root cause is clear**
   - Never repeat a search whose result is already known; once the edit site is known, edit and verify via compile/tests.
   - If several searches in a row bring nothing new, stop and report instead of widening the search.
