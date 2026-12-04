# Rook Core

The **SDK** half of [Rook]: the frozen ABI, the contract packages, and the conformance
host a plugin author compiles against — and nothing else. The **app** half (the extension-point
broker, the CLI surface, the `rl` executable) lives in the sibling `rook/` repository, which
consumes these packages by nupkg on publish and by project reference in development.

[Rook]: ../rook

[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![.NET](https://img.shields.io/badge/net-10.0-512BD4.svg)](Directory.Build.props)

## Packages

| Package | Kind | Purpose |
|---|---|---|
| `Re.Abi` | frozen | Game-agnostic mechanism API: ids, lifecycle, extension points, commands, store, jobs, events, trust, secrets. |
| `Re.Kernel.Contracts` | frozen | Convergence-mechanics carriers: capability, step envelope, question, diagnostic, operation identity. Closed enums, wire round-trip. |
| `Re.Contracts.Commands` | contract | Declarative command-layer types: `CommandDeclaration`, attributes, `ICompletionSource`. |
| `Re.Contracts.Games` | contract | `GameDefinition` and the `re.games/definitions` extension point. |
| `Re.Vocab.Core` | vocabulary | The verb vocabulary: aspects a game ecosystem may claim, subject kinds, promise/caveat types. Grows by publishing packages, never by editing a frozen enum. |
| `Re.Testing` | bench | The conformance stub-host on `Re.Abi` contracts: in-memory services plus a `TestHost` driving plugins through configure → resolve → activate. |

Frozen surfaces are locked by approval tests against recorded API files and a domain-word grep;
the locks and the rules behind them are the
[canon](docs/canon.md), with the decisions behind them in [docs/adr/](docs/adr).

## Build and test

```bash
./gate.sh
```

The gate is the single authority on green: build with warnings as errors (`TreatWarningsAsErrors`),
both test suites, the skip count against a recorded baseline in both directions, and a test-count
floor (zero tests never pass). Plain `dotnet build` / `dotnet test` work too — the gate is what a
push is judged by.

Requirements: the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (`global.json`
pins `10.0.100` with `rollForward: latestFeature`). `Re.Testing` is for test hosts; every other
package is net10.0-only and stays that way.

## Versioning

The core repository is at the first stable version, `1.0.0`. Every core assembly, contract and
package uses that version; a later release changes it deliberately. The module host contract lives
in the app repository's `Re.Module.Contracts` / `Re.Module.Sdk` packages at `2.0.0` and is versioned
separately by `ModuleContract.Version` (currently `2`) and the manifest's `minHostApi`
(`2` for rebuilt modules). The rule, including the pre-load PE reference check and the post-load
assembly stamp, is in [docs/versioning.md](docs/versioning.md).

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). The short version: the gate is green, one commit is one
logical change, and a frozen surface changes only with an approved API file and an ADR.

## License

[MIT](LICENSE)
