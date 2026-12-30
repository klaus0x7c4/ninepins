# 0023. Documents as xlsx templates filled with OfficeIMO

- Status: Accepted
- Date: 2026-12-17
- Supersedes [0007](0007-pdf-generation-with-questpdf.md)

## Context

M6 produces the documents of a match: the match report, the line-up sheet (*Mannschaftsaufstellung*,
Q120–Q124) and the tally sheet (*Abrechnungsblatt*, Q85). ADR-0007 chose QuestPDF for PDFs with one
C# class per layout. Q113 (how a report is submitted) changed the main output:

- The **TKV results service** imports match reports only as **xls/xlsx**, read cell by cell from the
  sheet `DKB` (the layout of the Excel report). How the file is produced is not regulated; formulas
  and macros are not needed (TKV support, 2026-11/12). Reports uploaded by teams and downloaded from
  the service contain only the sheet `DKB` with values: no formulas, no macros, no pictures.
- The **DKBC** leagues use Sportwinner (DKBC SpO C 1.6.3); its results service is unknown. Left out
  for now.
- A PDF is only needed to print (signatures, the line-up sheet before the match, the tally sheet) and
  to archive; it is not submitted.

A spike (branch `spike/officeimo`, `spikes/OfficeImo/README.md`) tested
[OfficeIMO](https://github.com/EvotecIT/OfficeIMO) 3.6.2 (MIT; depends only on the Open XML SDK, MIT;
no native libraries): it loads the TKV template (also the old `.xlt`), writes values into `DKB`
(Excel opens the file unchanged in layout), recalculates the template's formulas like Excel, and
renders the sheet as PDF nearly identical to Excel's own PDF export. The DKBC line-up form (xlsx)
rendered just as well.

Options:
1. QuestPDF for the PDFs plus a second library for the xlsx – every layout exists twice (C# for
   print, cells for upload), print and upload can differ.
2. Fill the xlsx and convert it with LibreOffice/Excel in the background – an additional program on
   the PC, which the app should replace.
3. **xlsx templates filled with OfficeIMO, the same workbook rendered as PDF with OfficeIMO.**

Update 2026-12-23: the spike was moved to OfficeIMO 4.0.1 with the same results. 4.0 no longer depends on
the Open XML SDK; the only transitive package is `OfficeIMO.Core` (MIT).

Update 2026-12-23 (Q126, Q127): NinePins gets a match report of its own for every supported competition;
association reports such as the TKV's are additional.

Update 2026-12-23 (first NinePins report): this report is a PDF only, so its decimal numbers, dates and times are
written as German text at once; replacing them after saving is only needed for the association reports. The PDF is
written to `documents` in the data folder (ADR-0019) and opened in the PDF program of the PC; NinePins has no
preview and no print function of its own. The cell addresses follow the sheet `DKB` of the TKV report,
except for the match number and match day, which have a header row of their own (`P7`, `V7`).

Update 2026-12-23 (4 players): the NinePins report has one template per game system, not per team size. As in the
TKV report, the rows of the positions 5 and 6 are hidden for 4 players, so the cell addresses stay the same; the
remarks get the free space. The NinePins version is printed at the bottom of the page. The document properties
contain the title, the host team as author, match type and league, and the version as keywords (OfficeIMO cannot
set the creator application); no names of persons.

Update 2026-12-23 (PDF/A): the NinePins report is rendered as **PDF/A-2u** (`PdfCreateOptions.PdfA`), as it is also
meant for archiving; samples were validated with veraPDF 1.30.4. If OfficeIMO refuses it, e.g. because a font cannot
be embedded, the plain PDF is saved and the reason is logged. Some PDF programs open PDF/A read-only and show a
notice (accepted).

Update 2026-12-27 (fonts): the app ships **Liberation Sans and Liberation Serif** 2.1.5 (regular, bold; OFL-1.1) for the
PDFs; they have the same character widths as Arial and Times New Roman. They are registered under the names used in
the template ("Arial", "Times New Roman"), so the template stays unchanged and Excel shows it with the real fonts,
and also as OfficeIMO's default fonts: with the names alone, OfficeIMO still embedded a system font as well. Before,
a PC without Arial and Times New Roman (tried on Ubuntu) got the wider DejaVu and a smaller table. Reports with 4 and
6 players were byte-identical on Windows and Ubuntu and valid PDF/A-2u (veraPDF 1.30.4). Characters
missing in Liberation, e.g. emoji in the remarks, still come from the fonts of the PC. The PDF names the embedded fonts
"Arial" and "Times New Roman".

Update 2026-12-27 (100/200 throws): both game systems share the template `MatchReport.TotalPins.xlsx`: the 120-throw
template with the same rows, without everything about SP, MP and team total points (Q130). The result columns and *Pz*
share the free width, so the placement is in `K`/`Y` instead of `L`/`Z`; all other cell addresses stay the same.

Update 2026-12-27 (tally sheet): the template `TallySheet.xlsx` is made from the sheet of the Excel tool (Q131): formulas and
placeholders removed, single instead of double borders (the PDF renderer draws double ones over the text). `MatchDocument` has
what all documents share (fonts, PDF/A, file name, properties), `MatchDocumentOpener` saves and opens them.

Update 2026-12-28 (line-up sheet): the template `LineUpSheet.xlsx` is new, based on the TKV and DKBC forms (Q122, Q132). The rows of
the positions 5 and 6 are hidden for 4 players; long texts shrink to fit by the cell format of the template.

Update 2026-12-28 (OfficeIMO 4.1.0): the `Culture` option of the PDF export now applies to cell values (tried in the spike), so
the association reports do not need their decimal numbers replaced by text after saving the xlsx. No code changes were
needed; the PDFs of the three documents look the same as with 4.0.1.

Update 2026-12-29 (ReadyToRun): the first PDF after the start is slow because about 10,000 methods, mostly of OfficeIMO, are
compiled when they run first (JIT, about 80 % of the time), not because of the size of the DLLs. Publishing for a platform
(`dotnet publish -r …`) therefore uses `PublishReadyToRun`: first PDF 0.5 s instead of 1.2 s, start of the app 1.5 s
instead of 2.3 s on the development PC; the published files are about 70 MB larger.
Opening a match report also renders an empty template once in the background with low priority
(`MatchDocumentOpener.Prepare`), which leaves about 0.1 s for the first PDF of the user. Until the PDF program is expected
to be open, the button shows the progress.

Update 2026-12-29 (printing): NinePins prints the documents itself with `OfficeIMO.Printing` 4.1.0 (MIT, with `OfficeIMO.Xps`;
no native libraries; Windows queues, CUPS on Linux). A dialog asks for the printer and, for the match report, the number of
copies, and still offers *Open as PDF* (Q135); finishing a report shows it instead of opening the PDF (Q90). There is still
no preview. Tried in the spike (branch `spike/officeimo`, `spikes/Printing.cs`):
- The PDF is printed from memory, not from `documents`, where it may be open in the PDF program and locked.
- Set explicitly: A4, no margin and actual size, because by default the library adds a margin of 18 pt and shrinks the page;
  single-sided, because the duplex setting of the printer would put the slips of the tally sheet back to back.
- Closing NinePins waits until the running print jobs are sent, at most one minute; it stays open if one fails.
- Printers that write a file (*Microsoft Print to PDF*) are hidden, as the dialog offers the PDF itself.
- The match report and the tally sheet were printed on paper on Windows (one copy, sent as an image). Printing on Linux
  (CUPS) works as well, but the printer has to be switched on already. Several copies were printed on paper as well.

Update 2026-12-30 (default font of the templates): the default font of a workbook (first font in `styles.xml`) must be
**Arial**, even if no cell uses it: the column widths depend on it. `TallySheet.xlsx` had Aptos Narrow, so on Linux the
columns got wider and the tally sheet needed twice the pages. With Arial 10 it looks the same as before on Windows, and
the PDFs are byte-identical on Windows and Ubuntu.

## Decision

Option 3. Every document is an **xlsx template** shipped with the app and **filled with OfficeIMO**
(`OfficeIMO.Excel`); the PDF is rendered from the filled workbook (`OfficeIMO.Excel.Pdf`).

- **NinePins match report:** always available, for every supported game system and number of players;
  templates of NinePins' own, based on the TKV report, no association logo. Offered as **PDF only**: an
  edited xlsx would differ from the data in NinePins, and corrections are made by reopening the report.
  The template is an xlsx like all others, so an xlsx export can be added later if users need it.
- **Association reports** are additional and offered as xlsx only where the association requires it. If
  there is one for the match, finishing opens it, otherwise the NinePins report.
- **TKV match report (association report):** templates for 4 and 6 players (120 throws), made from report files uploaded to
  the TKV results service and emptied (all values and document properties with personal data removed;
  `docs/resources/` stays the only place of the originals). The filled workbook is saved as the
  **upload file (xlsx)**; its PDF is the print copy. The 100-throw report follows when a sample is
  available.
- **Line-up sheet:** one template of NinePins' own (Q122), no logo (Q124). **Tally sheet:** a template
  of its own as well.
- **Values only:** NinePins writes every data cell itself – the values it calculated (SP, MP,
  placement, table points, …) and blanks for empty positions. Templates contain no formulas and no
  macros. A cell that held a formula is cleared first (`Value(...)` keeps an existing formula).
- **Cell format as in the uploaded files:** numbers as numbers, date and times as Excel date numbers,
  the player ID as a number; the cell addresses of the uploaded files are reproduced exactly and
  pinned by tests. Exception: a lost duel is written as MP `0`; the uploaded files contain `0.001`
  (team sum e.g. `1.003`), taken as an artifact of the file they were made with (accepted risk).
- **One class per document** maps a read-only view model (all values calculated, explicit culture
  `de-DE`, Q41) to cell addresses; templates are embedded resources.
- **Upload:** manual for now – NinePins saves the xlsx and opens the upload page of the results
  service. Accepted risk (product owner, 2026-12-17): the service's acceptance of the generated files
  is verified by a real upload, not in advance.

## Consequences

- One layout per document, edited in Excel or LibreOffice instead of C#; print and upload file always
  match.
- QuestPDF is not used (it was never added as a package); its entry in the license table of ADR-0010
  is obsolete. OfficeIMO goes into `ThirdPartyComponents.json` (ADR-0018).
- Decimal numbers in cells are printed with a comma if the `Culture` option of the PDF export is set to `de-DE`
  (since 4.1.0, [OfficeIMO #4699](https://github.com/EvotecIT/OfficeIMO/issues/4699)); needed for the association reports, as
  their cells contain numbers.
- OfficeIMO is a large, young API (4.x, breaking changes in 3.6, 4.0 and 4.1): the version is pinned in `Directory.Packages.props`, the used
  functions are covered by tests (cell values of the filled templates, PDF rendering does not throw);
  updates are checked against these tests.
- Printing succeeds as soon as the print queue has accepted the job: NinePins does not notice a printer that is switched off
  or out of paper, so the button says *Sent to the printer*. After an update of `OfficeIMO.Printing` print once on paper.
- The TKV template changes with the association's rules (template date in the sheet, e.g.
  "SZ- 01.08.2026"): a new version means an updated template file and checked cell addresses.
- DKBC/Sportwinner and a direct upload or API of the TKV results service (offered by the TKV support
  for CSV/XML/JSON) are later steps.
