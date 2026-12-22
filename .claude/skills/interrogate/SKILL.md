---
name: interrogate
description: >-
  Adversarial review that tries to break a change or design in VrBaseline and
  keeps only findings proven by running real code. Use when asked to
  "interrogate", "stress test this", "challenge this" or "find blind spots".
---

# Interrogate

Try to break it. **A finding survives only when an actual run proves it.** Report; don't fix unless asked. No branches or commits.

## Steps

1. **Frame:** scope is what the user names, otherwise the working tree diff. Restate the intended behaviour in 2–4 lines; ask if it is unclear.
2. **Attack:** work through distinct angles: data and old files, lifecycle and reload, links and ports, grab/socket/physics edge cases, live settings changes, per-frame cost. Use subagents only if the user asks for them; they only draft probes in the scratchpad, since there is one Unity Editor.
3. **Verify:** run each repro yourself, one at a time: a failing EditMode test (`editmode-testing`), a `Unity_RunCommand` probe (`unity-mcp-lean`), or exact compiler/Console output. Keep it only if the output violates the stated intent. Merge findings with the same root cause.
4. **Clean up:** remove temporary tests, probes and their `.meta` files; leave no dirty scene.

Leave out style, naming and "might break later". "No verified findings" is a valid result. Suspicions that only a headset can confirm go in their own list, marked unproven.

## Output

- **Intent**
- **Verified findings:** title, repro, observed vs. expected, root cause `file:line`
- **Needs headset:** what to try on Windows/Quest
- **Dropped:** count and why
