# Roadmap

Status legend: ☐ open · ◐ in progress · ☑ done

Stage 1 covers **team competitions** on a **single PC**. Order is a proposal and is adjusted as
[open questions](open-questions.md) get answered.

## M0 – Foundation ☑ (completed 2026-10-12)
- ☑ Repository layout (`src`, `test`, `build`, `docs`), central package management, .NET 10
- ☑ Empty Avalonia MVVM desktop project
- ☑ CLAUDE.md, requirements docs, glossary, ADR structure
- ☑ Analysis of the existing Excel tool and sample reports
- ☑ Answer open questions (domain + technology)
- ☑ Technology ADRs: logging (Serilog), migrations (FluentMigrator), PDF (QuestPDF), DI
- ☑ Clean up `NinePins.NHib`: remove PostgreSQL/Npgsql, rework the commented-out `Database`
  class taken from another project (SQLite only; domain mappings follow in M2)
- ☑ Wire project references (Desktop → Contracts, NHib), set up DI + Serilog (AppData, size-based
  rolling) in the app shell; NHibernate logging bridged to the same pipeline

## M1 – Domain model: master data
- ☐ Association, Club (with logo), Player (with photo), Team, team registration per season (+ guest players), Season, League
  (+ game system, players per team), Age group (+ calculation), venue of the installation (stored in the database, Q42)
- ☐ Make entities NHibernate-compatible (virtual members, protected parameterless constructors)
- ☐ Validation rules + unit tests

## M2 – Persistence
- ☐ `Database`/session factory setup for SQLite (file location: Q21)
- ☐ Auto mapping conventions (ids, names, foreign keys, cascades) + overrides where needed
- ☐ Migrations executed on app start
- ☐ Integration tests: migrations on SQLite in-memory + mapping validation

## M3 – Scoring engine (120 throws first)
- ☐ Game system model (120 / 100 / 200 throws), extensible
- ☐ Lane results: full + total + misses → clearing calculated
- ☐ SP, MP per duel incl. tie rules, additional team MP, final score, table points, placement
- ☐ Thorough unit tests, using the sample reports as test cases

## M4 – Master data UI
- ☐ Application shell with navigation
- ☐ List + edit views (create, edit, delete) for each master data entity
- ☐ Delete protection for data still referenced by matches

## M5 – Match report workflow
- ☐ "Start new match report" with minimal input (smart defaults from league/teams)
- ☐ Line-up per team incl. substitutes
- ☐ Fast manual result entry (keyboard-friendly, live totals, error highlighting)
- ☐ Header data, checklist, remarks, names
- ☐ Continue unfinished reports; finish a report
- ☐ Start screen with recent / unfinished reports

## M5b – Live score window (may also move to a later version)
- ☐ Second window for a projector / second large monitor showing the live score
- ☐ Window placement on a selected screen, full-screen mode

## M6 – PDF export
- ☐ Layout mechanism + default layout modelled on the DKB report (4 and 6 players)
- ☐ Layout selection
- ☐ Export a match report as PDF
- ☐ Tally sheet (*Abrechnungsblatt*) as PDF/print, available once the line-up is complete

## Cross-cutting
- ☑ Localization infrastructure German/English (`Resx` markup extension, ADR-0009)
- ☑ Register the localizer in the DI container as `ILocalizer` (replaces the ToDos in
  `Program` / `MainViewModel`)
- ☐ Make log levels and log file limits configurable (ADR-0005; currently constants in
  `SerilogSetup`, together with the application settings file)
- ☐ Show unexpected UI exceptions to the user as a localized message (global handler currently
  only logs)
- ☐ Application settings file (user preferences, not domain data) in
  `<LocalApplicationData>/NinePins/`, readable before the database is opened; missing or invalid
  file → defaults. Format/library to be decided (ADR).
- ☐ Ship a `THIRD-PARTY-NOTICES.txt` with the license texts of all bundled packages (LGPL-2.1
  for NHibernate, Apache-2.0 notices; ADR-0010); keep NHibernate a separate, replaceable DLL
- ☐ Persist the selected UI language in the settings file and restore it on start (fallback:
  system language mapped to a supported culture)

## Later / to be decided (Q22)
- Match schedule
- Upload to the results service (e.g. TKV) – after stage 1 has proven itself
- Result texts ("Heimsieg / Auswärtssieg …")
- Not planned: playing-rights CSV import, player list export
- Individual competitions, tournaments, additional game systems
- Lane control: configure and start competitions, take over results automatically
- Online results service with season tables
