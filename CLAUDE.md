# CLAUDE.md

Guidance for Claude Code when working in this repository.

## Project

NinePins is a desktop application for creating **match reports** (German: *Spielberichte*) for
**German nine-pin bowling** (*Kegeln*, 9 pins, smaller balls without finger holes — not ten-pin bowling).
Users previously created reports in Excel with macros; **ease of use and speed** of creating /
continuing a match report are the top priorities. The app runs on the central PC of a bowling
alley, shared by team captains of several teams (possibly different clubs) who are mostly not
computer-savvy.

Start here for context:
- [docs/requirements/vision.md](docs/requirements/vision.md) – goals, users, scope, stages
- [docs/requirements/game-systems.md](docs/requirements/game-systems.md) – competition types and scoring rules
- [docs/requirements/domain-model.md](docs/requirements/domain-model.md) – entities to manage
- [docs/requirements/excel-tool-analysis.md](docs/requirements/excel-tool-analysis.md) – features of the existing Excel tool, report content
- [docs/glossary.md](docs/glossary.md) – German ↔ English domain terms (use these names in code)
- [docs/planning/roadmap.md](docs/planning/roadmap.md) – open milestones and next steps
- [docs/planning/open-questions.md](docs/planning/open-questions.md) – unresolved questions
- `docs/planning/roadmap-completed.md`, `docs/planning/resolved-questions.md` – the archive of both, long: search
  (e.g. `grep "^| Q79 |"`), do not read as a whole
- [docs/adr/](docs/adr/) – architecture decision records

## Working rules

- **Language:** the user writes in German. Everything inside the repository (code, comments,
  commit messages, docs, ADRs) is written in **English**. The UI is **multilingual (German and
  English)**. Exceptions: the user-facing first part of `README.md` and `CHANGELOG.de.md` are German, the issue form in `.github/ISSUE_TEMPLATE/` is German and English. UI texts are never hard-coded: use the localization infrastructure in
  `src/NinePins.Desktop/I18n/` (`Resx` markup extension, `ILocalizer`, `ILocalizable`; ADR-0009) –
  do not invent another localization mechanism.
- **Do not guess.** When requirements, domain rules or technical choices are unclear, ask the user
  instead of assuming. Record open points in `docs/planning/open-questions.md`.
- Significant architecture/technology decisions get an ADR in `docs/adr/` (see the template there).
- Use the domain terms from `docs/glossary.md` consistently.
- **Planning docs:** a completed milestone moves from `roadmap.md` to the end of the milestones in
  `roadmap-completed.md`, an answered question from `open-questions.md` to the end of `resolved-questions.md`.
  New questions continue the numbering of both files.
- **Changelog:** `CHANGELOG.md` and `CHANGELOG.de.md` get an entry only when a version is published, not
  with every change; rules in ADR-0025.

## Workflow of the code owner

How the code owner (klaus0x7c4) works with Claude; not a rule for pull requests of others.

- Larger work happens on a branch `feature/<topic>` from `main`, small fixes directly on `main` if the user says so.
  Commit when the user asks for it. **Never push**, the user does that.
- A finished branch becomes one commit on `main`, the branch stays: skill `finish-feature`.
- After changes to the documents (PDFs) or their templates: skill `check-documents`.
- Everything addressed to the user is in German, also the findings of `/code-review` and other reviews: most severe
  first, each with what happens to the user of the app and a suggestion. Code, commits and docs stay English.

## Repository layout

```
src/        production projects
  NinePins.Contracts/   domain model (entities, value objects, enums) – no persistence/UI dependencies
  NinePins.NHib/        persistence: NHibernate + FluentNHibernate mappings/conventions, DB migrations
  NinePins.Desktop/     Avalonia UI desktop app (Windows/Linux), MVVM
    Assets/             fonts, icon, third-party license texts (shipped with the app)
    Documents/          printed documents (ADR-0023), one class per document; Templates/ has the xlsx files
    I18n/               localization (resx texts, Resx markup extension)
    Infrastructure/     services without UI: navigation, dialogs, clipboard/launcher, logging,
                        paths, version, support information, embedded licenses
    Themes/             colors, icons, styles
    ViewModels/, Views/ pages, windows and message box (view model first, found by ViewLocator)
test/       test projects (xUnit v3)
  NinePins.Tests/
docs/       requirements, planning, ADRs
.claude/    skills of this repository (public like the rest: no personal data)
.github/    workflows/ci.yml builds and tests pull requests and main, release.yml builds the packages and
            the draft release of a tag (ADR-0025)
eng/        Release.cs builds the release packages (ADR-0025); portable.txt is shipped in the portable ones,
            Setup.iss is the Windows setup (Inno Setup 6)
build/      all build output (configured via ArtifactsPath, git-ignored)
```

## Build & test

```
dotnet build NinePins.slnx
dotnet test NinePins.slnx
dotnet run --project src/NinePins.Desktop
dotnet run eng/Release.cs win-x64 beta.1     # packages in build/release/, also linux-x64 (ADR-0025); win-x64 needs Inno Setup 6 (not with --no-setup)
```

- `dotnet run` and the IDEs start the app in portable mode with the data in `build/data/`
  (`Properties/launchSettings.json` sets `NINEPINS_DATA_DIR`), so development does not touch the
  real database in `<LocalApplicationData>/NinePins/`.
- Built with the .NET 11 SDK (`global.json`), the app targets .NET 10 and needs its runtime.
- Target framework: `net10.0`, `Nullable` and `ImplicitUsings` enabled (root `Directory.Build.props`).
- **Central package management:** package versions live only in `Directory.Packages.props`;
  `<PackageReference>` elements in `.csproj` files must not carry a `Version`.
- Build output goes to `build/` via `ArtifactsPath` — do not add per-project output paths.
- The root `Directory.Build.targets` disables Avalonia's build-time telemetry (ADR-0021); after an
  Avalonia update check that `dotnet build -v:d` does not log `AvaloniaStatsTask`.

## Technology stack

- .NET 10, C#
- UI: Avalonia UI 12 (Fluent theme), MVVM with CommunityToolkit.Mvvm
- Persistence: NHibernate 5 + FluentNHibernate auto mapping with conventions, SQLite only
  (single PC), database in `<LocalApplicationData>/NinePins/` (ADR-0004), in portable mode in
  another data folder (see below); the NHibernate
  `ISession` is the repository – no additional repository abstraction (ADR-0013)
- Migrations: FluentMigrator in `NinePins.NHib/Migrations`, run on app start (ADR-0006); every
  schema change is a new migration numbered with its creation time `yyyyMMddHHmm`, released
  migrations are never edited; mapping conventions and storage formats (GUIDs/dates as text in
  `UNIQUEIDENTIFIER`/`DATE` columns) in ADR-0014
- Documents (TKV upload file, PDFs): xlsx templates filled with OfficeIMO, PDF rendered from the
  same workbook, one class per document; printed from the app with OfficeIMO.Printing (ADR-0023)
- DI: Microsoft.Extensions.DependencyInjection (ADR-0008)
- Localization: resx resources + `Resx` markup extension, language switch at runtime (ADR-0009)
- Logging: Serilog behind `Microsoft.Extensions.Logging`, size-based rolling files in
  `<LocalApplicationData>/NinePins/logs/` (ADR-0005)
- Preferences of the PC (UI language, window placement, …; not domain data): `AppSettings`,
  `settings.json` in the data folder, saved only on a regular close (ADR-0024)
- Data folder / portable mode (ADR-0019): `AppPaths` is the only place that knows the folders.
  `NINEPINS_DATA_DIR` (path, relative to the folder of the `portable.txt`, without one to the program folder) wins over a `portable.txt` in
  the program folder or its parent folder (data in `NinePinsData` next to the file), which wins over the per-user folder; the app
  does not start if the data folder cannot be created (no fallback)
- Tests: xUnit v3 on Microsoft.Testing.Platform (opted in via `global.json`, so `dotnet test` uses MTP)

## Domain essentials

- Stage 1: team competitions only; 120-throw international system first (4 or 6 players).
- Results are entered per player and lane as full pins, total pins and misses;
  clearing pins = total − full.
- The existing Excel tool in `docs/resources/` is the reference for the report content and the
  workflow users know (see `docs/requirements/excel-tool-analysis.md`).
- `docs/resources/` contains real personal data and is git-ignored – never copy names, birth
  dates or pass numbers from it into code, tests or docs; use invented data instead.

## Code conventions

- Follow [docs/coding-guidelines.md](docs/coding-guidelines.md) (design, visibility, exceptions,
  MVVM, logging without personal data, …).
- Style and naming are configured in `.editorconfig`; the build treats **warnings as errors**, so
  the build must stay free of warnings. Private fields `_camelCase`, constants and
  `static readonly` fields `PascalCase`, file-scoped namespaces, `var` allowed.
- Text files: UTF-8 without BOM, LF line endings (enforced by `.gitattributes`).
- Entities in `NinePins.Contracts` must stay persistence-ignorant but NHibernate-compatible
  (see ADR-0004 notes: virtual members, protected parameterless constructors).
  Entities derive from `Entity` (GUID v7 id, ADR-0012) and are always valid: violated domain rules
  throw `DomainValidationException` with a `ValidationError` code; every code and every enum shown
  in the UI needs a text in `Texts.resx` and `Texts.de.resx` (ADR-0011, checked by a test).
- UI texts: resource keys follow the naming convention in
  [src/NinePins.Desktop/I18n/Resx.Readme.md](src/NinePins.Desktop/I18n/Resx.Readme.md)
  (`<View>.<Element>`, `Common.*`, `Term.*`, `EnumName.Value`).
- Test naming: `Method_Scenario_ExpectedResult` (e.g. `AddPart_AddTwoParts_SecondPartIsClearer`).
