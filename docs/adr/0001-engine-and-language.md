# 0001 — Engine: Godot 4.x, Language: C# throughout

## Status
Accepted

## Context
Need a 2D top-down engine (Stardew-style movement/rendering) that can also
sustain a factory-sim simulation (GTNH-style automation at scale), targeting
Windows desktop, for a project expected to run for years.

Candidates considered: Unity (C#), Godot (GDScript or C#), custom/MonoGame.

## Decision
Godot 4.x using its .NET/C# build, with C# used for both the simulation core
and the presentation layer (no GDScript).

## Rationale
- Godot's 2D renderer and `TileMapLayer` are first-class, not a 3D engine's
  2D bolt-on — a good match for Stardew-style presentation.
- No runtime fees or licensing risk over a multi-year project, unlike
  Unity's post-2023 pricing model.
- C# over GDScript: static typing catches an entire class of "renamed an
  item ID, didn't update this one caller" bugs at compile time, which
  matters more here than in a short jam project given the years-long
  horizon. GDScript's dynamic typing is friendlier for very small scripts
  but this project's simulation core is not small.
- Godot 4's C# support lets `Game.Core` be a plain .NET class library with no
  engine reference at all (see ADR 0003 for why that matters).

## Consequences
- No Unity Asset Store ecosystem; expect to build more tooling in-house.
- C# in Godot has a slightly smaller community than GDScript-in-Godot for
  troubleshooting, though it's well-trodden.
- Full ECS (Unity DOTS-style) is not on the table; see ARCHITECTURE.md §5.2
  for the composition-based alternative chosen instead.
