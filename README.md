# Rook Core

The **contract and ABI core** of [Rook]: the contract packages, the approval-locked surfaces and
the conformance host. The **app** half (the extension-point broker, the CLI surface, the `rl`
executable) and the **module SDK packages** (`Re.Module.Contracts`, `Re.Module.Sdk`) live in the
sibling `rook/` repository, which consumes these packages by nupkg on publish and by project
reference in development.

[Rook]: https://github.com/rookstudio/rook

[![License: Apache-2.0](https://img.shields.io/badge/license-Apache--2.0-blue.svg)](LICENSE)
[![.NET](https://img.shields.io/badge/net-10.0-512BD4.svg)](Directory.Build.props)

> **Project status: active development.** Rook is early-stage and the SDK is stabilizing. Public
> APIs may change between releases. Approval tests and contract locks make each change deliberate;
> they are not a long-term compatibility guarantee. Read
> [`rook/STATUS.md`](https://github.com/rookstudio/rook/blob/main/STATUS.md) for the current
> platform position.

## Packages

| Package | Surface state | Purpose |
|---|---|---|
| `Re.Abi` | approval-locked | Game-agnostic mechanism API: ids, lifecycle, extension points, commands, store, jobs, events, trust, secrets. |
| `Re.Kernel.Contracts` | approval-locked | Convergence-mechanics carriers: capability, step envelope, question, diagnostic, operation identity. Closed enums, wire round-trip. |
| `Re.Contracts.Commands` | approval-locked | Declarative command-layer types: `CommandDeclaration`, attributes, `ICompletionSource`. |
| `Re.Contracts.Games` | contract | `GameDefinition` and the `re.games/definitions` extension point. |
| `Re.Vocab.Core` | vocabulary, review-locked | The verb vocabulary: aspects a game ecosystem may claim, subject kinds, promise/caveat types. Grows by publishing packages, never by editing a locked enum. |
| `Re.Testing` | bench | The conformance stub-host on `Re.Abi` contracts: in-memory services plus a `TestHost` driving plugins through configure → resolve → activate. |

"Approval-locked" means the exported surface is compared against a recorded API file in CI and a
change fails until the baseline and `contracts.lock.json` are updated deliberately. The locks and
the rules behind them are the [canon](docs/canon.md), with the decisions in [docs/adr/](docs/adr).

## What this repository is not

- It is not the launcher, the CLI or the desktop shell. Those live in `rook/`.
- It is not a promise that an API will never change. The workspace is in `stabilizing` contract
  mode; a locked surface is controlled, not frozen for the life of the project.
- It is not a sandbox. Modules are trusted code; see the app repository's
  [security model](https://github.com/rookstudio/rook/blob/main/docs/security.md).

## Build and test

```bash
./gate.sh
```

The gate is the single authority on green: build with warnings as errors
(`TreatWarningsAsErrors`), both test suites, the skip count against a recorded baseline in both
directions, and a test-count floor (zero tests never pass). Plain `dotnet build` / `dotnet test`
work too — the gate is what a push is judged by.

Requirements: the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (`global.json`
pins `10.0.100` with `rollForward: latestFeature`). `Re.Testing` is for test hosts; every other
package is net10.0-only and stays that way. The `gate` job checks out nothing beside this
repository. The separate `workspace` job builds downstream consumers; its conductor materializes
external libraries from `workspace.json` only for that build.

## Versioning

The core repository package version is `0.1.0-pre`. Every core assembly, contract and package uses
that version; a later release changes it deliberately. The number is a package release line, not a claim
that the platform ABI is frozen.

The module host contract lives in the app repository's `Re.Module.Contracts` / `Re.Module.Sdk`
packages. Those packages are version `0.1.0-pre` with assembly version `4.0.0.0`; the host API
generation is `ModuleContract.Version = 4`, and rebuilt modules declare `"minHostApi": 4`. Package
version and host API generation are different numbers on purpose. The rule, including the pre-load
PE reference check and the post-load assembly stamp, is in [docs/versioning.md](docs/versioning.md).

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). The short version: the gate is green, one commit is one
logical change, and a public-surface change updates its approval file and lock with a recorded
reason; a decision also gets an ADR.

At this stage, reproducible bug reports, documentation fixes and compatibility testing are the most
useful contributions. Discuss a new public API or a substantial surface change before implementing
it.

## License

[Apache-2.0](LICENSE). Documentation is CC-BY-4.0; see [LICENSING.md](LICENSING.md).
