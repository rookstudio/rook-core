# ADR 0002 — The carrier rule, and the ten types it admitted

Status: accepted (amended 2026-09-04: the out-of-process executor does not exist yet) · Scope: `Re.Kernel.Contracts`

## Context

A frozen type is permanent: a wrong field lives for the life of the project. The failure mode is
not picking the wrong types but freezing domain-empirical content inside them — a taxonomy, a
unit, a set of right kinds — the things that keep growing after the freeze.

## Decision

**Every public type is a carrier — an envelope, a handle, or an identity — never a model with
domain-empirical fields.**

Admission criterion for a TYPE: *name the invariant that becomes merely advisory without it.*
Admission criterion for a FIELD: *name the kernel invariant that reads it.*
Nothing else gets in. Taxonomies, right kinds, cost units and diagnostic classes are data
(schemas); hence `Effect.Kind` and `Diagnostic.Code` are strings, not enums.

Admitted, with the invariant each makes enforceable (numbering per the pre-split architecture document, section 7.1):

| Type | Invariant |
|---|---|
| `ICapability` | 1 — no path to an effect without a handle; 5 — a right is revocable and attenuable |
| `Effect` | 2 — nothing is executed until its read/write set is declared |
| `Payload` | 10 — the kernel holds no domain: a payload is schema-tagged bytes it cannot read |
| `StepEnvelope` | 2, 3 — declared effects, and an intent journalled before any effect |
| `StepId` | 4 — a journalled intent can be matched to its step after a crash |
| `Reversibility` | 4 — the kernel cuts stages at irreversibility boundaries before writing |
| `Question` | 6 — the only channel from contributed code to a human |
| `QuestionId` | 6 — an unanswered question outlives its surface and its process |
| `Diagnostic` | 9 — any failure is machine-attributable |
| `OperationId` | 4, 7 — an operation is addressable and outlives its process |

Ten of fifteen slots used.

## Mechanical enforcement

Checked in `tests/Re.Kernel.Contracts.ApprovalTests`:

* budget of 15 counting every public type including nested, with a negative probe that runs the
  same count-and-compare pipeline as the real check;
* the same domain-word grep `Re.Abi` is held to, over an allowlist that is **empty on purpose**;
* `EnumsStayClosed` — no public enum past three members;
* wire round-trip for every carrier, justified by a step reaching a sandboxed executor in another
  process.

## Amendment, 2026-09-04 — the wire locks are anticipatory

**No out-of-process executor exists.** Nothing in either repository spawns one; the only
`Process.Start` in the kernel is the reflink probe, and every step runs in-process today. The locks
stay: a carrier that cannot survive serialization would have to be redesigned *after* it froze,
which is the expensive order. Do not infer an out-of-process default from a green suite. When a
step first crosses a process boundary, this note is replaced by the commit that did it.

## Amendment, 2026-09-07 — process carriers now serve a real boundary

ADR 0006 removed the numeric budget; ADR 0007 admitted `ProcessSpec`, `ProcessOutcome`,
`ProcessOwnership`, and `IProcessStarter` by this ADR's semantic rule. Their wire locks are no
longer wholly anticipatory: a launch request crosses the neutral carrier boundary from contributed
code to the kernel's supervised `Process.Start`. This is not the sandboxed step
executor anticipated above. Ordinary reconciliation steps still run in-process, and no general
out-of-process plugin or step executor exists.

## Consequences

A payload's shape is checked by schema at run time, not by a type at build time. Acceptable only
while the conformance suite is real — an empty suite yields a falsely green lock.
