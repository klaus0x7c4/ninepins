# Open Questions

Questions that must be answered before the related work starts. When answered, the answer is moved
into the relevant requirements document or ADR and the question is listed under "Resolved".

## Open

### Domain rules / usage environment

| # | Question | Status |
|---|---|---|
| Q51 | Do pass numbers outside Germany contain letters? If so, should uniqueness ignore upper/lower case (`ab-123` = `AB-123`)? | In Germany only digits are used (2026-11-03); other countries unknown. The unique index `UX_Player_PassNumber` compares case-sensitively. If needed, a later migration recreates it with `COLLATE NOCASE` (or the entity normalizes the value); this only fails if numbers differing in case already exist. |
| Q52 | Are the derived values of a match report (SP, MP, team totals, final score, table points, placements) stored or always calculated from the lane results? Storing allows queries (e.g. season tables) and keeps finished reports unchanged if a scoring rule changes later; calculating avoids inconsistent data. | Open – needed for M3 (match report persistence). |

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
| Q9 | Roster per season? | Teams are registered per season, players have their playing right there. Exception: guest playing permit (player of club A in a higher-class team of club B). |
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
| Q45 | Club attributes | Name, association (e.g. TKV), optional logo. Club number omitted for now (not on the report, unclear whether uniform across associations). Players have a home club and an optional photo (no paper passes any more; some lane systems show player photos). Answered 2026-10-12. |
| Q46 | Image storage | Club logos and player photos are stored in the database. Large images are downscaled on import to a reasonable size, but only moderately so they do not pixelate on large displays (e.g. lane result display). Answered 2026-10-12. |
| Q41 | Match report language | A culture can be passed in when the report is created; default `de-DE`. Independent of UI language and regional settings. Answered 2026-10-12. |
| Q47 | League category / team type | Enum `LeagueCategory` as in the Excel tool (senior women, senior men, women, men, youth female, youth male, mixed) on the league; no team type on the team. Answered 2026-10-12. |
| Q48 | History of age groups | Optional validity period (valid from / valid until) per age group; changed rules become new age groups, the calculation uses the age groups valid in the season. Answered 2026-10-12. |
| Q49 | Validation of domain rules | Always-valid entities throwing `DomainValidationException` with a `ValidationError` code, localized by the UI; form validation in view models (ADR-0011). Answered 2026-10-12. |
| Q50 | Pass number required / unique? | Optional, but unique if given. Answered 2026-10-12. |
