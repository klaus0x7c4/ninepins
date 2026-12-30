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
| Windows setup | later | Inno Setup, per user without administrator rights; uninstalling keeps the data |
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

**Release.** Pushing a tag `v<version>` (e.g. `v0.6.6-beta.1`) builds both platforms on GitHub and
creates a **draft** release marked as pre-release; the maintainer publishes it. The build fails if
the tag does not match `VersionPrefix`. Started by hand, the workflow only builds the packages.

**Beta, not preview.** Test versions are called `-beta.N` (Q79): the word is known to the users and
says that the program can be used but may still have errors.

## Consequences

- Local and GitHub packages come from the same code; the workflow stays small.
- An update by hand takes several steps. Whoever unpacks a new version into a new folder starts without
  data until the takeover in the first-time setup exists; `portable.txt` and the README have to
  explain the update.
- The packages are not signed: Windows SmartScreen warns on the first start. To be explained in the README.
- The Linux package needs libraries of the system that desktop installations usually have (ICU, X11,
  fontconfig). If ICU or X11 libraries are missing, the app ends without a window; the README names them,
  the `.deb` declares them as dependencies.
- If `WAYLAND_DISPLAY` is set, the app uses Wayland without falling back to X11. In WSL it crashed on
  start because the compositor lacks `xdg_wm_base` version 3. On a real desktop it starts with Wayland
  (Pop!_OS 26.04) and with X11 (Ubuntu 26.04 with Xfce), tried on 2026-12-29.
