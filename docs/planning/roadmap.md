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
  their own; tests that the list matches the shipped packages (ADR-0018);
  the project page is shown from `PackageProjectUrl` in `Directory.Build.props`
- ☑ First-time setup when no venue exists: step 1 venue, step 2 first association with the default
  checklist (Q81); stored together with the current season and the league "Freundschaftsspiel"
  (Q82) when finished, an interrupted setup starts again
- ☑ Association at the league instead of the club, every report has a league (cups and friendly
  matches are leagues), *all club players eligible*, registration per league (Q82)
- ☑ Settings page: UI language, way to the about page, venue (form with validation, saved when the
  page or the window is left, *Correct* / *Discard changes* for invalid input); the
  settings file follows later (Q78, ADR-0024)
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

## M5 – Match report workflow ☑ (completed 2026-11-17)
UI decisions: ADR-0020, mockup `docs/design/m5-mockup.html`; questions Q84–Q94. Version 0.5.0 (Q79).
- ☑ "Start new match report" with minimal input (defaults from the last report and the league, Q86):
  tile on the start page, page *New match report* (leagues of the current season; the last report is
  the one with the latest date, of equal dates the one created last; a league of an earlier season is
  matched by name), host and guest from the active teams registered in the league, game system and
  players per team changeable with *Set differently*; *Create* stores the report with the venue data
  and replaces the page by the report page (`NavigationService.ReplaceAsync`), which at first showed the
  game data read-only (editable since the header data step)
- ☑ Default match type of the league (`League.MatchType`, migration `AddLeagueMatchType`: stored leagues
  become league matches, "Freundschaftsspiel" a club match; first-time setup: club match for
  "Freundschaftsspiel"), field in the league form, copied into a new report and preselected on the page
  *New match report* when the league is chosen (Q86)
- ☑ Line-up per team incl. substitutes: the report page gets the numbered areas as tabs (so far
  *1 Game* read-only and *2 Line-up* with the badge "filled/total" and a check mark when complete; a
  new report opens in the line-up), one card per position, every change stored at once in a session
  of its own (ADR-0020); player selection as the first `DialogViewModel<TResult>` (below): players with
  a playing right in the league (or of the club), stand-ins of the club as `[E]`/`[OE]`, players of
  other clubs after a search of two letters (warning "no playing right"), players already lined up
  shown but not selectable, archived players not offered; the age groups of the season are loaded for
  `SetPlayer`/`SetSubstitute`; substitute with optional *from throw* and the remark "B für A ab Wurf
  N." (`SubstitutionRemark`, Q88), removing it reminds of the remarks; warnings at the position (no
  playing right) and the team (too many substitutions); errors of the domain (e.g. results entered)
  in a message box
- ☑ Fast manual result entry (keyboard-friendly, live totals, error highlighting); a quick input
  "did not play" (0 / 0 / 0 on every lane) for a named player of a team playing short (Q57): area
  *3 Results* with one card per duel/pairing, host left, guest right, the lanes as rows on the same
  height (one grid per card, player and substitute in one line "A / B"); full pins, total pins and
  misses entered, clearing pins and set points calculated, sums, placement and duel MP; a value is
  taken when its field is left, a lane stored when complete and valid, removed when all three values
  are cleared; Enter and Tab go through all result fields in the order of the view (host lanes, guest
  lanes, next duel) and from the last field back to the first one, ↑/↓ change the lane; errors red at the field (domain
  rules of `LaneResult` and `GameSystemRules.CheckLaneResult`), unusual values yellow (Q65),
  incomplete lanes noted; leaving the report with such input asks *Correct* / *Discard*; tab badge
  "entered/total", errors and warnings; score bar above the tabs (MP large, 100/200 throws the pins;
  pins and SP per team, MP for the pins, intermediate or final score with TP) and the pin difference
  of the lanes entered on both sides (`PinDifference`) also per duel; a report in progress with a
  complete line-up opens in the results; the lane label (*1. Satz* / *Bahn 1*, Q93) comes from the
  texts per game system
- ☑ Start screen with recent / unfinished reports and continue reports (Q91), done before the result
  entry, so created reports can be opened again: tile *Continue match report* ("n reports in
  progress · search finished reports") always opens the page *Match reports*; below the tiles the last
  five reports, the ones in progress first; page *Match reports*: the reports in progress (progress of
  line-up or results) with *Delete* after a confirmation that it cannot be undone
  (`MatchReport.IsDeletable`, Q69), below them the finished reports (and the aborted ones, marked
  *aborted*, since aborting a match), newest first, with the result and *corrected* for a reopened one, a search (teams, league, date, match number) and a season filter
  (default: the current season, *All seasons*); a report opens in the line-up while it is incomplete,
  then in the results (since the result entry; also with a position left empty once a result is
  entered, Q57); a finished or aborted report in the area
  *Finish* (since finishing a report)
- ☑ The first dialog that is no message box (choosing a player): the overlay of `DialogService`
  shows dialog view models with a result (`DialogViewModel<TResult>`, shown by the `ViewLocator`,
  `MessageBoxViewModel` is one of them, `IDialogService.ShowAsync<TResult>`) instead of a dialog per
  view type; moved from M4, where *Take over* needed no dialog (ADR-0020)
- ☑ Header data, checklist, remarks, names; action to refresh the copied master data
  (`RefreshMasterData`), suggested after changing the date or league (banner in the mockup; moved
  from the line-up, as its trigger is the change of date or league): area *1 Game* editable
  (`GameDataViewModel`): league (leagues of the season of the report's league), host and guest (active
  teams registered in the league; fixed while a player of the team is lined up, Q92), date, match number,
  match day, start and end time typed ("1305", "13.05", "13:05") or *Now* (Q87) with the duration and the
  estimated playing time, match type, referee, game system and association read-only, the venue data in
  an expander (changed for this report only, Q34), the warnings of the header data (Q65); tab with a check
  mark when start and end time are entered, otherwise "n open"; *Copy master data again* always in the
  area, after a change of date or league suggested by a banner above the areas (*Copy again* / *Not
  now*). Area *4 Finish* so far without the check (`FinishViewModel`): checklist of the association and
  *referee OK* per team as yes/no (a second click removes the answer), team captains as free text with
  suggestions from the line-up and the registration (Q89; shown when the box gets the focus, stored when
  the focus leaves the box or a suggestion is chosen), remarks; the check follows in the next item. Every value stored at once when it is
  chosen or its field is left; rejected input stays at the field and leaving the report asks *Correct* /
  *Discard* for all areas
- ☑ Finish a report (area *4 Finish*: missing data and warnings, Q61, Q90), read-only afterwards with
  *Reopen*; delete a report in progress (Q69) in the report, after a confirmation that it
  cannot be undone (in the list: done, above): the area *Finish* shows on the right the check, *Still missing*
  (`GetFinishErrors`) and *Hints* (`MatchReportWarnings`, with position and lane), a click shows the area;
  tab badge "n open" or "ready", a check mark when finished. *Finish match report*: input of any area that
  is not stored and missing data are listed with *Go to the first one*; if only the end time is missing,
  the current time is offered (Q87); warnings are confirmed with *Check again* / *Finish anyway*, otherwise
  a confirmation. A finished report is read-only in every area, a banner above the areas offers *Reopen*,
  the area shows final score, set points, pins, table points and how often it was reopened; it opens in this
  area. *Reopen* and *Delete match report* (only in progress, the question of the list, then back to the
  previous page) after a confirmation
- ☑ Abort a match (Q94): state `Aborted` in `MatchReportState` (no migration needed: the state is stored as a number without a constraint), `MatchReport.Abort()`, read-only like a finished report (`ValidationError.MatchReportAborted`), reopen without counting a correction, not deletable; shown in the list with the finished reports, marked *aborted*: *Abort match* in the area *Finish* after a confirmation (*Continue playing* / *Abort match*; with empty remarks also *Enter reason*, which puts the cursor into the remarks); input that is not stored prevents it; the area shows the score at the abort, set points, pins and the lanes entered, the score bar "Score at the abort", a banner above the areas *Reopen*; the tab and the list show *aborted*, the report opens in the area *Finish*

## M5b – Live score window ☑ (completed 2026-11-20)
Design: ADR-0022, mockup `docs/design/m5b-mockup.html` (invented data); questions Q95–Q105.
- ☑ Second window for a projector / second large monitor showing the live score of a match report,
  updated on every input; read-only
- ☑ Button *Live score* on the report page opens the window for this report; if it is already open
  for this report, it is brought to the front (Q102)
- ☑ One window per report, title bar names the match; deleting a report closes its window, finishing
  or aborting keeps it open with the final score / score at the abort (Q104)
- ☑ 120 throws: host and guest mirrored (name · throws · misses · set 1–4 · SP · MP · pins), sets
  and duel MP colored won/draw/lost in color-blind safe colors (blue/grey/orange, Q96)
- ☑ 100/200 throws: name · throws · full · clearing · misses · total, mirrored, dots for the lanes
  played (Q98)
- ☑ Team band (MP or total pins), info line, team totals, pin difference, additional MP, lanes played
  (Q95); only as many rows as players per team, substitutes as "Name 1 / Name 2", empty positions
  *not filled* (Q99)
- ☑ Club logos at the outer edges of the team band on a light plate (Q107)
- ☑ Column *throws* always shown, from the entered lanes until the lane system is connected (Q97)
- ☑ Light look by default, dark look designed along and selectable in the context menu of the window
  (Q100, Q105)
- ☑ The view fills the window and scales with its size, no letterboxing (Q101)
- ☑ The window opens on the screen of the main window; the user moves it to the projector and
  maximizes it – a normal window, no separate full-screen mode (Q103)
- ☑ Opens where it was closed last, with the look chosen last (application settings file, ADR-0024, Q103)

## Rule adjustments (review of DKBC SpO 07/2026 and TKV Dfbst. 2026/27) ☑ (completed 2026-12-04)
- ☑ Show the pass number as *Spieler-ID* / *player ID* in UI and report texts (`Texts.resx`,
  `Texts.de.resx`, glossary); `Player.PassNumber` stays (Q51)
- ☑ Allowed substitutions per team as a league setting, defaulted from the players per team
  (6 → 2, 4 → 1), used by the warning `TooManySubstitutions` instead of
  `WarningLimits.DefaultMaxSubstitutionsPerTeam` (Q108); needs a migration
- ☑ Record a warm-up substitution as a substitution; the remark suggestion offers
  "B für A in der Einspielzeit" besides "B für A ab Wurf N" (Q109)
- ☑ Stand-in marker `[E]`/`[OE]` optional: association setting, default off (Q112)

## M5d – Sudden Victory (cup matches, 120 throws) ☑ (completed 2026-12-07)
Rules: DKBC SpO C 3.5 (game-systems.md "Sudden Victory"); decisions Q114–Q119.
The Sudden Victory block of the TKV report is part of M7. Version 0.5.3 (Q79).
- ☑ League setting *Sudden Victory on a draw* (`League.SuddenVictory`, only 120 throws, default
  off), field in the league form; copied into a new report (`MatchReport.SuddenVictory`) and
  changeable in the area *1 Game* while the report is in progress (Q115)
- ☑ Domain: entity `SuddenVictoryRound` (number, host pins, guest pins) as a child of the report, one
  per played round of the one Sudden Victory, the pins added up (`SuddenVictoryPins`);
  `AddSuddenVictoryRound` / `ChangeSuddenVictoryRound` / `RemoveLastSuddenVictoryRound` (and
  `RemoveSuddenVictoryRounds` for leftovers). Allowed only if the report has Sudden Victory, all
  results are entered, MP and SP are equal and every earlier round was equal; pins per round 0 to
  27 × players of the last round (rounds of at most half the lanes of the venue, filled evenly), all
  players if unknown (Q116)
- ☑ Scoring: `MatchScore` gets the Sudden Victory winner; the final score stays (e.g. 4 : 4,
  12 : 12 SP), table points are empty for a match decided by Sudden Victory and while it is still
  undecided (Q117); a report with Sudden Victory and a draw counts as complete only with a winner
- ☑ Finishing: a missing or undecided Sudden Victory is listed under *Still missing*; the winner is
  stored with the result (`SuddenVictoryWinner`, cleared when reopened, Q52); a Sudden Victory
  left from a draw that no longer exists (results corrected) is a warning and offered for removal
- ☑ Persistence: migration (columns at `League` and `MatchReport`, table `SuddenVictoryRound`),
  round-trip tests
- ☑ UI area *3 Results*: card *Sudden Victory* below the duels, shown when the report has Sudden
  Victory, all results are entered and it is a draw; one row per round ("1. Durchgang": host
  pins, guest pins), the next row appears while it is still equal, the sum from the second round; Enter/Tab run
  on from the last result field into the card; the tab badge counts it as open until decided (Q118)
- ☑ Show it in the score bar and in the result of the area *4 Finish* ("4 : 4 · Sudden Victory
  45 : 42" with the pins of all rounds, winner), and in the live score window (Q118)
- ☑ Texts German/English, unit tests of domain, scoring and view models
- ☑ Winner and what decided it (MP, SP or Sudden Victory) instead of table points in the score bar and the
  area *4 Finish* for every match with Sudden Victory (Q129)

## M6 – Documents: NinePins report and printouts ☑ (completed 2026-12-29)
Decided: Q113, ADR-0023 (xlsx templates filled with OfficeIMO, PDF rendered from the same workbook;
spike on branch `spike/officeimo`). Every match has a **NinePins match report** (PDF only, Q126);
association templates such as the TKV report come in addition with M7. DKBC/Sportwinner left out for now.
Version 0.6.0 (Q79).

Basics:
- ☑ Add OfficeIMO (`OfficeIMO.Excel`, `OfficeIMO.Excel.Pdf`, 4.1.0, version pinned) and the
  third-party list entry (OfficeIMO; ADR-0018)
- ☑ PDFs are written to `documents` in the data folder and opened in the PDF program of the PC, which
  prints and saves them (no preview in NinePins)
- ☑ Print directly from NinePins with `OfficeIMO.Printing`: dialog with the printer and, for the match report, the number
  of copies; *Open as PDF* stays available (Q135, ADR-0023)

NinePins match report (Q126):
- ☑ First complete report: 120 throws, 6 players (`NinePinsReportDocument`), opened with *Open as PDF* from
  the finished report; with substitutes, checklist, remarks, signatures and Sudden Victory
- ☑ Layout checked and adjusted by the product owner, before it is used for the other templates
- ☑ 120 throws, 4 players: the same template with the blocks 5 and 6 hidden, as in the report of the TKV
- ☑ Matches with Sudden Victory: the winner and what decided it instead of the table points (Q129)
- ☑ NinePins version at the bottom of the page and in the document properties of the PDF
- ☑ Saved as PDF/A-2u for archiving, as plain PDF if that is not possible (ADR-0023)
- ☑ Fonts of its own for the PDF (Liberation Sans and Serif), so it looks the same on every PC (ADR-0023)
- ☑ 100/200 throws (4 or 6 players, 200 throws only 6): one shared template, the 120-throw layout without SP, MP
  and team total points (Q130)
- ☑ Cell mapping with tests for every supported combination of game system and players per team;
  includes substitutes, checklist, remarks, signatures and the Sudden Victory block (Q118)
- ☑ Save/print as PDF from every finished report, whatever the association; no xlsx export
- ☑ Finishing a report shows the print dialog of the NinePins report (Q90)
- ☑ First PDF faster on slow PCs (ReadyToRun, prepared in the background) and progress in the button (ADR-0023)
- ☑ PDF of an aborted match, marked *abgebrochen*, with the score at the abort (Q133)

Other printouts:
- ☑ Tally sheet (*Abrechnungsblatt*) as PDF (`TallySheetDocument`), opened from the area *Results* at any time; positions
  without a player are printed without a name (Q85, Q131)
- ☑ Line-up sheet (*Mannschaftsaufstellung*) as PDF (`LineUpSheetDocument`), opened from the area *Line-up* at any time, signed on paper before the match, so
  disputes or replays can rely on it: one layout for all associations (based on the TKV and DKBC
  forms, no logo): league, host, guest, start, date; per team one row per position (players per team)
  with the players entered so far, always four empty rows for the reserves *E*, coach/attendant with *ADV-Nr.*;
  time and signature of both teams and of the referee with *ADV-Nr.*; everything not in NinePins is
  filled in by hand; available in every game system (Q120–Q124, Q132)

## M6b – First public beta ☑ (completed 2027-01-01)
Decided: Q136, ADR-0025. Portable packages for Windows and Linux, versions `0.6.x-beta.N` (Q79).

Portable packages, built locally:
- ☑ `AppPaths`: search `portable.txt` also in the parent folder of the program folder, `NinePinsData` next to
  the file found; update ADR-0019
- ☑ Start program `NinePins` next to `app/` (`CreateAppHost`)
- ☑ Ship a `THIRD-PARTY-NOTICES.txt` with the license texts of all bundled packages (LGPL-2.1
  for NHibernate, Apache-2.0 notices, SIL OFL for the embedded fonts; ADR-0010); keep NHibernate a separate, replaceable DLL;
  generated when packing from `ThirdPartyComponents.json`, the license texts and the notices of the shipped .NET
  runtime; a missing source stops the packing (ADR-0025)
- ☑ Show the .NET runtime in the third-party list of the about page (ADR-0018, ADR-0025)
- ☑ `eng/Release.cs`: test, publish without debug symbols, pack zip / tar.gz, checksums
- ☑ `portable.txt` with a short manual (start, data folder, update), German/English
- ☑ Test on a real Linux desktop, with Wayland (Pop!_OS 26.04) and X11 (Ubuntu 26.04 with Xfce)

GitHub Actions, step by step:
- ☑ Build and tests on Windows and Linux for every pull request and every push to `main` (`ci.yml`)
- ☑ Build the packages by hand (`release.yml`, started manually); the packages built on GitHub start on Windows and Linux
- ☑ Draft release (pre-release) for a tag `v<version>`; fails without an entry in both changelogs, release
  text taken from them; no second draft for the same tag (ADR-0025)
- ☑ Try the release with the tag of the first beta: a re-run of the job *Create draft release* fails because the
  release exists (tried after publishing, not with a draft)

Publish:
- ☑ README: download, start (SmartScreen, Linux libraries), backup of the data, update, feedback, known
  limits (no TKV upload, Q70)
- ☑ Issue form on GitHub with the request not to publish personal data of players
- ☑ `CHANGELOG.md` and `CHANGELOG.de.md` with the first entry (ADR-0025)
- ☑ Tag of the first beta, release published (0.6.6-beta.1, 2027-01-01)

## M7 – Association template: TKV match report (120 throws)
Decided: Q113, ADR-0023. The TKV report comes in addition to the NinePins report of M6 (Q126): an upload file (xlsx)
for the TKV results service and its PDF as the print copy. Questions to the TKV support pending (Q125, not blocking).
Version 0.7.0 (Q79).

- ☐ Clarify how NinePins recognizes that a TKV template applies (Q128)
- ☐ TKV report templates for 4 and 6 players (120 throws), made from report files uploaded to the
  TKV results service and emptied (no personal data; the document properties name the creator and
  last editor); keep the hidden template marker in `A2` (white text, e.g. `ManuSP-08.03-2026`), the
  hidden rows of positions 5–6 in the 4-player report and the placement helper columns `AG`/`AH`;
  embedded resources
- ☐ Cell mapping of the TKV report: header, line-up with player ID and birth month/year, lanes, sums,
  SP, MP, placement, table points, checklist, referee OK, remarks, names; value encodings as in the
  uploaded files (dates as Excel dates, player ID as a number; a lost duel MP `0`, not `0.001`, ADR-0023); tests against the uploaded
  files; Sudden Victory block of cup matches (M5d, Q118) – where the template has no rows for it yet,
  to be clarified
- ☐ Save the upload file (xlsx) when finishing or from the finished report, and open the upload page
  of the TKV results service (manual upload; accepted risk: verified by a real upload)
- ☐ PDF of the TKV report for printing and signing
- ☐ Finishing a report offers to print the association's report if there is a template for the association and game
  system, otherwise the NinePins report; the other one stays available from the finished report (Q127)

## Cross-cutting
- ☑ Try printing several copies on paper and printing on Linux (CUPS) (ADR-0023)
- ☑ Localization infrastructure German/English (`Resx` markup extension, ADR-0009)
- ☑ Register the localizer in the DI container as `ILocalizer` (replaces the ToDos in
  `Program` / `MainViewModel`)
- ☐ Warning limits of the results (Q65) in the settings file or editable in the UI (Q78; not part of
  the first settings file, ADR-0024)
- ☐ Make log levels and log file limits configurable (ADR-0005; currently constants in
  `SerilogSetup`; not part of the first settings file, ADR-0024)
- ☑ Show unexpected UI exceptions to the user as a localized message: done for database errors on
  startup (`StartupErrorWindow`); the global handler (`UnexpectedErrorHandler`) for later exceptions (Q75)
- ☑ Portable mode (ADR-0019, requested on the side, Q83): data folder next to the executable if a
  `portable.txt` is there, or the folder of the environment variable `NINEPINS_DATA_DIR`; reason
  logged at start and shown on the about page; no start if the data folder cannot be created;
  development uses `build/data/` via `launchSettings.json`
- ☑ Application settings file (user preferences, not domain data) in the data folder
  (`<LocalApplicationData>/NinePins/` or the portable folder, ADR-0019), readable before the database is opened; missing or invalid
  file → defaults; saved when the app is closed regularly, also the placement of the main window
  (ADR-0024)
- ☑ Persist the selected UI language in the settings file and restore it on start (fallback:
  system language mapped to a supported culture)

## Later / to be decided (Q22)
- Take over the data of an earlier version in the first-time setup: choose the old folder, NinePins copies
  the data (ADR-0025)
- Windows setup (Inno Setup) and Linux package (`.deb`); version numbers, folders and tests see ADR-0025
- Look for a newer version and update from the app (Q137, ADR-0025); needs the Windows setup
- Match schedule
- Upload to the results service (e.g. TKV) – after stage 1 has proven itself
- Result texts ("Heimsieg / Auswärtssieg …")
- Not planned: playing-rights CSV import, player list export
- Individual competitions, tournaments, additional game systems (e.g. 24-hour bowling: x players
  per team rotate on the lanes until the time is up; report format unknown, Q67)
- Lane control: configure and start competitions, take over results automatically
- Online results service with season tables
