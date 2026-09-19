# ADR 0008 — derived trees are one promised effect

Date: 2026-09-07
Status: accepted
Scope: `Re.Kernel.Contracts`

## Context

Some installed content is not a publisher-owned file. It is a deterministic tree derived from
verified inputs: native libraries selected from classifier JARs are the first case. Treating every
extracted entry as an independent write would require promises the publisher never supplied.
Treating the directory as an ordinary opaque write would make reconciliation unable to verify it.
Extracting during launch would place unjournalled files outside reconciliation and expose a partial
tree if extraction failed.

Recovery retains a step's effects and expected fingerprints, but deliberately does not interpret or
persist its payload. A derivation that exists only in a payload therefore cannot be verified after
the process that planned it has gone away.

## Decision

A derived tree is one ordinary reconciliation step with verified `fs` reads and exactly one `fs`
write. It adds no carrier to `Re.Kernel.Contracts`: `StepEnvelope`, `Effect`, `Payload`, and the
expected-fingerprint map already carry the complete request.

The application recognizes the neutral payload schema `re.archive/project@1`. Its expected
fingerprint starts with `archive-projection-v1:` and contains a canonical serialized recipe. The
recipe names each source and its published digest, selected suffixes, excluded path prefixes,
flattening, and output mode. Keeping the recipe in the promise makes it durable journal evidence,
not authority separate from the verified source archives.

Before staging, the executor demands every declared read and the tree write, then recomputes every
source digest. It validates every archive entry, rejects links and special entries, applies bounded
entry and expansion limits, normalizes names, and refuses collisions. Minecraft native projections
select `.so`, `.dll`, and `.dylib`, flatten to basenames, and interpret metadata exclusions as path
prefixes; `META-INF/` therefore excludes its complete subtree.

The executor writes one private staged directory and publishes it by one directory rename. Existing
targets are never replaced: a recipe-derived generation is immutable. The observer derives the
same expected tree from the recipe and verified sources. Recovery can consequently discard an
unpublished staged tree, adopt a complete published tree, or quarantine a changed tree using the
existing typed cases.

## Rejected alternatives

**Extract during launch through ReLib installation.** Rejected because installation downloads and
writes outside kernel-issued handles, intent ordering, promises, and recovery. ReLib continues to
own its complete launch pipeline; reconciliation prepares the native generation it receives.

**Promise every extracted file.** Rejected because Mojang publishes classifier-archive digests, not
per-entry output digests. Manufacturing output promises would replace publisher evidence with the
planner's claim.

**Promise only a directory marker.** Rejected because presence is not satisfaction. Recovery could
adopt a partial or mutated tree after a crash.

**Persist the recipe as a kernel payload model.** Rejected because it would teach frozen carriers an
archive schema and still leave recovery dependent on payload persistence. The recipe is opaque
promise data interpreted by the application executor and observer.

**Overwrite one mutable natives directory.** Rejected because readers could retain the old tree or
observe replacement races. A recipe-addressed immutable generation makes identity and conflict
explicit.

## Consequences

* A derived tree is visible all at once or not at all, and every source byte remains tied to a
  publisher digest.
* Archive projection re-reads source archives when checking satisfaction. Avoiding that cost later
  requires a cached canonical tree manifest that does not become new authority.
* The application exposes archive-aware executor and observer decorators to its composition root;
  frozen SDK packages do not grow.
* Minecraft can pass a real immutable `${re_natives}` area into ReLib without moving extraction into
  the launch effect.
