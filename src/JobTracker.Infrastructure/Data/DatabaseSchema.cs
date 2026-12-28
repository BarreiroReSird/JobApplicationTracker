using System.Data;
using Microsoft.EntityFrameworkCore;

namespace JobTracker.Infrastructure.Data;

public static class DatabaseSchema
{
    public static void EnsureCurrentColumns(AppDbContext context)
    {
        var connection = context.Database.GetDbConnection();
        var shouldClose = connection.State != ConnectionState.Open;

        if (shouldClose)
        {
            connection.Open();
        }

        try
        {
            var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var info = connection.CreateCommand())
            {
                info.CommandText = "PRAGMA table_info(\"JobApplications\");";
                using var reader = info.ExecuteReader();
                while (reader.Read())
                {
                    columns.Add(reader.GetString(1));
                }
            }

            if (!columns.Contains("FollowUpAt"))
            {
                using var alter = connection.CreateCommand();
                alter.CommandText = "ALTER TABLE \"JobApplications\" ADD COLUMN \"FollowUpAt\" TEXT NULL;";
                alter.ExecuteNonQuery();
            }

            if (!columns.Contains("ReplyReceivedAt"))
            {
                using var alter = connection.CreateCommand();
                alter.CommandText = "ALTER TABLE \"JobApplications\" ADD COLUMN \"ReplyReceivedAt\" TEXT NULL;";
                alter.ExecuteNonQuery();
            }
        }
        finally
        {
            if (shouldClose)
            {
                connection.Close();
            }
        }
    }
}
