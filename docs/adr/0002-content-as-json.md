# 0002 — Content lives as JSON under content/, not as Godot Resources

## Status
Accepted

## Context
GTNH-scale progression implies hundreds to thousands of items, recipes,
machines, tech nodes, and quests over the project's lifetime. This content
must be addable/editable without recompiling, and needs to survive years of
reordering and insertion without corrupting old saves.

Godot 4 supports custom `Resource` (`.tres`) types editable in the inspector,
which is a reasonable alternative for engine-native data.

## Decision
All gameplay content (items, recipes, machines, tech tree, quests, biomes)
is authored as JSON files under `content/`, parsed at boot by
`ContentRegistry` in `Game.Core` into strongly-typed `*Definition` objects.
Godot `Resource`s are still used for presentation-only data (sprite/animation
references, tile visuals) where the Godot inspector is genuinely the best
editing tool.

## Rationale
- JSON is diffable and mergeable in git; `.tres`/`.res` are workable but
  noisier to review and occasionally binary-adjacent.
- JSON is engine-independent — portable if the engine ever changes, and
  parseable by external tools (a future content validator, a spreadsheet
  export/import script, a wiki generator) without touching Godot at all.
- Keeping content parsing inside `Game.Core` (not Godot) keeps content
  loading unit-testable headlessly (referential-integrity checks run in
  xUnit, not by launching the editor).
- All cross-references use string IDs, never array index/enum ordinal, so
  inserting or reordering content never silently breaks an existing save.

## Consequences
- No inspector UI for editing content out of the box; a lightweight
  in-house content-validation tool (`tools/`) is the intended workflow,
  and a dedicated content editor is a plausible future addition once the
  schema stabilizes (see ROADMAP.md Phase 4).
- Every new content type needs a small amount of boilerplate (a
  `*Definition` C# type + a loader entry in `ContentRegistry`) the first
  time it's introduced — a one-time cost per *category* of content, not per
  item.
