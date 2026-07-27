# Project orientation for Claude

Read this first in any new session on this repo. It's a status/handoff
note, not the design itself — the actual architecture lives in `docs/` and
is linked below.

## What this project is

A survival factory game: Stardew Valley–style top-down pixel-art movement
and presentation, with GregTech: New Horizons–style long-form technological
progression (era/voltage-tier gated automation, deep recipe chains).
Standalone Windows desktop app. Intended as a multi-year, continuously
expanded project — the architecture was chosen specifically to keep years
of future content/features cheap to add.

## Key decisions already made (don't relitigate without a reason)

- **Engine/language:** Godot 4.x, .NET/C# build, C# throughout (no
  GDScript). See `docs/adr/0001-engine-and-language.md`.
- **Content is JSON**, not Godot Resources, loaded by a `ContentRegistry` in
  `Game.Core`. See `docs/adr/0002-content-as-json.md` and
  `docs/CONTENT_AUTHORING.md`.
- **All state mutation goes through `ICommand`** objects processed by a
  `CommandProcessor`, specifically so co-op multiplayer can be added later
  (host-authoritative state sync, not lockstep) without rewriting
  simulation systems. See `docs/adr/0003-command-pattern-for-multiplayer-readiness.md`.
  Multiplayer itself is **not** being built yet.
- **Hard split:** `src/Game.Core` is a plain C# class library with zero
  Godot references (all game rules/state, unit-testable headlessly).
  `src/Game.Presentation` is the actual Godot project (rendering, input,
  UI only — no gameplay rules). This split is the single most
  important thing to preserve as the codebase grows — see
  `docs/ARCHITECTURE.md` §3 before putting logic in the wrong layer.
- User (the project owner) is comfortable coding but new to game dev
  specifically — explain engine-specific concepts (scene tree, tick vs
  frame, serialization) as they come up rather than assuming familiarity.

## Where to look for detail

| Question | Doc |
|---|---|
| How is the whole thing designed, and why? | `docs/ARCHITECTURE.md` |
| What's the plan, phase by phase? | `docs/ROADMAP.md` |
| How do I write code that fits the project? | `docs/CODING_STANDARDS.md` |
| How do I add an item/recipe/machine/quest/tech/biome? | `docs/CONTENT_AUTHORING.md` |
| Why was a big decision made this way? | `docs/adr/` |

## Current state (as of 2026-07-27)

We are at the very start of **Phase 0 — Foundations** in `docs/ROADMAP.md`.
Done so far:

- All docs above written.
- Folder structure scaffolded per `docs/ARCHITECTURE.md` §10.
- `Game.sln`, `src/Game.Core/Game.Core.csproj` (net8.0 class library).
- One real system exists: `src/Game.Core/Simulation/TickManager.cs` — a
  fixed-rate tick clock (default 20 ticks/sec) that Presentation will drive
  from its own frame loop, decoupled from render rate per
  `docs/ARCHITECTURE.md` §5.1.
- `tests/Game.Core.Tests/` (xUnit) with `TickManagerTests.cs` covering it.

**Not done yet / not verified:**
- The .NET SDK and Godot 4.x are **not confirmed installed** on the dev
  machine — `dotnet test` has not actually been run successfully. This is
  the first thing to check in a new session before writing more code.
- No `src/Game.Presentation` Godot project files exist yet (no
  `project.godot`) — Phase 0 still needs the Godot project created (via the
  Godot editor itself, which generates its own project/csproj scaffolding)
  and wired to reference `Game.Core`.
- No `ContentRegistry`, no `*Definition` types, no actual content JSON, no
  player movement, no save system yet — all of Phase 0's remaining exit
  conditions (see `docs/ROADMAP.md`) are still open:
  - player sprite walks around a rendered tile world,
  - starting inventory loaded from a JSON item file via `ContentRegistry`,
  - save/load skeleton with `SaveVersion` from day one.

## Immediate next steps

1. Confirm/install .NET 8 SDK + Godot 4.x (.NET build) on this machine, then
   run `dotnet test tests/Game.Core.Tests` to verify the existing starter
   actually builds and passes.
2. Create the Godot project at `src/Game.Presentation/` via the Godot
   editor, add a reference to `Game.Core.csproj`, confirm cross-project
   build works end to end.
3. Build the rest of Phase 0 per `docs/ROADMAP.md`: minimal
   `ContentRegistry` + one `ItemDefinition` loaded from
   `content/items/*.json`, top-down player movement over a tilemap, and a
   versioned save/load skeleton.

Keep this file updated as phases complete or decisions change — it's the
first thing a new session should read.
