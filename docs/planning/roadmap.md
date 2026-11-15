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

## M1 – Domain model: master data ☑ (completed 2026-10-12)
- ☑ Association, Club (with logo), Player (with photo), Team, team registration per season (+ guest players), Season, League
  (+ category, game system, players per team), Age group (+ validity, calculation), venue of the installation (Q42, Q47–Q50)
- ☑ Make entities NHibernate-compatible (virtual members, protected parameterless constructors;
  checked by a test with NHibernate's proxy validator); ids: GUID v7 assigned on creation (ADR-0012)
- ☑ Validation rules + unit tests (always-valid entities, `ValidationError` codes with texts in
  German/English, ADR-0011)

## M2 – Persistence ☑ (completed 2026-10-12)
- ☑ `Database`/session factory setup for SQLite (file location: Q21)
- ☑ Auto mapping conventions (ids, names, foreign keys, cascades) + overrides where needed (ADR-0014)
- ☑ Map ids with the `assigned` generator and `Version` as NHibernate version (unsaved-value 0),
  field access for validated properties, column lengths from the entity constants, images lazily
  loaded (ADR-0011, ADR-0012)
- ☑ Unique pass number (if given), exactly one venue per installation – checked when saving
  (unique constraints, translated to `ValidationError` codes; ADR-0014)
- ☑ Seed the default TKV age groups (domain-model.md)
- ☑ Migrations executed on app start; an existing database file is backed up before a schema
  upgrade (`backups/ninepins-schema<N>.db`, written to a temporary file first, ADR-0014)
- ☑ Replaced or removed club logos / player photos are deleted (triggers, ADR-0014)
- ☑ Databases with migrations unknown to the app are refused; app instances started at the same
  time migrate one after the other (ADR-0014)
- ☑ Localized startup error window if the database cannot be opened or upgraded
- ☑ Integration tests: migrations on SQLite in-memory + mapping validation; reusing a freed unique
  value (pass number, venue) needs a flush in between (documented by tests, ADR-0014)

## M3 – Match report model and scoring engine (120, 100 and 200 throws, Q62) ☑ (completed 2026-11-04)
- ☑ Match report domain model (replaces the `Match` draft; domain-model.md "Match"): `Entity`,
  always valid; league, match number/day/type, host and guest team, date and times, venue data
  (defaults from the installation's venue), line-up per position incl. stand-ins `[E]`/`[OE]` and
  substitutes (throw number only in the remarks, Q58), results per position and lane, checklist (configurable items),
  referee OK, remarks, names, lifecycle in progress → finished (reopenable)
- ☑ Warnings for unusual values (Q65): `WarningLimits` per game system, configurable in code
- ☑ Persistence of the match report: mapping by the conventions, migration, round-trip tests
  (ADR-0014); the result (MP, TP, final score) is stored when finishing (Q52)
- ☑ Game system model (120 / 100 / 200 throws), extensible
  (one class per game system; replaces `GameSystemExtensions.GetSupportedPlayersPerTeam` and the
  `RoundMode`/`MatchMode` draft; the `GameSystem` enum stays the stored key)
- ☑ Lane results: full + total + misses → clearing calculated
- ☑ SP, MP per duel incl. tie rules, additional team MP, final score, table points, placement
- ☑ Thorough unit tests, using the sample reports as test cases

## M4 – Master data UI (concept: ADR-0016, Q72–Q78) ☑ (completed 2026-11-11)
- ☑ Application shell: start page with large tiles, navigation inside the main window
  (`NavigationService`, page stack, *Back* + page title)
- ☑ Visual design as in the mockup `docs/design/m4-mockup.html`: embedded fonts (Atkinson
  Hyperlegible, Barlow Semi Condensed), petrol accent, light/dark theme resources, own line icons
  as path geometries in `Icons.axaml` (ADR-0016); app icon `Assets/ninepins.ico`: the pin deck
  of the header logo on a petrol tile, 16 and 20 px drawn pixel-exact
- ☑ Own MVVM message box as an overlay in the main window (`IDialogService`, one at a time, page
  disabled behind it; Enter/Escape via default/cancel button)
- ☑ Global error handler: localized error message box with an expander for the exception details
  (Q75)
- ☑ Version number in `Directory.Build.props` (`VersionPrefix` 0.4.0, `VersionSuffix` dev; Q79)
- ☑ Version in a footer bar at the bottom left of every page (opens the about page) and in every
  error message and its copied details (ADR-0018)
- ☑ About page (from the settings and the footer): program, version with commit and build date,
  author, license, support information with *Copy* and *Open* for the data and log folder,
  third-party components from the embedded `ThirdPartyComponents.json`, license texts on a page of
  their own; tests that the list matches the shipped packages (ADR-0018); the project page follows
  once it exists
- ☑ First-time setup when no venue exists: step 1 venue, step 2 first association with the default
  checklist (Q81); stored together with the current season and the league "Freundschaftsspiel"
  (Q82) when finished, an interrupted setup starts again
- ☑ Association at the league instead of the club, every report has a league (cups and friendly
  matches are leagues), *all club players eligible*, registration per league (Q82)
- ☑ Settings page: UI language, way to the about page, venue (form with validation, saved when the
  page or the window is left, *Correct* / *Discard changes* for invalid input); in-memory
  `AppSettings`, the settings file follows later (Q78)
- ☑ Master-detail views (navigation rail, list with search and *Show archived*, form) for each
  master data entity; automatic save when leaving a form, invalid input cancels the navigation;
  a new entry stands on top of the list until it is stored with *Create* (or Enter; ADR-0016);
  done: the shared frame (`MasterDataCategoryViewModel`: list, search, *New*, delete, save when
  leaving the entry, the category, the page or the window), the associations, the players (age
  group of the current season, unique pass number at the field, photo), the teams (club fixed after
  creation, registrations per league with playing rights and guest players, shown per season), the
  clubs (name, logo), the seasons (newest first, a new season suggested as the next sports year),
  the leagues (season fixed after creation, association, game system with players per team, all
  club players eligible) and the age groups (gender, age range, validity, overlap checked when
  saving); *Show archived* for players, teams and clubs
- ☑ Team registrations at the team (per league, playing rights, guest players) and at the league
  (registered teams with the number of eligible players, register and remove; the playing rights are
  entered at the team); *Take over from previous season* (Q73, Q74) per registration into a league
  of the next season (chosen inline, no dialog)
- ☑ Form validation in view models using the entity rules; show `ValidationError` texts at the
  fields and in the message box (ADR-0011): the venue and every master data form
- ☑ Image import for club logos and player photos with SkiaSharp: EXIF orientation, longer edge
  ≤ 1024 px, logos PNG, photos JPEG (ADR-0017): `ImageImporter`, file picker, shared image field
  (`ImageFieldViewModel`) for the club logo and the player photo
- ☑ Unit tests of the view models (fake `IDialogService` / navigation / `TimeProvider`)
- ☑ Delete protection for referenced data: archive players, teams and clubs instead of deleting
  (nullable timestamp `ArchivedAt`, migration AddArchivedAt), delete only unreferenced entries (the
  message offers archiving), `StillInUse` for a foreign key violation (ADR-0015); archived clubs and
  players are not offered in the selection lists of the forms, existing assignments stay
- ☑ Fill a new association with the default checklist items of the Excel tool (German texts,
  Q60, Q76, Q81); edit, reorder and remove items
- ☑ Venue: number of lanes (Q66)
- ☑ Save in a short session per operation (a session is unusable after an exception); show the
  errors detected when saving (`PassNumberInUse` at the field, `VenueAlreadyExists`); call
  `AgeGroup.CheckNoOverlap` with the stored age groups before saving an age group (ADR-0014); a
  flush between freeing and reusing a pass number is not needed, every save stores one player
  in its own transaction

## M5 – Match report workflow
- ☐ "Start new match report" with minimal input (smart defaults from league/teams)
- ☐ Line-up per team incl. substitutes; load the age groups for `SetPlayer`/`SetSubstitute`;
  action to refresh the copied master data (`RefreshMasterData`), suggested after changing the
  date or league
- ☐ Fast manual result entry (keyboard-friendly, live totals, error highlighting); a quick input
  "did not play" (0 / 0 / 0 on every lane) for a named player of a team playing short (Q57)
- ☐ Header data, checklist, remarks, names
- ☐ Continue unfinished reports; finish a report; delete a report in progress (Q69)
- ☐ Start screen with recent / unfinished reports
- ☐ The first dialog that is no message box (e.g. choosing a player or a report): generalize the
  overlay of `DialogService` to dialog view models with a result (`DialogViewModel<TResult>`, shown
  by the `ViewLocator`, `MessageBoxViewModel` becomes one of them) instead of a dialog per view type;
  moved from M4, where *Take over* needed no dialog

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
- ☐ Warning limits of the results (Q65) in the settings file or editable in the UI – together with
  the settings file, not in M4 (Q78)
- ☐ Make log levels and log file limits configurable (ADR-0005; currently constants in
  `SerilogSetup`, together with the application settings file)
- ☑ Show unexpected UI exceptions to the user as a localized message: done for database errors on
  startup (`StartupErrorWindow`); the global handler (`UnexpectedErrorHandler`) for later exceptions (Q75)
- ☑ Portable mode (ADR-0019, requested on the side, Q83): data folder next to the executable if a
  `portable.txt` is there, or the folder of the environment variable `NINEPINS_DATA_DIR`; reason
  logged at start and shown on the about page; no start if the data folder cannot be created;
  development uses `build/data/` via `launchSettings.json`
- ☐ Application settings file (user preferences, not domain data) in the data folder
  (`<LocalApplicationData>/NinePins/` or the portable folder, ADR-0019), readable before the database is opened; missing or invalid
  file → defaults. Format/library to be decided (ADR).
- ☐ Ship a `THIRD-PARTY-NOTICES.txt` with the license texts of all bundled packages (LGPL-2.1
  for NHibernate, Apache-2.0 notices, SIL OFL for the embedded fonts; ADR-0010); keep NHibernate a separate, replaceable DLL
- ☐ Persist the selected UI language in the settings file and restore it on start (fallback:
  system language mapped to a supported culture)

## Later / to be decided (Q22)
- Match schedule
- Upload to the results service (e.g. TKV) – after stage 1 has proven itself
- Result texts ("Heimsieg / Auswärtssieg …")
- Not planned: playing-rights CSV import, player list export
- Individual competitions, tournaments, additional game systems (e.g. 24-hour bowling: x players
  per team rotate on the lanes until the time is up; report format unknown, Q67)
- Lane control: configure and start competitions, take over results automatically
- Online results service with season tables
