# 0008. Dependency injection with Microsoft.Extensions.DependencyInjection

- Status: Accepted
- Date: 2026-10-09

## Context

The desktop app follows MVVM (ADR-0003). View models need services (persistence, scoring, PDF
export, settings, logging) without creating them themselves, so they stay testable.

## Decision

- Use **Microsoft.Extensions.DependencyInjection** as DI container.
- The container is built at app start (`App.OnFrameworkInitializationCompleted`); view models are
  resolved from the container. Services are registered per project via extension methods
  (e.g. `services.AddNinePinsPersistence(...)`).
- Logging is registered through `Microsoft.Extensions.Logging` with Serilog as provider (ADR-0005).
- The Generic Host (`Microsoft.Extensions.Hosting`) is not used for now; it can be added later if
  configuration/hosted services are needed.

## Consequences

- Standard, well-known container that integrates with logging, FluentMigrator runner and options.
- Libraries (`NinePins.NHib`, …) only depend on the DI abstractions.
