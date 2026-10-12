# 0003. Avalonia UI with MVVM

- Status: Accepted
- Date: 2026-10-09

## Context

The application is a desktop app that must run on Windows and Linux. Users come from Excel with
macros, so the UI must be simple and fast to operate.

## Decision

- UI framework: **Avalonia UI** (currently 12.x) with the Fluent theme; Wayland support on Linux.
- Pattern: **MVVM** using **CommunityToolkit.Mvvm** (source-generated observable properties and
  commands). Views are resolved from view models by the `ViewLocator` naming convention
  (`...ViewModel` → `...View`).
- The app uses **dependency injection** and a **logging framework**; the concrete libraries are
  still to be decided (see open questions Q18, Q19) and will get their own ADR.

## Consequences

- One code base for Windows and Linux.
- View models are testable without UI.
- The reflection-based `ViewLocator` is not trimming-safe; acceptable as long as we do not publish
  trimmed/AOT builds.
