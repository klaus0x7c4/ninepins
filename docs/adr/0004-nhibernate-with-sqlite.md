# 0004. Persistence with NHibernate, FluentNHibernate and SQLite

- Status: Accepted
- Date: 2026-10-09

## Context

Master data and match reports must be stored locally. The domain model lives in
`NinePins.Contracts` and should stay free of persistence concerns.

## Decision

- Persistence in project **`NinePins.NHib`** using **NHibernate 5** and **FluentNHibernate**.
- Mapping via FluentNHibernate **auto mapping** (`AutoMap`) with **conventions**, and overrides
  (`IAutoMappingOverride<T>`) only where conventions are not sufficient.
- Database: **SQLite** only; the app is a single-user application on one PC.
  The PostgreSQL support (Npgsql) taken over from another project is removed. A possible later
  online results service will receive uploaded reports rather than share this database.
- Default database file: `<LocalApplicationData>/NinePins/ninepins.db`
  (Windows: `%LOCALAPPDATA%\NinePins`, Linux: `~/.local/share/NinePins`).
- Database version migrations are kept in `NinePins.NHib` as well (tool: see ADR-0006).

## Consequences

- Entities in `NinePins.Contracts` must be NHibernate-compatible:
  - public/protected members `virtual` (needed for lazy-loading proxies),
  - a parameterless constructor (may be `protected`),
  - collections exposed as interfaces (`IList<T>`, `ISet<T>`, `ICollection<T>`).
- Schema changes require a migration; the app upgrades the database on start.
- Tests can use SQLite in-memory (`SingletonConnectionProvider` already exists for that).
