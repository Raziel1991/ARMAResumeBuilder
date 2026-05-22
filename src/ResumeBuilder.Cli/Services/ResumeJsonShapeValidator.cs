using System.Text.Json;

namespace ResumeBuilder.Cli.Services;

public static class ResumeJsonShapeValidator
{
    public static IReadOnlyList<string> Validate(string json)
    {
        var errors = new List<string>();

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
        {
            errors.Add("Root JSON value must be an object.");
            return errors;
        }

        if (!TryGetProperty(root, "jobPosting", out var jobPosting) || jobPosting.ValueKind != JsonValueKind.Object)
        {
            errors.Add("jobPosting must be an object.");
        }
        else
        {
            RequireArray(jobPosting, "responsibilities", "jobPosting.responsibilities", errors);
            RequireArray(jobPosting, "qualifications", "jobPosting.qualifications", errors);
        }

        RequireArray(root, "technicalSkills", "technicalSkills", errors);
        RequireArray(root, "experience", "experience", errors);

        if (TryGetProperty(root, "experience", out var experience) && experience.ValueKind == JsonValueKind.Array)
        {
            var index = 0;
            foreach (var item in experience.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.Object)
                {
                    RequireArray(item, "bullets", $"experience[{index}].bullets", errors);
                }

                index++;
            }
        }

        if (TryGetProperty(root, "projects", out var projects))
        {
            if (projects.ValueKind != JsonValueKind.Array)
            {
                errors.Add("projects must be an array when provided.");
            }
            else
            {
                var index = 0;
                foreach (var item in projects.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.Object)
                    {
                        RequireArray(item, "sourceProjectIds", $"projects[{index}].sourceProjectIds", errors);
                        RequireArray(item, "bullets", $"projects[{index}].bullets", errors);
                    }

                    index++;
                }
            }
        }

        RequireOptionalArray(root, "education", "education", errors);
        RequireOptionalArray(root, "certifications", "certifications", errors);

        return errors;
    }

    private static void RequireArray(JsonElement parent, string propertyName, string displayName, List<string> errors)
    {
        if (!TryGetProperty(parent, propertyName, out var property))
        {
            errors.Add($"{displayName} must be an array.");
            return;
        }

        if (property.ValueKind != JsonValueKind.Array)
        {
            errors.Add($"{displayName} must be an array.");
        }
    }

    private static void RequireOptionalArray(JsonElement parent, string propertyName, string displayName, List<string> errors)
    {
        if (TryGetProperty(parent, propertyName, out var property) && property.ValueKind != JsonValueKind.Array)
        {
            errors.Add($"{displayName} must be an array when provided.");
        }
    }

    private static bool TryGetProperty(JsonElement parent, string propertyName, out JsonElement value)
    {
        foreach (var property in parent.EnumerateObject())
        {
            if (string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }
}

