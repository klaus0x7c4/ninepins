# Domain Model (draft)

Entities that must be managed to create match reports. The model lives in `NinePins.Contracts`.
This is a **requirements-level** draft; attributes marked **(open)** need clarification
(see [../planning/open-questions.md](../planning/open-questions.md)). The report content observed
in the Excel tool is listed in [excel-tool-analysis.md](excel-tool-analysis.md).

## Master data

### Player
- Last name, first name, date of birth, pass number / player ID, gender
- Gender: **female / male** only.
- The report always prints the birth month/year (`MM.YY`) next to the ID.
- Belongs to a **club** (home club).
- Optional **photo** (passport-style). There are no paper player passes any more; checks are done
  online, and some lane systems show player photos on the lane result display. The photo is not
  required for the match report but should be stored with the player (Q45). Storage: see
  "Images" below.

### Club
- Clubs are master data (Q43): the central PC at the alley is shared by teams of several clubs.
- Name, **association** (e.g. TKV), optional **logo** (Q45). Storage: see "Images" below.
- No club number for now: it does not appear on the match report and it is unclear whether it is
  uniform across associations (Q45).
- Used to group/filter teams and players by club and to offer stand-in players from other teams
  of the same club.

### Association
- State association a club belongs to, e.g. TKV (Thüringer Kegelverband). Name.

### Images (club logo, player photo)
- Stored **in the database** (backed up together with all other data, Q46).
- Large images are **downscaled on import** to a reasonable size – only moderately, so they still
  look sharp on large displays (projector, lane result display). The exact maximum size is set
  during implementation.

### Team
- Name
- Belongs to a **club**.
- **Registration per season:** a team is registered for a season (in a league); the registration
  holds the players with their **playing rights** for that season.
- Exception: **guest playing permit** (*Gastspielgenehmigung*) – a player of club A may play in a
  higher-class team of club B (often youth players). Such a player appears in the registration of
  the team in club B, flagged as guest player.
- Stand-in players from other teams of the same club are *not* part of the registration; they are
  selected per match (`[E]`/`[OE]`, see [game-systems.md](game-systems.md#substitutions-and-stand-in-players)).
- **(open)** Team type (women/men/mixed, existing `TeamType`) – derivable from the league's age
  group?

### Season
- Name (e.g. `2026/2027`), start date, end date
- Season = sports year: **1 July – 30 June** (defaults for start/end date).

### League
- Name, assigned to a season (e.g. "3. Landesklasse Männer – 120 Wurf, Staffel II")
- Game system and number of players per team (4/6) – both preset per league in the Excel tool
- Age category (e.g. Männer)
- **(open)** Teams participating in the league? Division (*Staffel*) as separate attribute?

### Age group
- **Age groups change over time** (e.g. U18 became U19) → must be master data, not an enum, and
  historical matches must keep their original age group.
- The Excel player list uses values like "allgemein", "Sen A", "u23" (optional field).
- **Gender-specific:** each age group exists per gender with its own name; the player has a gender
  and the age group must match age *and* gender (as in the existing `AgeGroup` draft).
- Age limits are stored as **ages** (min/max), not as birth years, so they stay valid every year.

#### Calculation rule (DKBC sports regulations)
- Season = **sports year: 1 July – 30 June** of the following year.
- The player's age is the age **reached within the season** in which the championship takes
  place, i.e. the age on the **last day of the season** (30 June).
- Example: born 15 Mar 2008, season 2026/27 → reaches 19 on 15 Mar 2027 → age 19 → U19.

#### Default age groups (to be seeded)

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

### Venue (bowling alley) – once per installation
- The app runs on the **central PC of a bowling alley** (shared by teams of possibly several
  clubs). The venue is therefore entered
  **once** for this installation and used for all match reports created on this PC.
- Stored in the **database** (domain data, backed up together with the reports), not in the
  application settings file, which only holds preferences such as UI language (Q42).
- Data: name, town (sample reports: "Ort" and "Bahnanlage" are separate fields), **lane
  certification valid until** (*Bahnabnahme*, comparable to a vehicle inspection – warn when
  expired), lane classification (A–D), lane surface, pin material (from the Excel basic inputs).
- The venue data are **copied into each report as defaults and can be overridden per report**
  (e.g. a report entered afterwards for a match played elsewhere).

### Referee
- **Free text** on the match (no master data in stage 1).

### Game system
- See [game-systems.md](game-systems.md).

## Planning data

### Match schedule (fixtures) – not in stage 1
- Per league: match number, match day, date, time, host team, guest team
- Would allow starting a report by just choosing the match number (as in Excel).
  Deferred; in stage 1 match number, match day and teams are entered per report.

## Transactional data

### Match (match report)
- League, match number, match day, match type (league/cup/international/club match)
- Host team, guest team (tournaments with more teams: later)
- Date, start time, end time, town, venue
- Line-up per team: player per position (registered player or stand-in with `[E]`/`[OE]`),
  optional substitute (+ throw number of the substitution)
- Venue data (defaults from the installation's venue, overridable)
- Results per position and lane: full pins, total pins, misses (clearing pins calculated)
- Derived: SP, MP, team totals, additional MP, final score, table points, placements
- Checklist items (yes/no), referee OK per team, attachments.
  The checklist depends on the association and the layout; the items from the Excel tool are the
  default list (see [excel-tool-analysis.md](excel-tool-analysis.md#checklist-yesno-per-item)).
  → the checklist must be configurable, not hard-coded.
- Remarks (free text)
- Names: host team captain, referee (free text), guest team captain
- Lifecycle: in progress → finished. A **finished report can be reopened**, e.g. to correct a typo
  or to print it again. Changes after finishing are not tracked (for now).

## Existing code vs. requirements

The current classes in `NinePins.Contracts` are an early draft. Known gaps:
- `Player` has no gender property.
- `Match` has no line-up, results, referee, checklist or final score; `State`/`Location`/`Facility`
  are untyped strings.
- `Team` has no registration/roster per season.
- `BiologicalSex` has a value `None`; the domain only knows female/male.
- `League` has no game system / number of players.
- Entities are not yet NHibernate-ready (non-virtual members, missing parameterless constructors
  for `Team`, `RoundMode`, `MatchModePlayer`).
