# Analysis of the Existing Excel Tool

Source: `docs/resources/spielbericht_vorlage_4spieler_120wurf.xlsm` (version "ManuSP-08.03-2026")
and the two sample PDF reports (4 and 6 players, 120 throws). The Excel tool is the reference for
what users are used to. It was built by volunteers of the Thuringian association (TKV) based on a
DKBC report template; one workbook covers 100/120 throws and 4/6 players.

## Workflow in the Excel tool

1. **Before the season** the league manager (*Staffelleiter*) prepares the workbook:
   - pastes the **match schedule** of the league from the TKV results service (web page copy),
   - imports the **playing rights** of all teams of the league from a CSV export
     ("REDAXO – Ergebnis-Dienst – Spielrechte"),
   - presets the game system (100/120 throws) and the number of players (4/6).
2. **Before the match** the home team enters venue, bowling alley and **match number**; league,
   match day and both teams are looked up from the schedule; the match number is validated.
3. Players are selected per team from drop-down lists (1st player, 2nd player, …); a substitute
   is selected below the player they replace. Additional players can be appended to the list.
4. "Match start" / "match end" buttons take date and time from the PC clock.
5. Results are entered on a separate sheet per player and lane: **full pins, total, misses**.
   Everything else (clearing pins, SP, MP, totals, placement, final score) is calculated and the
   report is updated live. Obvious errors / missing entries are highlighted.
6. The report is printed and **signed**; it can be **uploaded** to the TKV results service
   (the upload omits logo and birth dates).

## Feature inventory

| Excel feature | Description | Scope in NinePins |
|---|---|---|
| Match report sheet ("DKB") | The report itself, formatted by game system and player count | **Stage 1** |
| Result entry sheet | Per player and lane: full, total, misses | **Stage 1** |
| Live scoring | SP, MP, totals, placement, final score, result text | **Stage 1** |
| Validation | Highlights duplicate player IDs, missing/implausible entries | **Stage 1** |
| Teams and players | Player list with name, pass number / player ID, birth date, age class (optional), team | **Stage 1** (master data; age group calculated) |
| Basic inputs | Venue, bowling alley, match number, checklist items | **Stage 1** (venue once per installation, stored in the database) |
| Clear report | Clears results, remarks, match number/day – keeps the rest | Covered by "new report" |
| Match schedule | Pasted from the TKV results service; provides league, match day, teams | Later |
| Playing-rights import | CSV import from REDAXO results service | Not planned |
| Upload to TKV results service | Upload of the report | Later (after stage 1 has proven itself) |
| Tally sheet ("Abrechnungsblatt") | Printable sheet per duel to transcribe the lane machine print-outs (columns per set: V, A, F, S, Z-S) | **Stage 1** – printable at any time, positions without a player stay blank (Q85); useful without automatic lane control |
| Screen / projector views | Live score on additional screens or a projector | **Stage 1** (second window) |
| Player list export | Export for the software "TK" | Not planned |
| Result text | "Heimsieg / Auswärtssieg", "nach Mannschaftspunkten" | Later; TP are sufficient |

## Content of the match report

### Header
- Association title (e.g. "TKV – Spielbericht"), logo placeholder
- Country/state (*Land*), town (*Ort*), date, bowling alley (*Bahnanlage*)
- Match start, match end
- League/class, category (e.g. "Landesklasse / Männer")
- Match number, match day (*Spieltag*)
- Host team, guest team

### Per duel (one block per player position)
- Player: pass number / player ID, birth month/year (*Mo.Ja*, e.g. `07.82`), name
- Substitute (*Awsp.*): ID, name
- Per lane (4 rows): misses (FW), clearing (Abr), full (Volle), total (Ges), SP
- Totals row: FW, Abr, Volle, Ges, SP; MP of the duel; placement within the team

### Team totals and result
- Total misses (gF), clearing (gA), full (gV), pins (gK), SP, MP
- Total pins, additional team MP ("Kegel Punkte"), final score (MP), league table points
- Result text, e.g. "*** Auswärtssieg *** nach Mannschaftspunkten"

### Checklist (yes/no per item)
1. Lane/ball material OK, 2. Playing rights OK, 3. Protest, 4. Injury, 5. Warning, 6. Other;
"Referee OK" for each team; attachments (*Anlagen*).
Further items in the basic inputs sheet (not all printed in the samples): ADV OK,
exemption permit available, advertising OK.

### Venue / technical data (basic inputs sheet)
- Lane certificate valid until (*Bahnabnahmeurkunde*, warning if expired)
- Lane classification (A–D), lane surface (asphalt, plastic, segment, other), pin material
- Age category (senior women, senior men, women, men, youth female, youth male, mixed)
- Match type (league match, international match, cup match, club match)

### Footer
- Remarks (free text, e.g. substitution "B for A from throw 66")
- Names/signatures: host team captain, referee, guest team captain
