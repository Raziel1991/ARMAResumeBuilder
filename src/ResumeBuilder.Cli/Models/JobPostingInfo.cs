namespace ResumeBuilder.Cli.Models;

public sealed class JobPostingInfo
{
    public string? Company { get; set; }
    public string? JobTitle { get; set; }
    public string? JobPostingUrl { get; set; }
    public string? JobPostingDate { get; set; }
    public string? JobLocation { get; set; }
    public string? EmploymentType { get; set; }
    public string? SalaryBase { get; set; }
    public string? SalaryTop { get; set; }
    public string? SalaryCurrency { get; set; }
    public string? SalaryPeriod { get; set; }
    public string? SourceSite { get; set; }
    public string? JobId { get; set; }
    public string? JobDescription { get; set; }
    public List<string>? Responsibilities { get; set; } = new();
    public List<string>? Qualifications { get; set; } = new();
    public string? GeneratedDate { get; set; }
    public string? ApplicationStatus { get; set; } = "ResumeGenerated";
    public string? Notes { get; set; }
}

