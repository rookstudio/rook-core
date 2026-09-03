# ADR 0001 — A second contract package for the convergence mechanics

Status: accepted (amended 2026-09-03: the type budgets count nested public types) ·
Scope: `Re.Kernel.Contracts`

> **Amendment.** The budget checks originally counted top-level public types only, which made a
> nested public type free against the budget — `Re.Abi` had 39 top-level plus 3 public nested
> variants of `HookResult<T>` (`Continue`/`Replace`/`Veto`). A type a plugin can name is public API
> wherever it is declared, so the budgets now count every exported type: `Re.Abi` stands at 42 of
> 45, `Re.Kernel.Contracts` at 10 of 15. No type was added or removed by this amendment.

## Context

`Re.Abi` is frozen at 39 of 45 permitted public types. It carries the **mechanics of meeting**:
plugin lifecycle, addressable extension points with policy, imports/exports, hooks, the component
store, jobs, events, trust, secrets. Reading it against the platform architecture
(`../../../docs/architecture.md`) showed it is finished for that job — the extension-point model with
`Cardinality`/`Ordering`/`OnConflict`/`MinimumTrust` already IS the "sockets" model the architecture
calls for, and `EntityRef(Kind, Id)` already gives opaque subject addressing.

What is absent is the **mechanics of convergence**: declared intent, observed fact, plan, journalled
application, and the handle that gates an external effect. `Re.Abi` has **zero effect surface** — no
filesystem, no process, no network — which means contributed code today performs effects by calling
the platform runtime directly, and `Re.Host`'s `HasPermission` returns a literal `true`.

The architecture left the placement of the new types open (§13.7): grow `Re.Abi` by five, or add a
package with its own freeze speed. The doubt recorded there was that `Capability` seemed to belong to
both sides of any boundary we could draw.

## Decision

A separate package, `Re.Kernel.Contracts`, with its own type budget (15) and its own approval lock.
`Re.Abi` stays at 39 and is not touched.

The boundary that the doubt in §13.7 could not find is **lifetime**:

* `Re.Abi` hands out **long-lived** services at activation — a store, an event bus, a job runner.
  They live as long as the plugin does.
* `Re.Kernel.Contracts` hands out **per-step** objects — a capability that covers exactly one step's
  declared effects and dies with it.

`Capability` is per-step, so it belongs here, and `IActivationContext` needs no knowledge of it. The
line holds on the first type that tested it, which is what §13.7 asked for.

## Consequences

* Two frozen surfaces instead of one: a plugin author tracks two version boundaries.
* In exchange, the convergence types can be reviewed and frozen on their own schedule without
  reopening a package that is already correct.
* The domain-word grep and the budget check now run over both packages from one shared
  implementation (`tests/shared/ApiLock.cs`), so neither package can drift from the rule.
