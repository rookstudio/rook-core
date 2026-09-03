# ADR 0003 — Carriers that asked for a slot and were refused

Status: accepted · Scope: `Re.Kernel.Contracts`

## Context

A budget with only admissions recorded is not a budget — it is a wish list with a number on it. If no
candidate is ever refused, the admission criterion was not applied, it was rewritten to fit whatever
was wanted. This ADR exists so the criterion is provably load-bearing.

## Refusals

**`Grant` — refused.** A right *is* the handle (`ICapability`); the record of its issuance is a
journal row, which is data. Two representations of one right would let them disagree, and the
disagreement would be authoritative in the audit. The architecture originally listed six new types;
applying the criterion removed this one, taking the count to five plus supporting carriers.

**`Lease` — refused.** The kernel holds leases; contributed code never holds one. A carrier exists to
cross the boundary to contributed code, and this one has no boundary to cross. Exclusion between two
operations is enforced by the kernel refusing a plan, not by a type a plugin can hold.

**`Seal` — refused, same reason.** A seal is kernel-side policy data. Handing contributed code a seal
object would invite it to reason about, and eventually negotiate, its own restrictions.

**`Cost` — refused.** Read by the step's own executor, not by the kernel. Bytes, duration classes and
network weight are exactly the kind of content that grows for the life of the project, so it lives in
the step's payload where a schema release can change it.

**`EffectSet` — refused.** A single-field wrapper over a list of `Effect` with no behaviour is
ceremony. `IReadOnlyList<Effect>` says the same thing and costs no slot. Subset checking is behaviour
and belongs to the implementation, not to a contract package.

## Consequence

Five of fifteen slots stay empty, and that is a decision rather than an oversight: the remaining
convergence machinery (leases, seals, costs, realms) is kernel-internal by the reasoning above, so the
next carrier admitted will have to name an invariant none of the ten already covers.
