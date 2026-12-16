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
   - Use `Unity_ManageScene` with bounded `Depth` when inspecting hierarchy.
   - Use `Unity_ReadConsole` with `Types` / `FilterText` / small `Count` and `IncludeStacktrace: false` unless a stack trace is needed.

3. **Batch and verify cleanly**
   - Confirm `isPlaying == false` via `Unity_ManageEditor` before editing scenes or prefabs.
   - Know whether you are editing a prefab asset or a scene instance (override); prefer editing the asset.
   - Save scenes/prefabs explicitly via `Unity_ManageScene` after edits.
   - After script changes, check compile + `Unity_ReadConsole` (errors/warnings only) before moving on.

4. **If unity-mcp is unreachable**
   - Don't retry in a loop. Continue with C# work, say compile/console were not verified, and list the manual Editor steps for the user.
