using System.Globalization;
using System.Text;
using ResumeBuilder.Cli.Models;

namespace ResumeBuilder.Cli.Services;

public sealed record OutputPlan(
    string OutputFolder,
    string ResumeFilePath,
    string JsonFilePath,
    string MetadataFilePath);

public sealed class OutputFolderService
{
    private static readonly HashSet<string> ReservedWindowsNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON",
        "PRN",
        "AUX",
        "NUL",
        "COM1",
        "COM2",
        "COM3",
        "COM4",
        "COM5",
        "COM6",
        "COM7",
        "COM8",
        "COM9",
        "LPT1",
        "LPT2",
        "LPT3",
        "LPT4",
        "LPT5",
        "LPT6",
        "LPT7",
        "LPT8",
        "LPT9"
    };

    public OutputPlan CreateForOutputRoot(string outputRoot, JobPostingInfo jobPosting, string? fullName)
    {
        var fullOutputRoot = Path.GetFullPath(outputRoot);
        Directory.CreateDirectory(fullOutputRoot);

        var folderName = BuildApplicationFolderName(jobPosting);
        var outputFolder = Path.Combine(fullOutputRoot, folderName);
        Directory.CreateDirectory(outputFolder);
        var resumeFileName = BuildResumeFileName(fullName);

        return new OutputPlan(
            outputFolder,
            Path.Combine(outputFolder, resumeFileName),
            Path.Combine(outputFolder, "tailored-resume.json"),
            Path.Combine(outputFolder, "metadata.json"));
    }

    public OutputPlan CreateForOutput(string output)
    {
        var resumeFilePath = Path.GetFullPath(output);
        var outputFolder = Path.GetDirectoryName(resumeFilePath);
        if (string.IsNullOrWhiteSpace(outputFolder))
        {
            outputFolder = Directory.GetCurrentDirectory();
            resumeFilePath = Path.Combine(outputFolder, Path.GetFileName(output));
        }

        Directory.CreateDirectory(outputFolder);

        return new OutputPlan(
            outputFolder,
            resumeFilePath,
            Path.Combine(outputFolder, "tailored-resume.json"),
            Path.Combine(outputFolder, "metadata.json"));
    }

    private static string BuildApplicationFolderName(JobPostingInfo jobPosting)
    {
        var company = SanitizeFolderSegment(jobPosting.Company);
        var jobTitle = SanitizeFolderSegment(jobPosting.JobTitle);

        var folderName = string.Join("_", new[] { company, jobTitle }.Where(segment => segment.Length > 0));
        return folderName.Length <= 180 ? folderName : folderName[..180].Trim('-', '_', '.');
    }

    private static string BuildResumeFileName(string? fullName)
    {
        var name = SanitizeFileNameSegment(fullName);
        return $"{name}_Resume.docx";
    }

    private static string ResolveDateSegment(string? value)
    {
        if (DateOnly.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var dateTime))
        {
            return dateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        return string.IsNullOrWhiteSpace(value) ? DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : value;
    }

    public static string SanitizeFolderSegment(string? value)
    {
        var normalized = (value ?? "unknown").Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder();
        var lastWasSeparator = false;

        foreach (var character in normalized)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(character);
            if (category == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (character <= 127 && char.IsLetterOrDigit(character))
            {
                builder.Append(character);
                lastWasSeparator = false;
                continue;
            }

            if (character == '-' || character == '_' || char.IsWhiteSpace(character))
            {
                AppendSeparator(builder, ref lastWasSeparator);
                continue;
            }

            AppendSeparator(builder, ref lastWasSeparator);
        }

        var sanitized = builder.ToString().Trim('-', '_', '.');
        if (string.IsNullOrWhiteSpace(sanitized))
        {
            sanitized = "unknown";
        }

        if (ReservedWindowsNames.Contains(sanitized))
        {
            sanitized = $"_{sanitized}";
        }

        return sanitized.Length <= 80 ? sanitized : sanitized[..80].Trim('-', '_', '.');
    }

    private static string SanitizeFileNameSegment(string? value)
    {
        var normalized = (value ?? "Resume").Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder();
        var lastWasSeparator = false;

        foreach (var character in normalized)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(character);
            if (category == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (character <= 127 && char.IsLetterOrDigit(character))
            {
                builder.Append(character);
                lastWasSeparator = false;
                continue;
            }

            if (character == '_' || character == '-' || char.IsWhiteSpace(character))
            {
                AppendFileNameSeparator(builder, ref lastWasSeparator);
                continue;
            }

            AppendFileNameSeparator(builder, ref lastWasSeparator);
        }

        var sanitized = builder.ToString().Trim('_', '-', '.');
        if (string.IsNullOrWhiteSpace(sanitized))
        {
            sanitized = "Resume";
        }

        if (ReservedWindowsNames.Contains(sanitized))
        {
            sanitized = $"_{sanitized}";
        }

        return sanitized.Length <= 100 ? sanitized : sanitized[..100].Trim('_', '-', '.');
    }

    private static void AppendSeparator(StringBuilder builder, ref bool lastWasSeparator)
    {
        if (!lastWasSeparator && builder.Length > 0)
        {
            builder.Append('-');
            lastWasSeparator = true;
        }
    }

    private static void AppendFileNameSeparator(StringBuilder builder, ref bool lastWasSeparator)
    {
        if (!lastWasSeparator && builder.Length > 0)
        {
            builder.Append('_');
            lastWasSeparator = true;
        }
    }
}
