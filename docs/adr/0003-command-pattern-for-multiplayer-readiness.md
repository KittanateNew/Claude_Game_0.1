# 0003 — All state mutation flows through ICommand

## Status
Accepted

## Context
Multiplayer is an explicit "later, not now" goal. Retrofitting network
support into a codebase where UI/input code directly mutates game state is a
well-known expensive rewrite (every mutation site has to be found and
rerouted through validation/authority). We want to avoid that rewrite without
spending any effort on networking today.

## Decision
Every action that changes simulation state — placing a machine, crafting,
transferring items, starting a quest — is expressed as an object implementing
`ICommand`, submitted to a `CommandProcessor` living in `Game.Core`. Input
handling and UI code in `Game.Presentation` only ever construct and submit
commands; they never write to simulation state directly.

```csharp
public interface ICommand
{
    CommandResult Execute(SimulationContext ctx);
}
```

## Rationale
- Today (single-player), a command executes synchronously and immediately —
  no added latency or complexity.
- The moment multiplayer is actually built, the same command objects can be
  serialized and sent to a host; the host executes them through the exact
  same `CommandProcessor` already used in single-player and broadcasts the
  resulting state. No simulation system needs to change.
- We deliberately do not pursue lockstep/deterministic simulation (identical
  computation on every client) — it's fragile with floating point and
  dictionary iteration order, and unnecessary when host-authoritative state
  sync is sufficient for a co-op factory game.
- Side benefit unrelated to multiplayer: commands are a natural seam for
  undo/redo, replay/debugging ("what commands led to this desync"), and
  scripted test scenarios in `Game.Core.Tests`.

## Consequences
- Slightly more boilerplate per player action (a command class instead of a
  direct method call) — acceptable given the payoff.
- Discipline required: any contributor adding a new player-facing action
  must remember to route it through a command rather than reaching into
  simulation state directly from a UI script. Code review should treat a
  direct mutation from `Game.Presentation` into `Game.Core` state as a bug.
