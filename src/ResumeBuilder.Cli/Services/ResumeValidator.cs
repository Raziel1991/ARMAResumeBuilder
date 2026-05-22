using ResumeBuilder.Cli.Models;

namespace ResumeBuilder.Cli.Services;

public static class ResumeValidator
{
    public static IReadOnlyList<string> Validate(ResumeDocument resume, IReadOnlyList<string> shapeErrors)
    {
        var errors = new List<string>(shapeErrors);

        if (resume.JobPosting is null)
        {
            errors.Add("jobPosting is required.");
            return errors;
        }

        var jobPosting = resume.JobPosting;
        Require(jobPosting.Company, "jobPosting.company", errors);
        Require(jobPosting.JobTitle, "jobPosting.jobTitle", errors);
        Require(jobPosting.GeneratedDate, "jobPosting.generatedDate", errors);
        Require(jobPosting.ApplicationStatus, "jobPosting.applicationStatus", errors);

        Require(resume.FullName, "fullName", errors);
        Require(resume.Email, "email", errors);
        Require(resume.Location, "location", errors);
        Require(resume.ProfessionalSummary, "professionalSummary", errors);
        RequireAtLeastOne(resume.TechnicalSkills, "technicalSkills", errors);
        RequireAtLeastOne(resume.Experience, "experience", errors);

        ValidatePlainTextList(jobPosting.Responsibilities, "jobPosting.responsibilities", errors);
        ValidatePlainTextList(jobPosting.Qualifications, "jobPosting.qualifications", errors);
        ValidatePlainTextList(resume.TechnicalSkills, "technicalSkills", errors);

        if (resume.Experience is not null)
        {
            for (var index = 0; index < resume.Experience.Count; index++)
            {
                var experience = resume.Experience[index];
                Require(experience.Company, $"experience[{index}].company", errors);
                Require(experience.JobTitle, $"experience[{index}].jobTitle", errors);
                Require(experience.Location, $"experience[{index}].location", errors);
                Require(experience.DateRange, $"experience[{index}].dateRange", errors);
                RequireAtLeastOne(experience.Bullets, $"experience[{index}].bullets", errors);
                ValidatePlainTextList(experience.Bullets, $"experience[{index}].bullets", errors);
            }
        }

        if (resume.Projects is not null)
        {
            for (var index = 0; index < resume.Projects.Count; index++)
            {
                var project = resume.Projects[index];
                Require(project.Name, $"projects[{index}].name", errors);
                Require(project.Description, $"projects[{index}].description", errors);
                RequireAtLeastOne(project.Bullets, $"projects[{index}].bullets", errors);
                ValidatePlainTextList(project.SourceProjectIds, $"projects[{index}].sourceProjectIds", errors);
                ValidatePlainTextList(project.Bullets, $"projects[{index}].bullets", errors);
            }
        }

        ValidatePlainTextList(resume.Education, "education", errors);
        ValidatePlainTextList(resume.Certifications, "certifications", errors);

        return errors;
    }

    private static void Require(string? value, string fieldName, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors.Add($"{fieldName} is required.");
        }
    }

    private static void RequireAtLeastOne<T>(IReadOnlyCollection<T>? values, string fieldName, List<string> errors)
    {
        if (values is null || values.Count == 0)
        {
            errors.Add($"{fieldName} must contain at least one item.");
        }
    }

    private static void ValidatePlainTextList(IEnumerable<string>? values, string fieldName, List<string> errors)
    {
        if (values is null)
        {
            return;
        }

        var index = 0;
        foreach (var value in values)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                errors.Add($"{fieldName}[{index}] must not be empty.");
            }
            else if (!IsPlainSingleLineText(value))
            {
                errors.Add($"{fieldName}[{index}] must be single-line plain text and must not contain markdown tables.");
            }

            index++;
        }
    }

    private static bool IsPlainSingleLineText(string value)
    {
        if (value.Contains('\n') || value.Contains('\r'))
        {
            return false;
        }

        if (ContainsMarkdownTable(value))
        {
            return false;
        }

        return value.All(character => !char.IsControl(character) || character == '\t');
    }

    private static bool ContainsMarkdownTable(string value)
    {
        return value.Count(character => character == '|') >= 2 ||
               value.Contains("---|", StringComparison.Ordinal) ||
               value.Contains("|---", StringComparison.Ordinal);
    }
}

