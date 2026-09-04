# ReLauncherEx launcher-core

The **SDK** half of [ReLauncherEx]: the frozen ABI, the contract packages, and the conformance
host a plugin author compiles against — and nothing else. The **app** half (the extension-point
broker, the CLI surface, the `rl` executable) lives in the sibling `launcher/` repository, which
consumes these packages by nupkg on publish and by project reference in development.

[ReLauncherEx]: ../launcher

[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![.NET](https://img.shields.io/badge/net-10.0-512BD4.svg)](Directory.Build.props)

## Packages

| Package | Kind | Purpose |
|---|---|---|
| `Re.Abi` | frozen | Game-agnostic mechanism API: ids, lifecycle, extension points, commands, store, jobs, events, trust, secrets. Locked at a budget of 45 public types. |
| `Re.Kernel.Contracts` | frozen | Convergence-mechanics carriers: capability, step envelope, question, diagnostic, operation identity. Budget 15, closed enums, wire round-trip. |
| `Re.Contracts.Commands` | contract | Declarative command-layer types: `CommandDeclaration`, attributes, `ICompletionSource`. |
| `Re.Contracts.Games` | contract | `GameDefinition` and the `re.games/definitions` extension point. |
| `Re.Vocab.Core` | vocabulary | The verb vocabulary: aspects a game ecosystem may claim, subject kinds, promise/caveat types. Grows by publishing packages, never by editing a frozen enum. |
| `Re.Testing` | bench | The conformance stub-host on `Re.Abi` contracts: in-memory services plus a `TestHost` driving plugins through configure → resolve → activate. |

Frozen surfaces are locked by approval tests against recorded API files, type budgets, and a
domain-word grep; the locks, their budgets, and the rules behind them are the
[canon](docs/canon.md), with the decisions behind them in [docs/adr/](docs/adr).

## Build and test

```bash
./gate.sh
```

The gate is the single authority on green: build with warnings as errors (`TreatWarningsAsErrors`),
both test suites, and the skip count against a recorded baseline in both directions. Plain
`dotnet build` / `dotnet test` work too — the gate is what a push is judged by.

Requirements: the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (`global.json`
pins `10.0.100` with `rollForward: latestFeature`). `Re.Testing` is for test hosts; every other
package is net10.0-only and stays that way.

## Versioning

Versions come from [MinVer](https://github.com/adamralph/minver) over the git history: tag `v*`
for releases, previews otherwise. The repository has no release tags yet; the first one is a
deliberate act, not a leftover.

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). The short version: the gate is green, one commit is one
logical change, and a frozen surface changes only with an approved API file and an ADR.

## License

[MIT](LICENSE)
