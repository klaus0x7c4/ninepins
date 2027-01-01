---
name: check-documents
description: Create the PDFs of NinePins (match report, tally sheet, line-up sheet) with sample data, look at them as images and validate them as PDF/A. Use after changing anything in src/NinePins.Desktop/Documents (templates, cell mapping, fonts), after an OfficeIMO update, and when the user wants to see a sample PDF ("zeig mir ein Beispiel", "mach den vera test").
---

# Check the documents

```
powershell -NoProfile -ExecutionPolicy Bypass -File .claude/skills/check-documents/check.ps1
```

Writes to `build/samples/`: `<Document>-<GameSystem>-<players>.pdf`, one PNG per page next to it, and the result of
veraPDF (`PASS`/`FAIL` per file, PDF/A-2u). `-SkipVeraPdf` leaves out the validation while working on a layout. The
first run downloads veraPDF into `build/tools/`.

1. To compare a layout, run it before the change and copy the PNGs that matter to the scratchpad; every run empties the folder.
2. Read the PNGs of the documents that changed. Look for cut off or overlapping texts, missing borders, wrong alignment
   and extra pages. A change of a shared template or of the fonts concerns every game system.
3. Show the user the path of the PDF. What it looks like on paper, only the user can check.

A new document or a special case (e.g. a longer name, an association's report) is added to
`test/NinePins.Tests/Desktop/SampleDocuments.cs`, not to a temporary test. Invented data only.
