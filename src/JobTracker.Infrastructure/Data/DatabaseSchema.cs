using System.Data;
using Microsoft.EntityFrameworkCore;

namespace JobTracker.Infrastructure.Data;

public static class DatabaseSchema
{
    public static void EnsureCurrentColumns(AppDbContext context)
    {
        WithOpenConnection(context, connection =>
        {
            var columns = GetColumns(connection, "JobApplications");

            if (!columns.Contains("FollowUpAt"))
            {
                Execute(connection, "ALTER TABLE \"JobApplications\" ADD COLUMN \"FollowUpAt\" TEXT NULL;");
            }

            if (!columns.Contains("ReplyReceivedAt"))
            {
                Execute(connection, "ALTER TABLE \"JobApplications\" ADD COLUMN \"ReplyReceivedAt\" TEXT NULL;");
            }

            if (!columns.Contains("SavedAt"))
            {
                Execute(connection, "ALTER TABLE \"JobApplications\" ADD COLUMN \"SavedAt\" TEXT NULL;");
                Execute(connection,
                    "UPDATE \"JobApplications\" SET \"SavedAt\" = \"AppliedAt\" WHERE \"SavedAt\" IS NULL;");
            }
        });
    }

    public static void EnsureMergedTitle(AppDbContext context)
    {
        WithOpenConnection(context, connection =>
        {
            var columns = GetColumns(connection, "JobApplications");

            if (!columns.Contains("JobTitle"))
            {
                return;
            }

            Execute(connection,
                "UPDATE \"JobApplications\" SET \"RoleTitle\" = \"JobTitle\" " +
                "WHERE (\"RoleTitle\" IS NULL OR TRIM(\"RoleTitle\") = '') " +
                "AND \"JobTitle\" IS NOT NULL AND TRIM(\"JobTitle\") != '';");
            Execute(connection, "ALTER TABLE \"JobApplications\" DROP COLUMN \"JobTitle\";");
        });
    }

    public static void EnsureCompanies(AppDbContext context)
    {
        WithOpenConnection(context, connection =>
        {
            Execute(connection,
                "CREATE TABLE IF NOT EXISTS \"Companies\" (" +
                "\"Id\" INTEGER NOT NULL CONSTRAINT \"PK_Companies\" PRIMARY KEY AUTOINCREMENT, " +
                "\"Name\" TEXT NOT NULL, " +
                "\"NormalizedName\" TEXT NOT NULL, " +
                "\"Website\" TEXT NULL);");
            Execute(connection,
                "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_Companies_NormalizedName\" ON \"Companies\" (\"NormalizedName\");");

            var columns = GetColumns(connection, "JobApplications");

            if (!columns.Contains("CompanyId"))
            {
                Execute(connection, "ALTER TABLE \"JobApplications\" ADD COLUMN \"CompanyId\" INTEGER NULL;");
            }
        });
    }

    private static void WithOpenConnection(AppDbContext context, Action<IDbConnection> action)
    {
        var connection = context.Database.GetDbConnection();
        var shouldClose = connection.State != ConnectionState.Open;

        if (shouldClose)
        {
            connection.Open();
        }

        try
        {
            action(connection);
        }
        finally
        {
            if (shouldClose)
            {
                connection.Close();
            }
        }
    }

    private static HashSet<string> GetColumns(IDbConnection connection, string tableName)
    {
        var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using var info = connection.CreateCommand();
        info.CommandText = $"PRAGMA table_info(\"{tableName}\");";
        using var reader = info.ExecuteReader();
        while (reader.Read())
        {
            columns.Add(reader.GetString(1));
        }

        return columns;
    }

    private static void Execute(IDbConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
