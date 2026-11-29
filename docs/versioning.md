# Versioning and compatibility

Two independent numbers govern a module, and neither is a package version. `ModuleContract` lives
in the app repository (`rook/src/Re.Module.Contracts/ModuleContracts.cs`); this page records the
rule the two repositories share.

## `ModuleContract.Version` — the assembly contract

`ModuleContract.Version` (currently **1**) is the compile-time host API a module is built against.
The SDK stamps it on the module assembly:

```csharp
[assembly: LauncherModuleContract(ModuleContract.Version)]
```

The loader requires an **exact match**. A module built against another version is refused with a
named diagnostic before any of its types are constructed or enumerated. There is no negotiation and
no best-effort load: the number identifies the surface the module's binaries were compiled against.

**A host API change requires a new version.** Anything a module can observe is the host API: the
interfaces and records in `Re.Module.Sdk` (`ILauncherModule`, `IModuleBuilder`, `ModuleOptions`,
`ModuleServices`, `ModuleCommandGroup`, `ModuleContract`), their members and signatures, and the
meaning of the values they carry. Adding a member, removing or renaming one, changing a signature,
or changing a contract type's semantics all require incrementing `ModuleContract.Version` in the
same commit and rebuilding the bundled modules against it. Never reuse a version for a different
surface — an existing module binary assumes the surface its stamp names.

## `MinHostApi` — the manifest requirement

`module.json` carries `minHostApi` (integer, default `1`): the minimum assembly API the module
needs. The host accepts `1 <= minHostApi <= ModuleContract.Version`; a value outside that range is
refused with a diagnostic before the assembly is loaded. `module list` and `module audit` can read
it without loading the module, so registry and trust tooling decide distribution compatibility
before executing anything.

`minHostApi` alone does not make an old module run on a new host: the assembly stamp is still
checked, and an exact mismatch requires a rebuild. The two fields answer different questions —
`minHostApi` says what the module requires, the stamp says what it was compiled against.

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
grows by publishing a package, not by editing a frozen enum — the lock only records the surface
that was published.

`Re.Module.Sdk` carries its own public API baseline in the app repository; this page makes no claim
about it beyond the assembly stamp and manifest rules above.

## Regenerating a baseline

Baselines are generated, never hand-edited:

```bash
UPDATE_API_APPROVALS=1 dotnet test tests/Re.Vocab.Core.ApprovalTests
```

Review the diff in `ApprovedApi/*.txt` and commit it with the change. If the change is a decision
rather than an accident, it also needs an ADR in `docs/adr/` — including a refusal.
