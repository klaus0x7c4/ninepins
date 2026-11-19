# 0021. Opt out of Avalonia's build-time telemetry

- Status: Accepted
- Date: 2026-11-19

## Context

Avalonia (ADR-0003) pulls in the package `Avalonia.BuildServices` transitively. Its MSBuild target
`AvaloniaStats` runs before `CoreCompile` in every build and sends anonymous usage data
(hashed project and machine names, target framework, Avalonia version, IDE, OS, CI provider; see
<https://github.com/AvaloniaUI/Avalonia/wiki/Telemetry>). The built application is not affected.

The only documented opt-out is the environment variable `AVALONIA_TELEMETRY_OPTOUT=1`; the task
reads no MSBuild property. An environment variable is not part of the repository: every developer
machine, IDE and future build agent would have to set it, and a forgotten one goes unnoticed.

## Decision

The repository disables the telemetry itself: the root `Directory.Build.targets` redefines the
target `AvaloniaStats` as an empty target. MSBuild imports `Directory.Build.targets` after the
targets of NuGet packages, and the last definition of a target wins, so the telemetry task never
runs, independent of the machine, the IDE or the environment.

A future CI pipeline may additionally set `AVALONIA_TELEMETRY_OPTOUT=1`.

## Consequences

- No build of the repository sends telemetry, without any setup per machine.
- The override depends on the internal target name of `Avalonia.BuildServices`. If a later version
  renames the target, the telemetry silently runs again. After an Avalonia update, check the build
  log: `dotnet build -v:d` must report that `AvaloniaStats` is overridden by
  `Directory.Build.targets` and must not log `AvaloniaStatsTask`.
- Avalonia loses usage data from this project; Avalonia asks opted-out users to consider other
  support (sponsoring, contributions).
