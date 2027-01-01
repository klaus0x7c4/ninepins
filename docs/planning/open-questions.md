# Open Questions

Questions that must be answered before the related work starts. When answered, the answer is moved
into the relevant requirements document or ADR and the question to
[resolved-questions.md](resolved-questions.md). Areas without open questions are not listed.

## Open

### Domain rules / usage environment

| # | Question | Status |
|---|---|---|
| Q64 | How is a match not played by a whole team (no-show) recorded and scored? | Open – the abandoned match is answered separately (Q94). The scoring is given by the rules (2026-12-04, game-systems.md "Table points"): the team present wins (120: 0:2 TP, 0 MP, 0 SP for the guilty team, DKBC: 24:0 SP, 8:0 MP, 2:0 TP for 6 players; 100: 0:2 SWP); a team short by more than one player counts as a no-show; in the TKV the team present need not play. Proposal: NinePins records no report for a no-show (nothing is played, the league manager scores it); a report where a team plays more than one player short only gets a warning, if at all. |
| Q70 | A player asks to be deleted (GDPR): may the personal data be anonymized in the player and in the copies of finished match reports ("player deleted"), keeping the results? Does the association have retention rules for match reports? | Open – to be clarified soon, the master data UI is done (M4); until then referenced players are only archived (ADR-0015). |

### TKV match report (M7)

| # | Question | Status |
|---|---|---|
| Q125 | Questions to the support of the TKV results service before the first real upload: (1) which cells of the sheet `DKB` does the import read – also the placement helper columns `AG`/`AH`? (2) does the file name matter? (3) is xlsx without formulas fine, or must it be xls? (4) uploaded reports store a lost duel as MP 0.001 – may NinePins write 0? (5) is a test upload possible (test match or test account)? (6) several template variants exist with different hidden markers (`ManuSP-08.03-2026` in `A2`, `Version: 2003_01.09.26` in `AA2`, `07092026 -CCK2 - sz` near `Y1`) – how does the import tell them apart, and which marker should NinePins use? Known so far: the data cells (header, players, sums) are at the same addresses in the CC2 template and the ManuSP upload, only some labels differ. | Open (2026-12-17) – mail drafted, to be sent by the product owner. Decisions taken meanwhile (ADR-0023): ManuSP variant, xlsx, MP 0; accepted risk. |
| Q128 | How does NinePins recognize that the TKV template applies to a match? Associations are master data entered by the users, so name and abbreviation are free text. | Open (2026-12-23) – to be decided before the TKV template is implemented; does not block the NinePins report. |
