# JobApplicationTracker

A simple .NET desktop app to track job applications, status changes, and basic response metrics.

The main app is a WPF window in `src/JobTracker.Desktop`. The business rules stay in `src/JobTracker.Domain` so the window code remains simple.

## Why this project exists

I apply to jobs often and I used a spreadsheet to track applications, but it was hard to see status changes, response times, and which sources worked best. This app keeps the same data in a small Windows desktop program with clear status rules and simple statistics.

## Requirements

- Windows 10 or Windows 11
- .NET 10 SDK or newer
- Visual Studio Community or Visual Studio Code

## Run in Visual Studio Community

1. Install Visual Studio Community with the ".NET desktop development" workload.
2. Open `JobTracker.sln`.
3. In Solution Explorer, right-click `JobTracker.Desktop` and choose "Set as Startup Project".
4. Press `F5` to run with debugging, or `Ctrl+F5` to run without debugging.

## Run in Visual Studio Code

1. Install Visual Studio Code.
2. Install the "C# Dev Kit" extension from Microsoft.
3. Open this folder in VS Code.
4. Wait for the project restore to finish.
5. Open the Solution Explorer, select `JobTracker.Desktop`, and press `F5`.

If the WPF debugger does not start correctly, you can also run the app from the terminal:

```powershell
dotnet run --project src/JobTracker.Desktop
```

## Useful commands

```powershell
dotnet restore JobTracker.sln
dotnet build JobTracker.sln
dotnet test JobTracker.sln
dotnet run --project src/JobTracker.Desktop
```

## Project layout

- `src/JobTracker.Domain`: entities, enums, and business rules.
- `src/JobTracker.Application`: use cases and calculations.
- `src/JobTracker.Infrastructure`: SQLite data access.
- `src/JobTracker.Desktop`: WPF window and user interface.
- `src/JobTracker.CLI`: console project.
- `tests/JobTracker.UnitTests`: xUnit tests.
