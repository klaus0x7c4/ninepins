# 0018. About page, third-party list and version display

- Status: Accepted
- Date: 2026-11-05

## Context

Users report errors and wishes by sending screenshots. Without a visible version number the
developer has to ask back which version was used. The app also has to show its own license and
the licenses of the shipped third-party components (ADR-0010: MIT for NinePins, LGPL-2.1 for
NHibernate, Apache-2.0 notices, SIL OFL for the embedded fonts of ADR-0016), and it needs a place
for information that helps with support (where the database and the log files are).

## Decision

**Version everywhere.** The version is taken from the `AssemblyInformationalVersion` of the
desktop assembly (SemVer; the .NET SDK appends the git commit as `+<hash>`). It is shown as
*NinePins 0.4.0-dev (7f561d0)* (short commit hash):

- in a **footer bar at the bottom left of every page**, so every screenshot shows it; clicking it
  opens the about page,
- in **every error message box** (below the message, with date and time), and at the top of the
  details that *Copy details* puts on the clipboard, together with the support information. The details are
  complete and may contain names (file paths, entered values), so the message box asks to send them by e-mail only.

**About page.** A page of its own (*About NinePins*, not a section inside the settings, because
the list of components is long). It is opened from the settings page (section *About NinePins*
with version and license) and from the version in the footer; *Back* returns to the page it was
opened from. Content:

- program name, short description, logo,
- version with commit and build date,
- author(s), copyright (as in `LICENSE.txt`), license (MIT) with the full license text,
- project page – the line is only shown once a URL exists,
- **support information**: .NET runtime, operating system, UI language and regional format,
  database schema version (latest migration), data folder and log folder, each with *Open*; a
  *Copy* button puts the version (with build date), runtime, operating system, languages and schema
  version on the clipboard – the same lines as at the top of the error details; not the folders,
  their paths contain the user name,
- **third-party components** (libraries, fonts and the .NET runtime): name, kind, version, license, link to the
  project page; clicking the license shows its full text.

**Third-party list as embedded JSON.** The list is an embedded resource
`Assets/ThirdPartyLicenses/ThirdPartyComponents.json` in the desktop project, read by
`Infrastructure/EmbeddedLicenses`; the license texts are embedded files in the same folder
(the same files are shipped as `THIRD-PARTY-NOTICES.txt`). One entry stands for one component
(project and version); `packages` lists its NuGet packages as `Id/Version`, as they appear in the
restore result `project.assets.json`:

```json
[
  {
    "name": "NHibernate",
    "kind": "Library",
    "version": "5.7.0",
    "license": "LGPL-2.1-only",
    "url": "https://nhibernate.info",
    "licenseFile": "LGPL-2.1.txt",
    "packages": [ "NHibernate/5.7.0" ]
  }
]
```

`kind` is `Library`, `Font` or `Runtime` (localized in the UI); fonts and the runtime have no packages.
The .NET runtime (part of the self-contained packages, ADR-0025) has no `version` in the file; the app
shows the version it runs on, the notices file the one that is shipped. The list contains every
shipped component, including transitive packages (e.g. the dependencies of NHibernate); test-only
packages and the Debug-only diagnostics package are not shipped and not listed. Unit tests check
that

- the packages of all entries are exactly the shipped packages: every package reachable from the
  package and project references of the desktop project in `build/obj/NinePins.Desktop/project.assets.json`
  that contains runtime or native files (build tools and meta packages are not shipped),
- every package of an entry has the version of the entry,
- every referenced license file is embedded and every embedded license file is used,

so the list cannot silently fall behind. License texts that only differ in the copyright line are
kept per project (MIT, BSD); license texts without one are shared (`Apache-2.0.txt`,
`LGPL-2.1.txt`). The list is maintained by hand, not generated (Q80).

**License text as a page.** Clicking a license opens a page *License: <component>* with the
full text (*Back* returns to the about page) instead of a message box: license texts are long (the
LGPL has 26 KB) and need the whole window.

## Consequences

- Screenshots and copied error details always identify the version; fewer questions back.
- The version follows Semantic Versioning, maintained in `Directory.Build.props`
  (`VersionPrefix`, `VersionSuffix`); `0.<milestone>.<patch>` before 1.0, `-dev` for local builds,
  `-beta.N` for test versions (Q79).
- Adding or updating a package requires updating the JSON file (enforced by the test) until it is
  generated.
- The footer takes one line of height on every page.
