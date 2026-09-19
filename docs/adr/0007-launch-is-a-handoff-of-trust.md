# ADR 0007 — launch hands one process boundary to contributed code

Date: 2026-09-07
Status: accepted
Scope: `Re.Kernel.Contracts`, `Re.Vocab.Core`

## Context

A launchable ecosystem must retain ownership of its launch pipeline. It may resolve a runtime,
expand placeholders, apply traits, select a strategy, and run hooks before and after the child.
Reducing that pipeline to an argument list and starting the process elsewhere silently removes
those semantics. For Minecraft specifically, ReLib already owns that pipeline; using it only as a
metadata reader or command-line builder would duplicate the part it exists to manage.

The ecosystem cannot own the final operating-system boundary. Contributed code that can call
`Process.Start` can bypass declared effects, capability checks, write-ahead intent, scoped secrets,
recovery, and revocation. A process also cannot use reconciliation's promised-world check: unlike a
file, a started child has no durable fingerprint that proves the requested effect happened exactly
once.

## Decision

Admit four neutral process carriers to `Re.Kernel.Contracts`:

* `ProcessSpec` carries one tokenized request, late-bound filesystem areas, environment additions,
  secret references, output censoring, wait semantics, and ownership;
* `ProcessOutcome` carries one bounded, censored conclusion;
* `ProcessOwnership` distinguishes supervision through exit from deliberate handoff or detachment;
* `IProcessStarter` is the single-use boundary a platform gives contributed code.

`ILaunchable.StartAsync` receives an `IProcessStarter`. The ecosystem runs its complete launch
pipeline and installs an adapter only at that pipeline's final process seam. The adapter translates
its engine's process request into `ProcessSpec`; it does not start a child itself.

The application kernel binds that starter to one approved irreversible step. Before the operating
system can be reached it requires:

1. exactly one declared write effect of kind `proc`, naming the requested executable;
2. an exact set of declared filesystem reads for the working area and late-bound areas;
3. ownership and wait semantics that agree;
4. broker validation, followed by a durable intent;
5. a kernel-issued capability demanded at the final execution seam.

The starter is single-use. A supervised child is drained through exit; cancellation terminates its
process tree. Captured output is bounded and censored. Secret values are resolved only inside
`ISecretVault.UseAsync`, remain inside the callback that supervises the child, and are replaced in
captured output. Plans, journal rows, outcomes, logs, and exported descriptions carry references or
placeholders, never values.

A process step is irreversible and non-interruptible. If the host dies after intent but before
outcome, recovery closes the intent as `Indeterminate` without replay: starting a second child would
be another outside effect, not recovery.

## Rejected alternatives

**Capture the assembled command and start it later.** Rejected because it moves the final start out
of the engine's pipeline and loses post-exit hooks, runtime policy, strategy, and any semantics the
engine places around its process launcher.

**Let the ecosystem call `Process.Start`.** Rejected because a declaration without an enforced
boundary makes invariants 1–5 advisory.

**Run processes through reconciliation.** Rejected because a process has no promised world
fingerprint. Treating a missing fingerprint as success would weaken reconciliation; treating it as
failure would make every honest process step fail.

**Replay an unclosed process intent.** Rejected because recovery cannot distinguish a child that
never started from one that started and outlived the host.

## Consequences

* Engines such as ReLib keep their full launch semantics while the platform retains the only real
  operating-system process boundary.
* A surface can show and approve the exact executable and filesystem reach before contributed code
  receives a starter.
* `proc` is a third effect family beside `fs` and `net`, but the kernel still interprets no
  ecosystem or game word.
* Handed-off and detached children intentionally provide less evidence than supervised children;
  the ownership field makes that loss explicit rather than manufacturing an exit code.
* The process carriers are frozen public API. Their approval baseline, domain-word lock, enum
  ceiling, and wire round-trips are the mechanical cost of admitting them.

## Amendment — 2026-09-07: launch input is vocabulary, not a process carrier

A surface may supply optional, non-secret launch selections through `LaunchRequest`. Identity is the
first one. The platform transports it unchanged to the selected `ILaunchable`; only that ecosystem
can validate or interpret it. It does not belong in `ProcessSpec`: by the time a process request
exists, the ecosystem's launch engine has already translated the selection into its own invocation.

Minecraft uses this input as an explicit offline player name and derives Mojang's
version-3 offline UUID before entering ReLib's full `LaunchAsync` pipeline. Microsoft credentials
are not part of this amendment; future token values remain subject to the vault-only rule above.
