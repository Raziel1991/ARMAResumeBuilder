namespace ResumeBuilder.Cli.Models;

public sealed class ProjectItem
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public List<string>? SourceProjectIds { get; set; } = new();
    public List<string>? Bullets { get; set; } = new();
}

