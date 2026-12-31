# Architecture Decision Records

We record significant architecture and technology decisions as ADRs
(format based on Michael Nygard's template, see [0000-template.md](0000-template.md)).

- File name: `NNNN-short-title-with-dashes.md`, numbered sequentially.
- Status: `Proposed` → `Accepted` → (optionally) `Deprecated` / `Superseded by NNNN`.
- Accepted ADRs are not rewritten; a changed decision gets a new ADR that supersedes the old one.

| # | Title | Status |
|---|---|---|
| [0001](0001-record-architecture-decisions.md) | Record architecture decisions | Accepted |
| [0002](0002-repository-layout-and-build-output.md) | Repository layout and build output | Accepted |
| [0003](0003-avalonia-ui-with-mvvm.md) | Avalonia UI with MVVM | Accepted |
| [0004](0004-nhibernate-with-sqlite.md) | Persistence with NHibernate, FluentNHibernate and SQLite | Accepted |
| [0005](0005-logging-with-serilog.md) | Logging with Serilog | Accepted |
| [0006](0006-database-migrations-with-fluentmigrator.md) | Database migrations with FluentMigrator | Accepted |
| [0007](0007-pdf-generation-with-questpdf.md) | PDF generation with QuestPDF | Superseded by 0023 |
| [0008](0008-dependency-injection.md) | Dependency injection with Microsoft.Extensions.DependencyInjection | Accepted |
| [0009](0009-localization-with-resx.md) | Localization with resx resources and the Resx markup extension | Accepted |
| [0010](0010-mit-license.md) | MIT license | Accepted |
| [0011](0011-domain-validation.md) | Domain validation with always-valid entities and error codes | Accepted |
| [0012](0012-entity-identity.md) | Entity identity with GUIDs assigned on creation | Accepted |
| [0013](0013-nhibernate-session-as-repository.md) | NHibernate session as repository | Accepted |
| [0014](0014-persistence-mapping-and-schema-conventions.md) | Persistence mapping and schema conventions | Accepted |
| [0015](0015-archive-referenced-master-data.md) | Archive instead of delete for referenced master data | Accepted |
| [0016](0016-ui-concept-and-navigation.md) | UI concept: start tiles, in-window navigation and master-detail views | Accepted |
| [0017](0017-image-import-with-skiasharp.md) | Image import with SkiaSharp | Accepted |
| [0018](0018-about-page-and-version-display.md) | About page, third-party list and version display | Accepted |
| [0019](0019-portable-mode.md) | Portable mode and location of the data folder | Accepted |
| [0020](0020-match-report-ui.md) | Match report UI: report page, immediate saving, result entry and dialogs | Accepted |
| [0021](0021-avalonia-build-telemetry-opt-out.md) | Opt out of Avalonia's build-time telemetry | Accepted |
| [0022](0022-live-score-window.md) | Live score window: one window per report, updates from the stored report, scaling to the window | Accepted |
| [0023](0023-documents-as-xlsx-templates-with-officeimo.md) | Documents as xlsx templates filled with OfficeIMO | Accepted |
| [0024](0024-application-settings-file.md) | Application settings file and window placement | Accepted |
| [0025](0025-release-packages.md) | Release packages and release process | Accepted |
