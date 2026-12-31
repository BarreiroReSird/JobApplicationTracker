# Technical Decisions

This file records the main technical choices and trade-offs behind JobApplicationTracker. It is a short, stable reference, not a task log. See [LOG.md](LOG.md) for the chronological work history and [CHANGELOG.md](CHANGELOG.md) for release notes.

Add an entry only for a choice that is hard to reverse, has real trade-offs, or explains a non-obvious part of the code.

## D-001: Layered solution with a shared core and two entry points

- **Date:** 2026-11-20
- **Context:** The app needs a desktop window and a CLI. Business rules, import, export and statistics should not be written twice.
- **Decision:** Keep domain rules in `JobTracker.Domain`, use cases in `JobTracker.Application`, SQLite access in `JobTracker.Infrastructure`, and keep the WPF app and CLI as thin entry points. Both entry points call `JobApplicationService` and share the same database path rules.
- **Trade-offs and difficulties:** WPF is harder to test than plain classes, so UI code must stay small and delegate to the application layer. The test workflow needs a Windows runner because the solution contains a WPF project.
- **Consequences:** Status rules, dates, imports and reports behave the same in the desktop app and CLI. New features belong in the shared layers whenever possible.

## D-002: SQLite with EF Core, EnsureCreated and explicit startup upgrades

- **Date:** 2026-11-20, updated 2026-12-11 and 2026-12-16
- **Context:** This is a local single-user app. It should run without a database server, setup scripts or a migration pipeline.
- **Decision:** Use SQLite with EF Core and `Database.EnsureCreated` for a fresh database. Add later schema changes in `DatabaseSchema` on startup. The current upgrades add `FollowUpAt` and `SavedAt`, create the `Companies` table and `CompanyId` column, and `CompanyBackfill` links existing applications to companies.
- **Trade-offs and difficulties:** `EnsureCreated` does not migrate an existing database. New columns and tables need explicit SQL upgrade code, and `CompanyId` needs a second save so generated company ids exist before applications are linked. Other model changes still require deleting the database and re-importing data. The upgrade steps are not wrapped in a transaction, so a file copy is taken before they run (see D-019).
- **Consequences:** The app stays easy to run, but every model change needs a clear upgrade decision and the limits must stay documented in the README.

## D-003: App data prefers a private folder outside the build output

- **Date:** 2026-12-09, updated 2026-12-31
- **Context:** Republishing or rebuilding should not erase the database, settings, backups or error log. Private data must also stay out of git.
- **Decision:** `DataPaths` walks up from the executable until it finds a `local` folder and uses `local/private-data`. If no `local` folder is found, it falls back to files next to the executable. The CLI resolves the same path and honors `JOBTRACKER_DB` as an override.
- **Trade-offs and difficulties:** The desktop app and CLI must resolve the same location, otherwise they would see different databases. The path search is simple and depends on the `local` folder existing in the project tree.
- **Consequences:** When `local` exists, data survives republishing and stays ignored by git. Without `local`, the fallback keeps the app runnable but stores data next to the exe. Tests or scripts can point at a temporary database without touching the real one.

## D-004: The domain entity owns status transitions and date rules

- **Date:** 2026-11-19, updated 2026-11-20 and 2026-12-11
- **Context:** Invalid status moves and impossible dates had to be rejected in one place, not checked separately in each window and CLI command.
- **Decision:** `JobApplication` validates status transitions, records every change in `StatusHistory`, owns the `Interviews` collection and enforces date rules. The status set is `Considering`, `Applied`, `Interview`, `Rejected` and `Ghosted`. `Considering` is a pre-application state for saved jobs: it keeps a separate `SavedAt` date, cannot have interview dates, and only moves to `Applied`, which records the real applied date. `Rejected` is terminal, and `Ghosted` can move back to `Interview` or `Rejected`. Hiring is stored as `HiredAt`, not as a status. The early `Offer`, `Screening`, `TechnicalTest` and `Withdrawn` statuses were removed. `AppliedAt` cannot be in the future, rejected and hired dates cannot be before the applied date, and interview dates cannot be before the applied date.
- **Trade-offs and difficulties:** UI code must catch domain exceptions and show a clear message instead of crashing. Tests, importers and fixtures need consistent dates and status mappings after the status set is simplified, and imported rows with invalid dates need fallback handling.
- **Consequences:** The desktop app and CLI share the same rules, and history is always recorded the same way.

## D-005: Ghosting threshold is shared through settings

- **Date:** 2026-11-20, fixed 2026-12-11
- **Context:** The app had a default ghosting threshold of 60 days, but the CLI used a hardcoded 21 days. Both entry points could disagree about the same application.
- **Decision:** `GhostInactiveDays` in `settings.json` is the shared source of truth. The CLI reads it, the service default matches it, and overdue follow-ups are shown separately from ghosting risk.
- **Trade-offs and difficulties:** Settings live outside the database and need safe defaults when the file is missing or old. The CLI has to load the same settings file as the desktop app.
- **Consequences:** Both entry points agree on the threshold, and users can change it without a rebuild.

## D-006: One shared import pipeline for all table formats

- **Date:** 2026-12-09, expanded 2026-12-15
- **Context:** Applications can come from many file formats, with Portuguese or English headers and different text encodings. A separate parser per screen or format would duplicate mapping, deduplication and preview logic.
- **Decision:** `TabularFileReader` dispatches by extension and by content signature, and each reader returns tables of strings. `ApplicationTableImporter` maps headers and rows to `ImportedApplication`. `ApplicationFileImporter` picks the table with the most parsed rows and also accepts folders. `TextFileDecoder` handles BOM, UTF-16, UTF-32 and Latin-1 fallback. The desktop app shows a preview before writing, and the CLI accepts a file or folder.
- **Trade-offs and difficulties:** Every format has different quirks: binary Excel/Parquet/Avro/BSON readers need extra packages, PDF extraction is best-effort and works better with column-based layouts, and unreadable files in a folder import are skipped so valid files still load.
- **Consequences:** New formats plug into one pipeline and one header mapping. The format test suite and CLI matrix guard against regressions.

## D-007: Format-agnostic export with single dialogs

- **Date:** 2026-12-09, updated 2026-12-15
- **Context:** CSV export needed protection against formula-like cells. Separate export buttons per format were growing the toolbar, and the Excel-friendly CSV button was a special case that did not fit the general model.
- **Decision:** `ApplicationFileExporter` picks a writer from the file extension. The desktop app has one import dialog and one save dialog, and the CLI export command picks the format from the extension. Supported exports are CSV, TSV, JSON, NDJSON, XML, SQL, XLSX, Parquet, Avro, BSON and Markdown. CSV and TSV escape formula-like cells for safety.
- **Trade-offs and difficulties:** Writers differ in structure, and Markdown is export-only for list output. Only CSV and TSV apply formula escaping, so other formats keep the raw values. Round-trip behavior is not identical for every binary format.
- **Consequences:** Users pick the format by choosing a file extension. Removed format-specific buttons and simpler toolbar code.

## D-008: Duplicate imports get a field-level review and per-item update

- **Date:** 2026-12-22
- **Context:** Skipping every duplicate was safe but lost valid corrections. Updating every duplicate would overwrite good data with weaker rows.
- **Decision:** Keep the dedup key as normalized company, role and applied date. `FindDuplicateImportsAsync` compares every field of a repeated row against the existing application or an earlier row in the file and returns only duplicates that differ. `DuplicateReviewWindow` shows current versus imported values, a per-item keep or update checkbox, and keep-all and update-all shortcuts. `ImportApplicationsAsync` takes the set of duplicate items to update, applies `JobApplication.Update`, and applies the imported status only when the transition is allowed. `ImportResult` has an `Updated` counter. The CLI keeps the skip behavior.
- **Trade-offs and difficulties:** The same file can contain duplicates before any database row exists, so the comparison has to work with both `JobApplication` and `ImportedApplication`. Field comparison is text-based and uses Portuguese labels and dates for display. A duplicate update can fail validation or status transitions, and the counters must not count a row as both updated and duplicate.
- **Consequences:** Users can fix existing records from an import without a global overwrite. Tests cover differing duplicates, status transitions that are not allowed, and the skip path.

## D-009: Shared normalized Company entity with backfill

- **Date:** 2026-12-16
- **Context:** The same company was stored as separate text values with different case, accents or extra spaces. Company names were duplicated in reports and imports.
- **Decision:** Add `Company` with `Name`, unique `NormalizedName` and optional `Website`. `TextNormalizer` strips accents, lowercases and collapses spaces. `JobApplication` has an optional `CompanyId` link, while `CompanyName` stays as the display text. Add, edit and import reuse the matching company, updates re-link when the name changes, and existing databases get the table, column and backfill on startup. Top companies and company breakdowns group by the normalized name.
- **Trade-offs and difficulties:** Existing databases need both a schema upgrade and a data backfill. EF needs one save to generate company ids before applications can point to them. Renaming a company on edit must re-link the application, and the unique normalized name means two variants cannot become two company rows.
- **Consequences:** Company reuse is consistent across manual entry and imports. The backfill keeps older databases usable without manual cleanup.

## D-010: Separate summary statistics from detailed reports

- **Date:** 2026-12-22
- **Context:** The dashboard and first report view needed small summary numbers. Deeper analysis needed timing distributions, maturity, cohorts, interview rounds, transition counts and salary data. Mixing both in one large model made each view carry unrelated fields.
- **Decision:** Keep `ApplicationStatistics` for the summary: totals, rates, averages, status counts and top lists. `Considering` rows are counted separately and excluded from totals and rates until they become real applications. Add `DetailedStatistics` and `StatisticsCalculator` for reports: conversion funnel as an outcome breakdown (see D-020), timing distributions (mean, median, P25, P75) for response, interview, rejection, hire and gaps between interview rounds, 30-day maturity rates, pipeline aging buckets, outcome breakdowns by work model, company and month, interview round reach, status transition matrix and salary analysis. `SalaryRangeParser` parses free-text salary ranges. CLI `stats` and Markdown report export use the detailed data. Top source counts stay in the summary, and per-source outcome rates live in the detailed breakdowns (`SourceBreakdown`).
- **Trade-offs and difficulties:** Small samples and young applications make rates misleading, so the report separates mature applications at 30 days. A "real response" is based on status history reaching interview or rejection, not just any history row. Salary ranges are free text, so parsing is best-effort and coverage is reported next to medians. The Reports page needs conditional panels and a responsive grid layout.
- **Consequences:** The dashboard stays fast and simple while reports can grow without changing the summary model. Both models still share the same application data and normalization rules.

## D-011: Backups keep a SQLite recovery copy and a readable CSV copy

- **Date:** 2026-12-09, updated 2026-12-11
- **Context:** A backup must be able to restore the exact database, but a binary copy is not easy to inspect or read. A CSV alone loses relationships and exact state.
- **Decision:** Automatic backups run on startup, close and after data changes. Each backup writes a SQLite copy with `VACUUM INTO` and a CSV copy with notes and status history. A configurable limit prunes old files, and backup errors are swallowed so a backup failure never breaks the app.
- **Trade-offs and difficulties:** Two backup sets must be pruned separately, and two backups in the same second need suffix handling. The CSV backup is for reading, not for full recovery.
- **Consequences:** Users get both exact recovery and a readable history. The README states clearly that the SQLite copy is the recovery source.

## D-012: Local single-user scope and language split

- **Date:** 2026-11-20, updated 2026-12-30
- **Context:** The project is a personal job tracking tool, not a web service. The UI audience is Portuguese, while code and docs stay in simple English for readability and interviews.
- **Decision:** No login, roles, cloud sync or scraping. Import is manual via files. Code, tests, README and public docs are in English, and the desktop UI labels are English too (`UiText` and XAML). The importer still accepts Portuguese and English headers, so files from either language keep working.
- **Trade-offs and difficulties:** UI labels live in `UiText` and XAML, so new features need UI text in pt-PT and code names in English. Manual import means formats must be handled honestly instead of assuming a live API.
- **Consequences:** The scope stays small and safe. Out-of-scope items remain listed in the README.

## D-013: Tests and CI focus on rules and the format matrix

- **Date:** 2026-12-11, updated 2026-12-15 and 2026-12-31
- **Context:** Business rules and many file formats need repeatable checks, but the WPF desktop app cannot run in headless CI.
- **Decision:** Use xUnit tests for domain rules, services with a fake repository, text decoding, export safety, company normalization, statistics and multi-format round trips. The Tests workflow builds and runs the full suite on Windows. The Formats workflow runs the format tests and a CLI export then re-import matrix for every format. The Publish workflow builds the desktop app and creates a release on version tags.
- **Trade-offs and difficulties:** The Windows runner is required by the WPF project. A NuGet cache option was removed because the repo has no `packages.lock.json`, and CodeQL was removed until code scanning is enabled in the repository settings. Markdown is export-only, so the CLI matrix checks that the export produces a non-empty file instead of re-importing it.
- **Consequences:** Rule changes and format breaks are caught before merge. Manual UI checks still cover visual behavior that unit tests cannot see.

## D-014: Search has its own text normalizer

- **Date:** 2026-12-09
- **Context:** Users search without typing accents or exact spaces, for example `sao paulo` should match `São Paulo`. Company names need a normalized form too, but they must keep word boundaries.
- **Decision:** Add `SearchNormalizer` for search. It removes accents and all whitespace and lowercases text. `TextNormalizer` stays separate for company names because it collapses spaces into one and keeps words separated.
- **Trade-offs and difficulties:** Two normalizers look similar but solve different problems, so sharing one would make company names wrong or search too narrow. Every searchable field must use the same search path.
- **Consequences:** Search is accent and whitespace insensitive across text fields, while company names keep a readable normalized value with spaces.

## D-015: Job title and role title are the same field

- **Date:** 2026-12-29
- **Context:** The model stored two similar fields: `JobTitle` (the posting title, `Vaga`) and `RoleTitle` (the role, `Cargo`). In practice they held the same value and confused users in forms, the grid and exports.
- **Decision:** Keep only `RoleTitle` as the single title. `JobTitle` was removed from the entity, import model, service signatures, UI and export fields. On startup, `DatabaseSchema.EnsureMergedTitle` copies `JobTitle` into `RoleTitle` when the role is empty and drops the old column. Import column aliases for `vaga`/`jobtitle` still feed the role as a fallback when `cargo` is empty.
- **Trade-offs and difficulties:** Old export files lose the separate `JobTitle` column, and databases with different values in the two fields keep only `RoleTitle`. The import fallback keeps old CSV files working without a separate field.
- **Consequences:** One title field everywhere: forms, grid, dedup key, statistics and all export formats. The database schema stays simpler with no dual title columns.

## D-016: Status and detail timestamps cannot be in the future

- **Date:** 2026-12-29
- **Context:** `UpdateStatus` accepted any `changedAt` value and `UpdateDetails` accepted any `updatedAt` value. A future date would put the application in the future, break response-time statistics and hide it from ghosting alerts forever.
- **Decision:** The domain rejects timestamps after `DateTimeOffset.UtcNow` in `UpdateStatus` and `UpdateDetails`. The check compares UTC instants, not calendar dates, because imports and tests often use dates without a time part.
- **Trade-offs and difficulties:** A status change cannot be recorded before the application date either, but that rule was not added because existing imports and tests rely on `StatusChangedAt` falling back to `AppliedAt` and on fixed test dates.
- **Consequences:** History and `LastUpdatedAt` stay believable. The CLI and desktop app show the validation message instead of saving bad data.

## D-017: Duplicate review matches by post link too

- **Date:** 2026-12-29
- **Context:** Import deduplication already treated a normalized post link as a duplicate, but the duplicate review window only matched company, role and applied date. A row that only shared the link was always skipped and could never be updated.
- **Decision:** `FindDuplicateImportsAsync` also looks up existing applications and earlier rows in the file by normalized post link, and `ImportApplicationsAsync` can update the matched application when the user chooses to. Updates that fail validation now add an `ImportIssue` with the row number.
- **Trade-offs and difficulties:** A link match can pair rows with different companies or roles, so the field-by-field comparison is what tells the user whether the update is safe.
- **Consequences:** Link-only duplicates appear in the review window and can be corrected from the file. The dedup key stays unchanged.

## D-018: Folder imports report skipped files instead of hiding them

- **Date:** 2026-12-29
- **Context:** `ApplicationFileImporter.ImportDirectory` caught every exception and continued, so a corrupt file in a folder disappeared without any message.
- **Decision:** Add `ImportWithIssues`, which returns the imported items plus a `SkippedFiles` list with the file name and reason. The desktop import shows the skipped names and the CLI `import` command prints a warning per file. `Import` keeps its old signature for single files and existing callers.
- **Trade-offs and difficulties:** Entries inside archives that cannot be read are still skipped silently, because archive readers return tables without file names.
- **Consequences:** Users know which files were ignored and why, without changing the normal import flow.

## D-019: Copy the database file before schema upgrades

- **Date:** 2026-12-29
- **Context:** Startup runs `ALTER TABLE` and `DROP COLUMN` through `DatabaseSchema`. A failure in the middle could leave a damaged database with no recent copy, because automatic backups only ran after the window loaded.
- **Decision:** `DatabaseBackup.CopyFile` copies `jobtracker.db` into the backups folder before `EnsureCreated` and the schema steps, in both the desktop app and the CLI. The copy is a plain file copy, which is safe because the app is single-user and the database is not in WAL mode.
- **Trade-offs and difficulties:** The copy does not check integrity and is not pruned by the backup limit. If WAL mode is added later, this must switch to the SQLite backup API.
- **Consequences:** Every startup that changes the schema has a file copy from just before the change. The automatic SQLite and CSV backups stay as they were.

## D-020: The conversion funnel reports outcomes, not sequential steps

- **Date:** 2026-12-29
- **Context:** The funnel was a chain of steps (Applied, Responded, Interview, Hired) with a percent-of-previous column. A sequential funnel cannot show rejected or no-response applications, and counts at each step did not match the real outcome of each application, so hired applications that had been rejected before still looked like normal funnel progress.
- **Decision:** `StatisticsCalculator.BuildFunnel` now takes the application list and buckets each application into exactly one outcome: Total, Responded, Rejected, No response, Interviewed, In progress and Hired. An application counts as responded when it was hired, rejected or shows interview evidence; interview evidence comes from the status history or from recorded `Interviews` rows; hired wins over rejected so an application is never counted in two outcome buckets. The `PercentOfPrevious` field was removed from `FunnelStep`, the Markdown export, the CLI `stats` output and the desktop funnel, and the funnel, pipeline aging and interview round report lists render counts only, without proportional bars.
- **Trade-offs and difficulties:** The new labels are fixed English strings shared by the CLI, export and desktop, so renaming them means updating tests and docs together. Percent-of-total stays as the only rate, which is less precise for step-to-step conversion but avoids implying a strict order that the outcomes do not have.
- **Consequences:** Every application appears exactly once in the outcome buckets, silent and rejected applications are visible, and the report reads as a breakdown of results instead of a leaky funnel. The desktop funnel needed no label mapping because the calculator now emits final labels.

## D-021: Considering is a pre-application state excluded from statistics

- **Date:** 2026-12-29
- **Context:** Users save interesting postings before applying, but counting them as applications would skew response rates, funnels and pipeline metrics with rows that were never sent anywhere.
- **Decision:** `Considering` is a real status in the same state machine, but it is a separate bucket: it has its own `SavedAt` date, cannot have interview dates, only transitions to `Applied`, and is excluded from totals, rates, funnels, timing, aging and breakdowns in `ApplicationStatistics` and `StatisticsCalculator`. It still appears in the list, filters, status counts and due follow-ups, and it is not a ghosting candidate. The dedup key uses `SavedAt` instead of `AppliedAt` for these rows.
- **Trade-offs and difficulties:** Two date concepts now exist on the same entity, so add/edit windows and imports must pick the right one, and `AppliedAt` is only set for real when the row becomes `Applied`. Status counts and application totals no longer add up to the same number, which the UI labels as "applied records" to stay honest.
- **Consequences:** Saved postings are tracked without polluting the metrics, and the statistics models keep one meaning for "application". Adding a new pre-application state would follow the same pattern: visible everywhere, counted nowhere.

## D-022: Salary ranges are normalized to monthly values before statistics

- **Date:** 2026-12-30
- **Context:** Salary fields are free text and mix monthly and yearly values (`2800-3600`, `35k - 45k`, `25000€ to 32000€ per year`). Comparing them directly mixes units, and yearly values looked like absurd monthly salaries.
- **Decision:** `SalaryRangeParser` extracts the numbers, and when the maximum of a range is above 10,000 the whole range is treated as yearly and divided by 14 (average weeks per month). The rule applies to both offered and asked ranges, so the asked-minus-offered difference stays consistent. Salary bands are fixed 100-wide buckets from `0-899` to `5000+`, plus a no-salary bucket, classified by the range midpoint.
- **Trade-offs and difficulties:** The 10,000 threshold is a heuristic: a genuine monthly salary above 10,000 would be divided by mistake, which is rare in the target market. Dividing the whole range keeps mixed units from producing inverted ranges.
- **Consequences:** All salary statistics (coverage, range, median, bands, asked vs offered) work in monthly units across the desktop app, CLI and Markdown export.
