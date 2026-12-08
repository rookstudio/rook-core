# SDK canon: the locked surfaces and the rules that keep them controlled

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
| `Re.Abi` | 38 exported types | approved API file, domain-word grep |
| `Re.Kernel.Contracts` | 14 | approved API file, domain grep, closed enums, wire round-trip |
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

- **0001** — a second contract package for the convergence mechanics (amended: budgets count nested types).
- **0002** — the carrier rule, and the ten types it admitted.
- **0003** — carriers that asked for a slot and were refused.
- **0004** — contributed code contributes a schema; surfaces render.
- **0005** — cross-game reach comes from verbs, never from a shared noun.
- **0006** — numeric type budgets are dropped; semantic locks stay.
- **0007** — launch hands one process boundary to contributed code.
- **0008** — derived trees are one promised effect, with the recipe in durable evidence.

An ADR is not rewritten when reality moves past it; it gets a dated amendment note.

## Amendments

> **2026-12-04. The module host contract is version 2; no kernel carrier changed.**
> `ModuleContract.Version` is 2. `Re.Module.Contracts` / `Re.Module.Sdk` packages are version
> `1.0.0` with assembly version `2.0.0.0`; package version and host API generation are different
> numbers. The change is the app-side contribution model: one `IGameStatus` per game
> through `AddGame`, a game-neutral `LauncherInstanceView` with a `Facts` dictionary, a typed
> `LaunchRefusal` on the launch result, and the seeded `IPlatformEnvironment`, `IProcessQuery`,
> `IJavaRuntimeProbe` and `TimeProvider` services. Rebuilt modules declare `minHostApi: 2`. The
> loader reads the module's `Re.Module.Contracts` PE reference and refuses another major before
> load, then checks the assembly stamp exactly. The locked kernel carriers, their approval locks
> and the carrier/domain-word rules are unchanged.

> **2026-11-29. `Re.Vocab.Core` gains a review-only approval lock.** The package had no lock on the
> grounds that it grows by publishing. That stays true for `AspectId` values; the exported surface
> is now held by `tests/Re.Vocab.Core.ApprovalTests`, so a change is a reviewed commit rather than a
> side effect. No domain-word grep applies: the package's exported verbs are exactly the words that
> rule keeps out of the kernel. Compatibility of the module host contract (`ModuleContract.Version`,
> `minHostApi`) is recorded in [versioning.md](versioning.md).

> **2026-09-07. Launch selections are vocabulary input, not kernel carriers.**
> `LaunchRequest` carries an optional, non-secret identity from a surface to the selected
> `ILaunchable`. The ecosystem alone validates and interprets it before its engine produces a
> `ProcessSpec`; the kernel process boundary therefore gains no account or identity field.
> Architecture: ADR 0007 amendment.

> **2026-09-07. Archive projection adds no locked carrier.** One application executor recognizes
> an opaque payload schema and a derivation promise over ordinary `fs` effects. `StepEnvelope`,
> `Effect`, `Payload` and the expected-fingerprint map already carry the complete request; archive
> recipes therefore do not belong in `Re.Kernel.Contracts`. The carrier and domain-word locks are
> unchanged.

> **2026-09-07. Process execution is now a third capability-gated effect family.**
> `ProcessSpec`, `ProcessOutcome`, `ProcessOwnership`, and `IProcessStarter` bring
> `Re.Kernel.Contracts` to 14 exported types. Their admission is ADR 0007: an ecosystem keeps its
> complete launch pipeline but can reach the operating system only through a single-use starter
> bound to one approved, journalled `proc` effect. The new carriers have explicit wire round-trips;
> secret values are not carrier fields.

> **2026-09-05. The numeric type budgets are gone (ADR 0006).** `Re.Abi`'s 45 and
> `Re.Kernel.Contracts`'s 15 are deleted along with their probes and `ApiLock.FitsBudget`. A budget
> three types from its limit stops the next mechanism rather than a bad type, and it had no
> consumer. What remains is what shaped the packages anyway: the approved API file, the domain-word
> grep, closed enums, the wire round-trip. Growth now costs an ADR, not a constant.

> **2026-09-04. No out-of-process executor exists.** `StepEnvelopeSurvivesTheWire`,
> `QuestionSurvivesTheWire` and `DiagnosticSurvivesTheWire` are justified by a step reaching a
> sandbox in another process — nothing in either repository starts one, and the only
> `Process.Start` in the kernel is the reflink probe. The locks stay: a carrier that cannot survive
> serialization would have to be redesigned after it was locked. They are **anticipatory**.

> **2026-09-04. Two registries of "what ecosystems exist" coexist.** `Re.Contracts.Games` contributes
> `GameDefinition` to `re.games/definitions` (used by `rl game`), while ADR 0005's
> `SubjectKindDeclaration` is contributed to the vocabulary's own point. The second is the one
> third-party plugins bind through; the first still serves the CLI's game context. One must
> eventually absorb the other.

## The gate

`./gate.sh` is the single authority on green: build with warnings as errors, all approval suites,
the skip count held to a recorded baseline **in both directions** — a new skip is an undecided
obligation, a vanished skip is a deleted one — and a test-count floor that fails an empty or
shrunken suite. The application's `gate.sh` runs this script first and refuses to call itself
green over a red SDK.
