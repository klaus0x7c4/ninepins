# 0024. Application settings file and window placement

- Status: Accepted
- Date: 2026-12-29

## Context

Some preferences of the PC were lost when the app was closed: the UI language, the look of the live
score window and where the windows were. The live score window belongs on the projector, but opened
on the screen of the main window every time (Q103). Preferences are not domain data and do not
belong into the database (Q42); the language is needed before the database is opened, also for the
startup error window.

## Decision

**One JSON file.** `settings.json` in the data folder (ADR-0019), read and written with
`System.Text.Json` – no further library. `AppSettings` is a singleton that is loaded once at start.

| Setting | Restored |
|---|---|
| UI language, once the user has changed it | at start; missing or unknown: language of the system (ADR-0009) |
| Light/dark look of the live score | for new live score windows; open ones keep their look (Q105) |
| Placement of the main window | at start |
| Placement of the live score window closed last | for a new live score window if no other one is open (Q103, Q104) |

**Saved only on a regular close.** Changes are kept in memory and written once in the `Exit` event of
the app, when all windows are closed. After a crash nothing is saved, nor after a failed start
(startup error window). A file that cannot be read gives the defaults, a file that cannot be written
does not keep the app from closing; both are logged.

**Placement of a window** (`WindowPlacement`, `WindowPlacementTracker`): position, size and whether it
is maximized. For a maximized window the normal position and size are kept, so the window can be
restored to them; if it was maximized on another screen, its normal position is centered there. A
minimized window counts with the placement before.

**Visible in any case.** A saved placement is used only if the whole window, with title bar and
borders, is inside the working area of one screen; 8 device-independent pixels of tolerance cover the
invisible borders of windows snapped to the edge. Otherwise the default is used: the main window
centered on the primary screen, the live score centered on the screen of the main window (ADR-0022).
A maximized window only needs its screen to exist. This is checked before the window is shown and
again afterwards, when the size of the frame and the scaling of the screen are reliable. Default
placements are made smaller if they do not fit the screen.

**Not in the file:**

- filters, search texts and the last page: the PC is shared, they would confuse the next user;
- the venue and the defaults of a new report: they come from the database (Q42, Q86);
- the warning limits (Q65) and the log limits (ADR-0005): they cannot be changed in the app and stay
  separate items of the roadmap.

## Consequences

- New preferences only need a property in `AppSettings`; unknown and missing ones in the file are
  ignored, so no versioning is needed.
- Edits of the file while the app is running are overwritten when it is closed.
- If the app runs twice, the instance closed last wins.
- Screens are recognized by their place on the desktop, not by the device: after rearranging the
  screens a window may open on another one, but it is always visible.
- On Wayland an app cannot place its windows; there the system decides on the position.
