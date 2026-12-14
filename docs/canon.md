# SDK canon: the locked surfaces and the rules that keep them controlled

Status: current · Owner: rook-core · Canonical for: locked surfaces and contract decisions
Read next: versioning.md

Current host contract: `ModuleContract.Version = 4`; see [versioning.md](versioning.md).

**The operative copy, versioned with the code.** This repository is the SDK: everything a plugin
author compiles against, and nothing else. The ADRs and this document are the canonical record;
historical paths such as `launcher/` and `launcher-core/` in ADRs predate the repository split.

**Locked, not frozen for life.** The workspace contract mode is `stabilizing`. A locked surface is
checked against an approved API file and a recorded decision, so a change cannot happen by accident.
It is not a claim that the API will never change, and it is not a long-term compatibility guarantee.
A real contract freeze is a later, explicit step; see the app repository's
[`workspace/README.md`](https://github.com/rookstudio/rook/blob/main/workspace/README.md).

**Terminology.** Older ADRs and amendments use "frozen". Read that as "locked by an approval
baseline and a recorded decision" unless the text explicitly describes the later freeze step. An ADR
is not rewritten when the workspace stage changes; dated amendments are added instead.

**Direction rule.** `rook-core` never references `rook`.

**Contract-package rule.** Interfaces, records and static point declarations only — zero
implementation. A contracts package with behaviour becomes a version every plugin must agree on.

## Locked surfaces

| Package | Today | Lock |
|---|---|---|
| `Re.Abi` | 43 exported types | approved API file, domain-word grep |
| `Re.Kernel.Contracts` | 19 | approved API file, domain grep, closed enums, wire round-trip |
| `Re.Contracts.Commands` | — | approved API file |
| `Re.Vocab.Core` | — | approved API file, review-only: no domain grep, because its exported names are the verbs (launch, snapshot) the rule keeps out of the kernel (ADR 0005) |
| `Re.Contracts.Games` | — | none; a noun contract predating ADR 0005, see the amendment below |
| `Re.Testing` | — | none; the conformance bench, meant to change with the tests |

There is no numeric type budget: a type is admitted by the carrier rule and refused in writing
(ADR 0006). Every remaining lock has a probe proving it can turn red — `DomainProbe_IsCaught`,
`DeadAllowlistEntry_IsRejected`.

## The two rules the locks encode

**The carrier rule (ADR 0002).** A type in `Re.Kernel.Contracts` is an envelope, a handle, or an
identity, never a model with domain fields. Cost, preconditions, prompt text and taxonomies live
in a payload schema. Refused carriers are recorded in ADR 0003.

**The domain-word rule.** No public name in `Re.Abi` or `Re.Kernel.Contracts` may carry a domain
word: no game, mod, profile, instance, save. Enforced by a grep over the approved API with a
per-package `domain-allowlist.txt`; an allowlist entry that no longer matches anything fails the
suite.

## ADRs

| ADR | Decision |
|---|---|
| [0001](adr/0001-second-contract-package-for-convergence.md) | A second contract package for the convergence mechanics. |
| [0002](adr/0002-the-carrier-rule.md) | The carrier rule and the ten types it admitted. |
| [0003](adr/0003-refused-carriers.md) | Carriers that asked for a slot and were refused. |
| [0004](adr/0004-presentation-schemas-not-renderers.md) | Contributed code contributes a schema; surfaces render. |
| [0005](adr/0005-verb-vocabulary-not-noun-contracts.md) | Cross-game reach comes from verbs, never from a shared noun. |
| [0006](adr/0006-no-numeric-type-budget.md) | Numeric type budgets are dropped; semantic locks stay. |
| [0007](adr/0007-launch-is-a-handoff-of-trust.md) | Launch hands one process boundary to contributed code. |
| [0008](adr/0008-derived-trees-are-one-promised-effect.md) | Derived trees are one promised effect, with durable evidence. |
| [0009](adr/0009-completion-candidates-carry-a-description.md) | A completion candidate carries a description. |

An ADR is not rewritten when reality moves past it; it gets a dated amendment note.

## Amendments

History is a pointer, not a second spec. The operative text above is current.

| Date | Change |
|---|---|
| 2026-12-04 | Host contract moved to 2; superseded by 3. |
| 2026-11-29 | `Re.Vocab.Core` gained a review-only approval lock. |
| 2026-09-07 | Launch selections are vocabulary input, not kernel carriers (ADR 0007). |
| 2026-09-07 | Archive projection adds no locked carrier. |
| 2026-09-07 | Process execution became a third capability-gated effect family (ADR 0007). |
| 2026-09-05 | Numeric type budgets removed (ADR 0006). |
| 2026-09-04 | Wire-round-trip locks kept for an out-of-process executor that does not exist yet. |
| 2026-09-04 | Two ecosystem registries coexist; `Re.Contracts.Games` and the vocabulary point. |

## The gate

`./gate.sh` is the single authority on green: build with warnings as errors, all approval suites,
the skip count held to a recorded baseline **in both directions** — a new skip is an undecided
obligation, a vanished skip is a deleted one — and a test-count floor that fails an empty or
shrunken suite. The application's `gate.sh` runs this script first and refuses to call itself
green over a red SDK.
