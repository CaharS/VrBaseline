# CLAUDE.md — VrBaseline

Lightweight VR experience platform: experiences are built and edited inside the headset, advanced behaviours are written in C#. Keep it small, simple and cheap to render.

`Docs/PLAN.md` (Turkish) is the source of truth for goals, architecture, phases and decisions. Read the relevant section before design work. When a decision changes, update it there.

## Stack
- Unity `6000.3.27f2` on both machines (never upgrade on one side only). URP 17.3, Input System only (no legacy `UnityEngine.Input`).
- OpenXR 1.17 + XR Interaction Toolkit 3.5. Windows: SteamVR runtime, Oculus Touch / Touch Plus profiles. Android: Meta Quest support. Single Pass Instanced on both.
- **Controllers only.** Do not add XR Hands, hand tracking, Meta SDKs, AR Foundation, Composition Layers or Addressables. Ask before adding any package.
- `com.unity.ai.assistant` provides the Unity MCP connection: never remove it.

## Machines & Targets
- Mac (M1) = development, no headset Play mode. Windows (RTX 3070) = test via SteamVR + Steam Link + Quest 2.
- Active build target stays Standalone on both until the APK phase. Don't switch to Android.
- Code must still build for Quest later: Windows-only features (admin panel, free camera) go behind `UNITY_STANDALONE_WIN` or a runtime platform check.

## Layout
- Everything we own lives in `Assets/_Project/`. Code modules under `Scripts/`: `Core`, `Player`, `Experiences`, `Behaviours`, `Authoring`, `Admin`. Namespace = folder (`VrBaseline.<Module>...`).
- Assemblies: `VrBaseline.Runtime` (`Scripts/`, except `Core/Lens/`, which an `.asmref` compiles into URP's core assembly), `VrBaseline.Admin` (`Scripts/Admin/`, Windows + Editor only), `VrBaseline.Editor` (`Editor/`), `VrBaseline.Tests.EditMode` (`Tests/EditMode/`).
- **Before creating or moving any file, load the `project-structure` skill** (full map, dependency direction, check script). Run its check at the end of such tasks.
- `Assets/Samples/XR Interaction Toolkit/` = Starter Assets, reference and temporary rig only. Don't edit it (package updates overwrite it); copy what you need into `_Project` and make it lean.
- Base objects and variants are JSON templates in `Assets/StreamingAssets/Templates/platform.json`; furniture, nature, food and weapons are placeholders made of plain shapes in `things.json` beside it (no models from outside); built-in experiences are in `Assets/StreamingAssets/Experiences/`.
- Build scene: `Assets/_Project/Scenes/Core.unity` (rig, session, Hub). Experiences are loaded into it.
- After changing `platform.json`, run `VrBaseline > Build Museum`; a test fails when the museum is out of date.
- Ignore: `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `_PackageBackup/`, generated `*.csproj` / `*.slnx`.

## Architecture Invariants
- An experience is **data** (JSON: objects, behaviours + settings, tags, sensor → filter → effect links, experience settings), not a Unity scene. Scenes are only for the Core skeleton.
- Behaviours are C# components that register themselves in the catalog and serialize their settings to that data. Packages never contain code.
- Data format is versioned. Old experience files must keep loading; new fields get safe defaults.
- Every feature respects per-experience settings (locomotion, turn, hand mode, grab, physics...). No hard-coded player rules.
- Physics only where needed: static environment colliders, `Rigidbody` only on grabbable / throwable / topple-able objects, sleeping when idle, continuous collision for fast objects. Fixed timestep matches headset refresh.

## Performance Budget
- Quest 2 native budget everywhere: 72 Hz, ~100–200 draw calls per frame. Must also run on GTX 1050 class.
- URP: no post-processing, baked lighting, MSAA 4x, no realtime shadows unless agreed.
- Hot paths (`Update`, `FixedUpdate`, per-object code): no `Find`, `GetComponent`, LINQ, string building or allocations. Cache in `Awake()`, use `CompareTag()` and non-alloc physics queries.

## C# Rules
- Unity 6 APIs: `rb.linearVelocity`, `FindFirstObjectByType` / `FindAnyObjectByType` (never `FindObjectOfType`).
- Prefer XRI's existing interactors/interactables and events over reimplementing them; extend only where XRI falls short.
- Lifecycle: subscribe in `OnEnable()`, always unsubscribe in `OnDisable()` (static events too), stop coroutines there.
- Async: coroutines or `Awaitable`, no UniTask. `async void` only for Unity messages, with errors handled; check the object still exists after each `await`.
- Never rename or remove a serialized field without `[FormerlySerializedAs]`.
- English in code, logs and asset names. No XML doc blocks or narration comments; a short comment only for non-obvious invariants.
- Remove dead code you introduce; report pre-existing dead code instead of deleting it.

## Scene / Prefab / Settings Work
- Use `unity-mcp` for scenes, prefabs, components and references; load the `unity-mcp-lean` skill first. For code research follow `surgical-search`. Don't read or hand-edit `.unity` / `.prefab` / `.asset` YAML or write `.meta` files. Move/rename assets through Unity so GUIDs survive.
- Before editor edits: `isPlaying == false`, know whether you edit the prefab asset or a scene override, save explicitly.
- Before loading a scene or running tests, check the active scene's `isDirty`: save your own edits, warn about unexpected ones. If a `unity-mcp` call hangs, don't retry: a Unity dialog may be blocking it. Ask the user to look; never answer Save/Reload dialogs without approval.
- Changes to `ProjectSettings/`, XR/OpenXR settings, quality levels or URP assets: say exactly what changed and why; they affect both machines.
- If `unity-mcp` is unreachable: continue with C# work, say compile/console were not verified, and list manual editor steps.

## Verification
- After code changes: compile + Unity Console via `unity-mcp`; fix errors and warnings you introduced.
- Logic and data format changes: EditMode tests where practical (serialization round-trips especially). Load the `editmode-testing` skill to write or run them.
- Small edits: compile + Console, plus the affected test class if logic changed. Full test run only when a plan is finished, after data format / loader / catalog changes, or when asked.
- Say what was verified and what wasn't.
- Headset feel (grab, throw, latency, comfort) can't be tested on the Mac. End with a short "test on Windows/Quest" checklist when relevant.

## Git
- Every asset or `.cs` is committed with its `.meta`.
- Large binaries (models, textures, audio) go through Git LFS. LFS may not be installed yet: check before adding any.
- Work directly on `main`. Don't create or switch branches unless the user asks.
- Never rewrite history, force-push or change remotes.
- The user tests on the Windows machine from the commits. Whenever work reaches a point where it needs a headset test: verify, commit without asking, then give the test list (main focus first). The user pushes. At any other point commit only when asked.

## Workflow & Communication
- No research loops: don't repeat a search or read already in context. Once the edit site is known, edit. If several steps bring nothing new, stop and report with one question.
- If 2 fixes based on the same assumption fail, stop patching and test the assumption itself.
- Requirements are fixed, hypotheses are not: if a fix needs a requirement changed, stop and ask.
- Push back directly on risky scope, weak assumptions or unnecessary complexity.
- Reply in Turkish. Short: result first, then only what the user must decide or verify. No step-by-step recap.
- Don't paste code or diffs unless asked; reference `file:line`.
