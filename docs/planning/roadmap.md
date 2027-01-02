# Roadmap

Status legend: ☐ open · ◐ in progress · ☑ done

Stage 1 covers **team competitions** on a **single PC**. Order is a proposal and is adjusted as
[open questions](open-questions.md) get answered.

Completed milestones are in [roadmap-completed.md](roadmap-completed.md).

## M6c – Windows setup
Decided: ADR-0025. Inno Setup, for the current account without administrator rights.

- ☑ `eng/Setup.iss`, built by `eng/Release.cs win-x64` together with the portable package; links in the release text
- ☑ Tested: update from beta to beta and from beta to final, older version refused, update and uninstallation while
  NinePins is running, uninstalling keeps the data
- ☑ README: installation, data folder, update, change from the portable version
- ☑ Look through the wizard by hand in German and English (`/LANG=en`), in a Windows VM
- ☐ Build the packages on GitHub (`release.yml` started manually) and install the setup from there
- ☐ Remove the note in the README that the setup comes with the next version, when that version is published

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
- ☐ Warning limits of the results (Q65) in the settings file or editable in the UI (Q78; not part of
  the first settings file, ADR-0024)
- ☐ Make log levels and log file limits configurable (ADR-0005; currently constants in
  `SerilogSetup`; not part of the first settings file, ADR-0024)

## Later / to be decided (Q22)
- Take over the data of an earlier version in the first-time setup: choose the old folder, NinePins copies
  the data (ADR-0025)
- Linux package (`.deb`); version numbers, folders and tests see ADR-0025
- Look for a newer version and update from the app (Q137, ADR-0025); needs the Windows setup
- Match schedule
- Upload to the results service (e.g. TKV) – after stage 1 has proven itself
- Result texts ("Heimsieg / Auswärtssieg …")
- Not planned: playing-rights CSV import, player list export
- Individual competitions, tournaments, additional game systems (e.g. 24-hour bowling: x players
  per team rotate on the lanes until the time is up; report format unknown, Q67)
- Lane control: configure and start competitions, take over results automatically
- Online results service with season tables
