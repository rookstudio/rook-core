# SDK canon: the frozen surfaces and the rules that keep them frozen

**The operative copy, versioned with the code.** This repository is the SDK: everything a plugin
author compiles against, and nothing else. The project corpus (`architecture.md`,
`target-and-path.md`, `validation.md`) lives outside both repositories and is not covered by any
history, so what the code cites and the gate enforces is written down here.

**Direction rule.** `launcher-core` never references `launcher`. The application depends on the SDK;
the SDK does not know an application exists. A reference in the wrong direction is not a layering
preference, it is the mechanism by which a "plugin-facing" package starts shipping host types.

**Contract-package rule.** Interfaces, records and static point declarations only — zero
implementation. A contracts package with behaviour becomes a version every plugin must agree on.

## Frozen surfaces

| Package | Budget | Today | Lock |
|---|---|---|---|
| `Re.Abi` | 45 public types | 42 (39 top-level + 3 nested `HookResult<T>` variants) | approved API file, budget, domain-word grep |
| `Re.Kernel.Contracts` | 15 public types | 10 | approved API file, budget, domain grep, closed enums, wire round-trip |
| `Re.Contracts.Commands` | none | — | approved API file |
| `Re.Vocab.Core` | none | — | no lock by design: the vocabulary grows by publishing a package, `AspectId` is a string, not an enum (ADR 0005) |
| `Re.Contracts.Games` | none | — | none; a noun contract predating ADR 0005, see the amendment below |
| `Re.Testing` | none | — | none; the conformance bench, meant to change with the tests |

A budget counts nested public types too (ADR 0001, amended 2026-09-03): a nested type is as public as
a top-level one, and not counting it is how a surface grows while the number stays put. Every lock has
a probe proving it can turn red — `BudgetProbe_SixteenTypes_IsRejected`, `DomainProbe_IsCaught`,
`DeadAllowlistEntry_IsRejected` — because a check nobody has seen fail is a check nobody has tested.

## The two rules the locks encode

**The carrier rule (ADR 0002).** A type in `Re.Kernel.Contracts` is an envelope, a handle, or an
identity, and never a model with domain fields. Cost, preconditions, prompt text and taxonomies live
in a payload schema, so they can change without touching a frozen type. Carriers that asked for a slot
and were refused are recorded in ADR 0003 — a criterion with no recorded refusal was not applied, it
was rewritten to fit whatever was wanted.

**The domain-word rule.** No public name in `Re.Abi` or `Re.Kernel.Contracts` may carry a domain word:
no game, mod, profile, instance, save. Enforced by a grep over the approved API with a per-package
`domain-allowlist.txt`, and an allowlist entry that no longer matches anything fails the suite — a
dead exemption is an exemption nobody re-decided.

## ADRs

- **0001** — a second contract package for the convergence mechanics (amended: budgets count nested types).
- **0002** — the carrier rule, and the ten types it admitted.
- **0003** — carriers that asked for a slot and were refused.
- **0004** — contributed code contributes a schema; surfaces render (accepted **and** implemented).
- **0005** — cross-game reach comes from verbs, never from a shared noun.

An ADR is not rewritten when reality moves past it; it gets a dated amendment note, so the record
keeps showing what was decided and when it stopped being the whole truth.

## Amendments

> **2026-09-04. No out-of-process executor exists.** `StepEnvelopeSurvivesTheWire`,
> `QuestionSurvivesTheWire` and `DiagnosticSurvivesTheWire` are justified by a step reaching a sandbox
> in another process — nothing in either repository starts one, and the only `Process.Start` in the
> kernel is the reflink probe. The locks stay: a carrier that cannot survive serialization would have
> to be redesigned after it froze, which is the expensive order. But they are **anticipatory**, and
> that is recorded here rather than implied by a green suite.

> **2026-09-04. Two registries of "what ecosystems exist" coexist.** `Re.Contracts.Games` contributes
> `GameDefinition` to `re.games/definitions` (used by `rl game`), while ADR 0005's
> `SubjectKindDeclaration` is contributed to the vocabulary's own point. The second is the one
> third-party plugins bind through; the first is older than the ADR and still serves the CLI's game
> context. Recorded as a live tension, not as a design: one of them must eventually absorb the other.

## The gate

`./gate.sh` is the single authority on whether this repository is green: build with warnings as
errors, both suites, and the skip count held to a recorded baseline **in both directions** — a new
skip is an undecided obligation, a vanished skip is a deleted one. The application's `gate.sh` runs
this script first and refuses to call itself green over a red SDK.
