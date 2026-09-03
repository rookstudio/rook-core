# ADR 0004 — Contributed code contributes a schema; surfaces render

Status: accepted and **implemented** · Scope: platform-wide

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

Green, and enforced by a **reference-list** test — the only kind of surface-agnosticism claim that
cannot be argued with:
`launcher/tests/Re.Cli.Tests/ContributedCodeIsSurfaceAgnosticTests.cs`. It checks the sample plugin
and, transitively, every plugin-facing assembly, so a surface cannot be reached through the
vocabulary either.

## How it landed

`IPresentableResult` in `Re.Vocab.Core`: a command result returns labelled fields, and the surface
draws them. `Re.Sample.Mods` dropped its `RendererRegistry` registration together with its
references to `Re.Cli.UiKit` and Spectre, and its output is unchanged — the CLI draws the same
labelled card from the description. The old renderer path still works for existing code but is
marked as binding a plugin to one surface.

Output quality did not pay for portability, which was the main risk of this decision: a boolean is
still presented in the ecosystem's own words (`enabled`, not `True`), because the ecosystem chooses
the words rather than the renderer inferring them.
