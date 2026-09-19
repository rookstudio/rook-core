# ADR 0004 — Contributed code contributes a schema; surfaces render

Status: accepted and **implemented** · Scope: platform-wide

## Context

`launcher/samples/Re.Sample.Mods` registered a renderer in `RendererRegistry.Default` and pulled
Spectre.Console through `Re.Cli.UiKit`. That ties a plugin to one surface and makes a GUI-only
feature expressible — which architecture invariant 8 forbids ("a surface changes the world only by
propose-then-approve"; any function of one surface is expressible in another).

## Decision

Contributed code contributes a **presentation schema** — fields, types, ranges, localization keys.
The CLI renders a table from it; a GUI renders a form from it. One schema, two surfaces, parity
for free.

The entry threshold rises: describing a form as data is more work than calling a renderer, and
expressiveness is bounded by the presentation vocabulary. Accepted: a plugin displayable by only
one surface is not portable, and portability is the whole product.

## Enforcement

`launcher/tests/Re.Cli.Tests/ContributedCodeIsSurfaceAgnosticTests.cs` — a reference-list test
over the sample plugin and, transitively, every plugin-facing assembly, so a surface cannot be
reached through the vocabulary either.

## Implementation

`IPresentableResult` in `Re.Vocab.Core`: a command result returns labelled fields, and the surface
draws them. `Re.Sample.Mods` dropped its `RendererRegistry` registration together with its
references to `Re.Cli.UiKit` and Spectre, and its output is unchanged — the CLI draws the same
labelled card from the description. The old renderer path still works for existing code but is
marked as binding a plugin to one surface. A boolean is still presented in the ecosystem's own
words (`enabled`, not `True`), because the ecosystem chooses the words rather than the renderer
inferring them.
