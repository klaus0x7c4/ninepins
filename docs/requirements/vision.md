# Vision

## Goal

NinePins creates **match reports** for competitions in German nine-pin bowling (9 pins, smaller
balls without finger holes – not ten-pin bowling). Reports can be saved as **PDF**.

## Users and their background

- Club officials / team captains who fill in match reports at the bowling alley or afterwards.
- Until now they used **Excel workbooks with macros**.
- Users are mostly **not computer-savvy**; many already find working with Excel difficult.
- Consequence: **simple operation is the top priority.** Once master data is entered, starting,
  continuing and finishing a match report must be fast and obvious. The UI must be
  self-explanatory and must not assume familiarity with typical PC/Office concepts.

## Usage environment

- The software is used **at bowling alleys**. There is usually **one central PC** at the alley.
- This PC (and thus the installation) is **shared by several teams / team captains**.
- These teams may belong to **different clubs**.
- Consequence: the app must be easy to use for occasional users who did not set it up, and the
  data of several teams (and clubs) lives side by side in one installation.
- There is **no separation between users** inside the app: whoever has access to the PC / OS
  user account may work with the program and see and edit all data. Access control is left to the
  operating system account (Q44).

## Deployment

- Stage 1: **local application on a single PC** (local SQLite database), without user accounts;
  the PC is shared by several users one after another (see "Usage environment").
- Possibly much later: an **online variant / results service** where match results can be uploaded
  and season tables are shown. Not in scope now; the local app should merely not block it
  (e.g. stable identifiers, exportable data).

## Core functions (stage 1)

Only **team competitions** are needed in stage 1. The existing Excel tool and its features are
analysed in [excel-tool-analysis.md](excel-tool-analysis.md).

1. **Master data management** (create, edit, delete) – clubs, players, teams, seasons, leagues, age
   groups, venues, game systems … (see [domain-model.md](domain-model.md)).
2. **Match reports:** create a new report, enter results manually, continue an unfinished report,
   finish it.
3. **Scoring** according to the selected game system (see [game-systems.md](game-systems.md)).
4. **Live score display** in a **second window** for a projector or a second large monitor
   (like the "Bildschirm"/"Beamer" sheets of the Excel tool).
5. **Tally sheet** (*Abrechnungsblatt*): printable at any time (positions without a player stay blank, Q85), used to
   transcribe the lane machine print-outs when there is no automatic lane control.
6. **PDF export** based on **exchangeable report layouts** (HTML is not a requirement).
   - The application ships with one default layout.
   - Creating/editing templates inside the app is *not* required initially; at most a selection
     of an existing template.

## Languages

The UI is **multilingual** from the start: **German and English** initially. The language can be
switched at runtime; UI texts are never hard-coded but come from resx resources (ADR-0009).

## Later stages (not in scope now, but keep the architecture open for them)

- **Lane control:** connect to the lane system, configure and start competitions from the app and
  take over results automatically into the match report.
- Individual competitions and tournaments with more than two teams.
- Additional game systems and competition modes.
- Online results service (upload, season tables).

## Platforms and technology (decided)

- Desktop app for **Windows and Linux**, built with **Avalonia UI**.
- **MVVM**, **dependency injection**, a **logging framework**.
- Data stored in a local **SQLite** database through **NHibernate** (mapping in code with
  FluentNHibernate and conventions); database version migrations live in `NinePins.NHib`.
- Domain model in `NinePins.Contracts`.

See [../adr/](../adr/) for the recorded decisions and
[../planning/open-questions.md](../planning/open-questions.md) for what is not decided yet.
