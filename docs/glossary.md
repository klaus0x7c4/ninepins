# Glossary

German nine-pin bowling (*Kegeln*, discipline *Classic*) terms and the English names used in code.
Entries marked *(tbd)* are proposals that still need confirmation.

| German | English (code) | Meaning |
|---|---|---|
| Kegeln (Classic) | nine-pin bowling | Game with 9 pins and balls without finger holes |
| Kegel | pin | One of the 9 pins |
| Kugel | ball | |
| Wurf | throw | A single delivery of the ball |
| Volle / in die Vollen | full (throws) *(tbd)* | All 9 pins are set up for every throw |
| Räumer / Abräumen | clearers / clearing | Pins stay down; play continues on the remaining "picture" until all 9 pins are down, then all 9 are set up again. |
| Bild | picture *(tbd)* | The current pin constellation during clearing |
| Fehlwurf | miss | A throw where no pin falls; counted per lane |
| Bahn | lane | One lane of a bowling alley |
| Bahnanlage | venue | Facility with several lanes (usually 2 or 4, sometimes more 6, 8, ...); code: `Venue`, once per installation |
| Satz | set | Playing one lane (full throws followed by clearers). In code: *lane* (`MatchLane`, `LaneCount`) for all game systems. Shown numbered in playing order – 120 throws: *1. Satz*, *2. Satz*, …; 100/200 throws: *Bahn 1*, *Bahn 2*, … The physical lane of the venue is not recorded (Q93) |
| Satzpunkt (SP) | set point | Awarded per lane in the international system |
| Mannschaftspunkt (MP) | match point *(tbd)* | Awarded per player duel; the points for the team total pins are called *Kegelpunkte* (see there) |
| Duell | duel | 120 throws: player *n* of the host team against player *n* of the guest team, compared per set (SP) and as a whole (MP) |
| Paarung | pairing | 100/200 throws: player *n* of the host team and player *n* of the guest team; no points of their own, only the team total counts. No established term in the sports regulations; the UI uses *Paarung* where the 120 system says *Duell* (code: `MatchPosition` with the same number) |
| Durchgang | round | All players playing on the lanes of the venue at the same time (e.g. 4 players on 4 lanes), in all game systems; used to estimate the match duration; also a round of the Sudden Victory |
| Sudden Victory | Sudden Victory | Cup tie-break of the 120 system after equal MP and SP: the players of the last round throw 3 full throws each, the team total decides; on equal pins it is continued with another round (*Durchgang*, "1. Durchgang", "2. Durchgang", …) and the pins of all rounds are added up – it stays one Sudden Victory. Code: `League.SuddenVictory`, `MatchReport.SuddenVictory`, rounds `SuddenVictoryRound` |
| Spielbericht | match report | The document this application produces |
| Spiel abbrechen / abgebrochen | abort a match / aborted | State of a report whose match was abandoned (Q94); `MatchReportState.Aborted`, `MatchReport.Abort()` |
| Spiel | match | A competition event between teams/players |
| Spielnummer | match number | Official identifier of a match (code: `MatchReport.MatchNumber`) |
| Spielsystem | game system | Rules: number of throws, lanes, scoring |
| Wettkampf / Wettbewerb | competition | |
| Mannschaftswettkampf | team competition | |
| Einzelwettbewerb | individual competition | |
| Turnier | tournament | |
| Mannschaft | team | |
| Verein | club | Teams and players belong to a club |
| Heimatverein | home club | The club a player belongs to |
| Verband / Landesverband / Kreisverband | association | e.g. DKBC, TKV or a district association; runs leagues and cups, a league belongs to an association (Q82) |
| Vereinslogo | club logo | |
| Spielerfoto / Passfoto | player photo | Passport-style photo of a player |
| Spieler/in | player | |
| Passnummer | pass number | Former name of the *Spieler-ID* (see there); code: `Player.PassNumber` (optional, unique) |
| Saison | season | e.g. "2026/2027" |
| Liga / Klasse | league | Also cups and friendly matches ("TKV-Pokal", "Freundschaftsspiel"), so every match report has a league (Q82) |
| Altersgruppe / Altersklasse | age group | e.g. U14, U19, Seniors |
| Sportjahr | sports year | 1 July – 30 June; treated as identical to the season |
| Jugend A/B/C, Junioren/Juniorinnen, Senioren/Seniorinnen A/B/C | (age group names) | Kept as German names in the master data |
| Schiedsrichter | referee | |
| Gastgeber / Heimmannschaft | host team | |
| Gäste / Gastmannschaft | guest team | |
| Endstand | final score | |
| Auswechslung | substitution | Replacing a player during the match |
| Auswechselspieler (Awsp.) | substitute | Player coming in during the match; may be from the same team |
| Ersatzspieler | stand-in player *(tbd)* | Player from another team of the club helping out in this match; marked `[E]` (from a lower/senior team) or `[OE]` (from the next higher team) per TKV Dfbst. 2.9.1 – only if the association marks stand-ins (`Association.MarkStandIns`, default off, Q112). Not the same as a substitute! |
| Startplatz | position | Place in the line-up of a team (1 to 4 or 6); duels are played between the same positions; code: `MatchPosition` |
| Mannschaftsführer | team captain | Signs the match report; code: `MatchTeam.CaptainName` |
| Spieltag | match day | Round number within the schedule |
| Spielplan | schedule / fixtures | All matches of a league in a season |
| Spielrecht | playing right | Permission of a player to play for a team in a season; code: `PlayingRight` |
| Mannschaftsmeldung | team registration | Registration of a team in a league (of a season), holds the playing rights; code: `TeamRegistration` |
| Alle Spieler des Vereins spielberechtigt | all club players eligible | Cups and friendly matches: every player of the team's club may play without a playing right (players of other clubs still need one); code: `League.AllClubPlayersEligible` (Q82) |
| Gastspielgenehmigung | guest playing permit | Player of another club registered in a team; code: `PlayingRight.IsGuestPlayer` |
| Geschlecht | gender | Female / male; code: `Gender` |
| Kategorie (Liga) | league category | Women, men, seniors, youth, mixed; code: `LeagueCategory` |
| Spieler-ID / Pass-Nr. | player ID | Same as pass number: since 01.01.2026 there are no passes, the six-digit *Spieler-ID* is the former pass number (Q51). UI term *Spieler-ID* / *player ID*, code `Player.PassNumber` |
| Staffel | division *(tbd)* | Parallel group within a league class, e.g. "Staffel II" |
| Staffelleiter / Spielleiter | league manager *(tbd)* | Prepares schedule and player lists |
| Spielart | match type | League match, cup match, international match, club match; code: enum `MatchKind` (property `MatchReport.MatchType`) |
| Tabellenpunkte | table points | Points for the league table (winner 2 : 0) |
| Kegelpunkt (KP) | additional match point *(tbd)* | The 2 points for the team with more total pins (1 : 1 on equal pins); they count towards the final score like MP. German texts always say *Kegelpunkt(e)*, or *KP* where space is short – never "Zusatz-MP" or "MP Kegel" |
| Platzierung (Pl.) / Platzziffer (Pz) | placement *(tbd)* | Rank of a player within the team |
| Endstand | final score | Sum of MP including the KP, e.g. 2.0 : 6.0 |
| Heimsieg / Auswärtssieg | home win / away win | |
| Ergebnisdienst | results service | Online service of the association (e.g. TKV) |
| Bahnabnahme(-urkunde) | lane certification | Certificate with expiry date |
| Bahnklassifizierung | lane classification | A–D |
| Lauffläche | lane surface | Asphalt, plastic, segment (Excel also has "other" – not used, same as not specified) |
| Kegelmaterial | pin material | e.g. "Syndur Top" |
| Abrechnungsblatt | tally sheet | Printed sheet with an empty slip per player to transcribe lane machine print-outs (Q131); `TallySheetDocument` |
| Mannschaftsaufstellung | line-up sheet | Printed sheet with the line-ups of both teams, signed before the match (Q120–Q124, Q132); `LineUpSheetDocument` |
| FW / Fe | misses | Abbreviation on the report |
| Abr | clearing pins | |
| Ges | total pins | |
| gF / gA / gV / gK | team total misses / clearing / full / pins | Report abbreviations |
| TKV / DKBC | state association (Thuringia) / national association | Thüringer Kegelverband / Deutscher Keglerbund Classic |
