# ADR 0005 — Cross-game reach comes from verbs, never from a shared noun

Status: accepted · Scope: `Re.Vocab.Core`

## Context

A platform serving many games needs something in common between them, or every plugin is written
once per game. The obvious move is a shared noun — an `IGame`, an `IInstance`, an `IMod` — and it
is the move that breaks on the eleventh game, whose idea of a mod does not fit the interface: the
game either fights the platform or the platform grows a special case, and both are unrecoverable.

## Decision

The shared layer is a thin vocabulary of **verbs**: `launchable`, `reconcilable`, `snapshotable`,
`presentable`, `enumerable`. An ecosystem declares its own kinds of subject under its own opaque
names and claims the verbs it can honestly answer. Third-party plugins bind to a **verb**, never
to an ecosystem.

`AspectId` is a string, not an enum: the vocabulary grows by publishing a package, not by changing
a frozen type.

**Not claiming a verb is degradation, never failure.** A subject whose kind claims nothing is
listed and nothing more; a backup plugin skips it in silence. An ecosystem can ship on day one
with two verbs and add a third later without anyone's code changing.

A plugin written against `snapshotable` serves every conforming ecosystem, including ones
published after it was written — enforced by
`launcher/tests/Re.Host.Tests/CrossEcosystemPayoffTests.cs`: one backup plugin that names no game
serves two deliberately dissimilar ecosystems, one owning its bytes and one whose payload belongs
to a store behind DRM.

`Promises(Custody, Verification)` derives what can be said about a resource: byte rollback only
when the platform owns the bytes and can fingerprint them, deletion only when it owns them, drift
detection only when something is verifiable. Empty cells carry a `Caveat` in words a surface shows
verbatim. The test asserts that the foreign-root ecosystem's limits (no byte rollback, no snapshot
of its payload, no honest exit code) reach the report instead of being flattened into a success.

## Consequences

* The vocabulary is the platform's single point of cross-game value, and therefore its single
  point of product failure. Uncurated, it forks per ecosystem and the payoff dies — the risk named
  first in `docs/architecture.md` §11, and it is social, not technical.
* `Re.Contracts.Games` (`GameId`, `GameDefinition`) stays where it is: a noun package, but it
  lives OUTSIDE the kernel, which is exactly where domain belongs.
