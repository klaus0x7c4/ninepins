# Competitions and Game Systems

This document captures the domain rules as described by the product owner and as observed in the
sample reports in [../resources/](../resources/). Statements marked **(open)** are not confirmed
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
game systems (configurable rather than hard-coded where reasonable). The existing classes
`RoundMode`/`RoundPart` and `MatchMode` in `NinePins.Contracts` are a first draft of such a
configuration.

### 120 throws – international system

- 120 throws per player = 4 lanes × 30 throws (15 full + 15 clearing per lane).
- A team has **4 or 6 players**, depending on the league class (higher classes always 6).
- Players are paired: player *n* of the host team plays a **duel** against player *n* of the guest
  team over **4 sets** (lanes).
- **Set points (SP):** per lane the player with more total pins gets 1 SP; equal pins → **0.5 SP
  each** (seen in the sample report).
- **Match point (MP) per duel:** the player with more SP wins 1 MP. At **2:2 SP** the player with
  **more total pins** wins the MP; if total pins are also equal, each gets **0.5 MP**.
- **Additional team MP:** the team with **more total pins gets 2 additional MP**
  (*"Kegelpunkte"* on the report). Equal team totals → **1 : 1**.
- Total MP per match: 4 players → 4 + 2 = 6, 6 players → 6 + 2 = 8.
- **Final score** (*Endstand*): sum of MP, e.g. `2.0 : 6.0`. The team with more MP wins.
- **Table points** (*Tabellenpunkte*, TP): see [below](#table-points).
- The result texts of the Excel report ("Heimsieg / Auswärtssieg", "nach Mannschaftspunkten")
  are **not needed for now**; showing the TP is sufficient. Can be added later on demand.

### 100 throws

- 100 throws per player = 2 lanes × 50 throws (25 full + 25 clearing per lane).
- Typically **4 players** per team, sometimes 6.
- **No SP/MP.** Only the **team total pins** count; the team with more pins wins.
  Equal totals → draw.

### 200 throws

- 200 throws per player = 4 lanes × 50 throws (25 full + 25 clearing per lane).
- Always **6 players** per team.
- **No SP/MP.** Only the **team total pins** count; the team with more pins wins.
  Equal totals → draw.

### Table points

Valid for all game systems:
- Win → **2 : 0** TP for the winner, **0 : 2** for the loser.
- Draw (equal MP in the 120 system, equal total pins in the 100/200 systems) → **1 : 1** TP.
- In the league table the TP of all matches are added up (not part of stage 1).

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
- Recorded: the **substitute** and the **throw number** from which they played.
  The lane results stay on the **position** – they are not split between the two players.
- The report shows the substitute below the replaced player and a remark like
  "B for A from throw 66".

### Stand-in player (*Ersatzspieler*)
- A player who is **not registered in this team** but helps out in this match, coming from another
  team of the same club. Stand-ins can be in the line-up or come in as substitutes.
- Therefore the line-up must allow selecting **players from other teams of the same club**.
- Marker printed with the name (reference: DKBC rules "Dfbst 2.9.1"):
  - `[OE]` – player from a **higher** team, e.g. from the 1st men's team playing in the 2nd.
  - `[E]` – player from a **lower or other** team, e.g. from the 3rd team playing in the 2nd, or a
    senior helping out in the men's team.
- The **user selects** the marker; the app does not derive it (there is no ranking of a club's
  teams).
