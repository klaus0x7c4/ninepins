# 0006. Database migrations with FluentMigrator

- Status: Accepted
- Date: 2026-10-09

## Context

The SQLite database lives on the users' PCs. Every app update that changes the schema must upgrade
existing databases without data loss, automatically on app start. NHibernate's `SchemaExport` /
`SchemaUpdate` can create a schema but is not a reliable versioned migration mechanism
(no data migrations, no history, `SchemaUpdate` never drops/alters columns).

Options:
1. **FluentMigrator** – mature library; migrations are C# classes with a version number; keeps a
   version table; supports SQLite (including table rebuilds for some `ALTER` limitations); can run
   in-process at app start; supports data migrations and raw SQL.
2. **Self-written runner** – numbered SQL scripts as embedded resources plus a version table.
   Simple and fully under control, but SQLite specifics, transactions and testing are our job.
3. DbUp – script-based runner (SQL files), similar to option 2 but as a library.

## Decision

**FluentMigrator**, migrations in `NinePins.NHib/Migrations`, executed in-process on app
start before the NHibernate session factory is built.

The NHibernate mapping is then *not* used to create the schema in production. Tests run all
migrations against SQLite in-memory and validate the mapping against the resulting schema
(NHibernate `SchemaValidator`), so mapping and migrations cannot drift apart.

## Consequences

- Each schema change = one new migration class plus the entity/mapping change.
- Additional dependency (FluentMigrator.Runner, FluentMigrator.Runner.SQLite).
- Migrations are testable in CI with SQLite in-memory.
- Changes SQLite cannot do with `ALTER TABLE` (add a NOT NULL column with a foreign key, drop a
  column with a foreign key, change NOT NULL) rebuild the table: `TableRebuild` copies the rows into
  a table created from the changed `CREATE TABLE` text and restores indexes and triggers. Such a
  migration runs with `TransactionBehavior.None`, switches foreign keys off, uses its own transaction
  and checks `PRAGMA foreign_key_check` before committing (first used by `MoveAssociationToLeague`).
