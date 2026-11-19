# 0016. UI concept: start tiles, in-window navigation and master-detail views

- Status: Accepted
- Date: 2026-11-04

## Context

The app runs on the shared PC of a bowling alley and is used by team captains who are mostly not
computer-savvy (vision.md). Creating and continuing a match report must be fast and obvious; the
master data are maintained less often but by the same users. M4 builds the first real UI (the
shell is still the Avalonia template), so the basic interaction concept has to be fixed before the
views are written: how users navigate, how lists and forms are arranged, when data are saved and
how messages are shown. Avalonia has no built-in message box.

## Decision

**Start page with large tiles.** The main window opens on a start page with a few large tiles for
the main functions: *New match report* and *Continue match report* (M5), *Master data* and
*Settings*. Tiles of functions that are not implemented yet are not shown.

**Navigation inside the main window.** Pages replace each other in the main window; a header bar
shows a *Back* button and the page title; on the master data page the title includes the
selected category (*Master data: Players*). There is no clickable breadcrumb: the app has only two
levels (start page → area), so it would only duplicate *Back*.
Navigation is view-model-first: a `NavigationService` (DI singleton) keeps a stack of page view
models, the `MainViewModel` exposes the current page and the existing `ViewLocator` resolves its
view. Separate windows or dialogs are used only where needed (message box, file selection, the
live score window of M5b).

**Master-detail in one view.** The master data page has a navigation rail with the categories
(players, teams, clubs, leagues, seasons, associations, age groups). Each category shows the list
on the left – with a search box, *New* and a *Show archived* filter (ADR-0015) – and the selected
entry as a form on the right. The selected list entry is highlighted and the form header repeats
its name, so the relation between list and form is always visible. Dependent data are edited in
the form of their owner, e.g. the checklist items in the association. Team registrations are
edited in both places (Q73): the team form shows the registrations per season with their playing
rights (players added by search, guest players marked) and offers *Take over from previous
season* (copies registration and playing rights into a league of the new season, Q74); the league
form shows the registered teams and can register further teams.

**Automatic save on distinctive navigation.** There is no *Save* button for stored master data. Changes
of the current form are saved when the user leaves it: selecting another list entry, *Back*,
switching the category or page, closing the window. Every save runs in a short session of its
own (ADR-0014). If the input is invalid or the save fails (`ValidationError`, e.g.
`PassNumberInUse`), the navigation is cancelled, the fields are highlighted and a message box
offers *Correct* or *Discard changes*. Deleting and archiving are explicit actions with a
confirmation.

**New entries are created explicitly** (amended 2026-11-11). A new entry is not stored yet, so
without an entry in the list users were unsure where it went. *New* therefore puts a placeholder on
top of the list (selected, marked *new*, titled live with the heading of the form) and the cursor
into the first field; *Create* (accent button, also Enter) stores it, after which it appears at its
sorted place and stays selected. Invalid input is marked at the fields and listed in a message box.
*Discard* drops it. Leaving a new entry without *Create* still saves it automatically like any other
form, so no input is lost.

**Own MVVM message box as an overlay.** A `IDialogService` shows message boxes as a modal overlay
inside the main window (dimmed page, centered card). A message box is a view model with a
localized title/text, an icon kind (information, question, warning, error) and a list of buttons;
the service returns the chosen button asynchronously. View models depend only on
`IDialogService`, so they stay unit-testable with a fake.

**Unexpected errors.** A global handler (UI thread, unobserved tasks) logs the exception and shows
a localized error message box; an expander shows the exception details including the stack trace
(Q75).

**First-time setup.** If the database has no venue yet, the app starts with a setup page instead
of the start page: venue of the installation (incl. number of lanes), then the first association
(filled with the default checklist items). Further master data are added in the master data
views.

**Language selection.** The header bar of the start page and of the first-time setup shows a
language selection at the top right, so a user can switch the UI language before doing anything
else.

**Settings.** The *Settings* tile contains the UI language and the venue of the installation. The
values that will later be stored in the application settings file are held in memory by an
`AppSettings` singleton already now; the file itself comes later.

**Visual design.** The clickable mockup in
[docs/design/m4-mockup.html](../design/m4-mockup.html) (invented data) is the reference for the
layout and look of M4 (the match report pages of M5 follow ADR-0020 and its mockup in the same
visual design):

- Fonts: *Atkinson Hyperlegible* for text (designed for legibility, suits users who are not
  computer-savvy) and *Barlow Semi Condensed* for headings and tiles; both under the SIL Open Font
  License, embedded as font resources (they replace the Inter font package; the license texts go
  into `THIRD-PARTY-NOTICES.txt`, ADR-0010).
- Colors: cool neutral greys with a petrol accent; light and dark theme (Fluent theme variants),
  colors only through theme resources.
- Contrast: the PC stands in a bowling alley (changing light, glare, users of all ages), so every
  color pair of text and background meets at least WCAG AA – 4.5:1 for normal text, 3:1 for large
  text (from 18 pt, or 14 pt bold), icons, borders of input fields and focus marks – in both
  themes. This includes states the Fluent theme colors itself: selected text (own
  `NpTextSelectionBrush` instead of the dark accent), hover, pressed, disabled and selected list
  items. The contrast ratio is noted in `Colors.axaml` where a brush is meant for a specific pair.
- Icons: own simple line icons (incl. the logo: nine pins in diamond formation), no icon library
  or SVG renderer. They are stored as path geometries (SVG path syntax) in a resource dictionary
  `Icons.axaml` and drawn with `Path` (`Stroke`, round line caps), because `PathIcon` only fills
  geometries; small symbols (close, arrows, search) are icons as well, not Unicode characters. If
  many more icons are needed later, path data of an MIT-licensed set (e.g. Fluent UI System
  Icons) can be copied in the same way.

## Consequences

- One window, one way to go back: the users cannot lose a dialog behind the main window, and the
  page title and the navigation rail show where they are.
- Automatic saving removes the "did I save?" question but needs a reliable "leave the form" hook
  in every editing view model (navigation service asks the current page whether it may be left).
- Message boxes and the error dialog are testable through `IDialogService`; there is no native
  look of the operating system.
- The master data views share one layout (rail, list with search, form), so a generic
  master-detail base view model is worthwhile.
