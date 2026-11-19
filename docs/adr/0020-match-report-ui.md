# 0020. Match report UI: report page, immediate saving, result entry and dialogs

- Status: Accepted
- Date: 2026-11-15

## Context

M5 builds the workflow the app exists for: create a match report, enter the line-up and the
results, finish it. ADR-0016 fixed the frame (start tiles, navigation inside the main window,
automatic save, message box overlay) for the master data; the match report differs from a master
data form: it is long, it is filled in over two or more hours in any order, the users watch the
score while entering, and the player selection is the first dialog that returns a result. The
questions Q84–Q94 were decided with the clickable mockup
[docs/design/m5-mockup.html](../design/m5-mockup.html) (invented data), which is the reference for
the layout and look of M5, in the visual design of ADR-0016.

## Decision

**Start page and list of reports.** The tiles *New match report* and *Continue match report* are
active. Below the tiles the start page lists the last five reports, the reports in progress first.
*Continue match report* always opens the page *Match reports*: the reports in progress on top
(each with *Delete*), below them the finished and aborted reports, newest first, with a search
(team, league, date) and a season filter (default: the current season) (Q91).

**New report with defaults.** Only league, host, guest and date are needed; league and host are
taken from the last report, match day = last match day of the league + 1, the match type from
the league (`League.MatchType`), game system and players per team from the league with a link
*Change* (fixed after creation, Q86). After *Create* the report opens in the line-up.

**One page per report with four numbered areas.** The report page has a score bar and tabs for
the areas *1 Game* (header data, venue), *2 Line-up*, *3 Results* and *4 Finish* (checklist,
team captains, remarks, check and finish). The areas can be edited in any order. A tab shows a
badge with its state (e.g. *24/32*, *1 error*, *2 open*); a finished area shows a check mark
instead of its number. A position left empty on purpose keeps the line-up without a check mark
(Q84).

**Score bar.** Always visible above the tabs: the team names, in the middle the match points
large (100/200 throws: the total pins), per team the total pins and set points in large figures,
and the pin difference "+ 45 Kegel −" with the plus on the side of the leading team (host left).
The difference compares only the sets entered on both sides, so a side entered faster does not
seem to lead. No green/red coloring: red already marks input errors, and red-green color
blindness is common among the users (Q84).

**Every change is saved immediately.** There is no *Save* button and no "save on leaving" as in
the master data: every accepted change (a field, a player, a lane result, a check box) is stored
at once in a short session of its own (ADR-0014), so a crash or a closed window loses at most the
field being typed. Values the model rejects (e.g. total < full pins, `ValidationError`) and a lane
with only some of its three values stay in the view model, marked at the field, and are not
stored; leaving the report with such input asks *Correct* or *Discard* (as in ADR-0016).

**Result entry.** One card per duel (120 throws) or pairing (100/200 throws): host left, guest
right, the sets as rows – *1. Satz* … in the 120 system, *Bahn 1* … in the 100/200 systems,
numbered in playing order (Q93). Columns: full pins, total pins, misses (entered), clearing pins
and set points (calculated). The rows of both sides are always on the same height: player and
substitute share one header line ("A / B"), and both sides share the row heights of one grid
(e.g. one `Grid` per card or a `SharedSizeGroup`). Errors are marked red at the cell, unusual
values yellow, with the text below the table. No order is prescribed: Enter jumps to the next
field, ↑/↓ change the set, the scoring is updated from any partial state (Q84). *Did not play*
enters 0 / 0 / 0 on every lane of a named player (Q57).

**Line-up.** Positions can be filled at any time, also during the match; a result needs a player
on its position (Q85). The player selection is a dialog (below) listing the players with a playing
right in the league, stand-ins from other teams of the club with `[E]` / `[OE]`, and – after a
search of at least two letters – all other players, which only gives a warning. For a substitute
the dialog offers an optional *from throw* and appends "B für A ab Wurf N." to the remarks
(Q88).

**Finishing, aborting, deleting.** The area *Finish* lists what is missing (Q61) and the
warnings; a click on an entry jumps to the field. Missing data prevent finishing; warnings only
have to be confirmed. If only the end time is missing, *Finish* offers the current time (Q87,
Q90). A finished or aborted report is read-only and shows *Reopen* (Q94). *Delete* (only in
progress, Q69) and *Abort match* ask for confirmation; the delete message says that it cannot be
undone.

**Dialogs with a result.** The overlay of `IDialogService` (ADR-0016) is generalized from message
boxes to dialog view models with a result: `DialogViewModel<TResult>` completes a task with the
result when it is closed, the `ViewLocator` resolves its view, and `MessageBoxViewModel` becomes
one of them. View models still depend only on `IDialogService` and stay testable with a fake. The
player selection is the first such dialog.

## Consequences

- The users see the score and the effect of every entry at once and never have to think about
  saving; nothing typed into a stored field is lost.
- Many small transactions while entering results; with SQLite on a single PC this is cheap, but
  the view models must not write on every keystroke (store on leaving the field or on a complete,
  valid value).
- Invalid or incomplete input lives only in the view model; the report page needs the same "may
  the page be left" hook as the master data forms.
- The label of a lane depends on the game system (*Satz* / *Bahn*); whether it comes from
  `GameSystemRules` or from the report layout is decided when it is implemented (Q93).
- New domain work for M5: `League.MatchType` and the state `Aborted` (with migrations).
- `DialogViewModel<TResult>` replaces the special handling of the message box and is reused by
  later dialogs (e.g. choosing a report or a layout).
