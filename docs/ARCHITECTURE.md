# Architecture

## 1. Vision & constraints

A survival factory game: Stardew Valley–style top-down pixel-art movement and
presentation, GregTech: New Horizons–style long-form technological
progression (eras/voltage-tier machines, deep recipe chains, automation at
scale), shipped as a Windows desktop app, built to be expanded for years.

Three constraints drive every decision below:

1. **Content will outgrow code.** GTNH-scale progression means hundreds to
   thousands of items/recipes/machines eventually. None of that growth should
   require touching C# — only data files.
2. **Simulation will outgrow the render loop.** A base with thousands of
   machines/belts/pipes cannot each be a heavyweight scene node ticking every
   frame. Simulation must be decoupled from rendering and run at a fixed,
   lower rate.
3. **Today's single-player decisions must not block tomorrow's co-op.** We are
   not building multiplayer now, but every mutation to game state is written
   as if a network boundary could someday sit between the input and the
   result.

## 2. Engine & stack

- **Engine:** Godot 4.x (.NET/C# build)
- **Language:** C# throughout (both simulation and presentation layers) —
  chosen over GDScript for static typing, better refactoring safety as the
  codebase grows over years, and so the simulation core can be a plain,
  engine-independent class library.
- **Serialization:** `System.Text.Json` for content and save data.
- **Testing:** xUnit for the simulation core (headless, no Godot needed).
- **Art pipeline:** Aseprite (or equivalent) → spritesheets → Godot's native
  `AnimatedSprite2D` / `TileSet` import.

See [ADR 0001](adr/0001-engine-and-language.md) for the reasoning trail.

## 3. The two-layer split: Core vs. Presentation

This is the single most important structural decision in the project.

```
src/Game.Core/          <- plain C# class library. Zero Godot references.
src/Game.Presentation/   <- the actual Godot project. References Game.Core.
```

**`Game.Core`** owns all game *state* and *rules*: items, recipes, machines,
power, logistics, tech tree, quests, save data. It has no idea a screen
exists. It can be unit tested in milliseconds with plain xUnit, and it could
in principle run headless on a dedicated server if multiplayer is ever added.

**`Game.Presentation`** owns everything the player sees and touches: sprites,
tilemaps, animations, camera, UI, sound, and input handling. Its scripts are
intentionally "dumb" — they read state from `Game.Core` and render it, and
they translate input into `Commands` (see §5) sent back into `Game.Core`.
They must not contain gameplay rules.

**Rule of thumb when adding code:** if a change would still make sense with
no graphics at all (e.g. "smelting an ingot takes longer at low voltage
tier"), it belongs in `Game.Core`. If it's about how something looks, sounds,
or is clicked, it belongs in `Game.Presentation`.

This split is what makes the rest of this document's promises (testability,
data-driven content, future multiplayer, performance headroom) actually
achievable rather than aspirational.

## 4. Data-driven content

Everything a designer (future-you) should be able to add without recompiling
lives in `content/` as JSON, not in Godot `.tres` resources and not in C#.
JSON was chosen over Godot Resources specifically because it's diffable in
git, editable with any text editor or a future custom tool, and trivially
portable if the engine ever changes. See
[ADR 0002](adr/0002-content-as-json.md).

**Definition vs. instance**, the pattern every content system follows:

| Definition (static, loaded once)                     | Instance (runtime, per-occurrence)                  |
|--------------------------------------------------------|------------------------------------------------------|
| `ItemDefinition` — id, display name, stack size, tags   | `ItemStack` — definition ref + count + dynamic data   |
| `MachineDefinition` — tier, valid recipes, power draw   | `MachineInstance` — position, progress, buffers       |
| `RecipeDefinition` — inputs, outputs, required tier      | (recipes have no instance — they're pure data)       |
| `TechNodeDefinition` — prerequisites, unlocks            | `TechState` — which nodes a save has unlocked         |
| `QuestDefinition` — objectives, rewards                  | `QuestState` — per-save progress                      |

All cross-references between definitions (a recipe's input item, a tech
node's unlocked machine) are **string IDs**, never array indices or enum
ordinals. Indices/ordinals break the moment content is reordered or inserted;
string IDs survive it. This single rule is what keeps saves and content
forward-compatible as the game grows across years of updates.

At boot, `ContentRegistry` in `Game.Core/Content/` loads every JSON file under
`content/`, parses it into the appropriate `*Definition` type, and validates
referential integrity (a recipe cannot reference an item ID that doesn't
exist). See `docs/CONTENT_AUTHORING.md` for the schema and how to add new
content.

## 5. Simulation architecture

### 5.1 Fixed tick, decoupled from render

Godot's `_Process` runs once per rendered frame (variable rate);
`_PhysicsProcess` runs at a fixed rate but is meant for physics, not game
logic at factory scale. Instead, `Game.Core` owns a `TickManager` that
advances the simulation at a fixed rate (default 20 ticks/second, tunable).
Presentation reads the latest simulation state each render frame and
interpolates visuals between ticks where it matters (e.g. item movement on a
belt); it never blocks on or drives the simulation rate.

Decoupling matters for three reasons: it bounds worst-case simulation cost
independent of monitor refresh rate, it's a prerequisite for any future
server-authoritative multiplayer tick, and it makes simulation behavior
reproducible in tests (advance N ticks, assert state) without needing a
running Godot instance.

### 5.2 Composition over a full ECS

A textbook archetype ECS (à la Unity DOTS) is built for millions of
homogeneous entities updated in tight parallel loops — overkill for a solo
long-term project and it fights Godot's node-based rendering model. Instead:

- **World state** is a chunked 2D grid (chunk = e.g. 32×32 tiles), matching
  the Stardew/Terraria model. Only loaded chunks simulate.
- **Block entities** (placed machines, belts, pipes, tanks) live in a sparse
  dictionary keyed by tile position inside their chunk — not one Godot node
  per instance in the simulation sense (Presentation *may* spawn a visual
  node per visible one, but that's a rendering concern, not a simulation
  one).
- Each block entity is a plain C# object composed of small interfaces it
  needs: `ITickable`, `IPowered`, `IInventoryHolder`, `IFluidHolder`,
  `IUpgradeable`. A conveyor belt implements `ITickable` only; a machine
  implements `ITickable + IPowered + IInventoryHolder`. This gives the
  modularity benefit of ECS (mix capabilities freely, add new ones without
  touching existing types) without the archetype/query machinery, which is
  the right trade-off at this project's scale. Revisit only if profiling
  shows entity dispatch itself is the bottleneck (see §7) — don't pre-adopt
  full ECS on spec.

### 5.3 Command pattern for every mutation

No code — not input handling, not UI, not scripted events — mutates
simulation state directly. Every mutation is expressed as an `ICommand`
(`PlaceMachineCommand`, `CraftCommand`, `TransferItemCommand`, ...) submitted
to a `CommandProcessor` in `Game.Core`, which validates and applies it, then
raises resulting events on the `GameEventBus`.

```csharp
public interface ICommand
{
    CommandResult Execute(SimulationContext ctx);
}
```

This is the load-bearing decision for future multiplayer: today, a command
executes immediately and locally. If co-op is added later, the same command
objects can be serialized, sent to a host, validated there, and the
resulting state broadcast back — without rewriting machine, power, or
logistics logic. We are explicitly **not** aiming for lockstep determinism
(fragile with floats/dictionaries); the plan is host-authoritative state
sync, which this pattern supports directly. See
[ADR 0003](adr/0003-command-pattern-for-multiplayer-readiness.md).

### 5.4 Event bus for cross-system reactions

Quests, achievements, tutorial hints, and UI all need to react to things
happening in the simulation ("player crafted their first furnace") without
the simulation code knowing quests exist. A simple `GameEventBus`
(publish/subscribe, plain C# events or a typed pub-sub) decouples these.
Simulation systems publish; everything else (including `Game.Presentation`)
subscribes.

## 6. Key systems

- **Power (`Simulation/Power`):** machines connect into networks; network
  membership is recomputed only when topology changes (a cable is placed or
  removed), not every tick — this is the single biggest power-system
  performance lever. Tiered voltage/amperage rules mirror GTNH: exceeding a
  machine's voltage tier damages/destroys it, encouraging transformers as a
  genuine progression gate, not just a number to raise.
- **Logistics (`Simulation/Logistics`):** belts and pipes do **not** spawn a
  Godot node per item. Items in transit are lightweight structs in a
  per-belt-segment array/ring buffer (Factorio-style segment simulation);
  Presentation draws them via a single batched draw call per belt, reading
  positions out of the segment buffer. This is the difference between a
  factory of thousands of items running fine and not running at all.
- **Tech tree (`Simulation/Tech`):** a DAG of `TechNodeDefinition`s
  (prerequisites → unlocks), not a strict line — matches GTNH's "gated but
  not railroaded" progression and this project's "freedom to explore"
  requirement. Machine tiers and recipe availability gate on unlocked nodes.
- **Quests (`Simulation/Quests`):** a small fixed set of generic
  `IObjectiveEvaluator`s (collect X, craft X, place machine X, reach tech
  node X, deliver X to NPC) driven entirely by data + the event bus, so
  authoring a new quest is a JSON file, not a new class.

## 7. Performance strategy for large factories

1. Fixed-tick simulation decoupled from render (§5.1) bounds cost regardless
   of frame rate.
2. Only loaded chunks simulate; machines in unloaded chunks pause rather than
   fast-forward-simulate on reload (simpler, no desync risk — revisit only if
   playtesting shows it's punishing).
3. Dirty-flagging: recompute expensive derived state (power networks, belt
   topology) on topology change events, not every tick.
4. Batched, struct-based item transport instead of per-item nodes (§6).
5. Object pooling for short-lived VFX/particles in `Game.Presentation`.
6. Profiling checkpoints are part of the roadmap (`docs/ROADMAP.md`), not an
   afterthought bolted on at the end — Phase 2 (automation systems) is where
   this is first load-bearing and gets its own profiling pass.

## 8. Save/load & forward compatibility

- Every save file embeds a `SaveVersion` integer.
- A chain of `ISaveMigration` steps upgrades a save one version at a time to
  current, run automatically on load (same idea as Minecraft's
  DataFixerUpper, deliberately simplified for this project's scale).
- All content references in saves are string IDs (§4) — never enum ordinals
  or array indices — so reordering/inserting content never corrupts old
  saves.
- World data is chunked and only dirty chunks are (re)serialized, both for
  save performance and because it mirrors the loaded-chunk simulation model.
- Format starts as JSON (readable, diffable, easy to debug by hand during
  early development); the DTO layer in `SaveSystem/` is kept independent of
  the serializer so switching to a binary format (e.g. MessagePack) later,
  once the format has stabilized, doesn't ripple into game code.
- Golden-file tests keep sample saves from earlier versions in
  `tests/Game.Core.Tests/fixtures/saves/` and assert they still load and
  migrate correctly — this is the regression net that prevents a content
  update from silently corrupting existing players' saves.

## 9. Multiplayer readiness (not built now)

Nothing in this document builds multiplayer. What it does is avoid the two
mistakes that make multiplayer an expensive rewrite later:

- State mutation already flows through `ICommand` (§5.3), so a network
  boundary can be inserted between "input produces a command" and "command
  is applied" without touching simulation logic.
- Simulation is engine-independent (§3), so a dedicated host process could
  run `Game.Core` headlessly.

When/if multiplayer becomes a real target: host-authoritative state sync
(not lockstep) over Godot's built-in high-level multiplayer API, clients send
`ICommand`s, host validates and applies them and broadcasts resulting state
deltas. This is a future project, not a current one — don't build networking
scaffolding until it's actually being implemented.

## 10. Folder structure

```
GameProject/
├── Game.sln
├── src/
│   ├── Game.Core/                  # plain C# library, no Godot references
│   │   ├── Content/                 # *Definition types + ContentRegistry
│   │   ├── Simulation/
│   │   │   ├── World/                # chunked tile/grid storage
│   │   │   ├── Machines/             # MachineInstance + tick logic
│   │   │   ├── Power/                # EnergyNetwork
│   │   │   ├── Fluids/
│   │   │   ├── Logistics/            # belts, pipes, item transport
│   │   │   ├── Inventory/
│   │   │   ├── Tech/                 # progression DAG
│   │   │   ├── Quests/
│   │   │   ├── Commands/             # ICommand + CommandProcessor
│   │   │   ├── Events/               # GameEventBus
│   │   │   └── TickManager.cs
│   │   ├── SaveSystem/
│   │   │   └── Migrations/
│   │   └── Utils/
│   └── Game.Presentation/           # the actual Godot project
│       ├── project.godot
│       ├── Scenes/ (Player, World, Machines, UI/*)
│       ├── Scripts/ (thin views + input + Bootstrap/)
│       ├── Art/ (Sprites, Tilesets, Animations)
│       └── Audio/
├── content/                          # JSON: items, recipes, machines,
│                                      # tech_tree, quests, biomes
├── tests/
│   └── Game.Core.Tests/             # xUnit, headless
├── tools/                            # content validator, future editors
└── docs/
    ├── ARCHITECTURE.md               # this file
    ├── ROADMAP.md
    ├── CODING_STANDARDS.md
    ├── CONTENT_AUTHORING.md
    └── adr/                          # Architecture Decision Records
```

`Bootstrap/` in `Game.Presentation/Scripts/` is the one place where the two
layers meet: it loads `ContentRegistry`, constructs the `Game.Core`
simulation, starts `TickManager`, and wires Presentation's view scripts to
read from it. Keep that seam as small and explicit as possible.
