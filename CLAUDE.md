# KitchenEmpire
- Mobile-first single-player restaurant tycoon. Android primary, PC secondary.
- Unity (see ProjectSettings/ProjectVersion.txt), URP, C#. Isometric 3D orthographic camera, Synty Polygon assets.
- Put our scripts in Assets/_Project.
- Explain the plan and list the files that will change before editing.
- Make small changes. One feature at a time.
- Never edit Library, Temp, Logs, obj, UserSettings or generated *.csproj / *.sln.
- Never hand-edit .unity, .prefab or .meta files without asking first.
- Find the cause of an error before changing code.
- Prefer complete drop-in replacement files over partial snippets. ASCII-only in comments.
- Do not commit or push unless I ask.

## Architecture rules (never violate)
- Scene flow: AppBootstrap (index 0) -> PersistentUI (additive, never unloads) -> RestaurantRuntime (reloads daily).
- Exactly one EventSystem and one AudioListener, both in PersistentUI.
- No cross-scene references; scene reload = state reset. UI reads state, never owns it.
- Services live on GameContext.Current (save, game mode, pause, day timer).
- No global MonoBehaviour singletons (scene-scoped ones like OrderManager / TableManager are OK).
- Mid-day purchases go through PendingUpgrade, applied at next day start.
- Customers use a runtime-built NavMesh (RuntimeNavMeshBuilder, never NavMeshSurface).
  Staff who work behind the counter do NOT use NavMesh (counters are obstacles); they walk between stand points.
- Save data: single-slot JSON (SaveData v2).

## Driving the Unity Editor
- Use the unity-pipeline skill (.claude/skills/unity-pipeline) with the `unity command ...` CLI
  (package com.unity.pipeline) to recompile, run tests, read the Console and build.
- Run the architecture tests: `unity command test run --mode editor`.
- Build players with `unity command build run --confirm true --wait`.
- Final check on any change: zero Console errors (`unity command console status`).
