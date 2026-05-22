namespace ResumeBuilder.Cli.Models;

public sealed class ExperienceItem
{
    public string? Company { get; set; }
    public string? JobTitle { get; set; }
    public string? Location { get; set; }
    public string? DateRange { get; set; }
    public List<string>? Bullets { get; set; } = new();
}

