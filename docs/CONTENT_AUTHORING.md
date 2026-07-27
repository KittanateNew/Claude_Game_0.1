# Content Authoring

Everything in this document is data (`content/**/*.json`), not code. If
you're adding an item, a recipe, a machine, a tech node, a quest, or a
biome, you should never need to open a `.cs` file. If you find yourself
needing to, that's a gap in `ContentRegistry` worth fixing rather than
working around.

All IDs are strings, namespaced loosely as `category:name` (e.g.
`item:copper_ingot`) to avoid collisions as content grows. IDs are
permanent once shipped — renaming one breaks every save that references it
via quest/tech/inventory state. Add a new ID and deprecate the old one
instead of renaming, if it's ever shipped.

## items — `content/items/*.json`

One file may define one item or an array of items; `ContentRegistry` merges
everything under `content/items/`.

```json
{
  "id": "item:copper_ingot",
  "displayName": "Copper Ingot",
  "stackSize": 64,
  "tags": ["metal", "ingot", "tier:stone_age"]
}
```

- `stackSize`: max quantity per inventory slot.
- `tags`: free-form strings used by recipes/quests to match categories of
  items (e.g. "any ingot") without hardcoding every possible input.

## recipes — `content/recipes/*.json`

```json
{
  "id": "recipe:smelt_copper_ingot",
  "requiredMachine": "machine:furnace",
  "minTier": "tier:stone_age",
  "inputs": [
    { "item": "item:copper_ore", "count": 1 }
  ],
  "outputs": [
    { "item": "item:copper_ingot", "count": 1 }
  ],
  "ticksToComplete": 100,
  "powerPerTick": 0
}
```

- `requiredMachine` + `minTier`: a recipe is valid in any machine of that
  type at or above the given tier — this is how higher-tier machines stay
  backward-compatible with lower-tier recipes without duplicating data.
- `powerPerTick`: 0 for unpowered tiers (e.g. a manual furnace); nonzero
  once the recipe requires the power system.

## machines — `content/machines/*.json`

```json
{
  "id": "machine:electric_furnace",
  "displayName": "Electric Furnace",
  "tier": "tier:steam_age",
  "maxVoltage": 32,
  "inventorySlots": { "input": 2, "output": 2 },
  "acceptsRecipesFor": "machine:furnace"
}
```

- `acceptsRecipesFor`: lets a higher-tier machine (`electric_furnace`) run
  recipes authored against a conceptual base type (`furnace`) — new tiers of
  an existing machine don't require rewriting every recipe that targets it.
- `maxVoltage`: exceeding this from the power network is a balance-relevant
  failure state (ARCHITECTURE.md §6), not just a number — set it
  deliberately per tier.

## tech tree — `content/tech_tree/*.json`

```json
{
  "id": "tech:steam_age",
  "displayName": "Steam Age",
  "prerequisites": ["tech:stone_age"],
  "unlocks": {
    "machines": ["machine:electric_furnace"],
    "recipes": ["recipe:steam_engine"]
  }
}
```

- `prerequisites` is a list, not a single parent — this is how the tech
  tree stays a DAG (multiple valid unlock paths) rather than a straight
  line, per the "freedom to explore" requirement.

## quests — `content/quests/*.json`

```json
{
  "id": "quest:first_smelt",
  "displayName": "First Smelt",
  "objectives": [
    { "type": "craft", "item": "item:copper_ingot", "count": 1 }
  ],
  "rewards": { "items": [{ "item": "item:iron_pickaxe", "count": 1 }] },
  "recommendedAfter": ["quest:tutorial_gather"]
}
```

- `objectives[].type` must be one of the `IObjectiveEvaluator` kinds
  implemented in `Game.Core/Simulation/Quests/` (`collect`, `craft`,
  `place_machine`, `reach_tech`, `deliver`). Adding a genuinely new
  objective *type* is a code change (a new evaluator); using an existing
  type for a new quest is pure data.
- `recommendedAfter` is advisory ordering shown in the UI, not an
  enforced prerequisite — keep quests non-linear per the DAG design in
  ARCHITECTURE.md §6 unless a quest genuinely requires a specific prior
  state.

## biomes — `content/biomes/*.json`

```json
{
  "id": "biome:copper_hills",
  "displayName": "Copper Hills",
  "unlockedBy": "tech:stone_age",
  "oreWeights": { "item:copper_ore": 0.6, "item:tin_ore": 0.3 }
}
```

## Validation

Run the content validator in `tools/` before committing content changes. It
loads everything under `content/` the same way the game does at boot and
checks:

- every referenced ID (item/machine/recipe/tech) actually exists,
- no duplicate IDs within a category,
- numeric fields are in sane ranges (no negative stack sizes, no zero-tick
  recipes).

A validator failure should block a commit the same way a failing test
would — this is the check that keeps a content library at GTNH's scale from
quietly rotting.
