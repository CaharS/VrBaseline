# unity-mcp Lean Tool Cheatsheet

- **`Unity_ManageEditor`** (`required: Action`)
  - Props: `Action`, `LayerName`, `TagName`, `ToolName`, `WaitForCompletion`
- **`Unity_ManageScene`** (`required: Action`)
  - Props: `Action`, `BuildIndex`, `Depth`, `Name`, `Path`
  - Tip: Keep `Depth` small when inspecting hierarchy to avoid huge responses.
- **`Unity_ManageGameObject`** (`required: action`)
  - Props: `action`, `target`, `name`, `parent`, `search_method`, `search_term`, `search_in_children`, `search_inactive`, `find_all`, `component_name`, `component_properties`, `components_to_add`, `components_to_remove`, `include_non_public_serialized`, `position`, `rotation`, `scale`, `layer`, `tag`, `set_active`, `save_as_prefab`, `prefab_path`, `prefab_folder`, `primitive_type`
  - Tip: Target specific objects; avoid `find_all` without a narrow `search_term`.
- **`Unity_ManageAsset`** (`required: Action, Path, GeneratePreview`)
  - Props: `Action`, `Path`, `AssetType`, `Destination`, `FilterDate`, `FilterType`, `GeneratePreview`, `PageNumber`, `PageSize`, `Properties`, `SearchPattern`
  - Tip: Set `GeneratePreview: false` unless inspecting visual previews; use small `PageSize`.
- **`Unity_ReadConsole`** (`required: none`)
  - Props: `Action`, `Count`, `FilterText`, `Format`, `IncludeStacktrace`, `SinceTimestamp`, `Types`
  - Tip: Filter `Types` to errors/warnings, keep `Count` small, and keep `IncludeStacktrace: false` first.
- **`Unity_GetConsoleLogs`** (`required: none`)
  - Props: `logTypes`, `maxEntries`, `includeStackTrace`
- **`Unity_RunCommand`** (`required: Code`)
  - Props: `Code`, `Title`
