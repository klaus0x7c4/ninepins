# 0013. NHibernate session as repository

- Status: Accepted
- Date: 2026-10-12

## Context

A common pattern is to hide the O/R mapper behind repository interfaces (`IRepository<T>`,
`IPlayerRepository`, …) and a separate unit-of-work abstraction. NHibernate's `ISession` already
is a repository and unit of work: it loads, queries (LINQ via `Query<T>()`), tracks changes,
cascades and writes everything on flush/commit inside a transaction.

The app uses SQLite only (ADR-0004); exchanging the O/R mapper is not planned. Tests can use
SQLite in-memory, so no abstraction is needed for testability. The coding guidelines ask for no
abstractions in advance (YAGNI).

## Decision

- **NHibernate's `ISession` is the repository** (and the unit of work). Code that needs
  persistence uses `ISession` directly: `Get`/`Load`, `Query<T>()`, `Save`/`SaveOrUpdate`,
  `Delete`, transactions via `BeginTransaction()`.
- **No additional repository or unit-of-work abstraction** is introduced – neither generic
  (`IRepository<T>`) nor per entity. This is intentional, not a missing piece.
- Reusable queries may be written as extension methods on `ISession` or `IQueryable<T>` where
  this avoids duplication; they do not wrap the session.

## Consequences

- Less code and no leaky abstraction; NHibernate features (lazy loading, fetch strategies,
  batching, LINQ) are available without being re-exposed through custom interfaces.
- The code that uses persistence depends on NHibernate (`NHibernate.ISession`). Domain logic stays
  in `NinePins.Contracts` and remains free of persistence dependencies.
- Persistence tests run against SQLite in-memory instead of mocked repositories.
