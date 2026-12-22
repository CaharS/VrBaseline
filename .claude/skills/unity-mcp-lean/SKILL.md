---
name: unity-mcp-lean
description: >-
  Minimizes token usage when inspecting or editing Unity scenes, prefabs, assets,
  and console logs via unity-mcp. Use before calling unity-mcp tools or loading
  their schemas.
---

# Unity MCP Lean Workflow

Follow these rules to keep `unity-mcp` calls fast and low-token.

## Rules

1. **Check the cheatsheet before loading full tool schemas**
   - Look up common tool parameters in [tool-cheatsheet.md](./references/tool-cheatsheet.md) first.
   - Tools appear as `mcp__unity-mcp__<ToolName>`. If a tool is deferred, load its schema with `ToolSearch`; check the schema for an unlisted action or rare parameter.

2. **Never dump full scenes, prefabs, or console logs**
   - Never open `.unity`, `.prefab`, or `.asset` YAML files with `Read`; query them via `unity-mcp`.
   - Use `Unity_ManageGameObject` with `search_term` / `target` / `search_method` instead of dumping whole hierarchies.
   - Use `Unity_ManageScene` with bounded `Depth` (`0` or `1`) when inspecting hierarchy, or a targeted `Unity_RunCommand` query for specific components.
   - Use `Unity_ReadConsole` with `Types` / `FilterText` / small `Count` and `IncludeStacktrace: false` unless a stack trace is needed.
   - Use `Unity_ManageAsset` with `GeneratePreview: false` and a small `PageSize`, or `Unity_FindProjectAssets` for path lookups.

3. **Batch and verify cleanly**
   - Confirm `isPlaying == false` via `Unity_ManageEditor` before editing scenes or prefabs.
   - Know whether you are editing a prefab asset or a scene instance (override); prefer editing the asset.
   - Save scenes/prefabs explicitly via `Unity_ManageScene` after edits.
   - After script changes, check compile + Console (errors/warnings only) before moving on. `Unity_ReadConsole` can miss compile errors: also check `Unity_GetConsoleLogs` with a small `maxEntries`.
   - To run tests, use the `editmode-testing` skill.

4. **Avoid blocking Unity dialogs**
   - Never modify an open `.unity` / `.prefab` on disk. Before `Unity_ManageScene` `Load` / `Create` or a test run, check `isDirty` via `GetActive`: save your own edits, warn the user about unexpected ones.
   - If a call hangs or times out, a dialog (save scene, reload) is probably blocking Unity's main thread and every other call. Don't retry; ask the user to check the Editor and wait.
   - Never answer Save / Don't Save / Reload / Ignore without the user's approval.

5. **If unity-mcp is unreachable**
   - Don't retry in a loop. Continue with C# work, say compile/console were not verified, and list the manual Editor steps for the user.
