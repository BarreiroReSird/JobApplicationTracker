using JobTracker.Application.Import;
using JobTracker.Application.Models;

namespace JobTracker.Application.Services;

public static class CareerCsvImporter
{
    public static List<ImportedApplication> Parse(string csvContent)
    {
        var rows = DelimitedTextParser.Parse(csvContent);
        return ApplicationTableImporter.Parse(rows);
    }
}
