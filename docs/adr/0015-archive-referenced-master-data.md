# 0015. Archive instead of delete for referenced master data

- Status: Accepted
- Date: 2026-11-04

## Context

Master data are referenced by other data: players by playing rights and match reports, teams by
registrations and match reports, clubs by teams and players, leagues by registrations and match
reports, seasons by leagues, associations by clubs. The foreign keys (ADR-0014) have no `ON DELETE`
action, so SQLite rejects deleting a row that is still referenced. This keeps the data consistent,
but nothing says what a user can do instead, and the error reaches the user as a database
exception.

Match reports are official documents. They copy the printed master data (Q53), so a report would
still be complete without its references, but the references are needed for later evaluations
(e.g. statistics of a player over several seasons).

Options considered:

- **Restrict + archive:** keep the foreign keys restrictive; master data that are no longer used
  are archived (hidden) instead of deleted.
- **Set null:** nullable foreign keys with `ON DELETE SET NULL`; the reports keep their copies but
  lose the reference, evaluations get gaps and the domain model has to handle missing references
  everywhere.
- **Cascade:** deleting master data deletes the match reports – not acceptable for official
  documents.

## Decision

- The foreign keys to master data **stay restrictive** (no `ON DELETE` action). Match reports are
  never deleted as a side effect of deleting master data.
- **Players, teams and clubs can be archived**, changeable in both directions. The state is a
  nullable timestamp **`ArchivedAt`** instead of a flag, so it can be traced later when an entry
  was archived: null = active, set = archived (UTC, from `TimeProvider`; stored as ISO 8601 text
  like the dates of ADR-0014, read back as UTC by the mapping type `UtcDateTimeTextType`).
  Restoring an entry sets it back to null.
  Archived entries are hidden in selection lists (e.g. the line-up) and in the master data lists
  unless the user shows them with a filter; existing references and reports are unchanged.
- **Leagues, seasons and associations are not archived:** leagues are selected per season, so old
  leagues disappear from the selection with their season; associations rarely change.
- **Deleting** is offered only for entries that are not referenced, e.g. a player created by
  mistake. The UI checks this before deleting (queries on the `ISession`, ADR-0013) and offers
  archiving instead where available.
- As a safety net, a foreign key violation on save is converted into a `DomainValidationException`
  with the code `StillInUse` by the `SQLiteExceptionConverter` (ADR-0011). SQLite does not report
  which key failed, so the code is generic.
- Personal data of a player who asks to be deleted (GDPR) are not covered by this ADR (open
  question Q70).

## Consequences

- Reports and evaluations keep their references; no nullable references in the domain model.
- Archiving is easy to understand for the users ("player has stopped → hide").
- Archived entries accumulate in the database; this is harmless for the expected data volume.
- Every selection list must filter archived entries; the "is it referenced?" queries must be kept
  in sync with new references (a missing query is caught by the foreign key and the `StillInUse`
  safety net).
- Implemented with the master data UI (M4): migration adding `ArchivedAt`, the reference queries,
  the `StillInUse` code.
