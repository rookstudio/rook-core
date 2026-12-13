# Versioning and compatibility

Status: current · Owner: rook-core · Canonical for: host API version and admission
Read next: canon.md

Two independent numbers govern a module: `ModuleContract.Version` (the host API a module was
compiled against) and the package version. Neither is a promise that the surface is frozen.

## Host API: `ModuleContract.Version = 3`

`ModuleContract.Version` lives in `rook/src/Re.Module.Contracts/ModuleContracts.cs` and is stamped
on every module assembly:

```csharp
[assembly: LauncherModuleContract(ModuleContract.Version)]
```

Admission has two ordered checks:

1. **Before load.** The loader reads the module assembly's PE metadata and requires its
   `Re.Module.Contracts` reference to name the host's major version (3). Otherwise it refuses with
   `MODULE_ABI_MISMATCH` / `module.abi-mismatch` before the assembly enters the process.
2. **After load.** The `LauncherModuleContractAttribute` stamp must equal
   `ModuleContract.Version` exactly. A mismatch is refused before the entry type is constructed.

`module.json` carries `minHostApi` (default `1`): the minimum API the module needs. The host accepts
`1 <= minHostApi <= 3`; a value outside that range is refused before load. A module rebuilt on this
line declares `"minHostApi": 3`. `minHostApi` does not make an old binary run: the PE reference and
stamp still require a rebuild.

**A host API change requires a new version.** Anything a module can observe is the host API:
interfaces and records in `Re.Module.Sdk`, their members, signatures and the meaning of values.
Adding, removing or renaming a member requires incrementing `ModuleContract.Version` in the same
commit and rebuilding the bundled modules. Never reuse a version for a different surface.

## Package version

`Re.Module.Contracts` and `Re.Module.Sdk` are version `0.1.0-pre` with assembly version `3.0.0.0`.
The package version and the host API generation are different numbers on purpose. Core packages in
`rook-core` use `0.1.0-pre` as their release line.

## Approval locks

| Surface | Lock |
|---|---|
| `Re.Abi` | approved API file, domain-word grep |
| `Re.Kernel.Contracts` | approved API file, domain-word grep, closed enums, wire round-trip |
| `Re.Contracts.Commands` | approved API file |
| `Re.Vocab.Core` | approved API file (review-only, no domain grep) |
| `Re.Contracts.Games`, `Re.Testing` | none by design |

`Re.Module.Contracts` and `Re.Module.Sdk` carry their own API baselines in the app repository
(`tests/Re.Module.Sdk.Tests/PublicApi.*.txt`).

## Regenerating a baseline

Baselines are generated, never hand-edited:

```bash
UPDATE_API_APPROVALS=1 dotnet test tests/Re.Vocab.Core.ApprovalTests
```

Review the `ApprovedApi/*.txt` diff and commit it with the change. A decision, including a refusal,
also needs an ADR in `docs/adr/`.
