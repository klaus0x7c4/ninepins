# 0010. MIT license

- Status: Accepted
- Date: 2026-10-12

## Context

NinePins is a non-commercial open-source project. It is meant to be used free of charge by
bowling clubs, teams and bowling alley operators; there is no intention to earn money with it.
The license must therefore keep the hurdle for users as low as possible and must be compatible
with the licenses of all third-party packages that are shipped with the application:

| Package | License |
|---|---|
| Avalonia, CommunityToolkit.Mvvm, Microsoft.Extensions.* | MIT |
| Serilog (+ sinks), FluentMigrator | Apache-2.0 |
| FluentNHibernate | BSD-3-Clause |
| NHibernate | LGPL-2.1 |
| System.Data.SQLite | Public domain |
| QuestPDF | QuestPDF Community License (free for individuals, non-profits, open-source projects and companies below USD 1M annual revenue; ADR-0007) |

Test-only packages (xUnit, Moq, Microsoft.NET.Test.Sdk) and `AvaloniaUI.DiagnosticsSupport`
(referenced in Debug builds only) are not shipped and do not affect the choice.

Options:
1. **MIT** – permissive, simple, compatible with all packages above. A third party could build a
  closed-source product on top of NinePins.
2. **GPL-3.0** – strong copyleft, derivatives must stay open. The eligibility conditions of the
  QuestPDF Community License are "further restrictions" in the sense of the GPL, so the combination
  would need a linking exception or a different PDF library.
3. **MPL-2.0 / EUPL-1.2** – weak copyleft (changes to NinePins' own files must stay open),
  compatible with QuestPDF and LGPL; EUPL has an official German version.

## Decision

**MIT** (kept from the initial repository setup). Copyleft is not needed for a niche,
non-commercial tool; simplicity and full compatibility with the used packages are more valuable.
If preventing closed-source derivatives becomes important, MPL-2.0 is the preferred alternative.

## Consequences

- No license conflicts with the current packages; new packages must be checked for compatibility
  before they are added.
- Distributed binaries must ship a `THIRD-PARTY-NOTICES.txt` with the license texts of the
  bundled packages (in particular LGPL-2.1 for NHibernate and the Apache-2.0 notices).
- LGPL-2.1 (NHibernate): the NHibernate assembly must stay a separate, replaceable DLL – do not
  merge it into a single-file executable or trim/modify it. ReadyToRun rewrites assemblies, so NHibernate and
  re-linq EagerFetching (LGPL as well) are excluded from it (`PublishReadyToRunExclude`).
- QuestPDF: the Community License terms must be re-checked on updates, since the vendor has
  changed them in the past (see ADR-0007).
