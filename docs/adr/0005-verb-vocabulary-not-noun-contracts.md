# ADR 0005 — Cross-game reach comes from verbs, never from a shared noun

Status: accepted · Scope: `Re.Vocab.Core`

## Context

A platform serving many games needs SOMETHING in common between them, or every plugin is written
once per game and the platform is just an installer with a plugin loader. The obvious move is a
shared noun — an `IGame`, an `IInstance`, an `IMod` — and it is the move that kills the platform on
the eleventh game, whose idea of a mod does not fit the interface. Then the eleventh game either
fights the platform or the platform grows a special case, and both are unrecoverable.

## Decision

The shared layer is a thin vocabulary of **verbs**: `launchable`, `reconcilable`, `snapshotable`,
`presentable`, `enumerable`. An ecosystem declares its own kinds of subject under its own opaque
names and claims the verbs it can honestly answer. Third-party plugins bind to a **verb**, never to
an ecosystem.

`AspectId` is a string, not an enum: the vocabulary grows by publishing a package, not by changing a
frozen type.

**Not claiming a verb is degradation, never failure.** A subject whose kind claims nothing is listed
and nothing more; a backup plugin skips it in silence. This is what lets an ecosystem ship on day one
with two verbs and add a third later without anyone's code changing.

## What this buys, mechanically

A plugin written against `snapshotable` serves every conforming ecosystem — *including ones published
after it was written*. That is the platform's entire payoff and it is now a test, not a claim:
`launcher/tests/Re.Host.Tests/CrossEcosystemPayoffTests.cs` has one backup plugin that names no game
serve two deliberately dissimilar ecosystems, one owning its bytes and one whose payload belongs to a
store behind DRM.

## Honest degradation is computed, not promised

`Promises(Custody, Verification)` derives what can be said about a resource: byte rollback only when
the platform owns the bytes and can fingerprint them, deletion only when it owns them, drift
detection only when something is verifiable. Empty cells carry a `Caveat` in words a surface shows
verbatim.

This is why the first ecosystem is the **inconvenient** one. A game we install ourselves, byte-exact
and fully ours, would confirm the design and teach nothing. The foreign-root title cannot promise
byte rollback, cannot put its payload in a snapshot, and cannot report an exit code honestly — and
the test asserts that those limits reach the report instead of being flattened into a success. A
platform that reported both ecosystems the same way would be lying about one of them.

## Consequences

* The vocabulary is now the platform's single point of cross-game value, and therefore its single
  point of product failure. Uncurated, it forks per ecosystem and the payoff dies — the risk named
  first in `docs/architecture.md` §11, and it is social, not technical.
* `Re.Contracts.Games` (`GameId`, `GameDefinition`) stays where it is. It is a noun package, but it
  lives OUTSIDE the kernel, which is exactly where domain belongs; nothing about it needs to move,
  and rewriting the CLI's commands to prove a point would be churn.
