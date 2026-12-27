# 0007. PDF generation with QuestPDF

- Status: Superseded by [0023](0023-documents-as-xlsx-templates-with-officeimo.md)
- Date: 2026-10-09

## Context

Match reports must be saved as PDF. Several report layouts must be possible and exchangeable
(the app ships one default layout; users only select a layout, they do not edit it).
HTML is not a requirement. The project is non-commercial.

Options:
1. **QuestPDF** – layouts are written in C# with a fluent API; pure .NET + bundled Skia, works on
  Windows and Linux; precise table layouts, very good output quality; small footprint.
  License: free *Community* license for individuals, non-profits, open-source projects and
  companies below USD 1M annual revenue – fits this project.
2. HTML templates (Scriban/Fluid) + headless Chromium (PuppeteerSharp/Playwright) – layouts
  editable without compiling, but ships/downloads a browser (~150 MB) and is harder to run reliably
  on user PCs.
3. HTML + pure .NET HTML-to-PDF converter – limited CSS support, the dense report table layout is
  hard to get right.

## Decision

**QuestPDF**. A report layout is a class implementing a small interface
(e.g. `IMatchReportLayout`) that renders a read-only **report view model** (all values already
calculated). Layouts are discovered via DI; the user selects one.

The report is rendered with an explicit culture (texts and formats) that is passed in when the
report is created; default `de-DE`, independent of UI language and regional settings (Q41).

## Consequences

- Layouts require C# code; non-developers cannot create layouts. Acceptable for now
  (layout editing is out of scope).
- Layouts can later be shipped as separate assemblies (plugins) if needed.
- The calculation logic stays independent of the layout; the same report view model can also feed
  the on-screen preview.
- If the project becomes commercial later, the license must be re-evaluated.
