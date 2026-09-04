# ReLauncherEx launcher-core — development conventions

Rules for humans and agents working in `launcher-core/` (a git repository). **This is the core of
the plugin platform** — the frozen ABI, the contract packages, and the conformance host. It is the
meat-and-bones foundation both the launcher app and third-party plugins build against. NOT an "SDK"
in the vendor sense. It NEVER depends on the app (`launcher/`). Not a mono-repo — the app lives in
the sibling `launcher/` repository.

## Contents

- `Re.Abi` — frozen, game-agnostic mechanism API (ids, lifecycle, extension points, commands,
  store, jobs, events, trust, secrets).
- `Re.Kernel.Contracts` — frozen convergence-mechanics carriers: the capability handle that gates
  every external effect, the step envelope that declares what an effect touches, the typed question
  that is contributed code's only channel to a human, the attributable diagnostic, the operation
  identity that outlives a process. Sibling to `Re.Abi`, split by **lifetime**: an activation hands
  out long-lived services, a capability is handed out per step (ADR 0001).
- `Re.Contracts.Commands` — declarative command-layer types (CommandDeclaration, attributes,
  ICompletionSource).
- `Re.Contracts.Games` — GameDefinition + `re.games/definitions` point.
- `Re.Vocab.Core` — the verb vocabulary: aspects an ecosystem may claim (launchable, snapshotable,
  presentable, enumerable, contains, reconcilable), the subject-kind declaration, and the promise and
  caveat types a claim is qualified with. Not locked by a budget on purpose — the vocabulary grows by
  publishing a package, never by editing a frozen enum (ADR 0005).
- `Re.Testing` — autonomous conformance stub-host on Re.Abi contracts (no Re.Host dependency):
  in-memory services + a TestHost that drives plugins through configure→resolve→activate. What a
  plugin author uses to test a plugin.

The app's `Re.Host`/`Re.Cli.UiKit`/`Re.Cli`/`Re.Cli.App` live next door in `launcher/` and consume
this core — by nupkg on publish, by project-ref in development.

## Build and test

- `./gate.sh` — the single authority on whether this repository is green: build with warnings as
  errors, both suites, and the skip count against its recorded baseline in both directions. Run it
  before every commit that touches code; the app's gate runs it first and will not go green over a red
  SDK.
- `dotnet build` — must be 0 warning / 0 error (TreatWarningsAsErrors).
- `dotnet test` — no regressions; approval tests must not turn red without an ABI change.
- Working directory for commands: `/home/hoshi/Projects/ReLauncherEx/launcher-core/`.

## Git: semantic commits

Each state change is a **separate logical commit**. Commit after every meaningful action; do not
accumulate. Format:

```
<type>(<scope>): <short imperative description>
```

- `type`: `feat` (new capability), `fix` (correction), `refactor` (no behavior change),
  `test` (tests only), `docs` (docs/comments only), `chore` (infrastructure, config, ci),
  `build` (build system).
- `scope`: project or subsystem — `abi`, `host`, `cli`, `testing`, `contracts.games`,
  `approval`, `repo`.
- Body (optional, only when it adds context): resolution, gate, reason. No filler.
- Description = imperative, single, concrete. NOT "fixed some thing SomeComponent...", "tweaked
  blah". State what changed: `fix(abi): drop game word from public surface`.

Examples:

```
feat(cli): add rl game select with --game context resolution
fix(approval): structural domain match instead of text regex
test(host): cover Cardinality.One AllHonored conflict
chore(repo): add AGENTS conventions and gitignore
refactor(store): rename schemaVersion param to version
```

Rules:
- One commit = one logical change. Related edits merge only when inseparable (one does not
  compile without the other).
- Do not accumulate uncommitted working debris; either commit or leave it alone.
- Clean history; no "wip", "fix test", "oops" — decide and commit once.
- Main branch `master`. Feature/slice work on short kebab-case branches (`feat/cli-dispatcher`),
  merged to `master` after green gates.

## Hard boundaries

- **`Re.Abi` public surface is locked by checks** (approval + budget ≤45 + domain-grep). No public
  API change without a deliberate decision; dispatcher/internals are internal Re.Host API. It is
  **finished at 39 types** — new mechanism goes into a sibling package, not in here.
- **`Re.Kernel.Contracts` is locked the same way**, plus two rules of its own: budget ≤15, and
  **no public enum past three members** — an enum that grows is a taxonomy pretending to be a type,
  and a taxonomy belongs in a schema. Both locks share one implementation (`tests/shared/ApiLock.cs`)
  so neither package can drift from the rule.
- **The carrier rule** (ADR 0002) governs every frozen type: a public type is an envelope, a handle
  or an identity — never a model with domain-empirical fields. To admit a TYPE, name the invariant
  that becomes merely advisory without it; to admit a FIELD, name the kernel invariant that reads it.
  Refusals are recorded too (ADR 0003): a budget with only admissions is a wish list with a number
  on it.
- **Contract packages**: interfaces/records/static points only, zero implementation (§12.3).
- **`Re.Host` is invisible to plugins** (hard-lint §3). A plugin references only contract packages.
- Wire-first: immutable positional records, no setters, CancellationToken in async.

## Project docs

- `docs/canon.md` — the operative canon: the frozen surfaces with their budgets and locks, the carrier
  rule and the domain-word rule, the ADR index, and dated amendments where reality moved past a
  decision.
- `docs/adr/` — one ADR per decision, including the refusals. An ADR is never rewritten; it gets a
  dated amendment note.

The slice narrative is the git history, not a file. What survives a slice is a canon amendment, an
ADR, or a test.

**Repository content is English.** Docs, comments, commit messages, test names: no Cyrillic anywhere
in a tracked file.