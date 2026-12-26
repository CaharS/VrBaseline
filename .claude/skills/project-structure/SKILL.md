---
name: project-structure
description: >-
  Map of where everything lives in VrBaseline and where new files go. Use before
  creating any new script, asset, scene, prefab or folder, when unsure where a
  system lives, and run its check script at the end of any task that added,
  moved or renamed files.
---

# Project Structure

Predictable paths mean fewer searches. Every new file goes to the place below; if it fits nowhere, stop and ask instead of inventing a folder.

## Map

```
Assets/
├─ _Project/                      everything we own
│  ├─ Scripts/                    VrBaseline.Runtime   (namespace VrBaseline.<Module>)
│  │  ├─ Core/                    always-on platform: rig bootstrap, input, fade/comfort, haptics,
│  │  │                           spatial audio, reset/respawn, in-headset debug overlay, platform checks
│  │  │  └─ Lens/                 view zoom; compiled into URP's core assembly (.asmref), nothing else goes here
│  │  ├─ Player/                  locomotion, turning, stance, hand modes, grab, throw, weight,
│  │  │                           two-hand grab, physical body parts (head, hands), the visible body,
│  │  │                           its measuring and its mirror image
│  │  ├─ Experiences/             experience data model, JSON serialization + versioning, loader/unloader,
│  │  │                           experience settings, edit/play mode + snapshot, package format, Hub
│  │  ├─ Behaviours/              catalog + every behaviour a user can attach to an object
│  │  │  ├─ Catalog/              registry, behaviour base type/attributes, settings schema
│  │  │  ├─ Objects/              grabbable, physical, solid, socket, spawner...
│  │  │  ├─ Sensors/              area, button, lever, pressure plate...
│  │  │  ├─ Filters/              tag filters
│  │  │  └─ Effects/              confetti, sound, light, move, spawn, reset...
│  │  ├─ Authoring/               in-headset editor (Phase 3): place, transform, property panel, link tool
│  │  └─ Admin/                   VrBaseline.Admin — Windows + Editor only (Phase 8): monitor editor,
│  │                              player view, free camera, live settings, perf readout
│  ├─ Editor/                     VrBaseline.Editor — Unity Editor tooling only
│  ├─ Tests/EditMode/             VrBaseline.Tests.EditMode — NUnit
│  ├─ Scenes/                     Core.unity (+ Hub when needed)
│  │  └─ Sandbox/                 hand-built experiment scenes (Phase 1b), test scenes
│  ├─ Prefabs/                    Rig/, Objects/, UI/
│  ├─ Materials/
│  ├─ Input/                      Input Action assets
│  ├─ Config/                     ScriptableObject configs
│  └─ Art/                        Models/, Textures/, Audio/  (binaries → Git LFS)
├─ StreamingAssets/               JSON shipped with the app, read-only at runtime
│  ├─ Templates/platform.json     base objects and their variants
│  ├─ Templates/things.json       furniture, nature, food, weapons made of plain shapes (not in the museum)
│  └─ Experiences/                built-in experience files
├─ Samples/                       XRI Starter Assets — reference only, never edit
├─ Settings/, XR/, XRI/           URP, OpenXR, XRI project settings (Unity-managed)
└─ TextMesh Pro/                  TMP resources (Unity-managed)
```

Folders are created on first use, not up front (Git doesn't track empty folders and Unity would churn their `.meta`). Create them through Unity (`unity-mcp`) or let Unity import them so `.meta` files are generated.

## Where does it go?

| New thing | Place |
|---|---|
| Something every experience needs, independent of the player | `Scripts/Core/` |
| How the player moves, grabs, throws or collides | `Scripts/Player/` |
| Data, saving/loading, settings, edit/play switch | `Scripts/Experiences/` |
| Anything a VR user can attach to an object from the catalog | `Scripts/Behaviours/<Kind>/` |
| Tools used inside the headset to build experiences | `Scripts/Authoring/` |
| Desktop/monitor-only feature | `Scripts/Admin/` |
| Code that uses `UnityEditor` | `Editor/` (never in `Scripts/`, not even behind `#if`) |
| Built-in sample experience | `StreamingAssets/Experiences/<name>.json` |
| New base object or variant made of existing behaviours | `StreamingAssets/Templates/platform.json` (no code, no prefab) |
| New thing made of plain shapes (furniture, food...) | `StreamingAssets/Templates/things.json` |
| Something from `Samples/` you need to change | copy into the matching `_Project` folder, then trim it |

## Rules

- Namespace = folder: `Scripts/Behaviours/Sensors/AreaSensor.cs` → `namespace VrBaseline.Behaviours.Sensors`. One public type per file, file name = type name.
- Dependency direction: `Core` ← `Player` ← `Behaviours` ← `Experiences` ← `Authoring`. Lower layers never reference higher ones; use events or interfaces in the lower layer instead. Only `Admin` and `Editor` may reference everything, and nothing references them.
- Need tests to reach internals: add `Scripts/AssemblyInfo.cs` with `[assembly: InternalsVisibleTo("VrBaseline.Tests.EditMode")]` the first time; prefer `internal` hooks over reflection.
- No `Utils/`, `Helpers/`, `Misc/`, `Common/`, `Managers/` dump folders. A helper lives next to the module that uses it; if two modules share it, it goes in `Core/`.
- New module folder or new asmdef: only with a clear reason. Update this map and the Layout section in `CLAUDE.md` in the same change.
- Names: PascalCase for scripts, prefabs, scenes and folders. Asset names in English.

## Check

At the end of a task that added, moved or renamed files, run:

```bash
bash .claude/skills/project-structure/scripts/check-structure.sh
```

It reports code outside `_Project`, unknown module folders, namespace/folder mismatches, `UnityEditor` in runtime code, dump folders, missing or orphan `.meta` files and large binaries not tracked by LFS. Fix what you introduced; report pre-existing issues instead of fixing them silently. A missing `.meta` usually means Unity hasn't imported the file yet: refresh via `unity-mcp`, don't hand-write it.
