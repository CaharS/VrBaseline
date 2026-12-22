---
name: blast-radius
description: >-
  Finds what a change could break elsewhere in VrBaseline beyond what grep
  shows, and proves the key safety fact by running real code. Use when asked
  for "blast radius", "what could this break", or before finishing a risky
  change to the data format, loader, catalog, links, rig or grab physics.
---

# Blast Radius

Listing callers is not the job. Find the breakage grep misses, then prove safety by running code. Read-only: no fixes, commits or branches unless asked.

## Evidence ladder

Push the key fact as far down as is cheap, and say where it stopped:

1. Claimed only: worthless on its own.
2. Pointed at code: a real `file:line`.
3. Traced path: walked the failure step by step and showed it can't happen.
4. Ran code: a targeted EditMode test (`editmode-testing`) or `Unity_RunCommand` probe that fails loudly if wrong.
5. Verified live: short Play Mode run on the Mac with the simulator. Headset feel goes to the Windows/Quest checklist instead.

## Steps

1. Read the change (`git diff`): symbols added, changed, removed, plus behaviour that changed silently.
2. Find the one safety fact that makes it safe. Focus there, not on a long list of maybes.
3. Look where grep stops:
   - **Data:** old experience files and format version, missing-field defaults, template chain and diffs, renamed behaviour or port ids that only appear in JSON (`StreamingAssets/`), unknown behaviours kept on save.
   - **Links:** connect order, value sent on connect, loops, unlinking on unload.
   - **Lifecycle:** `Awake` / `OnEnable` / `OnDisable` order, coroutines and `Awaitable`s outliving their object, `static` events, lists and caches surviving an experience reload.
   - **Physics and grab:** ownership between hand, socket and seat; object destroyed, disabled or respawned while held; kinematic and collision-ignore state not restored; assumptions about a fixed `fixedDeltaTime` (it follows the headset rate).
   - **Settings:** each hand mode, locomotion and gravity option, including changes made live.
   - **Unity:** serialized field renames, prefab vs. scene overrides, code stripped by IL2CPP (`link.xml`), Windows-only code reaching Quest, `StreamingAssets` read without a web request on Android.
4. Prove the safety fact at step 4 or higher. If you can't run it, mark it **unproven**.

## Output

- **What it does:** including non-obvious effects.
- **The safety fact:** statement, ladder step, proof output.
- **Confirmed risks:** `file:line`, failure, likelihood and impact.
- **Cleared:** what was checked and why it is safe.
- **Lock it in:** cheapest regression test, plus what must be tried on the headset.
