# Domain Model

Entities that must be managed to create match reports. The model lives in `NinePins.Contracts`.
This document describes the requirements; what is still unclear is listed in
[../planning/open-questions.md](../planning/open-questions.md). The report content observed
in the Excel tool is listed in [excel-tool-analysis.md](excel-tool-analysis.md).

## Master data

### Player
- Last name, first name, date of birth, pass number / player ID, gender
- Pass number: **optional, but unique** if given (Q50); uniqueness is checked when saving (M2).
- Gender: **female / male** only.
- The report always prints the birth month/year (`MM.YY`) next to the ID.
- Belongs to a **club** (home club).
- Optional **photo** (passport-style). There are no paper player passes any more; checks are done
  online, and some lane systems show player photos on the lane result display. The photo is not
  required for the match report but should be stored with the player (Q45). Storage: see
  "Images" below.

### Club
- Clubs are master data (Q43): the central PC at the alley is shared by teams of several clubs.
- Name, optional **logo** (Q45). Storage: see "Images" below.
- No association: a club's teams play in leagues of different associations (e.g. first team in the
  2. Bundesliga of the DKBC, second team in a Landesklasse of the TKV, third team in a Kreisliga of a
  district association), so the association belongs to the league (Q82).
- No club number for now: it does not appear on the match report and it is unclear whether it is
  uniform across associations (Q45).
- Used to group/filter teams and players by club and to offer stand-in players from other teams
  of the same club.

### Association
- Association running leagues and cups, e.g. DKBC, TKV (Thüringer Kegelverband) or a district
  association (*Kreisverband*). Associations form a hierarchy in reality (district → state → DKBC); the
  app treats them as independent for now (Q82).
- Name (e.g. "Thüringer Kegelverband") and optional abbreviation for the report header (e.g. "TKV").
- **Checklist template** for the match reports (ordered yes/no items, Q60); a new report copies the
  template of the league's association. The UI fills a new association with the default items
  (M4).
- **Mark stand-ins** `[E]`/`[OE]` (default off, Q112): only then the player selection offers the markers.

### Images (club logo, player photo)
- Stored **in the database** (backed up together with all other data, Q46).
- Large images are **downscaled on import** to a reasonable size – only moderately, so they still
  look sharp on large displays (projector, lane result display). Longer edge at most 1024 px, logos as PNG,
  photos as JPEG (ADR-0017).
- An image is an entity of its own (PNG or JPEG), so lists of clubs/players load without the image
  content; a changed image is replaced by a new one.

### Team
- Name
- Belongs to a **club**.
- **Registration per league:** a team is registered in a league of a season; the registration
  holds the players with their **playing rights** for that league. A team may be registered in
  several leagues of a season, e.g. a cup team in the TKV cup and the DKBC cup (Q82).
- Exception: **guest playing permit** (*Gastspielgenehmigung*) – a player of club A may play in a
  higher-class team of club B (often youth players). Such a player appears in the registration of
  the team in club B, flagged as guest player.
- Stand-in players from other teams of the same club are *not* part of the registration; they are
  selected per match (`[E]`/`[OE]`, see [game-systems.md](game-systems.md#substitutions-and-stand-in-players)).
- A team does not change its club. One registration per team and league (`Team.Register`); a
  player may have playing rights in several teams of a season (e.g. own youth team + guest player).
- The guest flag is determined when the playing right is granted (player's club ≠ team's club) and
  stays unchanged if the player changes clubs later.
- No team type: women/men/mixed results from the category of the league the team is registered in
  (Q47).

### Season
- Name (e.g. `2026/2027`), start date, end date
- Season = sports year: **1 July – 30 June** (defaults for start/end date).

### League
- Name, assigned to a season (e.g. "3. Landesklasse Männer – 120 Wurf, Staffel II")
- **Cups and friendly matches are leagues as well** (e.g. "TKV-Pokal", "DKBC-Pokal",
  "Freundschaftsspiel"), so every match report has a league (Q82).
- **Association** running the league (required, Q82): its name is printed in the report header, its
  checklist template is copied into the report.
- **All club players eligible** (Q82): set for cups and friendly matches, where every player of the
  team's club may play without a playing right; players of other clubs still need one.
- The first-time setup creates the current season and the league "Freundschaftsspiel" (mixed,
  120 throws, 6 players, all club players eligible) of the first association (Q82).
- **Default match type** (league, cup, international or club match), copied into a new report and
  changeable there (Q86), e.g. cup match for "TKV-Pokal", club match for "Freundschaftsspiel"
- Game system and number of players per team (4/6) – both preset per league in the Excel tool; they
  are the defaults of the league's reports, a report may differ (e.g. a friendly with 4 players)
- **Category** as in the Excel tool (Q47): senior women, senior men, women, men, youth female,
  youth male, mixed. Not an age group, because age groups are gender-specific and mixed leagues exist.
- Allowed players per team: 120 throws 4 or 6, 100 throws 4 or 6, 200 throws 6.
- **Allowed substitutions per team** (Q108, `League.MaxSubstitutionsPerTeam`): defaulted from the players per team
  (6 → 2, 4 → 1), changeable for exceptions (youth, *VMM Senioren*: 2 with 4 players); only used
  for the warning `TooManySubstitutions`; copied into a new report (`MatchReport.MaxSubstitutionsPerTeam`).
- **Sudden Victory on a draw** (Q115, `League.SuddenVictory`, 120 throws only, default off): e.g. for
  the DKBC cup; copied into a new report (`MatchReport.SuddenVictory`) and changeable there.
- The participating teams follow from the team registrations. The division (*Staffel*) is part of
  the name (no separate attribute for now).

### Age group
- **Age groups change over time** (e.g. U18 became U19) → must be master data, not an enum, and
  historical matches must keep their original age group.
- The Excel player list uses values like "allgemein", "Sen A", "u23" (optional field).
- **Gender-specific:** each age group exists per gender with its own name; the player has a gender
  and the age group must match age *and* gender (`AgeGroup`).
- Age limits are stored as **ages** (min/max, each optional), not as birth years, so they stay
  valid every year.
- **Validity period** (optional "valid from" / "valid until", Q48): changed rules become new age
  groups; the old ones keep their limits and get a "valid until" date. The calculation only uses
  age groups valid on the season's reference date (its last day). Overlapping age groups (same
  gender, ages and validity) are rejected before saving (`AgeGroup.CheckNoOverlap` with all
  stored age groups, `AgeGroupOverlaps`); the calculation still reports them as
  `AgeGroupAmbiguous`.

#### Calculation rule (DKBC sports regulations)
- Season = **sports year: 1 July – 30 June** of the following year.
- The player's age is the age **reached within the season** in which the championship takes
  place, i.e. the age on the **last day of the season** (30 June).
- Example: born 15 Mar 2008, season 2026/27 → reaches 19 on 15 Mar 2027 → age 19 → U19.

#### Default age groups (seeded by a migration in M2)

Source: TKV, "Altersklassen für die Saison 2026/2027"
(https://www.tkv-kegeln.de/index.php?article_id=68). Ages = age on 30 June at the end of the
season. Note: the "U" names do not strictly mean "under N" (e.g. U19 includes 19-year-olds).

| Male | Female | Born (season 2026/27) | Age |
|---|---|---|---|
| Jugend U10 | Jugend U10 | after 30 Jun 2017 | ≤ 9 |
| Jugend U14 | Jugend U14 | 1 Jul 2012 – 30 Jun 2017 | 10 – 14 |
| Jugend U19 | Jugend U19 | 1 Jul 2007 – 30 Jun 2012 | 15 – 19 |
| U23 (Junioren) | U23 (Juniorinnen) | 1 Jul 2003 – 30 Jun 2007 | 20 – 23 |
| Männer (allgemein) | Frauen (allgemein) | 1 Jul 1977 – 30 Jun 2003 | 24 – 49 |
| Senioren A | Seniorinnen A | 1 Jul 1967 – 30 Jun 1977 | 50 – 59 |
| Senioren B | Seniorinnen B | 1 Jul 1957 – 30 Jun 1967 | 60 – 69 |
| Senioren C | Seniorinnen C | before 1 Jul 1957 | ≥ 70 |

Unit tests for the calculation should use exactly these boundary dates.

The migration `SeedAgeGroups` creates these 16 age groups **without validity period**, so they also
apply to earlier seasons until the users restrict them (e.g. when entering past seasons with the
former U18).

### Venue (bowling alley) – once per installation
- The app runs on the **central PC of a bowling alley** (shared by teams of possibly several
  clubs). The venue is therefore entered
  **once** for this installation and used for all match reports created on this PC.
- Stored in the **database** (domain data, backed up together with the reports), not in the
  application settings file, which only holds preferences such as UI language (Q42).
- Data: name, town (sample reports: "Ort" and "Bahnanlage" are separate fields), **lane
  certification valid until** (*Bahnabnahme*, comparable to a vehicle inspection – warn when
  expired), lane classification (A–D), lane surface, pin material (from the Excel basic inputs).
  **Number of lanes** (used to estimate the match duration, Q66).
  Name and town are required, the other data optional. Exactly one venue per installation is
  ensured when saving (M2/M4).
- The venue data are **copied into each report as defaults and can be overridden per report**
  (e.g. a report entered afterwards for a match played elsewhere).

### Referee
- **Free text** on the match (no master data in stage 1).

### Game system
- See [game-systems.md](game-systems.md).

## Planning data

### Match schedule (fixtures) – not in stage 1
- Per league: match number, match day, date, time, host team, guest team
- Would allow starting a report by just choosing the match number (as in Excel): league, teams,
  match day, match number and the scheduled date and time become the defaults of the new report
  (Q86, Q87).
  Deferred; in stage 1 match number, match day and teams are entered per report.

## Transactional data

### Match (match report)
- League (required; cups and friendly matches are leagues as well, Q82), match number, match
  day, match type (league/cup/international/club match)
- Game system and players per team: stored on the report, defaulted from the league, may differ
  from it (Q54, Q82); fixed
  when the report is created, as line-up and lane results depend on them
- Host team, guest team (tournaments with more teams: later)
- Date, start time, end time, town, venue
- Line-up per team: player per position (registered player or stand-in with `[E]`/`[OE]`),
  optional substitute (no throw number, Q58). A position may stay empty (team
  playing short, Q57). See [game-systems.md](game-systems.md#substitutions-and-stand-in-players)
  for the substitution rules (Q58).
  - Positions can be filled at any time, also during the match; a lane result needs a player on
    its position. The rules of the 120 system require the line-up before the match; the app does
    not enforce this (Q85).
  - A player appears only **once per match** (line-up and substitutes) – hard error (Q59).
  - A **playing right is not required**; a missing one is only a warning (may be submitted later,
    or the league manager decides, Q59). The playing rights of the team's registration in the
    report's league count; if the league makes all club players eligible, only players of other
    clubs than the team's are checked (Q82).
- Master data are referenced; the printed values (name, pass number, birth month/year, age group,
  team name, league name, association) are **copied into the report**, so later master data changes do
  not alter it (Q53). The age group is determined by the app from the age groups valid in the season
  of the league. While the report is in
  progress, the copies can be refreshed (`RefreshMasterData`), e.g. after correcting a typo in a
  player's name or after changing the league. Replacing the league by a league of another association copies that
  association's name and checklist (Q82); so does refreshing after the league itself was moved to another
  association in the master data (the report references the association of its checklist).
- Venue data (defaults from the installation's venue, overridable)
- Results per position and lane: full pins, total pins, misses (clearing pins calculated)
  - A lane result may be missing while the report is in progress; once entered, all three values
    are required (Q55).
  - Impossible values (negative, total < full, above the maximum of the game system) are hard
    errors; unusual values are warnings only (Q56).
  - Positions without a player or with a player who did not play count with 0 pins (Q57); an empty
    position gets no placement, a team without any player counts as not entered.
- Derived: SP, MP, team totals, additional MP, final score, table points, placements – calculated
  live; when the report is finished, the result (total pins, SP, MP and TP per team) is stored in
  addition; reopening recalculates (Q52).
- **Sudden Victory** (M5d, Q114–Q118): if the report has Sudden Victory and ends in a draw, one
  Sudden Victory, recorded as one `SuddenVictoryRound` per played round (number, host pins, guest pins;
  the pins of all rounds are added up), see
  [game-systems.md](game-systems.md#sudden-victory-cup-matches). Finishing needs a decided one; the
  winner is stored with the result (`SuddenVictoryWinner`). Every report with Sudden Victory names its
  winner and has no table points, also if none is needed (`MatchScore.Winner`, Q129).
- Checklist items (yes/no), referee OK per team.
  The checklist depends on the association and the layout; the items from the Excel tool are the
  default list (see [excel-tool-analysis.md](excel-tool-analysis.md#checklist-yesno-per-item)).
  → the checklist must be configurable, not hard-coded: a checklist template per association,
  defaulted with the Excel items; the report copies the item texts with their values (Q60).
  Attachments (*Anlagen*) are left out for now.
- Remarks (free text, also holds the substitution info "B for A from throw N" and a second substitute replacing the first one, Q58)
- Names: host team captain, referee (free text), guest team captain
- Lifecycle: in progress → finished (or aborted, see below). A **finished report can be reopened**, e.g. to correct a typo
  or to print it again. Changes after finishing are not tracked (for now); the report only counts
  how often it was reopened (`ReopenCount`).
  Finishing requires complete results, start and end time and the names of both team captains (Q61).
  A report can only be deleted while it is in progress (e.g. created by mistake), never when it is
  finished (Q69).
- Warnings (Q65): unusual lane results (limits per game system, see
  [game-systems.md](game-systems.md#warnings-for-unusual-results)), match date in the future or
  outside the season of the league, lane certification expired on the match date, end time not
  after the start time (match ended on the next day, Q67), more
  substitutions than allowed per team, missing playing right. Implausible match duration (Q66). Age/gender vs.
  league category are not checked.
- **Abandoned match** (Q94): a report in progress can be aborted; state *aborted*, the entered data
  are kept and may be incomplete, read-only, no stored result; scoring is decided by the league
  manager or the sports regulations. It can be reopened (no correction counted) and cannot be
  deleted.
- Host or guest team can be changed only while no player of that team is in the line-up (Q92).
- Not yet defined: match not played by a whole team (Q64).

## Implementation status

The master data (M1) are implemented in `NinePins.Contracts`: `Association`, `Club`, `Player`,
`Image`, `Team`, `TeamRegistration`, `PlayingRight`, `Season`, `League`, `AgeGroup`
(+ `AgeGroupCalculator`) and `Venue`. All entities derive from `Entity` (GUID v7 id, ADR-0012) and
validate their rules themselves (`DomainValidationException` with `ValidationError` code, ADR-0011).

They are persisted (M2) in `NinePins.NHib` by auto mapping with conventions (ADR-0014); the schema
is created by FluentMigrator migrations on app start (ADR-0006). The unique pass number and the
single venue are enforced by unique constraints when saving (`PassNumberInUse`,
`VenueAlreadyExists`). Overlapping age groups are not covered by a constraint: `AgeGroupsViewModel`
calls `AgeGroup.CheckNoOverlap` with the stored age groups before saving.

Players, teams and clubs that are still referenced are archived instead of deleted (`IArchivable`,
ADR-0015).

The game systems and the scoring (M3) are implemented in `NinePins.Contracts.GameSystems`
(`GameSystemRules`, `LaneResult`, `MatchScore`, `WarningLimits`).

The match report (M3) is implemented in `NinePins.Contracts.MatchReports`: `MatchReport` with
`MatchTeam` (host/guest), `MatchPosition` (line-up position with `MatchPlayer` entries for player
and substitute, `MatchLane` results), `MatchChecklistItem` and `SuddenVictoryRound` (M5d); warnings by
`MatchReportWarnings`.
The checklist template is `ChecklistTemplateItem` of `Association`. All are persisted (migrations
`CreateMatchReports` and `AddSuddenVictory`). A finished or aborted report rejects changes
(`MatchReportFinished`, `MatchReportAborted`) until it is reopened.
