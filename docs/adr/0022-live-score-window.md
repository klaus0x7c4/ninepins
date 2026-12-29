# 0022. Live score window: one window per report, updates from the stored report, scaling to the window

- Status: Accepted
- Date: 2026-11-19

## Context

M5b adds a second window that shows the live score of a match report on a projector or a second
large monitor, the "Bildschirm"/"Beamer" sheets of the Excel tool (vision, stage 1). The layout was
decided with the clickable mockup [docs/design/m5b-mockup.html](../design/m5b-mockup.html)
(invented data) in Q95–Q105: host and guest mirrored towards the middle, color-blind safe set
colors, a separate column set for the 100/200 systems, light look by default with a dark look, a
view that fills the window at any size, one window per report opened from the report page.

The window differs from everything built so far: it is a second top-level window (ADR-0016 has one
main window with pages and overlays), it must follow every input made on the report page, it has
no input of its own, and it is read from a distance, so it has to use the whole window at any
aspect ratio. A later stage will feed it from the lane system in real time.

## Decision

**One window per report, managed by a service.** `LiveScoreWindows` (singleton in
`Infrastructure`, behind the interface `ILiveScoreWindows` so the report page stays testable with a
fake) keeps the open windows by report id. The button *Live score* on the report page calls
`Show(reportId)`: if a window for this report is open, it is restored if minimized and activated;
otherwise a new `LiveScoreWindow` with a new `LiveScoreViewModel` (transient, from the DI container)
is created. Another report gets its own window; an open window never switches to another report
(Q102, Q104). The title bar names the match ("Live score – host : guest", localized), so several
windows can be told apart in the taskbar. The button is available in every state of the report.

**A normal window, placed on the screen of the main window.** The window is not owned by the main
window (an owned window would be minimized with it and stay in front of it, which is wrong for a
projector), has normal decorations and is resizable; the user moves it to the projector and
maximizes it – no separate full-screen mode (Q103). It opens where a live score window was
closed last (ADR-0024); the first time, if it would not be completely visible there, or if another
live score window is already open (it would be covered, Q104), centered on the screen of the main
window with a 16:9 size that fits that screen. The app's shutdown mode becomes "on main window
close", so closing the main window also closes the live score windows instead of keeping the app
running invisibly.

**Updates come from the stored report.** The window shows what is stored, never the input of the
report page: every accepted change is stored immediately anyway (ADR-0020), and input that is
incomplete or rejected must not appear on the projector. A singleton `MatchReportNotifier` raises
`Changed(reportId)` and `Deleted(reportId)`. The report page raises them where its areas already
report a stored change (`MatchReportAreaViewModel.ReportChanged`, which also covers finishing,
reopening and aborting) and where the report is deleted. A `LiveScoreViewModel` reacts only to its
own report: on `Changed` it loads the report in a short session of its own and recalculates
`MatchReport.Score()`; on `Deleted` its window closes. The window unsubscribes when it is closed.
There are no shared entity instances between the windows, and the database stays the single source
of truth (ADR-0013). Reading one report with SQLite on the same PC takes a few milliseconds, so no
caching or batching is needed. The later lane system feed will raise the same notification (or a
richer one); the window does not depend on who changed the report.

**View model built from the domain scoring.** `LiveScoreViewModel` does not calculate anything
itself: rows, set points, duel match points, totals, additional match points and placements come
from `MatchScore` (`PositionScore.LaneSetPoints` decides won/draw/lost per lane), the pin difference
from `PinDifference.ForTeams` as in the score bar (lanes entered on both sides, Q84), the throws
from the entered lanes × `GameSystemRules.ThrowsPerLane` until the lane system provides them (Q97).
Each cell carries a display state (`LaneOutcome`: won, draw, lost, opponent missing, not played)
instead of a color, so the colors stay in the theme and the states are testable. A substitute is
shown as "player / substitute", an empty position as *not filled* (Q99); finished and aborted
reports show *final score* / *score at the abort* like the score bar. Players are named by the
initials of their first names and the full last name ("H.-P. Becker", Q106); a name or team name
that is still too long is shrunk by the `ShrinkToFit` control (`Themes`) down to 70 % and only then
trimmed with "…". The club logos stand at the outer edges of the team band on a light plate, so dark
or transparent logos stay readable on the team colors; a team without a logo shows only its name
(Q107). A logo is passed on only when the club has a new one, so the view does not decode it with
every input.

**Two layouts, mirrored by column order.** One view per kind of game system: 120 throws (name ·
throws · misses · sets · SP · MP · pins) and the total pins systems 100/200 (name · throws · full ·
clearing · misses · total, lane progress dots, Q98). `LiveScoreViewModel.Table` is a
`LiveScore120TableViewModel` or a `LiveScoreTotalPinsTableViewModel`, so the `ViewLocator` creates
only the view that fits the report. Host and guest use the same cells; the guest side lists the
columns in reverse order. The header and every row are a `Grid` with the same star-sized column
definitions (the proportions of the mockup) across both sides, so the columns line up without a
grid shared by all rows. Only as many rows as players per team are shown.

**Scaling with `LayoutTransformControl`, not `Viewbox`.** The view is designed for a reference
size of 1600 × 900 device-independent pixels. A `LayoutTransformControl` scales it by
`s = min(width / 1600, height / 900)`, computed from the size of the window content. Because the
layout transform divides the available size by `s`, the content is laid out with 1600 in the
tighter direction and with more than 900 (or 1600) in the other one, and star-sized columns and the
team totals take the spare space. This is the behaviour of the mockup (`--u = min(1cqw, 1.78cqh)`):
text and figures grow with the window, and there are no margins or letterboxing (Q101). A
`Viewbox` with `Stretch="Uniform"` would scale the whole picture and leave bars at other aspect
ratios.

**Look and colors from the theme.** The live score brushes (host = app accent petrol, guest =
slate, won blue, draw grey, lost orange, open, frame; Q96) are theme resources with a light and a
dark variant in `Themes/Colors.axaml` (`NpLive*`). Two colors are darker than in the mockup to
reach the contrast of ADR-0016: the "–" of a set not played (3:1 for large text) and the frame of a
set whose opponent is missing (the muted color instead of the line color, 3:1 for borders). Pins are
shown without thousands separators, as in the mockup, so four-digit team totals fit.
The window sets its own `RequestedThemeVariant`: light by
default, dark selectable in the window (Q100), independent of the main window. The window has no
visible controls; its settings are in a context menu (right click anywhere in the window), for now
*Light* / *Dark* (Q105). Later settings of the window go into the same menu. The fonts are the
embedded fonts of the app (ADR-0016); figures use tabular digits. All texts come from the
resources (ADR-0009) and follow a language switch at runtime.

## Consequences

- The report page and the live score window are decoupled: the page knows only `ILiveScoreWindows`
  and the notifier, the window only the report id and the database. Pages written later that store
  a report (e.g. a lane system import) only have to raise the notifier.
- The projector never shows half-typed or invalid values; a value appears on the projector when it
  is stored on the report page (on leaving the field or with a complete lane, ADR-0020).
- Every stored change reloads the report once per open window; with SQLite on one PC this is cheap.
- The layout is fixed at a reference size; new elements must fit into 1600 × 900 and use star
  sizes where they should take spare space.
- `ShutdownMode` changes from the default; any other secondary window added later is closed with
  the main window as well.
- The light/dark choice is remembered in the application settings file (ADR-0024): new windows open
  with the look chosen last, light the first time.
