# ADR 0004 — Contributed code contributes a schema; surfaces render

Status: accepted · Scope: platform-wide · Implementation: deferred to the vocabulary slice

## Context

`launcher/samples/Re.Sample.Mods` registers a renderer in `RendererRegistry.Default` and pulls
Spectre.Console through `Re.Cli.UiKit`. That ties a plugin to one surface, and it makes a GUI-only
feature expressible — which architecture invariant 8 forbids ("a surface changes the world only by
propose-then-approve", and its corollary: any function of one surface is expressible in another).

## Decision

Contributed code contributes a **presentation schema** — fields, types, ranges, localization keys.
The CLI renders a table from it; a GUI renders a form from it. One schema, two surfaces, parity for
free and a new game gets a working settings screen on the day it ships, without a line of surface
code.

## Cost, stated plainly

The entry threshold rises. Describing a form as data is more work than calling a renderer, and the
expressiveness is bounded by the presentation vocabulary. That is accepted: a plugin that can only be
displayed by one surface is not portable, and portability is the whole product.

## Enforcement

The decision is recorded as a red fact, not as prose:
`launcher/tests/Re.Host.Tests/KernelInvariants.cs → Inv08b_ContributedCodeReferencesNoSurfaceAssembly`,
skipped until `Re.Vocab.Presentable` exists, at which point it moves to `Re.Cli.Tests` and turns
green by asserting that the sample references no surface assembly.
