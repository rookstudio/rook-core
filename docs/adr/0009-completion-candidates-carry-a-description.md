# ADR 0009 — A completion candidate carries a description

Status: accepted and **implemented** · Scope: command contract

## Context

`ICompletionSource.CompleteAsync` returned `IReadOnlyList<string>` — bare values. But the shells the
surface targets (zsh, fish) render a value alongside a one-line description, and a rich launcher CLI
leans on that: a Tab over an account should read `Hoxiee — offline`, over a mod `sodium — 45M
downloads`, over a version `1.21.1 — release`. With only a string to return, a completer could put
the gloss nowhere, so every menu was a column of opaque ids and a person had to already know the
value to pick it.

## Decision

A completion candidate is a value **and** an optional description: `ICompletionSource.CompleteAsync`
returns `IReadOnlyList<CompletionCandidate>`, where `CompletionCandidate(string Value, string?
Description = null)`. The value is what gets inserted; the description is a person-facing gloss a
shell shows beside it and never inserts. A provider that has nothing to add leaves it null and the
candidate renders as a bare value, so the change costs a no-description completer nothing.

The surface maps a described candidate to its completion item; a shell that cannot show a
description drops it. The description is advisory text for a human reading a menu — never parsed,
never part of the contract's meaning.

## Enforcement

`launcher-core/tests/Re.Contracts.Commands.ApprovalTests` locks the new signature and the
`CompletionCandidate` shape in the recorded public API.

## Implementation

`CompletionCandidate` in `Re.Contracts.Commands`; the host and dispatcher thread it through, and the
`Re.Cli` Respect adapter maps a described candidate to `CompletionItem.For(value, description)`. This
is the enabler for live, described completers over accounts, instances, versions, mods and Java —
the reference launcher's Tab experience, expressed once as data the surface renders.
