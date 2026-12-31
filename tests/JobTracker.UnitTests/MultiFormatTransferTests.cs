using JobTracker.Application.Export;
using JobTracker.Application.Import;
using JobTracker.Application.Services;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using Microsoft.Data.Sqlite;

namespace JobTracker.UnitTests;

public class MultiFormatTransferTests
{
    private static JobApplication CreateApp()
    {
        var app = new JobApplication(
            "Acme, Inc",
            "Backend Developer",
            WorkModel.Remote,
            location: "Portugal",
            source: "LinkedIn",
            postLink: "https://example.com/job/1",
            companyWebsite: "https://example.com",
            techStack: "C#;.NET",
            salaryRange: "3000-4000",
            askedSalaryRange: "3500",
            notes: "Referred by a friend",
            contractMonths: 12,
            appliedAt: new DateTimeOffset(2026, 11, 17, 0, 0, 0, TimeSpan.Zero));
        app.AddInterview(1, new DateTimeOffset(2026, 11, 25, 0, 0, 0, TimeSpan.Zero));
        return app;
    }

    private static List<JobTracker.Application.Models.ImportedApplication> RoundTrip(string extension)
    {
        var bytes = ApplicationFileExporter.Export(new[] { CreateApp() }, extension);
        using var stream = new MemoryStream(bytes);
        return ApplicationFileImporter.Import(stream, $"apps{extension}");
    }

    [Fact]
    public void Import_Json_ReadsArrayOfObjects()
    {
        const string json = """
            [
              { "Company": "Acme", "Role": "Dev", "AppliedAt": "2026-11-17", "Status": "Applied" },
              { "Company": "Globex", "Role": "Ops", "AppliedAt": "2026-11-18", "Status": "Rejected" }
            ]
            """;

        var items = ImportFromText(json, "apps.json");

        Assert.Equal(2, items.Count);
        Assert.Equal("Acme", items[0].CompanyName);
        Assert.Equal(ApplicationStatus.Rejected, items[1].Status);
    }

    [Fact]
    public void Import_Ndjson_ReadsOneObjectPerLine()
    {
        const string ndjson = """
            {"Company":"Acme","Role":"Dev","AppliedAt":"2026-11-17","Status":"Applied"}
            {"Company":"Globex","Role":"Ops","AppliedAt":"2026-11-18","Status":"Interview"}
            """;

        var items = ImportFromText(ndjson, "apps.ndjson");

        Assert.Equal(2, items.Count);
        Assert.Equal(ApplicationStatus.Interview, items[1].Status);
    }

    [Fact]
    public void Import_Xml_ReadsApplicationElements()
    {
        const string xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <Applications>
              <Application>
                <Company>Acme</Company>
                <Role>Dev</Role>
                <AppliedAt>2026-11-17</AppliedAt>
                <Status>Applied</Status>
              </Application>
              <Application>
                <Company>Globex</Company>
                <Role>Ops</Role>
                <AppliedAt>2026-11-18</AppliedAt>
                <Status>Rejected</Status>
              </Application>
            </Applications>
            """;

        var items = ImportFromText(xml, "apps.xml");

        Assert.Equal(2, items.Count);
        Assert.Equal("Acme", items[0].CompanyName);
        Assert.Equal(ApplicationStatus.Rejected, items[1].Status);
    }

    [Fact]
    public void Import_Sql_ReadsInsertStatements()
    {
        const string sql = """
            CREATE TABLE JobApplications (Company TEXT, Role TEXT, AppliedAt TEXT, Status TEXT);
            INSERT INTO JobApplications (Company, Role, AppliedAt, Status)
            VALUES ('Acme', 'Dev', '2026-11-17', 'Applied'),
                   ('Globex', 'Ops', '2026-11-18', 'Rejected');
            """;

        var items = ImportFromText(sql, "apps.sql");

        Assert.Equal(2, items.Count);
        Assert.Equal("Acme", items[0].CompanyName);
        Assert.Equal(ApplicationStatus.Rejected, items[1].Status);
    }

    [Theory]
    [InlineData(".csv")]
    [InlineData(".tsv")]
    [InlineData(".json")]
    [InlineData(".ndjson")]
    [InlineData(".xml")]
    [InlineData(".sql")]
    [InlineData(".xlsx")]
    [InlineData(".parquet")]
    [InlineData(".avro")]
    [InlineData(".bson")]
    public void Export_ThenImport_RoundTripsApplication(string extension)
    {
        var items = RoundTrip(extension);

        var item = Assert.Single(items);
        Assert.Equal("Acme, Inc", item.CompanyName);
        Assert.Equal("Backend Developer", item.RoleTitle);
        Assert.Equal("Portugal", item.Location);
        Assert.Equal("LinkedIn", item.Source);
        Assert.Equal("C#;.NET", item.TechStack);
        Assert.Equal(12, item.ContractMonths);
        Assert.Equal(new DateTimeOffset(2026, 11, 25, 0, 0, 0, TimeSpan.Zero), item.InterviewDates[1]);
    }

    [Fact]
    public void Export_Xlsx_ThenImport_XlsExtension_StillReads()
    {
        var bytes = ApplicationFileExporter.Export(new[] { CreateApp() }, ".xlsx");
        using var stream = new MemoryStream(bytes);

        var items = ApplicationFileImporter.Import(stream, "apps.xls");

        var item = Assert.Single(items);
        Assert.Equal("Acme, Inc", item.CompanyName);
    }

    [Fact]
    public void Import_Directory_ReadsSupportedFilesInside()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"jobtracker-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            var bytes = ApplicationFileExporter.Export(new[] { CreateApp() }, ".parquet");
            File.WriteAllBytes(Path.Combine(directory, "data.parquet"), bytes);
            File.WriteAllText(Path.Combine(directory, "notes.txt"), "ignored");

            var items = ApplicationFileImporter.Import(directory);

            var item = Assert.Single(items);
            Assert.Equal("Acme, Inc", item.CompanyName);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Import_Directory_ReportsFilesThatCannotBeRead()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"jobtracker-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            var bytes = ApplicationFileExporter.Export(new[] { CreateApp() }, ".parquet");
            File.WriteAllBytes(Path.Combine(directory, "data.parquet"), bytes);
            File.WriteAllBytes(Path.Combine(directory, "broken.parquet"), new byte[] { 1, 2, 3 });

            var (items, skippedFiles) = ApplicationFileImporter.ImportWithIssues(directory);

            Assert.Single(items);
            var skipped = Assert.Single(skippedFiles);
            Assert.Equal("broken.parquet", skipped.FileName);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Import_SqliteBackup_ReadsTablesAndInterviews()
    {
        var path = Path.Combine(Path.GetTempPath(), $"jobtracker-test-{Guid.NewGuid():N}.db");
        try
        {
            using (var connection = new SqliteConnection($"Data Source={path};Pooling=False"))
            {
                connection.Open();
                Execute(connection, """
                    CREATE TABLE JobApplications (
                        Id INTEGER PRIMARY KEY,
                        CompanyName TEXT,
                        RoleTitle TEXT,
                        JobTitle TEXT,
                        WorkModel TEXT,
                        Location TEXT,
                        Source TEXT,
                        PostLink TEXT,
                        CompanyWebsite TEXT,
                        TechStack TEXT,
                        SalaryRange TEXT,
                        AskedSalaryRange TEXT,
                        ContractMonths INTEGER,
                        CurrentStatus TEXT,
                        AppliedAt TEXT,
                        RejectedAt TEXT,
                        HiredAt TEXT,
                        FollowUpAt TEXT,
                        Notes TEXT,
                        LastUpdatedAt TEXT
                    );
                    CREATE TABLE Interviews (
                        Id INTEGER PRIMARY KEY,
                        JobApplicationId INTEGER,
                        Round INTEGER,
                        Date TEXT
                    );
                    INSERT INTO JobApplications (Id, CompanyName, RoleTitle, JobTitle, WorkModel, Location, Source, AppliedAt, CurrentStatus, Notes)
                    VALUES (1, 'Acme', 'Dev', 'Backend Dev', 'Remote', 'Portugal', 'LinkedIn', '2026-11-17', 'Applied', 'Test note');
                    INSERT INTO Interviews (JobApplicationId, Round, Date) VALUES (1, 1, '2026-11-25');
                    """);
            }

            var items = ApplicationFileImporter.Import(path);

            var item = Assert.Single(items);
            Assert.Equal("Acme", item.CompanyName);
            Assert.Equal("Dev", item.RoleTitle);
            Assert.Equal("Test note", item.Notes);
            Assert.Equal(new DateTimeOffset(2026, 11, 25, 0, 0, 0, TimeSpan.Zero), item.InterviewDates[1]);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    private static void Execute(SqliteConnection connection, string script)
    {
        foreach (var statement in script.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            using var command = connection.CreateCommand();
            command.CommandText = statement;
            command.ExecuteNonQuery();
        }
    }

    private static List<JobTracker.Application.Models.ImportedApplication> ImportFromText(string content, string fileName)
    {
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(content));
        return ApplicationFileImporter.Import(stream, fileName);
    }
}
