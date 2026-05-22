using System.Text;
using System.Text.Json;
using ResumeBuilder.Cli.Models;

namespace ResumeBuilder.Cli.Services;

public sealed record ResumeLoadResult(ResumeDocument Document, IReadOnlyList<string> ShapeErrors);

public sealed class ResumeJsonLoader
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public ResumeLoadResult Load(string inputPath)
    {
        var fullInputPath = Path.GetFullPath(inputPath);
        if (!File.Exists(fullInputPath))
        {
            throw new ResumeBuilderException($"Input file does not exist: {fullInputPath}");
        }

        var json = File.ReadAllText(fullInputPath, Encoding.UTF8);

        IReadOnlyList<string> shapeErrors;
        ResumeDocument? document;
        try
        {
            shapeErrors = ResumeJsonShapeValidator.Validate(json);
            document = JsonSerializer.Deserialize<ResumeDocument>(json, SerializerOptions);
        }
        catch (JsonException ex)
        {
            throw new ResumeBuilderException($"Invalid JSON in {fullInputPath}: {ex.Message}");
        }

        if (document is null)
        {
            throw new ResumeBuilderException("Input JSON did not contain a resume document.");
        }

        return new ResumeLoadResult(document, shapeErrors);
    }
}
