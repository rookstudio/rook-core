# Security Policy

## Reporting a vulnerability

Please report security vulnerabilities **privately** — do not open a public issue.

Use GitHub's private vulnerability reporting: **Repository → Security → Report a vulnerability**.
The repository is configured for it.

Please include:

- The package(s) and version(s) affected.
- A description of the vulnerability and its impact.
- Reproduction steps or a minimal proof of concept.
- Any suggested mitigation.

We will acknowledge reports within 5 business days and keep you informed of progress.

## Scope

This repository ships contract packages and a conformance host; it performs no privileged
operations itself. Privileged execution (containment, capability enforcement) lives in the
consuming host, and reports about a specific host belong there.

## Supported versions

The `0.1.0-pre` package line is under active development. Report issues against current `main`;
fixes target current development, not a maintained backport branch.
