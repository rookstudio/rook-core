# Versioning and compatibility

Two independent numbers govern a module, and neither is a package version. `ModuleContract` lives
in the app repository (`rook/src/Re.Module.Contracts/ModuleContracts.cs`); this page records the
rule the two repositories share.

Rook is in active development and the workspace contract mode is `stabilizing`. The rules below
describe how a host API generation is identified and admitted; they are not a promise that the
surface will never change. See
[`rook/STATUS.md`](https://github.com/rookstudio/rook/blob/main/STATUS.md).

## `ModuleContract.Version` — the assembly contract

`ModuleContract.Version` is currently **2**. It is the compile-time host API a module is built
against, and the SDK stamps it on the module assembly:

```csharp
[assembly: LauncherModuleContract(ModuleContract.Version)]
```

Version 2 is the contribution model: one `IGameStatus` per game through `AddGame`, a game-neutral
`LauncherInstanceView` with a `Facts` dictionary, `LaunchRefusal(Code, Message, Next)` on
`ApplicationLaunchResult`, and the seeded platform services (`IPlatformEnvironment`,
`IProcessQuery`, `IJavaRuntimeProbe`, `TimeProvider`). It replaced the split
`IEcosystemReadiness`/`ILauncherGame` surfaces and the Minecraft-shaped instance view; a module
built against contract 1 is refused and must be rebuilt.

Admission has two ordered checks:

1. **Before load.** The loader reads the module assembly's PE metadata and requires its
   `Re.Module.Contracts` assembly reference to name the host's major version (2). A missing or
   different reference is refused with `MODULE_ABI_MISMATCH` / `module.abi-mismatch` and the
   assembly never enters the process.
2. **After load.** The `LauncherModuleContractAttribute` stamp must equal
   `ModuleContract.Version` exactly. This second check catches an assembly that lies about or
   omits its reference; a mismatch is refused before the entry type is constructed.

There is no negotiation and no best-effort load: the number identifies the surface the module's
binaries were compiled against. The package on this line is `Re.Module.Contracts` /
`Re.Module.Sdk` version **0.1.0-pre**, assembly version **3.0.0.0**; the host API generation is
`ModuleContract.Version = 3`. Package version and host API generation are different numbers.

**A host API change requires a new version.** Anything a module can observe is the host API: the
interfaces and records in `Re.Module.Sdk` (`ILauncherModule`, `IModuleBuilder`, `ModuleOptions`,
`ModuleServices`, `ModuleCommandGroup`, `ModuleContract`, `IGameStatus`, `GameStatus`,
`LauncherInstanceView`), their members and signatures, and the meaning of the values they carry.
Adding a member, removing or renaming one, changing a signature, or changing a contract type's
semantics all require incrementing `ModuleContract.Version` in the same commit and rebuilding the
bundled modules against it. Never reuse a version for a different surface — an existing module
binary assumes the surface its stamp names.

## `MinHostApi` — the manifest requirement

`module.json` carries `minHostApi` (integer, default `1`): the minimum assembly API the module
needs. The host accepts `1 <= minHostApi <= ModuleContract.Version`; a value outside that range is
refused with a diagnostic before the assembly is loaded. `module list` and `module audit` can read
it without loading the module, so registry and trust tooling decide distribution compatibility
before executing anything.

A module rebuilt for this line declares `"minHostApi": 2`; the scaffold writes that value and the
current package version. `minHostApi` alone does not make an old module run on a new
host: the PE reference and the assembly stamp are still checked, and a contract-1 binary requires a
rebuild. The two fields answer different questions — `minHostApi` says what the module requires,
the reference and stamp say what it was compiled against.

## What the approval locks cover

| Surface | Lock |
|---|---|
| `Re.Abi` | approved API file, domain-word grep |
| `Re.Kernel.Contracts` | approved API file, domain-word grep, closed enums, wire round-trip |
| `Re.Contracts.Commands` | approved API file |
| `Re.Vocab.Core` | approved API file (review-only: no domain grep) |
| `Re.Contracts.Games`, `Re.Testing` | none by design |

The `Re.Vocab.Core` lock is deliberate and narrow. It makes every exported type and member a
reviewed commit; it applies no numeric budget and no domain-word grep, because the package's
exported names are the verbs (`launchable`, `snapshotable`) that the kernel rule keeps out of
`Re.Abi` and `Re.Kernel.Contracts`. `AspectId` remains a string (ADR 0005): the vocabulary still
grows by publishing a package, not by editing a locked enum — the lock only records the surface
that was published.

`Re.Module.Contracts` and `Re.Module.Sdk` carry their own public API baselines in the app
repository (`tests/Re.Module.Sdk.Tests/PublicApi.*.txt`); this page makes no claim about those
assemblies beyond the PE reference, the assembly stamp and the manifest rules above.

## Regenerating a baseline

Baselines are generated, never hand-edited:

```bash
UPDATE_API_APPROVALS=1 dotnet test tests/Re.Vocab.Core.ApprovalTests
```

Review the diff in `ApprovedApi/*.txt` and commit it with the change. If the change is a decision
rather than an accident, it also needs an ADR in `docs/adr/` — including a refusal.
