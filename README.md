# JobApplicationTracker

A simple .NET desktop app to track job applications, status changes, interview dates, and basic response metrics.

See [docs/CHANGELOG.md](docs/CHANGELOG.md) for the release history and [docs/DECISIONS.md](docs/DECISIONS.md) for the main technical choices and trade-offs.

> **Status:** the app is functional and usable, but it is still a work in progress. Some features may change and parts of the UI are still being refined.

The main app is a WPF window in `src/JobTracker.Desktop`. Business rules stay in `src/JobTracker.Domain`, use cases in `src/JobTracker.Application`, and SQLite access in `src/JobTracker.Infrastructure`.

## Why this project exists

I am going through a job search and wanted a better way to manage a focused set of applications. I used a spreadsheet at first, but it was hard to track status changes, response times, follow-ups, and which sources produced interviews or offers. This app keeps the same data in a small Windows desktop program with clear status rules and simple statistics.

## Requirements

- Windows 10 or Windows 11
- .NET 10 SDK or newer

## Run the app

From the terminal:

```powershell
dotnet run --project src/JobTracker.Desktop
```

Or open `JobTracker.sln` in Visual Studio Community or VS Code, set `JobTracker.Desktop` as the startup project, and press `F5`.

The SQLite database (`jobtracker.db`) is created automatically on first run. In this repo layout it uses `local/private-data` when the `local` folder exists; otherwise it falls back to the executable folder. No setup or config file is needed.

The desktop interface, code, README and tests are in English. The importer still accepts Portuguese and English file headers.

## Screenshots

![Dashboard](docs/screenshots/dashboard.png)

![Applications list](docs/screenshots/applications.png)

![Reports](docs/screenshots/reports.png)

![Settings](docs/screenshots/settings.png)

## Features

- Add, edit (double-click a row), filter, search, and delete applications.
- Warns before saving when company, role, and applied or saved date match an existing application.
- Status flow: `Considering` (saved, not yet applied), `Applied`, `Interview`, `Rejected`, `Ghosted`. Status changes are validated and recorded in a history table.
- Fields per application: company, role, work model (remote/hybrid/on-site), location, source, post link, company website, tech stack, offered and asked salary, contract months, saved/applied/follow-up/reply-received/rejected/hired dates, and up to 5 interview dates. Post link and company website must be valid http/https URLs and are normalized before saving.
- Shared company records: each application links to a `Company` keyed by normalized name (case, accent and whitespace insensitive), reused by add, edit and import, and backfilled for existing databases on startup.
- Import applications from CSV, TSV, JSON/NDJSON, XML, SQL dumps, Excel (`.xlsx`, `.xls`, `.xlsm`), OpenDocument (`.ods`), HTML tables, PDF, Parquet, Avro, BSON, SQLite databases and backup files (`.zip`, `.bacpac`, `.bak`, `.db`, `.sqlite`, `.sqlite3`). Portuguese and English headers are detected automatically. Text files are decoded tolerantly across common encodings. Rows are deduplicated by company, role, and applied or saved date, or by normalized post link. A preview window shows the parsed rows before importing, and when duplicates differ a review window lists each field-by-field difference so you can keep the current version or update it per application. The result reports imported, updated, duplicate, and invalid rows with the row number and reason for each invalid row. When a folder or archive contains files that cannot be read, the app reports the skipped file names instead of hiding them. PDF import is best-effort and works better with column-based layouts. The CLI `import` command also accepts a folder and reads every supported file inside it. Hired dates from the file are kept on the application.
- Export the filtered list to CSV, TSV, JSON, NDJSON, XML, SQL, Excel (`.xlsx`), Parquet, Avro, BSON or Markdown from a single save dialog, and export the detailed statistics report to Markdown. CSV and TSV export escape formula-like cells for safety.
- Reports page with maturity-aware KPIs (total applications, response and interview rates measured on applications at least 30 days old, hired count, median days to first response) and cards for the outcome funnel, stage timings, results after 30 days, pipeline aging, outcome breakdowns by source, work model, company and month applied, interview rounds, top technologies, and advertised salary. Rates show '—' when fewer than 5 applications qualify.
- Detailed reports with a conversion funnel broken down by outcome (total, responded, rejected, no response, interviewed, in progress, hired), timing stats (median shown in the app; mean, median, P25 and P75 in the export and CLI) for response, interview, rejection, hire and gaps between interview rounds, 30-day maturity rates, pipeline aging, outcome breakdowns by source, work model, company and month, interview round reach, status transition matrix, and salary analysis (coverage, ranges normalized to monthly values, asked vs offered difference, and 100-wide salary bands). The same report exports to Markdown and prints via the CLI `stats` command.
- Dashboard stats: total applications, response/interview/no-response rates, average days to response, ghosting alerts, overdue follow-ups, status distribution, and recent applications.
- Ghosting alerts for active applications with no status change for a configurable number of days.
- Follow-up date per application, with overdue reminders shown separately from ghosting risk.
- Grid rows use a subtle color per status, and the selected row uses the accent color.
- Optional sample data button in settings, available only when the list is empty.
- Splash screen on startup and assembly metadata for release builds.
- Accent and whitespace-insensitive search across all text fields.
- Grid extras: hide columns that are empty for every row, manual column sorting with direction indicators, default sort, text alignment, compact density, and column reordering (drag or the Column Order window) with the order saved between sessions.
- Five color palettes plus grid and backup settings in the settings page.
- Automatic backups on startup, close, and after data changes. Each backup keeps a SQLite copy for recovery and a CSV copy with notes and status history for reading, with a configurable limit. Before any schema upgrade on startup, the app also copies the database file into the backups folder.
- Errors are appended to `error.log` with a timestamp and rotated when the file grows large. WPF and background task exceptions are logged too.

## Useful commands

### Create the app shortcut (recommended)

This builds the app in Release mode and creates a `JobTracker.lnk` shortcut on the project root, so you can open the app like any other Windows program. Run this one line in PowerShell from the project folder:

```powershell
dotnet publish src/JobTracker.Desktop -c Release; $d="$PWD\src\JobTracker.Desktop\bin\Release\net10.0-windows\publish"; $w=New-Object -ComObject WScript.Shell; $s=$w.CreateShortcut("$PWD\JobTracker.lnk"); $s.TargetPath="$d\JobTracker.Desktop.exe"; $s.WorkingDirectory=$d; $s.Save()
```

The app still runs from the `publish` folder, but the database, settings and backups live outside the build output when the `local` folder exists; otherwise they fall back next to the exe. The app needs the .NET 10 runtime on the target machine.

### Build, test and run from source

To restore, build, test and run the app in one line:

```powershell
dotnet restore JobTracker.sln; dotnet build JobTracker.sln; dotnet test JobTracker.sln; dotnet run --project src/JobTracker.Desktop
```

To build, test, and run the app in one step:

```powershell
dotnet build; dotnet test; dotnet run --project src/JobTracker.Desktop
```

### CLI examples

```powershell
dotnet run --project src/JobTracker.CLI -- status 1 Interview; dotnet run --project src/JobTracker.CLI -- ghosts 30
```

## Project layout

- `src/JobTracker.Domain`: entities (`JobApplication`, `Company`, `StatusHistory`, `Interview`), enums, text normalization, and business rules.
- `src/JobTracker.Application`: use cases, multi-format file import, export, ghosting check, and detailed statistics.
- `src/JobTracker.Infrastructure`: EF Core SQLite access, repository, and the company backfill for existing databases.
- `src/JobTracker.Desktop`: WPF windows (main list, add, edit, import preview and duplicate review).
- `src/JobTracker.CLI`: console commands for `list`, `add`, `status`, `ghosts`, `import`, `export`, and `stats`. `import` accepts a file or a folder, `export` picks the format from the file extension, and `stats` prints the detailed report. Set `JOBTRACKER_DB` to override the database path resolved by `DataPaths`.
- `tests/JobTracker.UnitTests`: xUnit tests.
- `csv-files/`: sample CSV files for import testing, in pt-PT and English.

## Data model

The main entity is `JobApplication`: company, role, work model, location, source, links, tech stack, salary ranges, contract months, key dates (saved, applied, follow-up, reply received, rejected, hired), up to 5 interview dates and notes. Two child collections hang off it: `StatusHistory` (every status change with timestamp and notes) and `Interviews` (one row per round). A `Company` entity stores each normalized company name once with an optional website; applications link to it through `CompanyId`, while `CompanyName` stays as the display text. Top companies and company breakdowns group by the normalized name.

The status cycle is `Considering` -> `Applied` -> `Interview`, `Rejected` or `Ghosted`. `Considering` is for jobs saved to review later: it keeps a `SavedAt` date, cannot have interview dates, and only moves to `Applied`. `Rejected` is terminal. `Ghosted` can move back to `Interview` or `Rejected` if the company replies. `Considering` rows appear in the list, filters and status counts, but are excluded from application totals, rates, funnels and breakdowns until they are marked as applied. Date rules are enforced in the entity: `AppliedAt` cannot be in the future, `RejectedAt`/`HiredAt` cannot be before `AppliedAt`, interview dates cannot be before `AppliedAt`, and status or detail timestamps cannot be in the future.

## Architecture choices

- Clean layering: the UI never touches the database directly. The window calls `JobApplicationService`, which uses `IJobApplicationRepository`.
- Status transitions and date rules live in the domain entity, so invalid moves and impossible dates are rejected in one place and recorded in `StatusHistory`. Both the desktop app and the CLI go through the same rules.
- SQLite via EF Core with `EnsureCreated`, so a fresh database is made on first run without migrations. On startup, `DatabaseSchema` adds new columns such as `FollowUpAt` and `SavedAt`, creates the `Companies` table and `CompanyId` column, and `CompanyBackfill` links existing applications to shared companies. `DatabaseSchema.EnsureMergedTitle` merges the old `JobTitle` column into `RoleTitle` and drops it. Before these steps run, `DatabaseBackup.CopyFile` copies the database into the backups folder. This keeps the schema upgrade path small and explicit for a single-user local app.
- Companies are normalized with `TextNormalizer` (case, accents and extra spaces ignored) and stored once with a unique normalized name. Add, edit and import reuse the matching company, and deduplication uses normalized company and role names.
- App data prefers a private folder outside the build output. `DataPaths` walks up from the exe until it finds a `local/` folder and uses `local/private-data`, so the database, settings, backups and error log stay private, out of git, and survive republishing. If no `local` folder is found, it falls back to files next to the exe.
- The CLI shares the same database and rules as the desktop app. It resolves the same database path, honors `JOBTRACKER_DB` as an override, and reads `GhostInactiveDays` from `settings.json` so both entry points agree on the ghosting threshold.

## Limits

- Local single-user app. No login, sync, or cloud.
- The database schema is created once by `EnsureCreated`. The `FollowUpAt` and `SavedAt` columns, `Companies` table, `CompanyId` column and the `JobTitle` merge are upgraded on startup; for other model changes, delete `jobtracker.db` (`local/private-data` when the `local` folder exists, otherwise next to the exe) and re-import your CSV. The schema steps are not wrapped in a transaction, but a file copy of the database is taken before they run.
- CSV backups include the main fields, notes and status history. The SQLite backup remains the exact recovery copy and should be used to restore the database. The pre-upgrade file copy is a plain copy, so it is safe only while the app runs as a single user and the database is not in WAL mode.
- No scraping of job boards. Import is manual via file.
- Not every import format round-trips perfectly. PDF and some binary formats are read on a best-effort basis. Files inside archives that cannot be read are skipped without a name in the report.
- The DatePicker calendar popup and scroll bars still use the default Windows style.
- Errors are logged in `error.log`, which rotates to `error-<timestamp>.log` files when it grows past 512 KB. There is no remote logging.

## License

MIT. See [LICENSE](LICENSE).
