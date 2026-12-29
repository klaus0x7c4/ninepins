# Competitions and Game Systems

This document captures the domain rules as described by the product owner and as observed in the
sample reports in [../resources/](../resources/). It was checked against the DKBC *Sportordnung*
A/B/C 07/2026 and the TKV *Durchführungsbestimmungen* 2026/27 (summaries and comparison in
`../resources/Sportordnung/`, git-ignored). Statements marked **(open)** are not confirmed
yet – see [../planning/open-questions.md](../planning/open-questions.md).

## Basic rules of a set (lane)

- A **set** is the play on **one lane** and always consists of **full throws** followed by
  **clearing throws**.
- **Full throws** (*Volle*): all 9 pins are set up for every throw. The number of pins knocked down
  per throw is counted.
- **Clearing throws** (*Räumer / Abräumen*): fallen pins are not reset; the player keeps throwing at
  the remaining "picture" until all 9 pins are down, then all 9 pins are set up again.
- **Misses** (*Fehlwürfe*, throws where no pin falls) are counted **per lane**.
- Result per lane: full pins, clearing pins, total pins, misses.
- **Numbering (Q93):** the lanes of a player are numbered in playing order, never by the physical
  lane of the venue (a 200-throw match may be played on 6 lanes, a 100-throw match only on lanes 3
  and 4). Shown as *1. Satz*, *2. Satz*, … in the 120 system (the sets are compared for SP) and as
  *Bahn 1*, *Bahn 2*, … in the 100/200 systems. In the 100/200 systems the printed report mainly
  shows the player's totals; the single lane results play a minor role there (relevant for the PDF
  layouts, M6). In code the term is *lane* for all game systems; how the label is chosen (e.g. per
  game system or per report layout) is decided when it is implemented.

### Manual result entry (stage 1)

- Entered **per player and lane**: **full pins**, **total pins** and **misses**.
- **Clearing pins are calculated**: `clearing = total − full` (this proved itself in the Excel tool).
- Later stage: results are taken over automatically from the lane system.

## Competition types

| Type | Stage | Description |
|---|---|---|
| Team competition | **stage 1** | At least 2 teams with *x* players each compete. In tournaments also 4 or more teams. |
| Individual competition | later | Determine the best individual player; several players; different modes. |

## Game systems

Every competition defines the game system it is played with. The model must allow adding further
game systems. Implementation: one class per game system derived from `GameSystemRules`
(`NinePins.Contracts.GameSystems`, `GameSystemRules.For(GameSystem)`) with lanes, throws,
supported team sizes, the hard limits of a lane result and the scoring.

### Scoring while results are missing

While the report is in progress, the scoring shows what is decided so far: totals of the entered
lanes, set points of lanes where both players are entered, match points of duels where both
players are complete. Placements are shown once all results of a team are entered; additional
match points, final score and table points once all results of the match are entered.

### 120 throws – international system

- 120 throws per player = 4 lanes × 30 throws (15 full + 15 clearing per lane).
- Playing time: **12 minutes per lane** (30 throws). The playing time is fixed per game system;
  other game systems may have other times.
- A team has **4 or 6 players**, depending on the league class (higher classes always 6).
- Players are paired: player *n* of the host team plays a **duel** against player *n* of the guest
  team over **4 sets** (lanes).
- **Set points (SP):** per lane the player with more total pins gets 1 SP; equal pins → **0.5 SP
  each** (seen in the sample report).
- **Match point (MP) per duel:** the player with more SP wins 1 MP. At **2:2 SP** the player with
  **more total pins** wins the MP; if total pins are also equal, each gets **0.5 MP**.
- **Additional team MP:** the team with **more total pins gets 2 additional MP**
  (German always *Kegelpunkte*, KP). Equal team totals → **1 : 1**.
- Total MP per match: 4 players → 4 + 2 = 6, 6 players → 6 + 2 = 8.
- **Final score** (*Endstand*): sum of MP, e.g. `2.0 : 6.0`. The team with more MP wins.
- **Table points** (*Tabellenpunkte*, TP): see [below](#table-points).
- The result texts of the Excel report ("Heimsieg / Auswärtssieg") are **not needed for now**; showing
  the TP is sufficient. Matches with Sudden Victory name the winner instead, see below.

#### Sudden Victory (cup matches)

Rules of the DKBC cup (DKBC SpO C 3.5, 6 players); the TKV cup (4 players) plays it with the same
rules (Q119), the TKV Dfbst. 2.4.5.2 add that no substitution is possible in it.
- Played only if the league plays with Sudden Victory (setting of the league, Q115) and the match
  ends with **equal MP and equal SP** (6 players: 4 : 4 MP and 12 : 12 SP; 4 players: 3 : 3 MP and
  8 : 8 SP, Q114).
- The players of the **last round** (*Durchgang*) throw **3 full throws each** on the lane they
  played last: 6 lanes → players 4–6, 4 lanes → players 5 and 6 (in general the last
  *lanes ÷ 2* positions). The rounds are filled evenly, so a venue with more lanes than needed
  uses only some of them (4 players on 6 lanes: two rounds of 2 players, 6 players on 8 lanes: two
  rounds of 3 players). The team with more pins wins.
- On equal pins the players swap the lanes they played last with their opponents and the Sudden
  Victory is continued with another **round** (*Durchgang*) until it is decided; the pins of all
  rounds are **added up**, it stays **one** Sudden Victory (the Excel templates of the pinsetter
  maker have rows for up to five).
- No substitution, no change of the coach; warnings of the match do not carry over (all players
  start without), a warning in the Sudden Victory stays in its further rounds (C 3.5.2 Nr. 3).
- Recorded per round of the Sudden Victory: the **pins per team** only (Q116); range per round 0 to
  27 × players of the last round of the match (of the largest round if the players cannot be split
  evenly).
- Result (Q117): the final score stays (e.g. 4 : 4 MP, 12 : 12 SP); the Sudden Victory is shown with
  the pins of all rounds added up, its **winner** wins the match, **no table points** are shown
  (knock-out cup, no table).
- Every match with Sudden Victory has a winner, also if none is needed (Q129): the team with more MP,
  on equal MP the one with more SP, on equal MP and SP the winner of the Sudden Victory. The report
  shows *"Sieger nach Mannschaftspunkten / Satzpunkten / Sudden Victory ist \<team\>"* and no table points.

### 100 throws

- 100 throws per player = 2 lanes × 50 throws (25 full + 25 clearing per lane).
- Playing time: **20 minutes per lane** (50 throws).
- Typically **4 players** per team, sometimes 6 (TKV men's 100-throw league: 6, senior leagues: 4).
- A national system: the DKBC rules know only 120 throws, the TKV plays 100 throws on state level
  (Dfbst. 2.4.4); 200 throws appear in neither, presumably district level only.
- **No SP/MP.** Only the **team total pins** count; the team with more pins wins.
  Equal totals → draw.

### 200 throws

- 200 throws per player = 4 lanes × 50 throws (25 full + 25 clearing per lane).
- Playing time: **20 minutes per lane** (50 throws).
- Always **6 players** per team.
- **No SP/MP.** Only the **team total pins** count; the team with more pins wins.
  Equal totals → draw.

### Table points

Valid for all game systems:
- Win → **2 : 0** TP for the winner, **0 : 2** for the loser.
- Draw (equal MP in the 120 system, equal total pins in the 100/200 systems) → **1 : 1** TP;
  in a match with Sudden Victory there is no draw and no TP (see
  [Sudden Victory](#sudden-victory-cup-matches)).
- In the league table the TP of all matches are added up (not part of stage 1).
- **Table order** (Q71; DKBC SpO C 2.2.6 c, TKV Dfbst. 2.4.5.4, 2.8):
  - 120 throws: 1. TP plus (descending), 2. TP minus (ascending), 3. MP plus (descending). At the
    end of the season on equal TP and MP: direct comparison of the teams concerned by 4. TP,
    5. MP, 6. SP, then 7. average pins of all away matches without the mutual matches.
  - 100 throws (TKV): on equal points a separate table of the mutual matches; still tied → sum of
    the away pins against all teams not in that separate table (DKBC SpO B 2.8.3 names a decider
    match instead; the league's association decides).
- **No-show** (Q64; DKBC SpO B 2.7, C 2.2.6 d, TKV Dfbst. 2.7): the team present wins (120:
  0:2 TP, 0 MP, 0 SP for the guilty team; DKBC: 24:0 SP, 8:0 MP, 2:0 TP for 6 players; 100:
  0:2 SWP). A team short by **more than one player** counts as a no-show. In the TKV the team
  present need not play.

## Player ranking within a team

Each player gets a placement within their team (*Pl.* / *Pz* on the report):
1. more **total pins** ranks higher,
2. on a tie: more **clearing pins** ranks higher,
3. still tied: fewer **misses** ranks higher,
4. still tied: same placement; the following rank is skipped ("standard competition ranking"),
   e.g. with 4 players: 1, 2, 2, 4.

The placement is informational only; it has no effect on the match result.

## Substitutions and stand-in players

Two different things – do not mix them up:

### Substitution (*Auswechslung*, *Auswechselspieler*)
- A player is replaced **during the match** by a substitute.
- The substitute may come from the **same team** (a team usually has more registered players than
  the 4 or 6 who play) or be a stand-in player (see below).
- Recorded: the **substitute** per position (printed below the replaced player with pass number
  and name). The **throw number** is not stored: a substitution is possible at any time, the info
  "B for A from throw N" is free text in the remarks (the UI may suggest the text, Q58).
  The lane results stay on the **position** – they are not split between the two players.
- The report shows the substitute below the replaced player and a remark like
  "B for A from throw 66".
- At most **one substitute per position in the model** (Q58). The rules (DKBC SpO C 2.2.2,
  TKV Dfbst. 2.4.5.2) also allow the second substitute to replace the first one on the same
  position; this is **not** stored in the model but written into the remarks
  ("C für B ab Wurf 85").
- Allowed substitutions per team (DKBC SpO B 3.9, TKV Dfbst. 2.4.5.2): 4 players → **1**,
  6 players → **2** (all game systems); exceptions, e.g. youth and the senior club team
  championship (*VMM Senioren*) allow 2 with 4 players. Therefore the limit is a **league
  setting** defaulted from the players per team (Q108). The model does not enforce the limit; the
  UI shows a hint.
- A substitution during the **warm-up** (5 min), and the exchange of a starter after the line-up
  was handed in, **count as substitutions** (DKBC SpO B 3.4, C 2.2.1; TKV Dfbst. 2.4.3, 2.4.5.1).
  They are recorded like any other substitution: the substitute at the position, the remarks say
  e.g. "B für A in der Einspielzeit" (Q109).

## Team playing short

- A team may play with fewer players, e.g. a team of 4 with 3 players in the 120 system – it can
  still draw (Q57).
- The results of the missing player count as **0** (each lane lost, the duel's MP lost).
- Usually the team still names a player for the position (on a replay that player could play);
  the position may also stay empty, as in the Excel tool.
- An empty position gets **no placement**; the other players are placed among themselves.
- If both teams leave the same position empty, the duel is a tie: 0.5 SP per lane and 0.5 MP each.
  These points count only when all other results are entered; until then the duel is open, as the
  players may just not be lined up yet (Q134).
- A team without any player has not played yet: its results count as missing, so the report
  cannot be finished (a no-show of a whole team: Q64).

### Stand-in player (*Ersatzspieler*)
- A player who is **not registered in this team** but helps out in this match, coming from another
  team of the same club. Stand-ins can be in the line-up or come in as substitutes.
- Therefore the line-up must allow selecting **players from other teams of the same club**.
- Marker printed with the name (source: TKV *Durchführungsbestimmungen* 2026/27, Dfbst. 2.9.1 –
  not a DKBC rule):
  - `[OE]` – player from the **next higher** team, e.g. from the 1st men's team playing in the 2nd.
  - `[E]` – player from a **lower or senior** team, e.g. from the 3rd team playing in the 2nd, or a
    senior helping out in the men's team.
- The **user selects** the marker; the app does not derive it (there is no ranking of a club's
  teams).
- Whether stand-ins are marked is a **setting of the association** (*mark stand-ins*, default off,
  Q112): a newer TKV decision (not yet in the 2026/27 document) no longer requires the marker.
- TKV stand-in rules that the app documents but does **not check** (Q110): a player may play
  **five times** per season as a stand-in in a higher or the next lower team of the same age
  class, the 6th appearance needs a second playing right (Dfbst. 2.5.1–2.5.9, "higher/lower"
  follows the Roman numerals of the team names); **at most two players from the next higher
  team** per match (Dfbst. 2.5.7); in promotion/relegation matches stand-ins only from lower teams
  (Dfbst. 2.5.11).

### Player without start right (*ohne Wertung*)
A player without start right may play *without scoring* so that a lane does not stay empty (TKV
Dfbst. 2.4.1). The result counts for nothing and does not appear on the report or the live score:
the position stays **empty** and no results are entered – the same as a team playing short (Q111).

## Warnings for unusual results

Unusual values are only warnings (Q56, Q65); the limits are defaults per game system, configurable
in code (later possibly in the settings or the UI). A lane that was not played (0 pins) is not
"too low".

| Warning per lane if … | 120 throws | 100 / 200 throws |
|---|---|---|
| total pins below | 70 | 120 |
| total pins above | 180 | 280 |
| full pins above | 120 | 190 |
| clearing pins above | 75 | 110 |
| misses above | 10 | 15 |

## Estimated match duration

The players of both teams play in rounds (*Durchgänge*) of as many players as the venue has lanes; every round
takes *lanes per player × playing time per lane* (`GameSystemRules.EstimatePlayingTime`, without
warm-up and breaks):

- 120 throws, 4 players per team, 4 lanes: 2 rounds × 4 × 12 min = 96 min (in practice a good 2 h)
- 120 throws, 4 players per team, 2 lanes: 4 rounds × 48 min = 192 min (in practice at least 4 h)

Used for a warning on an implausible match duration (start/end time); limits: see Q66.
