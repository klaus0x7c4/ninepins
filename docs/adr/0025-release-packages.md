# 0025. Release packages and release process

- Status: Accepted
- Date: 2026-12-29

## Context

NinePins is ready for a first public beta, but there is no way to build a package yet: no script, no
CI, no download. The users are mostly not computer-savvy (vision.md), and a `dotnet publish` folder has
about 260 files next to the executable. NHibernate (LGPL) has to stay a separate, replaceable DLL
(ADR-0010), so everything in one executable is not possible. The packages have to be buildable on the
developer's PC as well as on GitHub.

## Decision

**Packages.** One self-contained publish per platform; every package of the platform is made from it.

| Package | When | Form |
|---|---|---|
| Windows portable | first beta | `NinePins-<version>-win-x64-portable.zip` |
| Linux portable | first beta | `NinePins-<version>-linux-x64-portable.tar.gz` |
| Checksums | first beta | `SHA256SUMS.txt` |
| Windows setup | after the first beta | `NinePins-<version>-win-x64-setup.exe`: Inno Setup, per user without administrator rights; uninstalling keeps the data |
| Linux package | later | `.deb` with menu entry and icon |

ARM only if somebody needs it (native SQLite library to be checked); macOS is not planned.

**Layout of the portable packages.** The user sees only a few entries and starts the obvious one:

```
NinePins/
  NinePins.exe      start program (Linux: NinePins)
  portable.txt      switches the portable mode on; its text is a short manual (German/English)
  app/              publish output with LICENSE.txt, THIRD-PARTY-NOTICES.txt and without debug symbols and XML documentation
  NinePinsData/     created on the first start
```

- The folder in the archive is always `NinePins`, the version is only in the name of the archive.
- The start program is the regular .NET app host with the path `app/NinePins.Desktop.dll`, created with
  the SDK task `CreateAppHost` (target `CreateStartProgram` in `NinePins.Desktop.csproj`, runs after the
  publish of `eng/Release.cs`). Not a link: Windows shortcuts store absolute paths, and
  a symbolic link does not reliably survive unpacking a zip on Windows. The start program was tried
  with the published app on Windows and on Ubuntu (WSL, X11).
- The data folder is **next to** `app/`, not in it, so an update can replace `app/`. For this
  `portable.txt` is also searched in the parent folder of the program folder, and `NinePinsData` is
  created next to the `portable.txt` that was found (extends ADR-0019).

**Third-party notices.** `THIRD-PARTY-NOTICES.txt` is generated when packing and not in git, so there is no
second list to maintain. Sources:

- `ThirdPartyComponents.json` and the license texts next to it (ADR-0018),
- `LICENSE.TXT` and `THIRD-PARTY-NOTICES.TXT` of the .NET runtime package that is shipped
  (`Microsoft.NETCore.App.Runtime.<rid>`), unchanged: a self-contained package contains the runtime, which
  the list did not cover so far.

Content (plain text, English): version of NinePins and its own license, overview of the components (name,
version, license, URL), a note that the LGPL libraries (NHibernate, re-linq EagerFetching) are unmodified,
separate and replaceable DLLs with the links to their source code, then every license text once with the
components it applies to, at the end the texts of the .NET runtime. A missing source stops the packing,
so no package is made without complete notices.

The .NET runtime is also shown in the list of the about page, so that the app and the file agree.

**Update of a portable version.** Close NinePins, then replace `app/` and the start program with those of
the new archive; `NinePinsData` stays. Later the first-time setup offers to take over the data of an
earlier version from a folder the user chooses, which also covers the change from portable to setup.

**One build, two places.** A small C# program in the repository (`eng/Release.cs`, run with `dotnet run`)
tests, publishes and packs for one platform. It is run locally or by GitHub Actions; the workflow only
calls it and contains no build logic of its own. C# instead of a shell script: it runs the same on
Windows and Linux and can set the executable permission in the `tar.gz` on Windows, too. The packages and
`SHA256SUMS.txt` are written to `build/release/`; every platform has its own build output below it
(`--artifacts-path`), so both can be built at the same time.

**Tests.** Every pull request and every push to `main` builds and tests the solution on Windows and Linux
(`.github/workflows/ci.yml`), without packages: an error in the packing is found by building the packages by
hand before the tag. A push to another branch without a pull request starts nothing.

**Release.** Pushing a tag `v<version>` (e.g. `v0.6.6-beta.1`) builds both platforms on GitHub and
creates a **draft** release, a beta marked as pre-release; the maintainer publishes it. Before anything is
built, `eng/Release.cs`, called with the tag instead of the suffix, checks that the tag matches `VersionPrefix`
and that both changelogs have the entry. If the tag already has a release, also a draft, no second one is
created: after moving a tag, the maintainer deletes the outdated draft and re-runs the failed job of the
new run. A run of the tag before it was moved cannot create a release any more.
Started by hand, the workflow (`.github/workflows/release.yml`) only builds the packages, to be downloaded
from the run; a tag can be entered to try its checks before it is set. Both platforms are built one
after the other on one Windows runner, as on the developer's PC, so `SHA256SUMS.txt` contains both.

**Beta, not preview.** Test versions are called `-beta.N` (Q79): the word is known to the users and
says that the program can be used but may still have errors.

**Changelog.** `CHANGELOG.md` (English) and `CHANGELOG.de.md` (German) in the root folder, with the same
versions and the same items, newest version on top.

- Only published versions get an entry. It is written for the release from the commits since the tag it is
  compared with; there is no "Unreleased" section. A version number that was set in the code but never
  published has no entry, its changes are part of the next published version.
- A beta lists the changes since the last published version, beta or final. A final version lists all
  changes since the last *final* version, so it sums up its betas, whose entries stay; errors that only
  existed in a beta are left out there. The first beta and the first final version contain a short
  overview of the functions instead.

  | Entry | Changes since |
  |---|---|
  | 2.0.0 | 1.0.0 |
  | 2.0.0-beta.2 | 2.0.0-beta.1 |
  | 2.0.0-beta.1 | 1.0.0 |

- Written for the team captains: only what they notice in the program, with the terms of the UI. No
  refactoring, tests or build changes.
- Heading: version and date, `## 0.6.6-beta.1 – 2026-12-30`, in German `## 0.6.6-beta.1 – 30.12.2026`.
- Sections in this order, empty ones are left out: *Please note* (*Bitte beachten*; the user has to know
  or do something, e.g. the older version cannot open the database afterwards), *New* (*Neu*), *Changed*
  (*Geändert*), *Fixed* (*Behoben*).
- The entry is committed before the tag is set. The release build of a tag fails if the entry is missing
  in one of the files; local packages are built without it.
- The text of the GitHub release is taken from both files, German first, then English, each with direct links to
  the packages above it, because GitHub lists the files only at the end, together with the source code.
  Every item is one line, because GitHub may show line breaks in the text of a release.
- Entries of published versions only get corrections of the wording. A withdrawn version stays in the
  changelog, marked as withdrawn (*zurückgezogen*), and its number is not used again.

**Versions in the installers.** The version is always `<prefix>-beta.N` or `<prefix>`; a final
version may follow its betas with the same number. `eng/Release.cs` converts it for the installers,
because neither format sorts a beta before its final version by itself:

| Version | `.deb` | Windows setup (comparison only) |
|---|---|---|
| 0.6.6-beta.1 | `0.6.6~beta.1` | 0.6.6.1 |
| 0.6.6-beta.2 | `0.6.6~beta.2` | 0.6.6.2 |
| 0.6.6 | `0.6.6` | 0.6.6.65535 |

- `.deb`: `~` sorts before the end of the version (checked with `dpkg --compare-versions`); with `-` the
  beta would be newer than the final version.
- Setup: the `AppId` never changes, so an installed version is updated in place. The setup stores the
  comparison number and warns if a newer version is installed.
- Setup: all program files get `ignoreversion`. All betas of a version have the same file version
  (0.6.6.0), and Inno Setup would keep the old files.
- No build number (e.g. `github.run_number`) as fourth part: the commit in the version already identifies
  the build, local packages would have no number, and a new workflow counts from 1 again.
- Therefore `eng/Release.cs` only accepts `beta.<number>` or nothing as the suffix.
- Tested on 2027-01-01: update from beta to beta, from beta to final, and installing an older version (a silent
  setup refuses it, otherwise the user decides).

**Folders of the `.deb` (later).** A `.deb` installs to fixed folders for the whole PC and needs
administrator rights:

```
/opt/ninepins/                             publish output
/usr/bin/ninepins                          symbolic link to the program
/usr/share/applications/ninepins.desktop   menu entry
/usr/share/icons/hicolor/…/ninepins.png    icon
```

- `/opt` is the place for self-contained programs that do not belong to the distribution; `/usr/lib` is
  for the packages of the distribution, `/usr/local` must not be used by packages.
- The package contains no `portable.txt`: the data folder would be in `/opt`, where users cannot write, and
  the app would not start (ADR-0019). The data is in the per-user folder `~/.local/share/NinePins` and
  stays when the package is updated or removed.
- Without administrator rights the portable package is used. AppImage and Flatpak only if somebody needs
  them.
- To be tested when the package is built: start by the menu entry and by the symbolic link.

**Windows setup.** `eng/Setup.iss`, compiled by `eng/Release.cs win-x64` from the same publish output as the portable
package. Needs Inno Setup 6, which the Windows runners of GitHub contain; without it nothing is built, except with
`--no-setup` (only the portable package, not possible for a tag). It installs to
`%LocalAppData%\Programs\NinePins`, its default folder without administrator rights.

- The setup does not ask for the folder. It creates a start menu entry for the current account; the
  desktop icon is optional.
- Not the program files folder: every installation and update would need administrator rights.
- No `portable.txt`, as in the `.deb`: the data stays in `%LocalAppData%\NinePins`, separate from the program.
- If NinePins is running, the setup closes it regularly, so it saves its changes (asks before, except with `/SILENT`).
  The uninstaller cannot do that and would remove files the program still needs, so it asks the user to close NinePins.
- Files that a newer version no longer contains stay until NinePins is uninstalled; .NET does not load them.

Why Inno Setup: a familiar wizard, also in German, installs without administrator rights, contains the
uninstaller, needs no change of the app and is free of charge for this project. Alternatives:

| Alternative | Why not |
|---|---|
| NSIS | smaller setups, but update and uninstallation have to be scripted mostly by hand |
| Velopack | brings online updates, but needs a library in the app; installs to `%LocalAppData%\<package id>`, with the id `NinePins` that is the data folder |
| WiX (MSI) | made for company networks; MSI compares only three numbers, so all betas of a version are equal |
| MSIX | can only be installed with a trusted certificate, the packages are not signed |

**Update from the app (later).** The app can look for a newer version on GitHub, started by the user or, as
an option that is off by default, when the app starts (Q137).

1. The app asks GitHub for the published versions. Betas are only offered if a beta is installed.
2. It shows the version and its changelog; nothing happens without the confirmation of the user, so that no
   running match is disturbed.
3. It downloads the setup and checks it against `SHA256SUMS.txt`.
4. It starts the setup with `/SILENT` and closes regularly. The setup replaces the files and starts NinePins
   again.

- Only the version installed with the Windows setup updates itself. The portable packages and the `.deb`
  show the newer version and open the download page.
- Without internet the check on start shows nothing; only a check started by the user reports the error.
- To be tested when it is built: the setup waits until the app has ended.

## Consequences

- Local and GitHub packages come from the same code; the workflow stays small.
- An update by hand takes several steps. Whoever unpacks a new version into a new folder starts without
  data until the takeover in the first-time setup exists, and so does whoever changes to
  the setup; `portable.txt` and the README have to explain the update, the README also the change.
- The packages are not signed: Windows SmartScreen warns on the first start. To be explained in the README.
- The Linux package needs libraries of the system that desktop installations usually have (ICU, X11,
  fontconfig). If ICU or X11 libraries are missing, the app ends without a window; the README names them,
  the `.deb` declares them as dependencies.
- If `WAYLAND_DISPLAY` is set, the app uses Wayland without falling back to X11. In WSL it crashed on
  start because the compositor lacks `xdg_wm_base` version 3. On a real desktop it starts with Wayland
  (Pop!_OS 26.04) and with X11 (Ubuntu 26.04 with Xfce), tried on 2026-12-29.
