# 0019. Portable mode and location of the data folder

- Status: Accepted
- Date: 2026-11-15

## Context

The database and the log files are stored in the per-user folder `<LocalApplicationData>/NinePins/`
(ADR-0004, ADR-0005). That fits the installed app on the PC of the bowling alley, but not

- running the app from a folder or a USB stick without leaving data on the PC, and moving the app
  together with its data,
- development: every start from the IDE worked on the developer's real database, which had to be
  backed up before trying something out.

The feature was requested on the side; it was not part of a milestone (Q83).

## Decision

**The data folder is decided once at start**, in this order (`AppPaths.Detect`):

| # | Condition | Data folder | Mode |
|---|---|---|---|
| 1 | The environment variable `NINEPINS_DATA_DIR` is set and not blank | its value; a relative path is relative to the folder of the `portable.txt` that was found (see 2), without one to the program folder | portable |
| 2 | A file `portable.txt` is in the program folder or, if not there, in its parent folder | `NinePinsData` next to the `portable.txt` that was found | portable |
| 3 | otherwise | `<LocalApplicationData>/NinePins/` | standard |

- The program folder is `AppContext.BaseDirectory`. The content of `portable.txt` is not read, an
  empty file is enough. On Linux the file name is case-sensitive.
- The parent folder is searched because the portable packages have the program in `app/`, and
  `portable.txt` and the data next to it, so that an update can replace `app/` (added 2026-12-29, ADR-0025).
  For the same reason a relative path of the variable starts at the `portable.txt`: `data` must not end
  up in `app/` (changed 2026-12-31).
- The layout inside the data folder is the same in every mode: `ninepins.db`, `settings.json`
  (ADR-0024), `logs/`, `documents/` (PDFs, ADR-0023) and `backups/` (database before a schema upgrade,
  ADR-0014). Everything stored later belongs into the data folder as well, so that
  nothing is written to the user profile in portable mode.
- The data of one mode is not moved or copied to another mode. Switching the mode means working
  with another database; whoever wants to take the data along copies the folder.

**Visible reason.** At start the app logs whether the portable mode is on, why (variable or file)
and the data folder. The about page shows the mode with its reason (*Data storage*) above the data
and the log folder; the copied support information and the details of an error message get the
line `Data storage: default | portable (portable.txt) | portable (NINEPINS_DATA_DIR)` – without
the folder, which may contain the user name (ADR-0018).

**No start without the data folder.** Before the database is opened, the app creates the data
and the log folder and writes a test file (an existing folder on a read-only medium is only
noticed when writing). If that fails – in any mode – the startup error window names the folder,
in portable mode also the reason why this folder is used, and the app ends when the window is
closed. There is deliberately **no fallback** to the per-user folder: the app would silently work
with another database, and match reports would seem to be lost.

**Development.** `src/NinePins.Desktop/Properties/launchSettings.json` sets
`NINEPINS_DATA_DIR=../../../data`, i.e. `build/data/` in the repository (git-ignored), for
`dotnet run` and the IDEs. The folder survives a rebuild, but not deleting `build/`. Starting the
built executable directly does not read the launch settings and uses the standard mode, unless
the variable is set or a `portable.txt` is put next to it (or one folder above).

## Consequences

- The app can be carried around with its data; development no longer touches the real database.
- `AppPaths` stays the only place that knows the folders; code must not use
  `Environment.SpecialFolder` paths for application data itself.
- A portable folder that is not writable (e.g. below `Program Files`, read-only medium) stops the
  app with a message instead of falling back – whoever sets up the portable mode has to choose a
  writable place.
- If the data folder cannot be created, the reason is usually not in a log file either, because
  the log files live in the same folder; the message on screen has to be enough.
- The environment variable also applies to an installed app if it is set system-wide; the about
  page and the log show that.
