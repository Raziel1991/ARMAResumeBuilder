using System.Text.Json;
using Microsoft.Data.Sqlite;
using ResumeBuilder.Cli.Models;
using ResumeBuilder.Cli.Services;

namespace ResumeBuilder.Cli.Data;

public sealed record ApplicationTrackingResult(long Id, bool Created);

public sealed class ApplicationTrackingService
{
    public ApplicationTrackingService(string? databasePath = null)
    {
        DatabasePath = Path.GetFullPath(databasePath ?? Path.Combine(Directory.GetCurrentDirectory(), "storage", "ResumeTracker.db"));

        var databaseDirectory = Path.GetDirectoryName(DatabasePath);
        if (!string.IsNullOrWhiteSpace(databaseDirectory))
        {
            Directory.CreateDirectory(databaseDirectory);
        }
    }

    public string DatabasePath { get; }

    public ApplicationTrackingResult SaveOrUpdate(ResumeDocument resume, OutputPlan outputPlan)
    {
        var jobPosting = resume.JobPosting ?? throw new ResumeBuilderException("jobPosting is required.");
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = DatabasePath }.ToString());
        connection.Open();

        EnsureSchema(connection);

        var existingId = FindExistingId(connection, jobPosting, outputPlan);
        if (existingId.HasValue)
        {
            UpdateRecord(connection, existingId.Value, jobPosting, outputPlan);
            return new ApplicationTrackingResult(existingId.Value, Created: false);
        }

        var createdId = InsertRecord(connection, jobPosting, outputPlan);
        return new ApplicationTrackingResult(createdId, Created: true);
    }

    private static void EnsureSchema(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
CREATE TABLE IF NOT EXISTS JobApplications (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Company TEXT NOT NULL,
    JobTitle TEXT NOT NULL,
    JobPostingUrl TEXT,
    JobPostingDate TEXT,
    JobLocation TEXT,
    EmploymentType TEXT,
    SalaryBase TEXT,
    SalaryTop TEXT,
    SalaryCurrency TEXT,
    SalaryPeriod TEXT,
    SourceSite TEXT,
    JobId TEXT,
    JobDescription TEXT,
    ResponsibilitiesJson TEXT,
    QualificationsJson TEXT,
    GeneratedDate TEXT NOT NULL,
    ApplicationStatus TEXT NOT NULL,
    OutputFolder TEXT NOT NULL,
    ResumeFilePath TEXT NOT NULL,
    JsonFilePath TEXT NOT NULL,
    Notes TEXT,
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT NOT NULL
);
""";
        command.ExecuteNonQuery();
    }

    private static long? FindExistingId(SqliteConnection connection, JobPostingInfo jobPosting, OutputPlan outputPlan)
    {
        if (!string.IsNullOrWhiteSpace(jobPosting.JobPostingUrl))
        {
            var id = FindId(connection, "JobPostingUrl = @JobPostingUrl", command =>
            {
                command.Parameters.AddWithValue("@JobPostingUrl", jobPosting.JobPostingUrl.Trim());
            });

            if (id.HasValue)
            {
                return id;
            }
        }

        if (!string.IsNullOrWhiteSpace(jobPosting.JobId))
        {
            var id = FindId(connection, "Company = @Company AND JobTitle = @JobTitle AND JobId = @JobId", command =>
            {
                command.Parameters.AddWithValue("@Company", Value(jobPosting.Company));
                command.Parameters.AddWithValue("@JobTitle", Value(jobPosting.JobTitle));
                command.Parameters.AddWithValue("@JobId", jobPosting.JobId.Trim());
            });

            if (id.HasValue)
            {
                return id;
            }
        }

        return FindId(connection, "Company = @Company AND JobTitle = @JobTitle AND GeneratedDate = @GeneratedDate AND OutputFolder = @OutputFolder", command =>
        {
            command.Parameters.AddWithValue("@Company", Value(jobPosting.Company));
            command.Parameters.AddWithValue("@JobTitle", Value(jobPosting.JobTitle));
            command.Parameters.AddWithValue("@GeneratedDate", Value(jobPosting.GeneratedDate));
            command.Parameters.AddWithValue("@OutputFolder", outputPlan.OutputFolder);
        });
    }

    private static long? FindId(SqliteConnection connection, string whereClause, Action<SqliteCommand> bind)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT Id FROM JobApplications WHERE {whereClause} LIMIT 1;";
        bind(command);

        var result = command.ExecuteScalar();
        return result is null || result == DBNull.Value ? null : Convert.ToInt64(result);
    }

    private static long InsertRecord(SqliteConnection connection, JobPostingInfo jobPosting, OutputPlan outputPlan)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
INSERT INTO JobApplications (
    Company,
    JobTitle,
    JobPostingUrl,
    JobPostingDate,
    JobLocation,
    EmploymentType,
    SalaryBase,
    SalaryTop,
    SalaryCurrency,
    SalaryPeriod,
    SourceSite,
    JobId,
    JobDescription,
    ResponsibilitiesJson,
    QualificationsJson,
    GeneratedDate,
    ApplicationStatus,
    OutputFolder,
    ResumeFilePath,
    JsonFilePath,
    Notes,
    CreatedAt,
    UpdatedAt
) VALUES (
    @Company,
    @JobTitle,
    @JobPostingUrl,
    @JobPostingDate,
    @JobLocation,
    @EmploymentType,
    @SalaryBase,
    @SalaryTop,
    @SalaryCurrency,
    @SalaryPeriod,
    @SourceSite,
    @JobId,
    @JobDescription,
    @ResponsibilitiesJson,
    @QualificationsJson,
    @GeneratedDate,
    @ApplicationStatus,
    @OutputFolder,
    @ResumeFilePath,
    @JsonFilePath,
    @Notes,
    @CreatedAt,
    @UpdatedAt
);
SELECT last_insert_rowid();
""";

        BindParameters(command, jobPosting, outputPlan, includeCreatedAt: true);
        return Convert.ToInt64(command.ExecuteScalar());
    }

    private static void UpdateRecord(SqliteConnection connection, long id, JobPostingInfo jobPosting, OutputPlan outputPlan)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
UPDATE JobApplications
SET
    Company = @Company,
    JobTitle = @JobTitle,
    JobPostingUrl = @JobPostingUrl,
    JobPostingDate = @JobPostingDate,
    JobLocation = @JobLocation,
    EmploymentType = @EmploymentType,
    SalaryBase = @SalaryBase,
    SalaryTop = @SalaryTop,
    SalaryCurrency = @SalaryCurrency,
    SalaryPeriod = @SalaryPeriod,
    SourceSite = @SourceSite,
    JobId = @JobId,
    JobDescription = @JobDescription,
    ResponsibilitiesJson = @ResponsibilitiesJson,
    QualificationsJson = @QualificationsJson,
    GeneratedDate = @GeneratedDate,
    ApplicationStatus = @ApplicationStatus,
    OutputFolder = @OutputFolder,
    ResumeFilePath = @ResumeFilePath,
    JsonFilePath = @JsonFilePath,
    Notes = @Notes,
    UpdatedAt = @UpdatedAt
WHERE Id = @Id;
""";

        BindParameters(command, jobPosting, outputPlan, includeCreatedAt: false);
        command.Parameters.AddWithValue("@Id", id);
        command.ExecuteNonQuery();
    }

    private static void BindParameters(SqliteCommand command, JobPostingInfo jobPosting, OutputPlan outputPlan, bool includeCreatedAt)
    {
        var now = DateTimeOffset.UtcNow.ToString("O");

        command.Parameters.AddWithValue("@Company", Value(jobPosting.Company));
        command.Parameters.AddWithValue("@JobTitle", Value(jobPosting.JobTitle));
        command.Parameters.AddWithValue("@JobPostingUrl", DbValue(jobPosting.JobPostingUrl));
        command.Parameters.AddWithValue("@JobPostingDate", DbValue(jobPosting.JobPostingDate));
        command.Parameters.AddWithValue("@JobLocation", DbValue(jobPosting.JobLocation));
        command.Parameters.AddWithValue("@EmploymentType", DbValue(jobPosting.EmploymentType));
        command.Parameters.AddWithValue("@SalaryBase", DbValue(jobPosting.SalaryBase));
        command.Parameters.AddWithValue("@SalaryTop", DbValue(jobPosting.SalaryTop));
        command.Parameters.AddWithValue("@SalaryCurrency", DbValue(jobPosting.SalaryCurrency));
        command.Parameters.AddWithValue("@SalaryPeriod", DbValue(jobPosting.SalaryPeriod));
        command.Parameters.AddWithValue("@SourceSite", DbValue(jobPosting.SourceSite));
        command.Parameters.AddWithValue("@JobId", DbValue(jobPosting.JobId));
        command.Parameters.AddWithValue("@JobDescription", DbValue(jobPosting.JobDescription));
        command.Parameters.AddWithValue("@ResponsibilitiesJson", JsonSerializer.Serialize(jobPosting.Responsibilities ?? new List<string>()));
        command.Parameters.AddWithValue("@QualificationsJson", JsonSerializer.Serialize(jobPosting.Qualifications ?? new List<string>()));
        command.Parameters.AddWithValue("@GeneratedDate", Value(jobPosting.GeneratedDate));
        command.Parameters.AddWithValue("@ApplicationStatus", Value(jobPosting.ApplicationStatus));
        command.Parameters.AddWithValue("@OutputFolder", outputPlan.OutputFolder);
        command.Parameters.AddWithValue("@ResumeFilePath", outputPlan.ResumeFilePath);
        command.Parameters.AddWithValue("@JsonFilePath", outputPlan.JsonFilePath);
        command.Parameters.AddWithValue("@Notes", DbValue(jobPosting.Notes));
        command.Parameters.AddWithValue("@UpdatedAt", now);

        if (includeCreatedAt)
        {
            command.Parameters.AddWithValue("@CreatedAt", now);
        }
    }

    private static object DbValue(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? DBNull.Value : value.Trim();
    }

    private static string Value(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
    }
}

