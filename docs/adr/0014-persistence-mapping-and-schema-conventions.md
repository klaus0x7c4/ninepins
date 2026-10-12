# 0014. Persistence mapping and schema conventions

- Status: Accepted
- Date: 2026-10-12

## Context

M2 maps the master data entities (ADR-0004) and creates their schema with FluentMigrator
(ADR-0006). Several details need a uniform rule so that new entities are mapped without extra
code, the mapping stays consistent with the migrations, and domain rules that need the database
(ADR-0011) are enforced reliably:

- how ids, versions, strings, enums, references and collections are mapped,
- how GUIDs and dates are stored in SQLite (no native types),
- how "unique pass number" and "one venue per installation" are checked when saving,
- how tests run migrations and NHibernate against the same in-memory database.

## Decision

**Auto mapping conventions** (`NinePins.NHib/Mapping`), applied to every concrete subclass of
`Entity`:

- Mapped are public properties with a setter (also protected) or a `_camelCase` backing field;
  computed properties are not mapped.
- Id: column `Id`, generator `assigned`. `Version`: NHibernate version, unsaved-value `0`
  (ADR-0012).
- Properties and references with a backing field use **field access**, so loading does not run
  the validation in the setters.
- Strings: length from the entity constant `Max<Property>Length` (fallback `MaxNameLength` for
  properties ending with `Name`); the mapping fails if there is none.
- Enums are stored as **integers**.
- NOT NULL follows the **nullable annotations** of the entity.
- References: column `<Property>Id`, lazy (proxy). Collections: bag through the backing field,
  inverse, cascade all-delete-orphan; key column taken from the child's reference to the parent.
- Overrides only where a convention does not fit (image content, cascades of logo/photo to their
  owner). Conventions and overrides are registered explicitly (they are internal).
- **Replaced images:** `Image` is immutable and owned by its club or player. NHibernate cannot
  delete an image that is no longer referenced by a many-to-one reference (no delete-orphan), so
  triggers (`DeleteReplacedImages` migration) delete the old image when `Club.LogoId` or
  `Player.PhotoId` changes. Deleting the owner deletes the image by cascade.

**Storage formats:** SQLite has no GUID or date type, only the storage classes NULL, INTEGER, REAL,
TEXT and BLOB; a declared column type only sets the type affinity. GUIDs and dates are stored as
**text** (connection string `BinaryGUID=False`; dates as ISO 8601 `yyyy-MM-dd HH:mm:ss`):

- readable in database tools and identical to the GUID literals written by migrations (seed data),
- the text form of a GUID v7 sorts by creation time, unlike .NET's binary form (mixed byte order),
  so the primary key index stays time-ordered (ADR-0012),
- SQLite's date functions work with ISO 8601 text.

The columns are declared as `UNIQUEIDENTIFIER` and `DATE` (`AsUniqueIdentifier()` / `AsDateOnly()`
in migrations), so database tools show what they contain; `NinePinsSQLiteDialect` registers these
names for NHibernate, whose SQLite dialect would expect `TEXT`. The values stay text because they
never look like numbers (NUMERIC affinity).

**Rules checked when saving:** implemented as **unique constraints** created by the migrations
(`UX_Player_PassNumber`; `UX_Venue_SingleRow` on an unmapped column with the same default value
in every row). A custom `ISQLExceptionConverter` turns their violation into a
`DomainValidationException` (`PassNumberInUse`, `VenueAlreadyExists`). The database enforces the
rule also for entities saved in the same flush; no query before saving is needed.

SQLite checks unique constraints per statement (they cannot be deferred to the commit), and
NHibernate executes all inserts of a flush before its updates and deletes, and the updates in the
order the entities were loaded. **Code that frees a unique value and reuses it in the same
transaction must call `session.Flush()` in between**, e.g. delete the venue → flush → save the new
venue; remove or change a pass number, or delete the player → flush → give the number to another
player. Without the flush, the save fails with `VenueAlreadyExists` / `PassNumberInUse`
(documented by tests in `MappingTests`).

**Migrations** are frozen: they use literal values (lengths, enum values), not the entity
constants, and are never changed once released. The mapping is validated against the migrated
schema in a test (`SchemaValidator`).

**Migration numbers** are the **creation time `yyyyMMddHHmm`** (e.g. `202610121700`), kept as
constant `Version` in the migration class. Branches (e.g. a hotfix for a released version) create
unique numbers without coordination. FluentMigrator applies every migration missing in
`VersionInfo`, also one older than the latest applied migration (e.g. merged from another branch);
tests check this and that all numbers are unique timestamps. Migrations from different branches
must not depend on each other in a way their order could break; this is checked when merging.

**Unknown schema versions:** if `VersionInfo` contains a migration the app does not know (the
database was upgraded by a newer version, e.g. before the older one was reinstalled), `Migrate`
throws `UnknownSchemaVersionException` instead of letting NHibernate work against a schema it was
not built for. The desktop app shows a localized message instead of the main window; the same
applies to any other error while opening or upgrading the database.

**Concurrent start:** `Migrate` holds a named mutex derived from the database path while it checks
and applies the migrations, so two instances started at the same time do not both apply them.

**Backup before upgrade:** before migrations are applied to an existing database file, `Database`
copies it with SQLite's online backup to `backups/<name>-schema<N>.db` next to the file (N = number
of the latest applied migration; replaced if it exists, e.g. after a failed upgrade). The copy is
written to a temporary file first, so an existing backup is only replaced by a complete one; if it
cannot be replaced (e.g. opened in a database tool), the new backup is kept as
`<name>-schema<N>-2.db` (next free number). New databases are not backed up. The backups are not
deleted automatically.

**In-memory databases** (tests) are named shared-cache in-memory databases kept alive by one open
connection of `Database`, so FluentMigrator and NHibernate use the same database. The former
`SingletonConnectionProvider` is removed.

## Consequences

- A new entity needs only its class and a migration; the mapping follows from the conventions.
  The schema validation test and the round-trip tests show missing or mismatching columns.
- Text GUIDs need more space than binary ones – negligible for the expected data volume.
- Rule violations are detected at flush/commit; as with every NHibernate exception, the session
  must be discarded afterwards. The UI (M4) should use a short session per save and may check the
  rules before saving for a better user experience, using the same error codes.
- Reusing a freed unique value needs a flush in between (see above); swapping the pass numbers of
  two players needs a temporary value or a flush after clearing one of them. This is accepted:
  the UI (M4) saves one change per short session, and the combinations needing a flush are rare.
- The image triggers are domain logic in the database: an image object must not be shared by
  several owners, and a replaced image must not be assigned again in the same session after the
  flush (its row is already deleted).
- A developer database migrated on another branch is reported as unknown schema version; it has
  to be recreated or migrated with that branch.
- The exception converter recognizes constraints by SQLite's message ("UNIQUE constraint failed:
  Table.Column"); renaming such a column requires updating the converter.
- A failed or unwanted upgrade can be undone by copying the backup back; one backup per schema
  version accumulates (small for the expected data volume).
