# Game Project

A survival factory game: Stardew Valley–style top-down pixel-art movement
and presentation, with GregTech: New Horizons–style long-form technological
progression and automation. Windows desktop, built for years of continuous
expansion.

## Start here

- [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) — how the project is
  structured and why. Read this first.
- [`docs/ROADMAP.md`](docs/ROADMAP.md) — the phased plan from empty repo to
  live release.
- [`docs/CODING_STANDARDS.md`](docs/CODING_STANDARDS.md) — conventions and
  testing expectations.
- [`docs/CONTENT_AUTHORING.md`](docs/CONTENT_AUTHORING.md) — how to add
  items, recipes, machines, tech nodes, quests, and biomes as data, with no
  code changes.
- [`docs/adr/`](docs/adr/) — the record of major decisions and why they
  were made.

## Layout

```
src/Game.Core/           plain C# simulation — no Godot references
src/Game.Presentation/   the Godot project (rendering, input, UI)
content/                 JSON game content (items, recipes, machines, ...)
tests/Game.Core.Tests/   xUnit tests for the simulation core
tools/                   content validator and future authoring tools
docs/                    architecture, roadmap, standards, ADRs
```

## Getting set up

Prerequisites: [Godot 4.x (.NET/C# build)](https://godotengine.org/download)
and the [.NET 8 SDK](https://dotnet.microsoft.com/download).

1. Build and test the simulation core (no Godot needed for this step):
   ```
   dotnet test tests/Game.Core.Tests
   ```
2. Open `src/Game.Presentation/project.godot` in the Godot editor. The first
   time you open it, Godot will regenerate its own solution/project files
   (this is normal for a Godot C# project) and pick up the reference to
   `Game.Core`.
3. Press play in the editor to run the game.

## Contributing to your future self

If a change would still make sense with no graphics at all, it belongs in
`Game.Core` and should have a test. If it's about how something looks,
sounds, or is clicked, it belongs in `Game.Presentation`. See
`docs/ARCHITECTURE.md` §3 for the full reasoning — this one rule is what
keeps the codebase sane as it grows.
