# Open Questions

Questions that must be answered before the related work starts. When answered, the answer is moved
into the relevant requirements document or ADR and the question is listed under "Resolved".

## Open

### Domain rules / usage environment

| # | Question | Status |
|---|---|---|
| Q51 | Do pass numbers outside Germany contain letters? If so, should uniqueness ignore upper/lower case (`ab-123` = `AB-123`)? | In Germany only digits are used (2026-11-03); other countries unknown. The unique index `UX_Player_PassNumber` compares case-sensitively. If needed, a later migration recreates it with `COLLATE NOCASE` (or the entity normalizes the value); this only fails if numbers differing in case already exist. |
| Q64 | How are a match not played by a whole team (no-show) and an abandoned match recorded and scored? | Open – not needed for the M3 model of a played match (a team playing short is covered by Q57). |
| Q70 | A player asks to be deleted (GDPR): may the personal data be anonymized in the player and in the copies of finished match reports ("player deleted"), keeping the results? Does the association have retention rules for match reports? | Open – not needed before the master data UI; referenced players are archived (ADR-0015). |
| Q71 | How is a league table ordered on equal table points (120 throws: MP difference, SP difference, total pins, direct comparison …; 100/200 throws: total pins)? | Open – needed for season tables (later). Finished reports already store total pins, SP, MP and TP per team, so the order can be decided later. |

### Build and release

| # | Question | Status |
|---|---|---|
| Q80 | Can the third-party list (`ThirdPartyComponents.json`, ADR-0018) be generated automatically? | Open – for later. Possible: a dotnet tool such as *nuget-license* reads all (transitive) packages with license and project URL and writes JSON, run manually or in CI; fonts would stay a hand-written addition. Until then the list is maintained by hand and checked by a test. |

### Localization
_No open questions at the moment._

## Resolved

| # | Question | Answer (2026-10-09) |
|---|---|---|
| Q1 | Team and/or individual competitions in stage 1? | Team competitions only. |
| Q2 | Single PC or shared data? | Single PC. Much later possibly an online results service with season tables. |
| Q2b | Keep PostgreSQL support? | No, remove it. SQLite only. |
| Q3 | Sample report? | `docs/resources/` (Excel tool + 2 PDFs); analysed in `excel-tool-analysis.md`. Substitutes exist. |
| Q5 | 120 throws tie rules | Lane tie 0.5 SP each; 2:2 SP → more total pins wins the MP; equal → 0.5 MP each. |
| Q6 | 120 throws team scoring | Team with more total pins gets 2 additional MP; 4 or 6 players depending on league class (higher classes: 6). |
| Q7 | Granularity of result entry | Per lane: full pins, total, misses. Clearing pins are calculated. |
| Q8 | Substitutions | Substitute + throw number; lane results stay on the position. `[E]`/`[OE]` mark substitutes from other teams of the same club. |
| Q9 | Roster per season? | Teams are registered per season, players have their playing right there. Exception: guest playing permit (player of club A in a higher-class team of club B). Revised by Q82: registered per league. |
| Q10 | Clubs as entity? | Not in stage 1. Revised by Q43: yes. |
| Q11 | Age groups calculated? | Yes – the age group reached within the season; a season usually starts on 1 August. Reference date: Q29. |
| Q12 | Gender values | Female / male. |
| Q13 | Venue and referee | Venue: once per installation (central PC of one bowling alley). Referee: free text. |
| Q14 | Reopen finished reports? | Yes (typo correction, print again). |
| Q15 | Individual competition modes | Deferred (not in stage 1). |
| Q16 | Auto mapping or class maps? | Auto mapping with conventions and overrides, as in the draft. |
| Q17 | Migration tool | FluentMigrator (ADR-0006). |
| Q18 | Logging | Serilog (ADR-0005). |
| Q19 | DI container | Microsoft.Extensions.DependencyInjection (ADR-0008). |
| Q20 | PDF / templates | Exchangeable layouts, HTML not required → QuestPDF (ADR-0007). |
| Q21 | Database location | LocalApplicationData; log files there too, rolling by file size. |
| Q23 | Personal data in samples | `docs/resources/` is git-ignored. |
| Q24 | 120 throws: team tie, table points | Equal team pins → additional MP 1 : 1. Win 2 : 0 TP, draw (equal MP) 1 : 1 TP. |
| Q25 | Placement tie-break | Total pins → clearing pins → fewer misses → same rank. No effect on the result. |
| Q26 | 100 / 200 throws | 100: usually 4 players (also 6); 200: always 6. No SP/MP, only total pins; TP 2 : 0, tie 1 : 1. |
| Q27 | Birth month/year on report | Yes, always printed. |
| Q28 | Checklist | Depends on association and layout; the Excel list is the default. |
| Q4 | UI language | Multilingual: German and English initially; infrastructure provided by the product owner (done: ADR-0009). |
| Q22 | Excel features in stage 1 | Second window for projector/monitor: yes. Match schedule: later. Rest: Q22b. |
| Q31 | `[E]` vs. `[OE]` | Stand-in players from other teams of the club: `[OE]` from a higher team, `[E]` from a lower/other team. The user selects; players from other teams must be selectable. Stand-ins ≠ substitutes. |
| Q32 | Placement ties | Standard competition ranking, e.g. 1, 2, 2, 4. |
| Q33 | Result text | Not needed for now; TP are sufficient. |
| Q34 | Venue per report | Installation defaults, overridable per report. Venue includes lane certification expiry date. |
| Q35 | Track changes after finishing | No, not for now. |
| Q22b | Remaining Excel features | Tally sheet: stage 1 (printable after line-up). Upload to results service: later. CSV import, player list export: not planned. |
| Q29 | Age group reference date | Age reached within the season (1 July – 30 June), i.e. age on 30 June. Born 15 Mar 2008 → 2026/27: age 19 → U19. |
| Q37 | Sports year vs. season | Treated as the same: 1 July – 30 June. |
| Q38 | Exact age limits | From the TKV table for 2026/27: U10 ≤ 9, U14 10–14, U19 15–19, U23 20–23, general 24–49, Seniors A/B/C 50–59 / 60–69 / ≥ 70 (age on 30 June). |
| Q30 | Gender in age groups | Age groups are gender-specific with own names (e.g. Senioren A / Seniorinnen A); player has a gender. |
| Q36 | Live score window milestone | After the match report workflow (M5b) or a later version. |
| Q39 | Resource key naming convention | Per view (`SettingsView.ClubName`), plus `Common.*`, `Term.*` (glossary terms) and `EnumName.Value`; English PascalCase. Answered 2026-10-10, documented in `src/NinePins.Desktop/I18n/Resx.Readme.md`. |
| Q40 | Formatting culture | UI language and formats are separate (as in Windows/Office): the app sets only `CurrentUICulture`; dates and numbers follow the user's regional settings (`CurrentCulture`). The match report gets its own culture (Q41). Answered 2026-10-10. |
| Q42 | Venue storage | In the database (domain data, defaults for match reports, backed up with the reports). The application settings file only holds preferences (UI language, window placement, …). Answered 2026-10-10. |
| Q43 | Clubs on a shared PC | The central PC is used by teams of different clubs → clubs become master data in stage 1 (revises Q10). Teams and players belong to a club; stand-ins are offered from other teams of the same club. Answered 2026-10-12. |
| Q44 | Separation between users | Not needed in the app: whoever has access to the PC / OS user account may work with the program and see and edit all data. Access control is done by the operating system account. Answered 2026-10-12. |
| Q45 | Club attributes | Name, association (e.g. TKV), optional logo. Club number omitted for now (not on the report, unclear whether uniform across associations). Players have a home club and an optional photo (no paper passes any more; some lane systems show player photos). Answered 2026-10-12. Revised by Q82: the association belongs to the league, not to the club. |
| Q46 | Image storage | Club logos and player photos are stored in the database. Large images are downscaled on import to a reasonable size, but only moderately so they do not pixelate on large displays (e.g. lane result display). Answered 2026-10-12. |
| Q41 | Match report language | A culture can be passed in when the report is created; default `de-DE`. Independent of UI language and regional settings. Answered 2026-10-12. |
| Q47 | League category / team type | Enum `LeagueCategory` as in the Excel tool (senior women, senior men, women, men, youth female, youth male, mixed) on the league; no team type on the team. Answered 2026-10-12. |
| Q48 | History of age groups | Optional validity period (valid from / valid until) per age group; changed rules become new age groups, the calculation uses the age groups valid in the season. Answered 2026-10-12. |
| Q49 | Validation of domain rules | Always-valid entities throwing `DomainValidationException` with a `ValidationError` code, localized by the UI; form validation in view models (ADR-0011). Answered 2026-10-12. |
| Q50 | Pass number required / unique? | Optional, but unique if given. Answered 2026-10-12. |
| Q52 | Derived values of a match report stored or calculated? | Calculated live from the lane results while the report is in progress. When the report is finished, the result (MP and TP per team, final score) is stored in addition, so finished reports stay unchanged and can be queried; reopening recalculates. Answered 2026-11-03. |
| Q53 | Master data in the report: reference or copy? | The report references player, team and league and additionally stores a copy of the printed values (name, pass number, birth month/year, age group, team name), so later master data changes do not alter old reports. Answered 2026-11-03. |
| Q54 | Is a league required? | No: cup, club or international matches may have no league. Game system and players per team are stored on the report and defaulted from the league. Answered 2026-11-03. Revised by Q82: every report has a league, cups and friendly matches are leagues; the report's game system may differ from the league's. |
| Q55 | Incomplete result entry | A lane result may be missing while the report is in progress; once entered, full pins, total pins and misses are all required. Completeness is only required when finishing. Answered 2026-11-03. |
| Q56 | Plausibility of results | Impossible values (negative, total < full, above the maximum of the game system, e.g. 120 throws per lane: full ≤ 135, clearing ≤ 135, misses ≤ 30) are hard errors; unusual values are warnings only. Answered 2026-11-03. |
| Q57 | Team playing short | Must be possible: e.g. a team of 4 plays with 3 in the 120 system and can still draw. The missing player's results count as 0. Usually a player is still named (on a replay the 4th player could play); a position may also stay empty, as in Excel. Answered 2026-11-03. |
| Q58 | Substitutions | At most one substitution per position. Per team: 4 players → 1 substitution, 6 players → 2 (all game systems); not enforced by the model, the UI shows a hint. A substitution during the warm-up (5 min) is entered as free text in the remarks and is not shown at the position. The throw number is not stored: a substitution is possible at any time and the "B for A from throw N" info is free text in the remarks (the UI may suggest the text); the substitute is selected per position (printed below the replaced player, checked for duplicates). Answered 2026-11-03, throw number 2026-11-04. |
| Q59 | Line-up checks | A player may appear only once per match (line-up and substitutes) – hard error. A playing right is not required (may be submitted later, or the league manager decides) – warning only. Answered 2026-11-03. |
| Q60 | Configurable checklist | Checklist template per association, defaulted with the Excel items; the report copies the item texts with their yes/no values. Attachments (*Anlagen*, yes/no in Excel) are left out for now. Answered 2026-11-03. |
| Q61 | Conditions for finishing a report | All results complete, start and end time, names of both team captains. Answered 2026-11-03. |
| Q62 | 100/200 throws in M3? | Yes, the scoring of all three game systems is implemented in M3. Answered 2026-11-03. |
| Q63 | Sample reports as test cases | The numbers of the sample reports may be used in tests, with invented names. Answered 2026-11-03. |
| Q65 | Warnings for unusual values | Limits in code, configurable per game system (`WarningLimits`; settings file or UI later, variant A). Per lane – 120 throws: total < 70 or > 180, full > 120, clearing > 75, misses > 10; 100/200 throws: total < 120 or > 280, full > 190, clearing > 110, misses > 15. Further warnings: match date in the future, match date outside the season of the league, lane certification expired on the match date, more substitutions than allowed, missing playing right. Match duration: estimated from the fixed playing time per lane (120 throws: 12 min, 100/200 throws: 20 min) and the number of lanes of the venue (Q66). Not checked: age/gender vs. league category (mixed leagues exist). Answered 2026-11-04. |
| Q66 | Match duration warning | The venue gets the number of lanes (`Venue.LaneCount`, optional), copied into the report and overridable like the other venue data. Warning if the match took less than the estimated pure playing time or more than twice of it (factor configurable in code). Answered 2026-11-04. |
| Q67 | Lane with 0 pins / end before start | A lane with 0 pins (missing player) gives no "too few pins" warning. An end time not after the start time means the match ended on the next day (e.g. 24-hour bowling, a yearly fun event of some clubs) – only a warning (`MatchEndsNextDay`), not an error; the duration is counted over midnight. Answered 2026-11-04. |
| Q68 | State (*Land*) in the report header | Not needed, left out (the 4-player sample shows "Land: Thüringen"). Answered 2026-11-04. |
| Q69 | Can match reports be deleted? | Only while in progress (e.g. created by mistake); a finished report cannot be deleted. Answered 2026-11-04. |
| Q72 | UI concept for the master data UI (M4) | Start page with large tiles for the main functions; navigation inside the main window, dialogs only where needed; master-detail in one view, recognizable as such; automatic save on distinctive navigation; search in the master data; first-time setup; own MVVM message box; view model unit tests only. Details in ADR-0016. Answered 2026-11-04. |
| Q73 | Where are team registrations and playing rights maintained? | In both places: at the team (registrations per season with playing rights, guest players) and at the league (registered teams). Answered 2026-11-04. |
| Q74 | Take over registrations from the previous season? | Yes, already in M4: the action *Take over from previous season* copies the registration and the playing rights of a team into a league of the new season. Answered 2026-11-04. Refined 2026-11-09 (registrations per league, Q82): the action sits at a registration and takes it over into the next season; the target league is chosen inline (the league of the same name is preselected), so no separate dialog is needed. |
| Q75 | Global error handler in M4? | Yes: unexpected exceptions are shown as a localized message box with an expander for the exception details incl. stack trace. Answered 2026-11-04. |
| Q76 | Language of the default checklist items of a new association | Always German for now (Q60). Answered 2026-11-04. |
| Q77 | Image import (size, format, library) | Left to the developer, few dependencies preferred: SkiaSharp (already a dependency of Avalonia), EXIF orientation applied, longer edge ≤ 1024 px, logos PNG, photos JPEG quality 85, no cropping (ADR-0017). Answered 2026-11-04. |
| Q78 | Settings file and warning limits in M4? | No: the settings file comes later; an in-memory `AppSettings` class may exist already. Warning limits stay in code (Q65). Answered 2026-11-04. |
| Q79 | Version scheme: where is the version number maintained and how is it increased? | Semantic Versioning. Maintained in `Directory.Build.props` (`VersionPrefix`, `VersionSuffix`). Before the first release `0.<milestone>.<patch>` (e.g. 0.4.0 for M4). From 1.0: major = the users have to act or cannot simply follow (higher system requirements, data that cannot be upgraded automatically, removed functions); minor = new functions, also with an automatic schema migration (the older version then refuses the database, the backup of the migration allows going back); patch = fixes without schema change. Pre-releases: `-dev` for local builds, `-beta.N` for test versions at the bowling alley. The SDK appends the git commit as build metadata (`+<hash>`), the UI shows the short hash: *NinePins 0.4.0-dev (7f561d0)* (ADR-0018). Answered 2026-11-05. |
| Q81 | Default checklist items of a new association | The six items printed on the Excel report, with the German texts of the Excel tool: *Bahn/Kugelmaterial in Ordnung*, *Pässe in Ordnung*, *Protest*, *Verletzung*, *Verwarnung*, *Sonstiges*. The further items of the basic inputs sheet (*ADV in Ordnung*, *Ausnahmegenehmigung vorhanden*, *Werbung in Ordnung*) are not added; users can add them at the association. Answered 2026-11-08. |
| Q82 | Association at the club or at the league? | At the league: the teams of one club play in leagues of different associations (e.g. 2. Bundesliga – DKBC, Landesklasse – TKV, Kreisliga – district association), and the league's association decides report header and checklist. The club has no association. Cups and friendly matches are leagues as well (e.g. "TKV-Pokal", "DKBC-Pokal", "Freundschaftsspiel"), so every report has a league (revises Q54); the report's game system and players per team are only defaulted from the league (e.g. a friendly with 4 players). A league can make all club players eligible (cups, friendly matches): the players of the team's club need no playing right; players of other clubs still do (clarified 2026-11-11). A team is registered per league, not per season, so a cup team can play in two cups of a season with its own playing rights each (revises Q9). Associations form a hierarchy (district → state → DKBC) but are independent in the app for now. The first-time setup creates the current season and the league "Freundschaftsspiel" (mixed, 120 throws, 6 players, all club players eligible) of the first association. Age groups stay the same for all associations; the report layout follows game system and players per team of the league. Answered 2026-11-08. |
| Q83 | Portable mode (requested on the side, not part of a milestone) | On if a `portable.txt` is next to the executable (data in `NinePinsData` next to it) or if the environment variable `NINEPINS_DATA_DIR` names the data folder (wins over the file; relative paths are relative to the program folder). The reason is logged at start and shown on the about page. If the data folder cannot be created, the app shows a message and does not start – no fallback to the per-user folder. Development uses the variable via a checked-in `launchSettings.json` (`build/data/`), so the real database is not touched. ADR-0019. Answered 2026-11-15. |
