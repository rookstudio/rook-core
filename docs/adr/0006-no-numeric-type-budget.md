# ADR 0006 — the numeric type budget is dropped; the locks stay

Date: 2026-09-05
Status: accepted
Scope: `Re.Abi`, `Re.Kernel.Contracts`

## Context

Both frozen packages carried a numeric ceiling on exported types — 45 for `Re.Abi`, 15 for
`Re.Kernel.Contracts` — enforced by `PublicTypeBudgetIsRespected` over a shared
`ApiLock.FitsBudget`. `Re.Abi` stood at 42 of 45 and `Re.Kernel.Contracts` at 10 of 15 while the
platform served exactly one verb (`Reconcilable`) and had no ecosystem outside its own samples.

Two things follow from those numbers. First, a ceiling three types from its limit does not stop a
bad type; it stops the *next* type, whichever that is, and the next mechanism the platform needs is
a process family and a content-addressed store. Second, a budget under pressure has two exits and
both are worse than no budget: raise the number, which proves it never bound anything, or fold new
mechanism into an existing type to satisfy the counter, which corrupts the API to protect a
constant.

A budget also has no consumer. A type ceiling is a promise to somebody who reads the count; no
plugin author outside this repository exists yet, and the guarantee they will eventually want is
that a name they compiled against still means what it meant — which the approval file already
gives.

## Decision

Delete the numeric budgets, their probes, and `ApiLock.FitsBudget`. A public type is admitted or
refused by the carrier rule (ADR 0002) and recorded either way (ADR 0003) — by an argument, not by
arithmetic.

Everything else that locks these packages stays, and none of it was doing the budget's work:

* the **approved API file** — a surface change is deliberate or the suite is red;
* the **domain-word grep** — the constraint that actually shapes the kernel, and the one that keeps
  a Minecraft ecosystem outside it;
* **closed enums** (three members) in `Re.Kernel.Contracts` — a growing taxonomy belongs in data;
* the **wire round-trip** — a carrier that cannot survive serialization is a fiction;
* the **dead-allowlist** rejection.

## Consequences

* Growth in a frozen package now costs an argument in an ADR instead of a number in a test. The
  gate no longer answers "may this type exist"; a human does, and the answer is written down.
* `Re.Abi` and `Re.Kernel.Contracts` are still frozen in the sense that matters: nothing changes
  there without re-approving the API file on purpose.
* The counting mechanics are gone rather than parked, so nothing pretends a check exists. Restoring
  a ceiling would be a new decision with its own ADR — and, unlike this one, would need a consumer
  who benefits from it.
