---
name: editmode-testing
description: >-
  Writes and runs NUnit EditMode tests in VrBaseline.Tests.EditMode via
  unity-mcp. Use when adding or running tests, or after changing logic, the
  experience data format, templates, behaviours or links.
---

# EditMode Testing

## Writing

- Place: `Assets/_Project/Tests/EditMode/<Module>/<Feature>Tests.cs`, `namespace VrBaseline.Tests.<Module>`. Model new fixtures on an existing one: `Behaviours/LinkTests.cs` (components, ports), `Experiences/ExperienceFileTests.cs` (JSON, loading).
- Create objects in `[SetUp]`, destroy them with `Object.DestroyImmediate` in `[TearDown]` (ScriptableObjects and materials too). Unsubscribe `static` events there.
- Tests that write files use a unique folder under `Path.GetTempPath()`, deleted in `[TearDown]`. Never write to `StreamingAssets` or `persistentDataPath`.
- `VrBaseline.Runtime` already exposes internals to the test assembly: prefer an `internal` hook over reflection.
- `Awake` / `OnEnable` don't run on `AddComponent` in edit mode. `Configure` methods must not rely on `Awake` caches.
- Expected warnings and errors: declare them with `LogAssert.Expect`.
- Data format changes need a round-trip test and an old-version file test.

## How much to run

- **Small or local edit:** compile + Console. If logic changed, also the affected test class.
- **Full assembly:** once all steps of a plan are done, after data format / loader / catalog changes, or when the user asks.
- **None:** docs, layout or visual tweaks.

## Running

1. After editing C#: `AssetDatabase.Refresh()` in one `Unity_RunCommand`, then `Unity_ManageEditor` `GetState` with `WaitForCompletion: true` until `IsCompiling` is false. Check the Console for compile errors.
2. Confirm `IsPlaying` is false and the active scene is not dirty (`Unity_ManageScene` `GetActive`): a save dialog blocks the run.
3. Run [RunEditModeTests.md](./examples/RunEditModeTests.md). Change only its filter; don't improvise another runner.
4. Read the `pass= fail= skip=` line. The call can return `success:false` just because a test logs an expected warning; only `fail` above 0, or a missing result line, is a failure.
5. Never skip or relax an assertion to get a green run.

## `Unity_RunCommand` traps (don't retry these)

- `TestRunnerApi.RunSync` does not exist.
- Nested classes inside `CommandScript` get duplicated by the tool's rewriter (CS0103). Implement interfaces on `CommandScript` itself.
- `System.Reflection` in a command comes back as a bare "Object reference not set". Make the member `internal` and test it from the test assembly.
