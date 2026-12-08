# Contributing to Rook Core

Thanks for wanting to help. This repository is the SDK: everything a plugin author compiles
against. That shapes every rule below — most of all the locked-surface rules.

Rook is in active development and the SDK is stabilizing. A locked surface is controlled by an
approval file and a recorded decision; it is not a promise that the API will never change. Read
[`rook/STATUS.md`](https://github.com/rookstudio/rook/blob/main/STATUS.md) before treating a
package version as a long-term compatibility guarantee.

At this stage, reproducible bug reports, documentation fixes, conformance failures and
compatibility testing are the most useful contributions. Discuss a new public API or a substantial
surface change before implementing it; see [Contributions at this stage](#contributions-at-this-stage).

## Getting set up

```bash
git clone <this repository> rook-core
cd rook-core
./gate.sh
```

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0); `global.json`
pins `10.0.100` with `rollForward: latestFeature`, so any 10.0.1xx SDK works. The repository is
net10.0-only — that is deliberate, not an oversight; please do not send multi-targeting PRs.

The app (`rook/`) is a sibling repository that references this one; clone them side by side
if you work across both. Nothing here references it, and a PR that adds such a reference will be
refused.

## The gate

`./gate.sh` is the single authority on green, and CI runs exactly it. It builds with
`TreatWarningsAsErrors`, runs all approval suites, and checks the **skip count** against a recorded
baseline in both directions: a new skip means a promise was parked without a decision, and a
vanished skip means a parked promise was deleted rather than kept. `PendingInvariants`-style
skips live in the app repository; here the baseline is 0 and stays 0. The gate also holds a
**test-count floor** (`MIN_TESTS`) and fails when any assembly ran zero tests: a suite that
discovers nothing must never report green.

Run the gate before every commit that touches code. There is no such thing as a warning here —
`CS1591` (missing XML docs on a public member) is a build error for every packable project. The
fix for a firing rule is never a bare `#pragma`; either the code is wrong or the rule is wrong,
and both have different fixes.

## Locked surfaces

`Re.Abi`, `Re.Kernel.Contracts`, `Re.Contracts.Commands` and `Re.Vocab.Core` are locked: approval
tests against recorded files in `tests/*/ApprovedApi/`. `Re.Abi` and `Re.Kernel.Contracts` also get
a domain-word grep and closed enums; `Re.Vocab.Core` is review-only, because its exported names are
the verbs the domain rule keeps out of the kernel (`docs/versioning.md`). A public API change fails
CI until the approved file is deliberately updated:

```bash
UPDATE_API_APPROVALS=1 dotnet test tests/Re.Abi.ApprovalTests
```

Review the diff in `ApprovedApi/*.txt` and commit it alongside the change. A baseline edit alone
is not enough: `contracts.lock.json` records the SHA-256 and the decision, and the gate fails when
the two disagree. Record the change deliberately:

```bash
UPDATE_API_APPROVALS=1 dotnet test tests/Re.Abi.ApprovalTests
scripts/contracts.sh update Re.Abi --reason "why the surface changed"
unset UPDATE_API_APPROVALS
./gate.sh
```

The gate refuses to run while `UPDATE_API_APPROVALS` is set, so an inherited environment cannot
rewrite the evidence it checks. If the change is a decision rather than an accident, it also needs
an ADR in `docs/adr/` — including a refusal: a type that was considered and rejected is recorded
too, so the same proposal is not re-litigated from scratch later.

The workspace starts in `stabilizing` mode: changes are allowed but every one is recorded. When
the platform stabilizes, the app repository's `workspace/freeze-contracts.sh` freezes every lock;
after the locks merge, its `--promote` phase sets the workspace to `frozen`. Then a change
additionally needs an ADR, a version bump and an explicit `ROOK_CONTRACT_CHANGE=1`. The
budgets, the carrier rule, the versioning rule, and the current state of every lock are in
[docs/canon.md](docs/canon.md) and [docs/versioning.md](docs/versioning.md).

New mechanism does not go into `Re.Abi` or `Re.Kernel.Contracts`; it goes into a sibling
package. The vocabulary grows by publishing a package, never by editing a locked enum.

## Conventions

- **Repository content is English.** Docs, comments, commit messages, test names: no Cyrillic in
  any tracked file. The gate greps for it, mechanically.
- Immutable positional records, no setters, `CancellationToken` in async signatures.
- Contract packages carry interfaces, records, and static point declarations only — zero
  implementation.
- One commit = one logical change, `type(scope): imperative description` (see `AGENTS.md` for
  the full convention). No "wip", no "fix test".
- Main branch is `main`; slice work on short kebab-case branches, merged after a green gate.

## Contributions at this stage

| Kind of contribution | Current policy |
|---|---|
| Reproducible bug reports | Welcome. |
| Documentation fixes | Welcome. |
| Conformance and compatibility tests | Welcome. |
| Fixes to an existing locked surface | Discuss first; a surface change needs a recorded decision. |
| New public API or package | Discuss first; it needs a decision and an ADR. |
| Large architectural pull requests | Discuss first. |

The SDK is not yet a supported third-party compatibility surface. Please do not start a large
change on the assumption that a package version freezes the API.

## Reporting problems

Bugs and proposals as issues. Security vulnerabilities privately — see
[SECURITY.md](SECURITY.md), and please do not open a public issue for them.
