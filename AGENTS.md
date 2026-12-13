# Rook Core — development conventions

Rules for humans and agents working in `rook-core/` (a git repository). This is the core of the
plugin platform: the frozen ABI, the contract packages, and the conformance host. It NEVER depends
on the app (`rook/`), which lives in the sibling repository.

## Contents

- `Re.Abi` — frozen, game-agnostic mechanism API (ids, lifecycle, extension points, commands,
  store, jobs, events, trust, secrets).
- `Re.Kernel.Contracts` — frozen convergence-mechanics carriers (capability, step envelope,
  question, diagnostic, operation identity). Split from `Re.Abi` by **lifetime**: activation hands
  out long-lived services, a capability is handed out per step (ADR 0001).
- `Re.Contracts.Commands` — declarative command-layer types (CommandDeclaration, attributes,
  ICompletionSource).
- `Re.Contracts.Games` — GameDefinition + `re.games/definitions` point.
- `Re.Vocab.Core` — the verb vocabulary: the aspects an ecosystem may claim (launchable,
  snapshotable, presentable, enumerable, reconcilable), the subject-kind declaration,
  and the promise/caveat types. No budget on purpose: it grows by publishing a package, never by
  editing a frozen enum (ADR 0005).
- `Re.Testing` — autonomous conformance stub-host on Re.Abi contracts (no Re.Host dependency):
  in-memory services + a TestHost driving plugins through configure→resolve→activate.

The app's `Re.Host`/`Re.Cli.UiKit`/`Re.Cli`/`Re.Cli.App` live in `rook/` and consume this core
by nupkg on publish, by project-ref in development.

## Build and test

- `./gate.sh` — the single authority on green: build with warnings as errors, all approval suites,
  skip count against its recorded baseline in both directions, and a test-count floor that fails a
  zero-test or shrunken suite. Run before every commit that touches code; the app's gate runs it
  first and will not go green over a red SDK.
- `dotnet build` — 0 warning / 0 error (TreatWarningsAsErrors).
- `dotnet test` — no regressions; approval tests must not turn red without an ABI change.
- Working directory: `rook-core/`.

## Git: semantic commits

Each state change is a **separate logical commit**; do not accumulate. Format:

```
<type>(<scope>): <short imperative description>
```

- `type`: `feat` (new capability), `fix` (correction), `refactor` (no behavior change),
  `test` (tests only), `docs` (docs/comments only), `chore` (infrastructure, config, ci),
  `build` (build system).
- `scope`: project or subsystem — `abi`, `host`, `cli`, `testing`, `contracts.games`,
  `approval`, `repo`.
- Body (optional): resolution, gate, reason. No filler.
- Description = imperative, single, concrete: `fix(abi): drop game word from public surface`.

Examples:

```
feat(cli): add rl game select with --game context resolution
fix(approval): structural domain match instead of text regex
refactor(store): rename schemaVersion param to version
```

Rules:
- One commit = one logical change; related edits merge only when inseparable.
- Do not accumulate uncommitted working debris; either commit or leave it alone.
- Clean history; no "wip", "fix test", "oops".
- Main branch `main`. Feature/slice work on short kebab-case branches (`feat/cli-dispatcher`),
  merged after green gates.

## Hard boundaries

- **`Re.Abi` public surface is locked by checks** (approved API file + domain-grep). No public API
  change without a deliberate decision; dispatcher/internals are internal Re.Host API. There is no
  numeric type budget (ADR 0006): a type is admitted by the carrier rule and refused in writing.
- **`Re.Kernel.Contracts` is locked the same way**, plus **no public enum past three members** — an
  enum that grows is a taxonomy pretending to be a type — and a wire round-trip. Both locks share
  one implementation (`tests/shared/ApiLock.cs`).
- **The carrier rule** (ADR 0002): a public type is an envelope, a handle or an identity — never a
  model with domain-empirical fields. To admit a TYPE, name the invariant that becomes merely
  advisory without it; to admit a FIELD, name the kernel invariant that reads it. Refusals are
  recorded too (ADR 0003).
- **Contract packages**: interfaces/records/static points only, zero implementation (§12.3).
- **Core contracts never reference `Re.Host`.** The app SDK may bundle host services for trusted
  module authors; `rook-core` stays contract-only and has no host dependency.
- Wire-first: immutable positional records, no setters, CancellationToken in async.

## Project docs

- `README.md` / `CONTRIBUTING.md` / `SECURITY.md` — the OSS front door: what this repository is,
  how to build and gate it, how to report problems. Human-facing; `AGENTS.md` stays the working
  rulebook.
- `docs/canon.md` — the operative canon: frozen surfaces and their locks, the carrier rule
  and the domain-word rule, the ADR index, dated amendments.
- `docs/versioning.md` — the only canonical source for `ModuleContract.Version`, `minHostApi` and
  package versions. Do not repeat those numbers in READMEs or skills.
- `docs/adr/` — one ADR per decision, including the refusals. An ADR is never rewritten; it gets a
  dated amendment note.

Docs rules: link, do not copy; READMEs describe the present, history goes to ADRs; keep entry docs
within the budgets in the root `AGENTS.md`. `rook/workspace/check-docs.py` enforces links and ADR
coverage.

The slice narrative is the git history, not a file. What survives a slice is a canon amendment, an
ADR, or a test.

**Repository content is English.** Docs, comments, commit messages, test names: no Cyrillic
anywhere in a tracked file.
