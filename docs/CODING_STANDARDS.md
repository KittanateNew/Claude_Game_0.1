# Coding Standards

These exist so that code written this month and code written in three years
read the same way. Since you're newer to game dev but comfortable coding,
the emphasis here is on a small number of rules that prevent the most common
long-term-maintenance problems, not an exhaustive style guide.

## C# conventions

- `PascalCase` for types, methods, and public members. `camelCase` for
  locals and parameters. `_camelCase` for private fields.
- One public type per file; filename matches the type name
  (`MachineDefinition.cs` contains `MachineDefinition`).
- Prefer `readonly` and immutable `Definition` objects (§4 of
  ARCHITECTURE.md) — definitions are loaded once and never mutated at
  runtime. If you find yourself wanting to mutate a `*Definition`, that
  value belongs on the corresponding `*Instance`/`*State` type instead.
- XML doc comments (`///`) only on public `Game.Core` APIs where the name
  and signature don't already say everything — e.g. document *why* a
  voltage-tier check exists, don't restate "gets the item's name" over a
  `GetName()` method.
- No comments explaining *what* code does when a better name would do the
  same job. A comment earns its place by explaining a non-obvious *why*
  (a workaround, an invariant, a constraint from GTNH-style balance).

## Where code goes

- If it would still make sense with no graphics (ARCHITECTURE.md §3), it's
  `Game.Core`. Everything else is `Game.Presentation`.
- `Game.Presentation` scripts should be thin: read state, render it,
  translate input into `ICommand`s. If a Presentation script contains a
  branch on game rules (e.g. "if voltage exceeds tier, do X"), that logic
  has leaked out of `Game.Core` and should move back.
- New content categories get a `*Definition` type in `Game.Core/Content/`
  plus a loader entry in `ContentRegistry` — see `CONTENT_AUTHORING.md`.
  New *content instances* (a new item, a new recipe) never require a new
  C# type at all — only a new JSON entry.

## Testing expectations

- Every new `Game.Core` system (a machine behavior, a power-network rule, a
  quest objective evaluator) gets xUnit tests in
  `tests/Game.Core.Tests` covering at minimum: the intended behavior, and
  one edge case that would silently corrupt state if broken (e.g. a save
  round-trip, a network merge/split, an off-by-one in tier comparison).
- Save format changes require a migration (`SaveSystem/Migrations/`) *and*
  a golden-file test fixture from the prior version — see
  ARCHITECTURE.md §8. A save-format PR without a fixture is incomplete.
- Content changes (new/edited JSON) should pass the `tools/` content
  validator before being committed — treat a validator failure the same as
  a failing test.
- `Game.Presentation` gets lighter integration tests (view binds to the
  right state, input produces the right command) — the underlying rule
  being tested should already be covered in `Game.Core.Tests`; Presentation
  tests exist to catch wiring mistakes, not to re-verify game rules.

## Architecture Decision Records (ADRs)

When making a decision that would be expensive to reverse (a serialization
format, a core pattern like the command bus, a "we will not do X" scope
call), write a short ADR in `docs/adr/NNNN-title.md`: Status, Context,
Decision, Rationale, Consequences. See `docs/adr/0001-*.md` through
`0003-*.md` for the format. The point is so that future-you, six months
in, doesn't have to reverse-engineer *why* from the code — and doesn't
accidentally re-litigate a decision that was already made deliberately.

Not every decision needs an ADR — routine content design, balance numbers,
and normal refactors don't. Reach for one when reversing the decision later
would mean rewriting rather than editing.
