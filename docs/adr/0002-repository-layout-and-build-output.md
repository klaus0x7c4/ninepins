# 0002. Repository layout and build output

- Status: Accepted
- Date: 2026-10-09

## Context

The solution consists of class libraries, a desktop app and test projects. A predictable layout
and a single place for build artifacts keep the working tree clean.

## Decision

- Production projects live in `src/`, test projects in `test/`, documentation in `docs/`.
- All build output goes to `build/` via `ArtifactsPath` in the root `Directory.Build.props`.
- NuGet package versions are managed centrally in `Directory.Packages.props`
  (`ManagePackageVersionsCentrally`).
- Common settings (target framework `net10.0`, nullable, implicit usings) are defined in the root
  `Directory.Build.props`; `src/` and `test/` have their own `Directory.Build.props` importing it.
- Solution file format: `NinePins.slnx`.
- Everything inside the repository is written in English.

## Consequences

- `build/` is git-ignored and can be deleted at any time.
- Project files must not specify package versions or their own target framework unless deviating
  on purpose.
