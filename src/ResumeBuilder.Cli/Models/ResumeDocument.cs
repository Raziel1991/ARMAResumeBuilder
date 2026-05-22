namespace ResumeBuilder.Cli.Models;

public sealed class ResumeDocument
{
    public JobPostingInfo? JobPosting { get; set; }
    public string? FullName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? LinkedIn { get; set; }
    public string? GitHub { get; set; }
    public string? Location { get; set; }
    public string? TargetRole { get; set; }
    public string? ProfessionalSummary { get; set; }
    public List<string>? TechnicalSkills { get; set; } = new();
    public List<ExperienceItem>? Experience { get; set; } = new();
    public List<ProjectItem>? Projects { get; set; } = new();
    public List<string>? Education { get; set; } = new();
    public List<string>? Certifications { get; set; } = new();
}

