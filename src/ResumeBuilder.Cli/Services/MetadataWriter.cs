using System.Text;
using System.Text.Json;
using ResumeBuilder.Cli.Data;
using ResumeBuilder.Cli.Models;

namespace ResumeBuilder.Cli.Services;

public static class MetadataWriter
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true
    };

    public static void Write(
        ResumeDocument resume,
        OutputPlan outputPlan,
        string sourceJsonFilePath,
        string databasePath,
        ApplicationTrackingResult trackingResult)
    {
        var metadata = new
        {
            jobPosting = resume.JobPosting,
            generatedAtUtc = DateTimeOffset.UtcNow.ToString("O"),
            outputFolder = outputPlan.OutputFolder,
            resumeFilePath = outputPlan.ResumeFilePath,
            jsonFilePath = outputPlan.JsonFilePath,
            metadataFilePath = outputPlan.MetadataFilePath,
            sourceJsonFilePath = Path.GetFullPath(sourceJsonFilePath),
            databasePath,
            trackingRecordId = trackingResult.Id,
            trackingRecordCreated = trackingResult.Created
        };

        var metadataDirectory = Path.GetDirectoryName(outputPlan.MetadataFilePath);
        if (!string.IsNullOrWhiteSpace(metadataDirectory))
        {
            Directory.CreateDirectory(metadataDirectory);
        }

        var json = JsonSerializer.Serialize(metadata, SerializerOptions);
        File.WriteAllText(outputPlan.MetadataFilePath, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }
}

