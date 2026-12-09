# Changelog

All notable changes to JobApplicationTracker are documented in this file. Dates use YYYY-MM-DD. The project does not use semantic version numbers yet.

## Unreleased

### Added

- Multi-format import for CSV, TSV, Excel (`.xlsx`), OpenDocument (`.ods`), HTML tables and PDF files.
- Shared tabular readers for delimited text, Excel, OpenDocument, HTML and PDF.
- Portuguese and English header detection for imported tables.
- Unit tests for file import and updated CSV importer tests.
- New packages: ClosedXML, HtmlAgilityPack and PdfPig.

### Changed

- The import button now accepts all supported file types instead of CSV only.
- Career CSV import now uses the shared table importer.
- Imported rows with missing company or role use clear placeholders.
- Rows with invalid dates fall back to other available dates or the current date.
- Imported status notes now say "Imported from file" instead of "Imported from CSV".

### Notes

- PDF import is best-effort and works better with column-based layouts.

## 2026-12-07

### Changed

- Track elapsed days on applications and set the default ghosting threshold to 60 days.

## 2026-11-21

### Added

- Settings view with configurable ghosting threshold.

## 2026-11-20

### Added

- Portuguese UI, dashboard view and persistent column order.
- Reports page with KPIs, hiring funnel, source performance, top sources, top tech tags, top companies and work model distribution.
- Edit window and contract months field.
- Interview tracking with up to five interview dates.
- CSV and Markdown export for applications and statistics.
- CSV import for career spreadsheet with deduplication by company, role and applied date.
- Delete and delete all actions.
- Filter toolbar and inline status updates.
- Ghosting alerts and response-rate cards.
- Application statistics with rates and breakdowns.
- Ghosted application detection and marking.
- Add application dialog.
- EF Core SQLite storage with dependency injection.
- Repository, application service and unit tests.
- JobApplication aggregate with status transition rules.

### Removed

- Offer status removed from the application status flow.
- HelloWindow sample replaced by the main WPF window.

### Changed

- Main window starts maximized.
- README and ignore rules updated for local SQLite database files.

## 2026-11-19

### Added

- Initial .NET solution structure.
- Application status and work model enums.
- StatusHistory entity with status transition validation.
- JobTracker.Desktop WPF project.
- HelloWindow sample app.
