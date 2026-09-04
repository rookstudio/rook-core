# ADR 0002 — The carrier rule, and the ten types it admitted

Status: accepted (amended 2026-09-04: the out-of-process executor does not exist yet) · Scope: `Re.Kernel.Contracts`

## Context

A frozen type is permanent: a field that turns out to be wrong lives for the life of the project and
grows workarounds. The failure mode is not "we picked the wrong five types" but "we put
domain-empirical content inside them" — a taxonomy, a unit, a set of right kinds — because those are
exactly the things that keep growing after the freeze.

## Decision

**Every public type is a carrier — an envelope, a handle, or an identity — never a model with
domain-empirical fields.**

Admission criterion for a TYPE: *name the invariant that becomes merely advisory without it.*
Admission criterion for a FIELD: *name the kernel invariant that reads it.*
Nothing else gets in. Taxonomies, enumerations of right kinds, cost units and diagnostic classes are
data (schemas), which is why `Effect.Kind` and `Diagnostic.Code` are strings and not enums.

Admitted, with the invariant each makes enforceable (numbering per architecture §7.1):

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

The rule is checked, not merely stated (`tests/Re.Kernel.Contracts.ApprovalTests`):

* budget of 15 counting every public type including nested, with a negative probe that runs the
  same count-and-compare pipeline as the real check (a probe that evaluates `16 <= 15` on its own
  proves nothing about the counting);
* the same domain-word grep `Re.Abi` is held to, over an allowlist that is **empty on purpose**;
* `EnumsStayClosed` — no public enum past three members, because an enum that grows is a taxonomy
  pretending to be a type. This is the check that kept `Diagnostic.Code` a string;
* wire round-trip for every carrier, because a step reaches a sandboxed executor in another process
  and a carrier that cannot survive JSON makes the out-of-process default a fiction.

## Amendment, 2026-09-04 — the wire locks are anticipatory

The round-trip bullet above justifies itself with "a step reaches a sandboxed executor in another
process". **No such executor exists.** Nothing in either repository spawns one; the only
`Process.Start` in the kernel is the reflink probe, and every step runs in-process today.

The locks stay, for the reason they were written: a carrier that cannot survive serialization would
have to be redesigned *after* it froze, and that is the expensive order. What changes is the claim
around them — they defend a boundary that is planned, not one that is in place, and a reader must not
infer an out-of-process default from a green suite. The bullet's own wording ("makes the out-of-process
default a fiction") reads today as a description of the code rather than of a risk; that is the part
this note corrects.

Closing condition: when a step first crosses a process boundary, this note is replaced by the commit
that did it.

## Consequences

A class of error moves from the compiler into the conformance suite: a payload's shape is checked by
schema at run time, not by a type at build time. That is the price of not freezing content, and it is
only acceptable while the conformance suite is real — an empty suite yields a falsely green lock.
