# LOG.md

## [2026-12-31] - docs: sync README reports and grid notes with current UI

- **Done:** Reviewed the README against the current code. Rewrote the stale Reports page bullet to describe the maturity-aware KPIs and report cards that actually ship, added the funnel's total bucket and the Markdown/CLI export note to the detailed reports bullet, renamed the dashboard ghost rate to its no-response label, documented column reordering with persisted order in the grid extras, and added `.sqlite3` to the import extension list. Refreshed the four README screenshots from the current Release build. No code changed.
- **Files touched:** README.md, docs/screenshots/, docs/LOG.md
- **Next step:** Pick the next improvement.

## [2026-12-31] - docs: sync documentation with current app state

- **Done:** Reviewed README, CHANGELOG, DECISIONS and LOG against the current code. Clarified the app data path fallback and the `Considering` dedup date, backfilled the missing English UI changelog entry, removed internal planning references from the public log, and recorded the remaining data path fallback issue. No code changed. 204 tests pass.
- **Files touched:** README.md, docs/CHANGELOG.md, docs/DECISIONS.md, docs/LOG.md
- **Next step:** Pick the next improvement.

## [2026-12-30] - docs: sync documentation after the reports and import work

- **Done:** Reviewed the public docs after the reports UI rework, the salary normalization, the hired-date import fix and the sample data expansion. Updated the README reports and import notes, added a changelog entry, and fixed the decisions log (the source breakdown still exists, the UI language is English, new salary normalization decision). No code changed.
- **Files touched:** README.md, docs/CHANGELOG.md, docs/DECISIONS.md, docs/LOG.md
- **Next step:** Pick the next improvement.

## [2026-12-30] - feat: expand sample data and rewrite the CSV samples

- **Done:** `SampleApplications` now seeds 25 applications covering Considering, Applied, Interview (with and without recorded rounds), Rejected, Ghosted and Hired, with every field filled and consistent status history. Both CSV samples were rewritten with the same 25 scenarios in pt-PT and English, a new Source/Origem column, correct Interview Count values and coherent dates.
- **Files touched:** src/JobTracker.Application/Services/SampleApplications.cs, csv-files/JAT-Importer-Sample-en.csv, csv-files/JAT-Importer-Sample-pt.csv, tests/JobTracker.UnitTests/JobApplicationServiceTests.cs, docs/LOG.md
- **Next step:** Pick the next improvement.

## [2026-12-30] - feat: normalize large salary ranges and import hired dates

- **Done:** `SalaryRangeParser` now treats ranges whose maximum is above 10,000 as yearly values and divides them by 14, so annual postings compare correctly with monthly asks. Salary bands are now 100-wide from `0-899` to `5000+` plus a no-salary bucket. The importer now keeps the hired date end to end: `ImportedApplication.HiredAt`, the new `JobApplication.MarkAsHired`, new imports and duplicate updates, and the duplicate snapshots.
- **Files touched:** src/JobTracker.Application/Services/SalaryRangeParser.cs, src/JobTracker.Application/Services/StatisticsCalculator.cs, src/JobTracker.Application/Models/ImportedApplication.cs, src/JobTracker.Application/Import/ApplicationTableImporter.cs, src/JobTracker.Application/Services/JobApplicationService.cs, src/JobTracker.Domain/Entities/JobApplication.cs, tests/JobTracker.UnitTests/SalaryRangeParserTests.cs, tests/JobTracker.UnitTests/StatisticsCalculatorTests.cs, docs/LOG.md
- **Next step:** Pick the next improvement.

## [2026-12-30] - fix: count interview evidence in round stats and refresh the active view

- **Done:** Interview round reach, recorded-round counts, average interviews per application and the between-rounds timing now use interview evidence (Interview status or recorded interview dates) instead of status only, so applications with logged interviews but no Interview status are counted. Added `InterviewEvidenceCount` to `DetailedStatistics` and used it for the reports round panel. All mutation handlers (add, edit, delete, ghost, import) now call `RefreshActiveViewAsync` so the Dashboard and Reports reload when they are the visible view. 204 tests pass.
- **Files touched:** src/JobTracker.Application/Services/StatisticsCalculator.cs, src/JobTracker.Application/Models/DetailedStatistics.cs, src/JobTracker.Desktop/MainWindow.xaml.cs, tests/JobTracker.UnitTests/StatisticsCalculatorTests.cs, docs/LOG.md
- **Next step:** Pick the next improvement.

## [2026-12-30] - feat: simplify reports cards and unify the layout

- **Done:** Reworked the Reports page for readability. The Timings panel shows one median-based row per stage instead of a metric/n/mean/median table, Maturity and Pipeline aging use the same label-value rows with friendlier bucket labels, outcome breakdowns show name, mature count and response/interview/hire rates, and the Salary panel became label-value rows with a separator before the band table. Interview Rounds gained a summary section and hides empty rounds. All report cards live in a single two-column grid that skips collapsed panels and lets the last card span the row when needed. KPI boxes auto-size to their text via MinWidth, and every breakdown card carries its own subtitle explaining the 30-day maturity rule.
- **Files touched:** src/JobTracker.Desktop/MainWindow.xaml, src/JobTracker.Desktop/MainWindow.xaml.cs, docs/LOG.md
- **Next step:** Pick the next improvement.

## [2026-12-29] - fix: enforce no interview dates while status is Considering

- **Done:** Closed a gap where the rule "Considering applications cannot have interview dates" was only enforced by the windows. `AddInterview` and `Update` now reject interview dates while the status is `Considering`, the import skips interview dates for saved rows and for duplicates that stay `Considering`, and the edit window applies the `Considering` to `Applied` transition before saving details so legitimate interview dates are kept. Added unit tests for the domain guards and the import paths. 202 tests pass.
- **Files touched:** src/JobTracker.Domain/Entities/JobApplication.cs, src/JobTracker.Application/Services/JobApplicationService.cs, src/JobTracker.Desktop/EditApplicationWindow.xaml.cs, tests/JobTracker.UnitTests/JobApplicationTests.cs, tests/JobTracker.UnitTests/JobApplicationServiceTests.cs, docs/LOG.md
- **Next step:** Pick the next improvement.

## [2026-12-29] - docs: sync documentation after the Considering status

- **Done:** Reviewed the public docs after the `Considering` status shipped. Fixed the README duplicate warning to mention the saved date used by `Considering` rows and added decision D-021 explaining why `Considering` is tracked but excluded from totals, rates, funnels and breakdowns until applied. No code changed.
- **Files touched:** README.md, docs/DECISIONS.md, docs/LOG.md
- **Next step:** Pick the next improvement.

## [2026-12-29] - feat: add Considering status for jobs not yet applied

- **Done:** Added the `Considering` status for vacancies saved to review before applying. `JobApplication` now keeps a separate `SavedAt` date, the add window can create applications directly in this state (saved date instead of applied date, no interview fields), and the edit window can move them to `Applied` while recording the real applied date. The status filter, grid colors, dashboard status list and UI labels include the new state. Statistics count `Considering` separately and exclude it from totals, rates, funnels and breakdowns until applied; ghosting alerts ignore it and due follow-ups include it. Import maps "considering"/"pondering"/"saved"/"shortlist"/"watchlist"/"to apply" values to the new status, exports keep the status name, and existing databases get the `SavedAt` column on startup. Updated README, changelog and decisions log. 196 tests pass.
- **Files touched:** src/JobTracker.Domain/Enums/ApplicationStatus.cs, src/JobTracker.Domain/Entities/JobApplication.cs, src/JobTracker.Application/Services/JobApplicationService.cs, src/JobTracker.Application/Services/StatisticsCalculator.cs, src/JobTracker.Application/Models/ApplicationStatistics.cs, src/JobTracker.Application/Models/DetailedStatistics.cs, src/JobTracker.Application/Import/ApplicationTableImporter.cs, src/JobTracker.Infrastructure/Data/DatabaseSchema.cs, src/JobTracker.Desktop/AddApplicationWindow.xaml, src/JobTracker.Desktop/AddApplicationWindow.xaml.cs, src/JobTracker.Desktop/EditApplicationWindow.xaml, src/JobTracker.Desktop/EditApplicationWindow.xaml.cs, src/JobTracker.Desktop/MainWindow.xaml, src/JobTracker.Desktop/MainWindow.xaml.cs, src/JobTracker.Desktop/ThemePalette.cs, src/JobTracker.Desktop/UiText.cs, src/JobTracker.CLI/Program.cs, tests/JobTracker.UnitTests/JobApplicationTests.cs, tests/JobTracker.UnitTests/JobApplicationServiceTests.cs, tests/JobTracker.UnitTests/StatisticsCalculatorTests.cs, tests/JobTracker.UnitTests/ExportServiceTests.cs, tests/JobTracker.UnitTests/CareerCsvImporterTests.cs, README.md, docs/CHANGELOG.md, docs/DECISIONS.md, docs/LOG.md
- **Next step:** Pick the next improvement.

## [2026-12-29] - feat: rework conversion funnel into outcome buckets

- **Done:** Rebuilt the detailed report funnel as mutually exclusive outcome buckets (Total, Responded, Rejected, No response, Interviewed, In progress, Hired) so each application counts once and rejected, silent and still-active applications are all visible. Interview records now count as interview evidence even without an interview status in the history, and hired wins over rejected so an application is never counted twice. Removed the percent-of-previous column from the model, the Markdown export and the CLI stats output, and simplified the funnel, pipeline aging and interview round report lists to counts without bars. Synced the README, changelog, decisions log and work log. 182 tests pass.
- **Files touched:** src/JobTracker.Application/Models/DetailedStatistics.cs, src/JobTracker.Application/Services/StatisticsCalculator.cs, src/JobTracker.Application/Services/ExportService.cs, src/JobTracker.CLI/Program.cs, src/JobTracker.Desktop/MainWindow.xaml, src/JobTracker.Desktop/MainWindow.xaml.cs, tests/JobTracker.UnitTests/StatisticsCalculatorTests.cs, tests/JobTracker.UnitTests/ExportServiceTests.cs, README.md, docs/CHANGELOG.md, docs/DECISIONS.md, docs/LOG.md
- **Next step:** Pick the next improvement.

## [2026-12-29] - docs: sync public docs and harden startup, import and error handling

- **Done:** Synced the README, CHANGELOG, DECISIONS and this log with the current code. Fixed the changelog entry that wrongly said source performance statistics were removed, removed the old `csv-files/JAT-Importer-Sample.csv`, aligned the desktop assembly version with the release tags (`0.2.0`), and cleaned internal references from this log. Added robustness fixes: `UpdateStatus` and `UpdateDetails` reject future timestamps, duplicate review and updates also match by normalized post link, folder and archive imports report skipped files through `ApplicationFileImporter.ImportWithIssues`, the database file is copied before schema upgrades on startup in the desktop app and the CLI, `DeleteAllApplicationsAsync` removes unused companies, sample data is linked to companies when seeded, `error.log` appends with rotation and logs WPF and task exceptions, and saving the column order no longer blocks closing. Added unit tests; 180 tests pass. Regenerated the README screenshots from the current build.
- **Files touched:** src/JobTracker.Domain/Entities/JobApplication.cs, src/JobTracker.Application/Import/ApplicationFileImporter.cs, src/JobTracker.Application/Models/SkippedFile.cs, src/JobTracker.Application/Interfaces/IJobApplicationRepository.cs, src/JobTracker.Application/Services/JobApplicationService.cs, src/JobTracker.CLI/Program.cs, src/JobTracker.Desktop/App.xaml.cs, src/JobTracker.Desktop/ErrorLog.cs, src/JobTracker.Desktop/BackupService.cs, src/JobTracker.Desktop/MainWindow.xaml.cs, src/JobTracker.Infrastructure/Data/DatabaseBackup.cs, src/JobTracker.Infrastructure/Repositories/JobApplicationRepository.cs, src/JobTracker.Desktop/JobTracker.Desktop.csproj, tests/JobTracker.UnitTests/JobApplicationTests.cs, tests/JobTracker.UnitTests/JobApplicationServiceTests.cs, tests/JobTracker.UnitTests/MultiFormatTransferTests.cs, csv-files/JAT-Importer-Sample.csv, README.md, docs/CHANGELOG.md, docs/DECISIONS.md, docs/LOG.md, docs/screenshots/
- **Next step:** Pick the next robustness item, like wrapping the schema upgrade steps in a transaction or adding integration tests with a real SQLite database.

## [2026-12-29] - refactor: merge job title into role title

- **Done:** Removed `JobTitle` ("Vaga") and kept `RoleTitle` ("Cargo") as the single title field. Updated the domain entity, service signatures, import model, duplicate snapshots, CSV/Markdown export headers, all export writers through `ApplicationFields`, the add/edit windows, the grid column, the import preview, the search filter and `SampleApplications`. Import still accepts "Vaga"/"JobTitle" columns as a fallback when "Cargo" is empty. Added `DatabaseSchema.EnsureMergedTitle`, which copies `JobTitle` into empty `RoleTitle` values and drops the old column on startup in the desktop app and the CLI. Updated unit tests; 173 tests pass.
- **Files touched:** src/JobTracker.Domain/Entities/JobApplication.cs, src/JobTracker.Application/Models/ImportedApplication.cs, src/JobTracker.Application/Import/ApplicationTableImporter.cs, src/JobTracker.Application/Services/JobApplicationService.cs, src/JobTracker.Application/Services/ExportService.cs, src/JobTracker.Application/Services/SampleApplications.cs, src/JobTracker.Infrastructure/Data/DatabaseSchema.cs, src/JobTracker.Desktop/App.xaml.cs, src/JobTracker.CLI/Program.cs, src/JobTracker.Desktop/AddApplicationWindow.xaml, src/JobTracker.Desktop/AddApplicationWindow.xaml.cs, src/JobTracker.Desktop/EditApplicationWindow.xaml, src/JobTracker.Desktop/EditApplicationWindow.xaml.cs, src/JobTracker.Desktop/ImportPreviewWindow.xaml, src/JobTracker.Desktop/MainWindow.xaml, src/JobTracker.Desktop/MainWindow.xaml.cs, tests/JobTracker.UnitTests/JobApplicationTests.cs, tests/JobTracker.UnitTests/JobApplicationServiceTests.cs, tests/JobTracker.UnitTests/StatisticsCalculatorTests.cs, tests/JobTracker.UnitTests/ExportServiceTests.cs, tests/JobTracker.UnitTests/CareerCsvImporterTests.cs, tests/JobTracker.UnitTests/MultiFormatTransferTests.cs, docs/CHANGELOG.md, docs/DECISIONS.md, docs/LOG.md
- **Next step:** Pick the next improvement.

## [2026-12-28] - feat: URL validation and reply received tracking

- **Done:** PostLink and CompanyWebsite are validated as http/https URLs in the domain entity, default to https when the scheme is missing, and are normalized to lowercase scheme and host before saving. Added ReplyReceivedAt, set on the first transition to Interview, with a startup column upgrade for existing databases. Import invalid rows now carry the file row number and reason, and import dedup also matches normalized post links. Updated README, changelog and test count (125 xUnit tests).
- **Files touched:** src/JobTracker.Domain/Entities/JobApplication.cs, src/JobTracker.Infrastructure/Data/DatabaseSchema.cs, src/JobTracker.Application/Models/ImportIssue.cs, src/JobTracker.Application/Models/ImportResult.cs, src/JobTracker.Application/Models/ImportedApplication.cs, src/JobTracker.Application/Import/ApplicationTableImporter.cs, src/JobTracker.Application/Services/JobApplicationService.cs, tests/JobTracker.UnitTests/JobApplicationTests.cs, tests/JobTracker.UnitTests/JobApplicationServiceTests.cs, tests/JobTracker.UnitTests/CareerCsvImporterTests.cs, README.md, docs/CHANGELOG.md, docs/LOG.md
- **Next step:** Pick the next improvement.

## [2026-12-22] - refactor: remove source performance and clean up reports

- **Done:** Removed the source performance statistic from the Reports page, detailed Markdown report and CLI `stats` output, keeping top source counts in the summary. Removed the old "Funil de Contratação" panel that listed Rejected and Ghosted as steps, renamed the detailed funnel to "Funil de Candidaturas" and mapped its step labels to pt-PT. Dropped `SourceStats`, `SourceStat` and `SourceBreakdown` along with their calculator, service and test code.
- **Files touched:** src/JobTracker.Application/Models/ApplicationStatistics.cs, src/JobTracker.Application/Models/DetailedStatistics.cs, src/JobTracker.Application/Services/StatisticsCalculator.cs, src/JobTracker.Application/Services/JobApplicationService.cs, src/JobTracker.Application/Services/ExportService.cs, src/JobTracker.CLI/Program.cs, src/JobTracker.Desktop/MainWindow.xaml, src/JobTracker.Desktop/MainWindow.xaml.cs, tests/JobTracker.UnitTests/JobApplicationServiceTests.cs, tests/JobTracker.UnitTests/StatisticsCalculatorTests.cs, tests/JobTracker.UnitTests/ExportServiceTests.cs, README.md, docs/CHANGELOG.md, docs/DECISIONS.md, docs/LOG.md
- **Next step:** Check the Reports page layout with real data and pick the next improvement.

## [2026-12-22] - docs: verify decisions log against full git history

- **Done:** Reviewed every commit from the initial commit and compared it with `docs/DECISIONS.md`. Expanded the status flow decision to cover the simplified four-status model and the removed early statuses, updated the export decision date for CSV formula protection, and added the search normalizer decision.
- **Files touched:** docs/DECISIONS.md, docs/LOG.md
- **Next step:** Keep the decision log updated when a non-obvious technical choice changes.

## [2026-12-22] - docs: add public technical decisions log

- **Done:** Added `docs/DECISIONS.md` with the main technical choices, alternatives, trade-offs and difficulties. It covers layering, SQLite upgrades, data paths, domain rules, ghosting settings, import and export pipelines, duplicate review, shared companies, detailed reports, backups, scope and CI. Linked it from the README and added it to the project documentation workflow.
- **Files touched:** docs/DECISIONS.md, README.md, docs/LOG.md
- **Next step:** Keep the decision log updated when a non-obvious technical choice changes.

## [2026-12-22] - docs: sync README, changelog and log with company and detailed report work

- **Done:** Updated the README feature list, project layout, data model, architecture notes and limits for shared companies, detailed reports, startup upgrades and the 160 test count. Added the missing changelog and work log entries for company linking, detailed statistics and the duplicate review flow, and closed the finished work items.
- **Files touched:** README.md, docs/CHANGELOG.md, docs/LOG.md
- **Next step:** Pick the next improvement.

## [2026-12-22] - feat: add duplicate review and update flow for imports

- **Done:** Replaced the skip-only duplicate handling with a review step. `FindDuplicateImportsAsync` compares every field of each repeated row (against the existing application or an earlier row in the file) and returns only the duplicates that differ. The new `DuplicateReviewWindow` lists them with field-by-field current vs imported values and a per-item keep/update checkbox, plus keep-all and update-all buttons. `ImportApplicationsAsync` now accepts the set of duplicate items to update; chosen duplicates are overwritten through `JobApplication.Update` and their status is applied when the transition is allowed. `ImportResult` gained an `Updated` counter and the result message reports it.
- **Files touched:** src/JobTracker.Application/Models/ImportResult.cs, src/JobTracker.Application/Models/ImportDuplicate.cs, src/JobTracker.Application/Models/ImportFieldDifference.cs, src/JobTracker.Application/Services/JobApplicationService.cs, src/JobTracker.Desktop/DuplicateReviewWindow.xaml, src/JobTracker.Desktop/DuplicateReviewWindow.xaml.cs, src/JobTracker.Desktop/MainWindow.xaml.cs, tests/JobTracker.UnitTests/JobApplicationServiceTests.cs, README.md, docs/CHANGELOG.md, docs/LOG.md
- **Next step:** Pick the next improvement.

## [2026-12-22] - feat: add detailed application statistics and reports

- **Done:** Added `DetailedStatistics`, `StatisticsCalculator` and `SalaryRangeParser`. The Reports page now shows a conversion funnel with step rates, timing distributions (mean, median, P25, P75) for response, interview, rejection, hire and gaps between interview rounds, 30-day maturity rates, pipeline aging buckets, outcome breakdowns by source, work model, company and month, interview round reach, a status transition matrix, and salary analysis (coverage, offered range and median, asked vs offered difference and salary bands). The CLI `stats` command and Markdown report export use the same detailed data. Added unit tests for the calculator, salary parser and detailed Markdown export.
- **Files touched:** src/JobTracker.Application/Models/DetailedStatistics.cs, src/JobTracker.Application/Services/StatisticsCalculator.cs, src/JobTracker.Application/Services/SalaryRangeParser.cs, src/JobTracker.Application/Services/ExportService.cs, src/JobTracker.Application/Services/JobApplicationService.cs, src/JobTracker.CLI/Program.cs, src/JobTracker.Desktop/MainWindow.xaml, src/JobTracker.Desktop/MainWindow.xaml.cs, tests/JobTracker.UnitTests/StatisticsCalculatorTests.cs, tests/JobTracker.UnitTests/SalaryRangeParserTests.cs, tests/JobTracker.UnitTests/ExportServiceTests.cs
- **Next step:** Add duplicate review and update flow for imports.

## [2026-12-16] - test: cover company linking, normalization and dedup grouping

- **Done:** Added unit tests for company name normalization and validation, company reuse on add, edit and import, normalized dedup keys, and grouping of top companies by normalized name.
- **Files touched:** tests/JobTracker.UnitTests/CompanyTests.cs, tests/JobTracker.UnitTests/JobApplicationServiceTests.cs
- **Next step:** Add detailed application statistics and reports.

## [2026-12-16] - feat(applications): link applications to shared normalized companies

- **Done:** Applications now link to a shared `Company` through `CompanyId`. Add, edit and import reuse the company that matches the normalized name, and updates re-link the application when the company name changes. Added the repository company methods, EF mapping, startup creation of the `Companies` table and `CompanyId` column, and the company backfill for existing databases in both the desktop app and the CLI.
- **Files touched:** src/JobTracker.Application/Interfaces/IJobApplicationRepository.cs, src/JobTracker.Application/Services/JobApplicationService.cs, src/JobTracker.CLI/Program.cs, src/JobTracker.Desktop/App.xaml.cs, src/JobTracker.Infrastructure/Data/AppDbContext.cs, src/JobTracker.Infrastructure/Data/CompanyBackfill.cs, src/JobTracker.Infrastructure/Data/DatabaseSchema.cs, src/JobTracker.Infrastructure/Repositories/JobApplicationRepository.cs
- **Next step:** Cover company linking, normalization and dedup grouping with tests.

## [2026-12-16] - feat(domain): add Company entity and normalized-name text helper

- **Done:** Added the `Company` entity with a unique normalized name and optional website, `TextNormalizer` for case, accent and whitespace insensitive names, and the optional `CompanyId` link on `JobApplication`.
- **Files touched:** src/JobTracker.Domain/Entities/Company.cs, src/JobTracker.Domain/Entities/JobApplication.cs, src/JobTracker.Domain/TextNormalizer.cs
- **Next step:** Link applications to shared normalized companies.

## [2026-12-15] - docs: sync README, changelog and log with the multi-format release

- **Done:** Updated the README import and export feature lists, the CLI notes and the test count (114 xUnit tests), added a 2026-12-15 changelog section for the multi-format import/export work, and logged the feature entry that was missing from the work log.
- **Files touched:** README.md, docs/CHANGELOG.md, docs/LOG.md
- **Next step:** Pick the next improvement.

## [2026-12-15] - feat: multi-format import and export for all supported formats

- **Done:** Extended the shared tabular readers with JSON/NDJSON, XML, SQL dumps, Excel binary (.xls/.xlsm), Parquet, Avro, BSON, SQLite databases and archives (.zip/.bacpac/.bak/.db/.sqlite), and added folder import. Added a format-agnostic ApplicationFileExporter with per-format writers and wired single import and export dialogs in the desktop app and the CLI export command. Added round-trip unit tests and a Formats CI workflow that exports and reimports every format.
- **Files touched:** src/JobTracker.Application/Import/, src/JobTracker.Application/Export/, src/JobTracker.Application/Services/ApplicationFileExporter.cs, src/JobTracker.Application/Services/ExportService.cs, src/JobTracker.CLI/Program.cs, src/JobTracker.Desktop/MainWindow.xaml, src/JobTracker.Desktop/MainWindow.xaml.cs, tests/JobTracker.UnitTests/MultiFormatTransferTests.cs, .github/workflows/formats.yml, docs/CHANGELOG.md, docs/LOG.md
- **Next step:** Pick the next improvement.

## [2026-12-11] - docs: add application screenshots to the README

- **Done:** Captured the dashboard, applications list, reports and settings views from the published build and embedded them in a new Screenshots section in the README.
- **Files touched:** README.md, docs/screenshots/dashboard.png, docs/screenshots/applications.png, docs/screenshots/reports.png, docs/screenshots/settings.png, docs/LOG.md
- **Next step:** Commit the documentation updates and create the v0.1.0-alpha.1 tag.

## [2026-12-11] - docs: replace CSV sample with pt-PT and English versions

- **Done:** Removed the old sample file and added two clean UTF-8 samples that the importer accepts: JAT-Importer-Sample-pt.csv with Portuguese headers and JAT-Importer-Sample-en.csv with English headers. Both cover all supported columns and import with the expected statuses.
- **Files touched:** csv-files/JAT-Importer-Sample.csv, csv-files/JAT-Importer-Sample-pt.csv, csv-files/JAT-Importer-Sample-en.csv, docs/CHANGELOG.md, docs/LOG.md
- **Next step:** Push the branch and open a pull request.

## [2026-12-11] - feat: add shared custom styles for common controls

- **Done:** Created a shared ControlStyles dictionary merged in App.xaml with custom templates for Button, TextBox, ComboBox, ListBoxItem and ToolTip, all driven by the color palettes. Removed the duplicated button styles from the dialog windows, fixed the ComboBox template so the drop-down arrow no longer overlaps the selected text, and gave the settings drop-downs a minimum width.
- **Files touched:** src/JobTracker.Desktop/Themes/ControlStyles.xaml, src/JobTracker.Desktop/App.xaml, src/JobTracker.Desktop/AddApplicationWindow.xaml, src/JobTracker.Desktop/EditApplicationWindow.xaml, src/JobTracker.Desktop/ImportPreviewWindow.xaml, src/JobTracker.Desktop/ColumnOrderWindow.xaml, src/JobTracker.Desktop/MainWindow.xaml, docs/CHANGELOG.md, docs/LOG.md
- **Next step:** Commit the new CSV sample files and continue with the next item.

## [2026-12-11] - ci: simplify workflows for a stable first run

- **Done:** Removed the NuGet cache option from setup-dotnet because the repo has no packages.lock.json, and removed the CodeQL workflow until code scanning is enabled in the repository settings. Kept the test workflow and the publish workflow.
- **Files touched:** .github/workflows/tests.yml, .github/workflows/publish.yml, .github/workflows/codeql.yml, docs/LOG.md
- **Next step:** Push the branch and confirm the test run is green in the Actions tab.

## [2026-12-11] - ci: add GitHub Actions workflows

- **Done:** Added a test workflow that restores, builds and runs the xUnit suite on every push and pull request, a publish workflow that packages the Release build as an artifact and creates a GitHub Release on version tags, and a CodeQL workflow for static security analysis of the C# code.
- **Files touched:** .github/workflows/tests.yml, .github/workflows/publish.yml, .github/workflows/codeql.yml, docs/LOG.md
- **Next step:** Push the branch and open a pull request to run the new workflows.

## [2026-12-11] - docs: make README commands single-line and document data model

- **Done:** Rewrote the README command blocks as single lines like the publish command, noted that the desktop interface is in pt-PT, mentioned the 97 xUnit tests, and added a short data model section with the status cycle and date rules.
- **Files touched:** README.md, docs/LOG.md
- **Next step:** Sync CHANGELOG and LOG after each change and pick the next item.

## [2026-12-11] - docs: explain architecture choices in README

- **Done:** Expanded the architecture section to cover domain rules, the EnsureCreated schema approach, the private data folder resolution and how the CLI shares the database and settings.
- **Files touched:** README.md, docs/LOG.md
- **Next step:** Pick the next item from the validation or UX groups.

## [2026-12-11] - feat: validate application dates in the domain

- **Done:** Added date rules to JobApplication: AppliedAt cannot be in the future, RejectedAt and HiredAt cannot be before AppliedAt, and interview dates cannot be before AppliedAt. The add application window now shows validation errors instead of failing. Added unit tests and adjusted fixtures that used inconsistent dates.
- **Files touched:** src/JobTracker.Domain/Entities/JobApplication.cs, src/JobTracker.Desktop/AddApplicationWindow.xaml.cs, tests/JobTracker.UnitTests/JobApplicationTests.cs, tests/JobTracker.UnitTests/ExportServiceTests.cs, docs/CHANGELOG.md, docs/LOG.md
- **Next step:** Pick the next item, like URL validation or the Needs Attention dashboard section.

## [2026-12-11] - fix: align ghost threshold between app and CLI

- **Done:** The CLI ghosts command now reads GhostInactiveDays from settings.json and the service default matches the app setting, so both entry points use the same threshold instead of a hardcoded 21 days.
- **Files touched:** src/JobTracker.CLI/Program.cs, src/JobTracker.Application/Services/JobApplicationService.cs, tests/JobTracker.UnitTests/JobApplicationServiceTests.cs, docs/CHANGELOG.md, docs/LOG.md
- **Next step:** Pick the next item from the validation or UX groups.

## [2026-12-11] - feat: store app data in a private folder outside the build

- **Done:** Added DataPaths in Infrastructure, which walks up from the exe until it finds a local folder and uses local/private-data for the database, settings, column order, backups and error log. The CLI resolves the same database path, and old snapshots were moved out of the project root and publish folder.
- **Files touched:** src/JobTracker.Infrastructure/DataPaths.cs, src/JobTracker.Desktop/AppPaths.cs, src/JobTracker.CLI/Program.cs, src/JobTracker.Desktop/MainWindow.xaml, README.md, docs/CHANGELOG.md, docs/LOG.md
- **Next step:** Pick the next item from the validation or UX groups.

## [2026-12-11] - fix: highlight Inicio nav item on startup

- **Done:** The palette settings handler ran during window load and marked Candidaturas as active while the dashboard was visible. The startup code now sets the Inicio nav item explicitly after the theme is applied.
- **Files touched:** src/JobTracker.Desktop/MainWindow.xaml.cs, docs/CHANGELOG.md, docs/LOG.md
- **Next step:** Pick the next item from the validation or UX groups.

## [2026-12-11] - feat: complete optional release features

- **Done:** Added status row colors, follow-up dates with overdue Dashboard reminders and import/export support, CLI status and ghost list commands, optional sample data and a splash screen with assembly branding. Existing databases get the new FollowUpAt column on startup. Added tests for follow-up filtering, seed data and the new export columns. Build passes with 0 warnings and all 90 tests pass.
- **Files touched:** src/JobTracker.Domain/Entities/JobApplication.cs, src/JobTracker.Application/Import/ApplicationTableImporter.cs, src/JobTracker.Application/Models/ImportedApplication.cs, src/JobTracker.Application/Services/ExportService.cs, src/JobTracker.Application/Services/JobApplicationService.cs, src/JobTracker.Application/Services/SampleApplications.cs, src/JobTracker.Infrastructure/Data/DatabaseSchema.cs, src/JobTracker.Desktop/App.xaml.cs, src/JobTracker.Desktop/AddApplicationWindow.xaml, src/JobTracker.Desktop/AddApplicationWindow.xaml.cs, src/JobTracker.Desktop/EditApplicationWindow.xaml, src/JobTracker.Desktop/EditApplicationWindow.xaml.cs, src/JobTracker.Desktop/ImportPreviewWindow.xaml, src/JobTracker.Desktop/JobTracker.Desktop.csproj, src/JobTracker.Desktop/MainWindow.xaml, src/JobTracker.Desktop/MainWindow.xaml.cs, src/JobTracker.Desktop/SplashWindow.xaml, src/JobTracker.Desktop/SplashWindow.xaml.cs, src/JobTracker.Desktop/ThemePalette.cs, src/JobTracker.CLI/Program.cs, tests/JobTracker.UnitTests/ExportServiceTests.cs, tests/JobTracker.UnitTests/JobApplicationServiceTests.cs, README.md, docs/CHANGELOG.md, docs/LOG.md
- **Next step:** Pick the highest value next step.

## [2026-12-11] - fix: clarify CSV export button labels

- **Done:** Renamed the two CSV buttons to "Exportar CSV (programas)" and "Exportar CSV (Excel)" and added tooltips that explain which one to use. Updated the changelog wording.
- **Files touched:** src/JobTracker.Desktop/MainWindow.xaml, docs/CHANGELOG.md, docs/LOG.md
- **Next step:** Pick another optional idea, like row colors by status or CLI status commands.

## [2026-12-11] - feat: add Excel friendly CSV export

- **Done:** Added a semicolon separated CSV export with a UTF-8 BOM for Excel pt-PT, plus a new export button in the applications toolbar. The regular comma separated CSV export is unchanged. Added a unit test for the semicolon delimiter and escaping, and updated the README and changelog.
- **Files touched:** src/JobTracker.Application/Services/ExportService.cs, src/JobTracker.Desktop/MainWindow.xaml, src/JobTracker.Desktop/MainWindow.xaml.cs, tests/JobTracker.UnitTests/ExportServiceTests.cs, README.md, docs/CHANGELOG.md, docs/LOG.md
- **Next step:** Pick another optional idea, like row colors by status or CLI status commands.

## [2026-12-11] - feat: include notes and status history in CSV backups

- **Done:** Added a backup CSV export that keeps notes and status history, and switched automatic backups to use it. The normal CSV export keeps the same columns as before. Added a unit test for the new columns and updated the backup wording in the README and changelog.
- **Files touched:** src/JobTracker.Application/Services/ExportService.cs, src/JobTracker.Desktop/BackupService.cs, tests/JobTracker.UnitTests/ExportServiceTests.cs, README.md, docs/CHANGELOG.md, docs/LOG.md
- **Next step:** Pick another optional idea, like Excel friendly CSV export or CLI status commands.

## [2026-12-11] - test: use neutral sample data in unit tests

- **Done:** Replaced test fixture values that came from real applications with neutral placeholders, including company names, locations and links.
- **Files touched:** tests/JobTracker.UnitTests/ApplicationFileImporterTests.cs, tests/JobTracker.UnitTests/CareerCsvImporterTests.cs, tests/JobTracker.UnitTests/JobApplicationServiceTests.cs, docs/LOG.md
- **Next step:** Continue with the next item.

## [2026-12-11] - docs: neutralize early project history wording

- **Done:** Reworded a few early history lines and a gitignore comment so the story reads as one continuous project with neutral wording.
- **Files touched:** docs/CHANGELOG.md, docs/LOG.md, .gitignore
- **Next step:** Continue with the next item.

## [2026-12-11] - fix: keep tech stack, contract months and notes on file import

- **Done:** The table importer recognized the tech stack, contract months and notes headers but never mapped them, so imported rows lost those fields. Added the properties to ImportedApplication, mapped the columns, passed them to the JobApplication constructor and added unit tests.
- **Files touched:** src/JobTracker.Application/Models/ImportedApplication.cs, src/JobTracker.Application/Import/ApplicationTableImporter.cs, src/JobTracker.Application/Services/JobApplicationService.cs, tests/JobTracker.UnitTests/ApplicationFileImporterTests.cs, tests/JobTracker.UnitTests/JobApplicationServiceTests.cs, docs/CHANGELOG.md, docs/LOG.md
- **Next step:** Pick an optional idea, like Excel friendly CSV export or CLI status commands.

## [2026-12-11] - docs: polish README for release quality

- **Done:** Added a changelog link and a license section to the README, fixed the salary field wording and updated the project layout description to mention multi-format import.
- **Files touched:** README.md, docs/LOG.md
- **Next step:** Pick an optional idea, like Excel friendly CSV export or CLI status commands.

## [2026-12-11] - docs: add shortcut command for published exe

- **Done:** Updated the README publish steps to a single command that publishes the app and creates a JobTracker.lnk shortcut on the project root pointing to the published exe.
- **Files touched:** README.md, docs/LOG.md
- **Next step:** Pick an optional idea, like Excel friendly CSV export or CLI status commands.

## [2026-12-11] - fix: make add application form scrollable and complete

- **Done:** Rebuilt the add application window with a scrollable form like the edit window, so all fields and the action buttons are always reachable. Added the missing fields: tech stack, notes, applied date and up to five interview dates. Extended AddApplicationAsync with optional parameters for them. The duplicate check now uses the chosen applied date.
- **Files touched:** src/JobTracker.Desktop/AddApplicationWindow.xaml, src/JobTracker.Desktop/AddApplicationWindow.xaml.cs, src/JobTracker.Application/Services/JobApplicationService.cs, docs/CHANGELOG.md, docs/LOG.md
- **Next step:** Pick an optional idea, like Excel friendly CSV export or CLI status commands.

## [2026-12-11] - docs: add publish command to README

- **Done:** Documented dotnet publish for the desktop app and where the published files are written.
- **Files touched:** README.md, docs/LOG.md
- **Next step:** Pick an optional idea, like Excel friendly CSV export or CLI status commands.

## [2026-12-11] - feat: add import preview and duplicate warning

- **Done:** File imports now open a preview window with the parsed rows and a confirm or cancel choice before writing to the database. Adding or editing an application now warns when company, role and applied date match an existing entry, with an option to continue anyway. Added FindDuplicateAsync to the application service and unit tests for it.
- **Files touched:** src/JobTracker.Application/Services/JobApplicationService.cs, src/JobTracker.Desktop/ImportPreviewWindow.xaml, src/JobTracker.Desktop/ImportPreviewWindow.xaml.cs, src/JobTracker.Desktop/MainWindow.xaml.cs, src/JobTracker.Desktop/AddApplicationWindow.xaml.cs, src/JobTracker.Desktop/EditApplicationWindow.xaml.cs, tests/JobTracker.UnitTests/JobApplicationServiceTests.cs, README.md, docs/CHANGELOG.md, docs/LOG.md
- **Next step:** Pick an optional idea, like Excel friendly CSV export or CLI status commands.

## [2026-12-11] - docs: mark app as work in progress and fix dashboard feature list

- **Done:** Added a status note at the top of the README saying the app is functional but still a work in progress. Corrected the dashboard feature list to match what the dashboard actually shows.
- **Files touched:** README.md, docs/LOG.md
- **Next step:** Pick an optional idea, like import preview or duplicate warning on manual add.

## [2026-12-11] - docs: refresh changelog and clean up finished work

- **Done:** Updated the public changelog with the dashboard layout fix and refreshed the work log after the import, backup, grid, theme and CLI update. Closed finished work items and kept only optional future ideas.
- **Files touched:** docs/CHANGELOG.md, docs/LOG.md
- **Next step:** Pick an optional idea, like import preview or duplicate warning on manual add.

## [2026-12-11] - fix: keep dashboard panels side by side

- **Done:** Restored the missing grid column on the dashboard status distribution card so it no longer renders over the ghosting alerts panel.
- **Files touched:** src/JobTracker.Desktop/MainWindow.xaml, docs/LOG.md
- **Next step:** Pick an optional idea, like import preview or duplicate warning on manual add.

## [2026-12-09] - feat: add import result, backups, grid tools, themes and CLI

- **Done:** Import now returns detailed counts for imported, duplicate and invalid rows. Text imports decode UTF-8, UTF-16, UTF-32 and Latin-1 style files. Added automatic SQLite and CSV backups with a configurable limit and an open-folder button. Added grid column hiding, manual sorting, alignment, density and default sort. Ported five color palettes and applied them to the main and secondary windows. Reorganized settings and added working CLI commands.
- **Files touched:** src/JobTracker.Application/Import/, src/JobTracker.Application/Models/ImportResult.cs, src/JobTracker.Application/Services/JobApplicationService.cs, src/JobTracker.CLI/Program.cs, src/JobTracker.Desktop/, tests/JobTracker.UnitTests/, README.md, docs/LOG.md
- **Next step:** Pick an optional idea, like import preview or duplicate warning on manual add.

## [2026-12-09] - feat: stabilize data paths, harden CSV export and improve search

- **Done:** Added AppPaths so the database, settings, column order and error log stay next to the exe. Added CSV formula-injection protection and accent/whitespace-insensitive search with unit tests.
- **Files touched:** src/JobTracker.Desktop/AppPaths.cs, src/JobTracker.Desktop/App.xaml.cs, src/JobTracker.Desktop/AppSettings.cs, src/JobTracker.Desktop/MainWindow.xaml.cs, src/JobTracker.Application/Services/ExportService.cs, src/JobTracker.Application/Services/SearchNormalizer.cs, README.md, tests/JobTracker.UnitTests/ExportServiceTests.cs, tests/JobTracker.UnitTests/SearchNormalizerTests.cs, docs/LOG.md
- **Next step:** Pick the next quick win, likely detailed import result or hide empty columns.

## [2026-12-09] - feat: import applications from multiple file formats

- **Done:** Added shared tabular readers for CSV, TSV, Excel, OpenDocument, HTML and PDF. Routed career CSV import through the shared table importer, updated the desktop import dialog and README, and added importer tests.
- **Files touched:** src/JobTracker.Application/Import/, src/JobTracker.Application/Services/CareerCsvImporter.cs, src/JobTracker.Desktop/MainWindow.xaml, src/JobTracker.Desktop/MainWindow.xaml.cs, README.md, tests/JobTracker.UnitTests/ApplicationFileImporterTests.cs, tests/JobTracker.UnitTests/CareerCsvImporterTests.cs
- **Next step:** Pick the first quick win, likely stable app data paths.

## [2026-12-09] - docs: add public changelog

- **Done:** Created docs/CHANGELOG.md with unreleased multi-format import notes and dated project history.
- **Files touched:** docs/CHANGELOG.md, docs/LOG.md
- **Next step:** Pick the first quick win, likely stable app data paths.

## [2026-12-09] - docs: move work log to docs and organize next steps

- **Done:** Moved the work log to docs/LOG.md so it can stay with public docs and noted the next steps.
- **Files touched:** docs/LOG.md
- **Next step:** Pick the first quick win, likely stable app data paths.

## [2026-11-20] - docs: complete tests review and README

- **Done:** Verified xUnit coverage for status transitions, ghosting rule, and statistics (52 tests passing). Rewrote README with current features, setup steps, architecture choices, and limits. Marked the remaining setup items as done.
- **Files touched:** README.md, docs/LOG.md
- **Next step:** Optional seed data option.

## [2026-11-20] - feat: add delete and delete all to main window

- **Done:** Added DeleteAsync to IJobApplicationRepository and JobApplicationRepository (EF cascade removes status history). Added DeleteApplicationAsync and DeleteAllApplicationsAsync to JobApplicationService. Main window bottom bar now has Delete (selected row, with confirm dialog) and Delete All (with stronger confirm). Added two service tests and updated the fake repository.
- **Files touched:** src/JobTracker.Application/Interfaces/IJobApplicationRepository.cs, src/JobTracker.Infrastructure/Repositories/JobApplicationRepository.cs, src/JobTracker.Application/Services/JobApplicationService.cs, src/JobTracker.Desktop/MainWindow.xaml, src/JobTracker.Desktop/MainWindow.xaml.cs, tests/JobTracker.UnitTests/JobApplicationServiceTests.cs
- **Next step:** Finish the tests review and README.

## [2026-11-20] - feat: add CSV import for career spreadsheet

- **Done:** Added CareerCsvImporter that parses the Portuguese career spreadsheet format (quoted fields, dd/MM/yyyy dates, Estado Atual mapping to Applied/Rejected/Interview/Offer, Tipo Presenca to WorkModel, LinkedIn source detection). Added ImportedApplication model and JobApplicationService.ImportApplicationsAsync with dedup by company, role and applied date. Added Import CSV button with OpenFileDialog in the main window. Verified against the real file: 47 of 48 rows parsed.
- **Files touched:** src/JobTracker.Application/Models/ImportedApplication.cs, src/JobTracker.Application/Services/CareerCsvImporter.cs, src/JobTracker.Application/Services/JobApplicationService.cs, src/JobTracker.Desktop/MainWindow.xaml, src/JobTracker.Desktop/MainWindow.xaml.cs, tests/JobTracker.UnitTests/CareerCsvImporterTests.cs, tests/JobTracker.UnitTests/JobApplicationServiceTests.cs
- **Next step:** Finish the tests review and README.

## [2026-11-20] - fix: make button padding actually apply in custom template

- **Done:** The custom Button ControlTemplate ignored the Padding property because the inner Border did not bind it, so text sat against the edges. Added Padding="{TemplateBinding Padding}" to the Border in both windows and raised padding to 25,14 (MainWindow) and 20,10 (AddApplicationWindow).
- **Files touched:** src/JobTracker.Desktop/MainWindow.xaml, src/JobTracker.Desktop/AddApplicationWindow.xaml
- **Next step:** Finish the tests review and README.

## [2026-11-20] - feat: add CSV and Markdown export to main window

- **Done:** Added ExportService with ApplicationsToCsv, ApplicationsToMarkdown and StatisticsToMarkdown (numbers formatted with invariant culture). Main window bottom bar now has Export CSV, Export Markdown (exports the filtered list) and Export Summary buttons using SaveFileDialog. Added four unit tests.
- **Files touched:** src/JobTracker.Application/Services/ExportService.cs, src/JobTracker.Desktop/MainWindow.xaml, src/JobTracker.Desktop/MainWindow.xaml.cs, tests/JobTracker.UnitTests/ExportServiceTests.cs
- **Next step:** Finish the tests review and README.

## [2026-11-20] - feat: add filter and status update to main window

- **Done:** Added a toolbar with text search (company or role) and a status filter combo above the grid. Selecting a row shows its allowed next statuses via the new JobApplication.GetAllowedNextStatuses and an Update Status button calls UpdateStatusAsync. Added two domain tests for the new method.
- **Files touched:** src/JobTracker.Domain/Entities/JobApplication.cs, src/JobTracker.Desktop/MainWindow.xaml, src/JobTracker.Desktop/MainWindow.xaml.cs, tests/JobTracker.UnitTests/JobApplicationTests.cs
- **Next step:** Export summary or list to CSV or Markdown.

## [2026-11-20] - feat: show statistics and ghosting alerts in main window

- **Done:** Reworked the stats cards to show total applications, response rate, interview rate and average response days. Added a ghosting alerts panel that lists possible ghosts with days inactive and a Mark as Ghosted button wired to MarkAsGhostedAsync.
- **Files touched:** src/JobTracker.Desktop/MainWindow.xaml, src/JobTracker.Desktop/MainWindow.xaml.cs
- **Next step:** Add filter and status update in the window, then CSV/Markdown export.

## [2026-11-20] - feat: complete application statistics

- **Done:** Extended ApplicationStatistics with response rate, interview rate, per-status funnel counts, top sources and top tech tags. GetStatisticsAsync now computes all metrics, including apps that reached interview even if later rejected. Added five unit tests.
- **Files touched:** src/JobTracker.Application/Models/ApplicationStatistics.cs, src/JobTracker.Application/Services/JobApplicationService.cs, tests/JobTracker.UnitTests/JobApplicationServiceTests.cs
- **Next step:** Show statistics and ghosting alerts in the window and add status update UI.

## [2026-11-20] - feat: add ghosting detection to application service

- **Done:** Added GetPossibleGhostsAsync (default 21 inactive days, active statuses only) and MarkAsGhostedAsync to JobApplicationService, with unit tests using a fake repository.
- **Files touched:** src/JobTracker.Application/Services/JobApplicationService.cs, tests/JobTracker.UnitTests/JobApplicationServiceTests.cs
- **Next step:** Complete statistics (funnel, rates, top sources and tags) next.

## [2026-11-20] - docs: mark completed setup steps

- **Done:** Marked SQLite setup and ghosting detection as done. Noted that seed data was still pending.
- **Files touched:** docs/LOG.md
- **Next step:** Complete statistics next.

## [2026-11-19] - feat: add JobApplication entity with status transition rules

- **Done:** Created JobApplication entity with status transition rules, status history, and automatic update timestamps. StatusHistory entity validation is complete.
- **Files touched:** src/JobTracker.Domain/Entities/JobApplication.cs, src/JobTracker.Domain/Entities/StatusHistory.cs
- **Next step:** Set up SQLite storage next.

## [2026-11-19] - feat: add StatusHistory entity

- **Done:** Created StatusHistory entity in JobTracker.Domain with basic status and timestamp validation.
- **Files touched:** src/JobTracker.Domain/Entities/StatusHistory.cs
- **Next step:** Create JobApplication entity with status transition rules.

## [2026-11-19] - feat: add JobTracker.Desktop WPF window project

- **Done:** Removed the early sample window and created JobTracker.Desktop WPF project linked to JobTracker.sln and JobTracker.Domain.
- **Files touched:** JobTracker.sln, the early sample window project, src/JobTracker.Desktop/
- **Next step:** Create StatusHistory entity in JobTracker.Domain.

## [2026-11-19] - docs: record window-first direction

- **Done:** Recorded the window-first direction for the desktop app.
- **Files touched:** docs/LOG.md
- **Next step:** Decide whether to keep or remove the early sample window and create the StatusHistory entity.

## [2026-11-19] - feat: add ApplicationStatus and WorkModel enums

- **Done:** Added ApplicationStatus and WorkModel enums in JobTracker.Domain.
- **Files touched:** src/JobTracker.Domain/Enums/ApplicationStatus.cs, src/JobTracker.Domain/Enums/WorkModel.cs
- **Next step:** Create StatusHistory entity.

## [2026-11-19] - chore: scaffold .NET solution structure for JobTracker

- **Done:** Created the initial .NET solution and project folders.
- **Files touched:** JobTracker.sln, .gitignore, src/, tests/
- **Next step:** Add ApplicationStatus and WorkModel enums.
