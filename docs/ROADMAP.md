# Roadmap

Phased from empty repo to a live, continuously-updated release. Each phase
has an explicit exit condition — don't move on because time passed, move on
because the condition is met. This is a solo/small-team long-term project;
phases are sized in "what has to be true," not calendar weeks, since pace
will vary.

## Phase 0 — Foundations
**Goal:** the two-layer architecture is real and provably wired together,
before any real gameplay is built on top of it.

- Repo, `Game.sln`, `Game.Core` class library, `Game.Presentation` Godot
  project referencing it.
- `TickManager` running a fixed-rate tick loop, callable headlessly from an
  xUnit test (no Godot process needed) to prove the Core/Presentation split
  is real, not aspirational.
- `ContentRegistry` loads a trivial `content/items/*.json` file and exposes
  one `ItemDefinition` — proves the data-driven pipeline end to end before
  any real content is authored.
- Player top-down movement + a rendered tile world in Godot (Stardew-style)
  — proves the 2D pipeline.
- Save/load skeleton with `SaveVersion` from day one, even if there's almost
  nothing to save yet. Retrofitting versioning after saves already exist in
  the wild is much more painful than starting with it.

**Exit condition:** a player sprite walks around a tile world whose starting
inventory came from a JSON file, and the game can save and reload that state.

## Phase 1 — Core loop prototype
**Goal:** validate that Command pattern + Content Registry + Tick Manager
actually support real gameplay, using a deliberately small slice.

- Resource gathering, inventory, a single crafting bench, one complete
  "era 1" tier (a Stone-Age-equivalent) with a handful of items/machines,
  fully data-driven.
- First `ICommand` implementations (craft, place, gather) exercised through
  real player input, not just tests.
- First quest chain (data-driven, DAG-capable even if only linear in
  practice at this size) guiding the player through era 1.

**Exit condition:** a new player can be handed the build, follow the quest
chain unassisted through era 1, and every item/recipe/machine involved
exists only as JSON.

## Phase 2 — Automation systems
**Goal:** the GTNH-flavored heart of the game — this is where the
performance architecture (§7 of ARCHITECTURE.md) first becomes load-bearing,
not theoretical.

- Belts/pipes (segment-based, struct-based item transport — no per-item
  nodes).
- Power networks with dirty-flagged topology recomputation.
- Multiblock machines.
- **A dedicated profiling pass is part of this phase, not deferred**: build
  a stress-test save with a large automated factory and confirm tick time
  stays bounded before adding more content on top.

**Exit condition:** a stress-test factory (target: define a concrete
machine/belt-count number once Phase 1 content exists to calibrate against)
holds a stable tick rate.

## Phase 3 — Progression depth
**Goal:** breadth of content, using the pipeline proven in Phases 1–2.

- Multiple tech eras/voltage tiers, tiered tools/machines.
- Biomes tied to progression gating.
- Expanded tech-tree DAG and quest content — multiple valid unlock paths,
  not a single rail.
- First balancing pass across the full progression curve.

**Exit condition:** a playtester can go from era 1 to the current final era
via more than one viable route.

## Phase 4 — Content scale-out
**Goal:** prove the architecture's core promise — that most future growth
is data, not code.

- Bulk content authoring toward GTNH-like scale, using the
  `tools/` content validator continuously (referential integrity across
  hundreds+ of items/recipes stops being eyeballable well before this
  phase).
- If this phase requires frequent `Game.Core` changes to add ordinary
  content, that's a signal the data-driven design has a gap — treat it as a
  bug in the architecture, not a normal cost of adding content.

**Exit condition:** a week of content additions produces zero `Game.Core`
commits.

## Phase 5 — Polish & release prep
- UI/UX pass, audio, settings/accessibility options.
- Crash reporting and (if desired) analytics.
- Windows packaging/installer.
- Broader playtesting pass focused on new-player onboarding (quest clarity,
  first-hour experience).

**Exit condition:** a first-time player with no developer assistance can
install, launch, and complete the first quest chain.

## Ongoing — Post-release
This is the phase the whole architecture was built for: new eras, machines,
and quests ship primarily as `content/` additions, validated by the same
`tools/` validator and covered by the same save-migration safety net
(ARCHITECTURE.md §8) so existing players' saves are never silently broken by
an update.
