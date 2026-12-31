# Changelog

All notable changes to JobApplicationTracker are documented in this file. Dates use YYYY-MM-DD.

## 2026-12-30

### Added

- Simplified Reports page: the Timings panel shows one median-based row per stage, Maturity and Pipeline aging use the same label-value rows with friendlier bucket labels, and outcome breakdowns (source, work model, company, month, salary bands) show name, mature count and response/interview/hire rates. Each breakdown card carries its own subtitle explaining the 30-day maturity rule.
- Salary panel rewritten as label-value rows (coverage, advertised range, typical salary, asked minus advertised) with a separator before the band table.
- Interview Rounds summary section: reached interview, recorded rounds, average interviews per application and median gap between rounds. Empty rounds are hidden.
- `InterviewEvidenceCount` in detailed statistics, counting applications with Interview status or recorded interviews.
- Hired date support in file import: the hired column is parsed into `ImportedApplication`, validated by the new `JobApplication.MarkAsHired` and applied on new imports and duplicate updates. Previously the column was read but silently dropped.
- Salary ranges whose maximum is above 10,000 are treated as yearly values and divided by 14, so annual postings compare correctly with monthly asks. Salary bands are now 100-wide (`0-899` up to `5000+`, plus a no-salary bucket).
- Sample data now seeds 25 applications covering Considering, Applied, Interview (with and without recorded rounds), Rejected, Ghosted and Hired, with every field filled. Both CSV samples were rewritten with the same 25 scenarios in pt-PT and English, a new Source/Origem column and correct interview counts.
- KPI boxes on the Dashboard and Reports auto-size to their text instead of clipping long labels.

### Changed

- All report cards now live in a single two-column grid that skips collapsed panels, so visible cards always pack into full columns; the last card spans the full width when the last row is partial.
- Interview round reach, recorded-round counts, average interviews per application and the between-rounds timing now use interview evidence (Interview status or recorded interviews) instead of status only.
- Add, edit, delete, ghost and import actions now refresh the Dashboard or Reports when that view is the active one, instead of only reloading the applications grid.
- 204 unit tests.

### Fixed

- Dashboard and Reports showed stale data after add, edit, delete, ghost and import actions until the user navigated away and back.
- Round statistics missed applications that had recorded interviews but no Interview status in their history.
- KPI labels such as "Median to 1st response (days)" were clipped at a fixed width.

## 2026-12-29

### Added

- Timestamp validation in the domain: `UpdateStatus` and `UpdateDetails` now reject dates in the future, so status history and `LastUpdatedAt` cannot be set ahead of the current time.
- Duplicate review and duplicate updates now also match applications by normalized post link, so a row that only shares the link with an existing application can be reviewed and updated instead of being silently skipped.
- Folder and archive imports now report files that cannot be read. `ApplicationFileImporter.ImportWithIssues` returns a `SkippedFiles` list, the desktop import shows the skipped file names, and the CLI `import` command prints a warning per skipped file.
- Automatic database copy before schema upgrades run on startup, in both the desktop app and the CLI, so the database has a recent copy before any `ALTER TABLE` or column drop.
- New `Considering` status for jobs saved to review before applying. The add window can create applications directly in this state with a saved date, the edit window can move them to `Applied`, and the status filter, grid colors and dashboard status list show them. Existing databases get the new `SavedAt` column on startup, backfilled from `AppliedAt`.
- Import maps "considering", "pondering", "saved", "shortlist", "watchlist" and "to apply" status values to `Considering`, and CSV/JSON/backup exports keep the status name.
- Unit tests for the new rules (196 tests in total).

### Changed

- Desktop interface and user-facing strings translated to English; the importer still accepts Portuguese and English headers.
- Merged the job posting title into the role field. `JobApplication` and `ImportedApplication` now keep a single `RoleTitle` ("Cargo"). Existing databases copy `JobTitle` into `RoleTitle` when the role is empty and drop the old column on startup.
- Import files that still have "Vaga", "JobTitle" or "Cargo" columns keep working. The value is used for the role, and "Cargo" wins when both columns have values.
- Duplicate updates that fail validation now add an entry to `ImportResult.Issues` with the row number and reason, like other invalid rows.
- `DeleteAllApplicationsAsync` also removes companies that no application uses anymore.
- Sample data is linked to shared companies when it is seeded, so it does not depend on the startup backfill.
- `error.log` now appends errors with a timestamp and rotates to `error-<timestamp>.log` when it grows past 512 KB, instead of overwriting the previous error. WPF dispatcher and unobserved task exceptions are logged too.
- Closing the window no longer fails if saving the column order cannot write the file.
- The conversion funnel in the detailed report is now an outcome breakdown: Total, Responded, Rejected, No response, Interviewed, In progress and Hired. Each application lands in exactly one bucket, so rejected, silent and still-active applications are all visible, and hired applications that passed through Rejected are not counted twice. Interview records count as interview evidence even when the status history has no interview entry.
- `Considering` applications are excluded from application totals, response/interview/ghost/hire rates, funnels, timing, aging and breakdowns until they are marked as `Applied`. They still appear in the applications list, filters, status counts and due follow-ups, and they are not candidates for ghosting alerts.
- The funnel, pipeline aging and interview round report lists now show counts only, without the proportional bars they had before.

### Fixed

- The changelog entry for 2026-12-22 wrongly said that source performance statistics were removed. They are still in the Reports page, the detailed Markdown report and the CLI `stats` output; only the old "Funil de Contratação" panel was removed.
- The old `csv-files/JAT-Importer-Sample.csv` file was removed. The pt-PT and English samples are the supported ones.
- The desktop assembly version now matches the release tags (`0.2.0`).

### Removed

- The `PercentOfPrevious` field on funnel steps and the percent-of-previous column from the desktop funnel, the Markdown export and the CLI `stats` output.
- The proportional bars in the funnel, pipeline aging and interview round report lists.
- The "Vaga (anúncio)" field from the add and edit windows, the "Vaga" column from the applications grid and the import preview, the `JobTitle` property from the domain and import models, and the `JobTitle` column from CSV, TSV, JSON, NDJSON, XML, SQL, Excel, Parquet, Avro and BSON exports.

## 2026-12-28

### Added

- `ReplyReceivedAt` on applications, set automatically on the first transition to `Interview` so the first positive reply does not depend only on status history. Existing databases get the new column on startup.
- Import issue details: invalid rows now report the file row number and the reason in `ImportResult.Issues`.
- Import deduplication also checks the normalized post link, catching duplicates inside the same file and against existing entries.

### Changed

- `PostLink` and `CompanyWebsite` must be valid `http`/`https` URLs. A missing scheme defaults to `https`, the scheme and host are normalized to lowercase, and invalid values are rejected on save and counted as invalid rows on import.

## 2026-12-22

### Added

- Duplicate review window on import: when imported rows repeat an existing application (same company, role and applied date) or an earlier row in the file, the app compares every field and lists only the duplicates that differ. Each row shows the field-by-field differences between the current and imported values, with a per-item checkbox to keep the current version or update it, plus "keep all" and "update all" shortcuts.
- Detailed statistics and reports: conversion funnel with step rates, timing distributions (mean, median, P25, P75) for response, interview, rejection, hire and gaps between interview rounds, 30-day maturity rates, pipeline aging buckets, outcome breakdowns by work model, company and month, interview round reach, status transition matrix, and salary analysis (coverage, offered range and median, asked vs offered difference, and salary bands).
- Detailed statistics Markdown export for the applications list and summary export, and the same detailed report in the CLI `stats` command.
- Salary range parsing with unit tests, plus tests for the statistics calculator and detailed Markdown export.

### Changed

- `ImportApplicationsAsync` now takes the set of duplicate items to update instead of a global skip/update flag; the CLI keeps the previous skip behavior.
- Import results report a new `Updated` count for duplicates overwritten by the file.
- The detailed report section for the conversion funnel is now titled "Funil de Candidaturas" and its steps use pt-PT labels in the desktop app.

### Removed

- The duplicate "Funil de Contratação" panel that listed Rejected and Ghosted as funnel steps. The source outcome breakdown panel ("Desempenho por Fonte") stays in the Reports page.

## 2026-12-16

### Added

- `Company` entity with a unique normalized name and optional website. Applications link to a shared company through `CompanyId`, and add, edit and import reuse the matching company by normalized name (case, accents and extra spaces ignored).
- Startup upgrade for existing databases: the `Companies` table and `CompanyId` column are created and existing applications are backfilled and linked to their companies.
- Unit tests for company normalization, company linking on add, edit and import, and normalized company grouping in top company statistics.

### Changed

- Application deduplication and group comparisons use normalized company and role names, so accent, case and whitespace variants match each other.
- Top companies and report breakdowns group by normalized company name.

## 2026-12-15 - v0.2.0

### Added

- Multi-format import for JSON/NDJSON, XML, SQL dumps, Excel binary files (`.xls`, `.xlsm`), Parquet, Avro, BSON, SQLite databases and archives (`.zip`, `.bacpac`, `.bak`, `.db`, `.sqlite`), on top of the existing CSV, TSV, `.xlsx`, OpenDocument, HTML and PDF support.
- Folder import: the shared importer and the CLI `import` command accept a directory and read every supported file inside it.
- Format-agnostic export to CSV, TSV, JSON, NDJSON, XML, SQL, Excel (`.xlsx`), Parquet, Avro, BSON and Markdown through a single export dialog in the desktop app and the CLI `export` command.
- New packages for the additional readers and writers (Parquet, Avro, BSON and Excel binary support).
- A Formats CI workflow that runs the format unit tests and exports then reimports every format through the CLI on each push and pull request.

### Changed

- The desktop import and export buttons now use single dialogs that cover all supported formats instead of per-format buttons.
- The CLI `export` command picks the output format from the file extension.
- CSV and TSV remain the only formats that escape formula-like cells; the Excel friendly semicolon CSV button was removed with the per-format export buttons.

## 2026-12-11 - v0.1.0

First alpha pre-release. Everything below ships in this tag.

### Added

- Follow-up date per application, with overdue follow-up reminders on the Dashboard and support in import, CSV export and backups.
- Subtle grid row colors by status, with the accent color for the selected row.
- CLI commands `status <id> <status>` and `ghosts [days]`.
- Optional sample data button in settings, available only when the list is empty.
- Splash screen on startup and assembly metadata for release builds.
- Automatic upgrade for the new `FollowUpAt` column in existing databases.
- Multi-format import for CSV, TSV, Excel (`.xlsx`), OpenDocument (`.ods`), HTML tables and PDF files.
- Shared tabular readers for delimited text, Excel, OpenDocument, HTML and PDF.
- Portuguese and English header detection for imported tables.
- Shared custom styles for buttons, text boxes, drop-downs, list items and tooltips, consistent across all five color palettes.
- pt-PT and English CSV import samples covering all supported columns.
- Tolerant text decoding for CSV, TSV and HTML imports, including UTF-8 BOM, UTF-16, UTF-32 and Latin-1 fallback.
- Excel friendly CSV export with semicolon separators and a UTF-8 BOM for Excel pt-PT.
- Detailed import results with imported, duplicate and invalid row counts.
- Automatic backups on startup, close and after data changes. Backups keep a SQLite recovery copy and a readable CSV copy that now includes notes and status history, with a configurable limit.
- Grid improvements: hide columns that are empty for every row, manual column sorting with direction indicators, default sort, text alignment and compact density.
- Five color palettes and appearance settings applied to the main and secondary windows.
- Settings reorganization with grouped cards for ghosting, appearance, grid defaults, backups and general info.
- Working CLI commands: `list`, `add`, `import`, `export` and `stats`.
- App data files for the database, settings, column order, error log and backups, resolved to `local/private-data` outside the build output.
- Date validation rules in the domain: `AppliedAt` cannot be in the future, `RejectedAt` and `HiredAt` cannot be before `AppliedAt`, and interview dates cannot be before `AppliedAt`.
- Accent and whitespace-insensitive search.
- Import preview window that shows the parsed rows before committing an import.
- Duplicate warning when adding or editing an application with the same company, role and applied date as an existing one.
- Add application window now has a scrollable form with all fields, including tech stack, notes, applied date and interview dates.
- Unit tests for file import, import results, text decoding, export safety and search normalization.
- New packages: ClosedXML, HtmlAgilityPack and PdfPig.

### Changed

- The import button now accepts all supported file types instead of CSV only.
- The export toolbar now has two clear CSV buttons, one for other programs and one for Excel pt-PT.
- The CLI help now lists the status update and ghost list commands.
- CSV and backup exports include the follow-up date.
- Career CSV import now uses the shared table importer.
- Imported rows with missing company or role use clear placeholders.
- Rows with invalid dates fall back to other available dates or the current date.
- Imported status notes now say "Imported from file" instead of "Imported from CSV".
- CSV export escapes cells that start with formula-like characters.
- Appearance and grid settings apply immediately.
- The CLI uses `JOBTRACKER_DB` or `local/private-data/jobtracker.db`, and its `ghosts` command defaults to `GhostInactiveDays` from `settings.json`, the same threshold the app uses.

### Fixed

- Dashboard layout: the status distribution card no longer overlaps the ghosting alerts panel.
- Add application window: the save and cancel buttons were unreachable because the form had no scroll area.
- File import now keeps the tech stack, contract months and notes columns instead of dropping them.
- Startup now highlights the Inicio nav item to match the visible dashboard.
- The add application window shows validation errors in a message box instead of failing on invalid dates.

### Notes

- PDF import is best-effort and works better with column-based layouts.
- CSV backups include notes and status history. The SQLite backup remains the exact recovery copy.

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
- The early sample window was replaced by the main WPF window.

### Changed

- Main window starts maximized.
- README and ignore rules updated for local SQLite database files.

## 2026-11-19

### Added

- Initial .NET solution structure.
- Application status and work model enums.
- StatusHistory entity with status transition validation.
- JobTracker.Desktop WPF project.
- Initial sample window app.
