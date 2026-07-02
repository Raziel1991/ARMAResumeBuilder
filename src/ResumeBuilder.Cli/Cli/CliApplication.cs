using ResumeBuilder.Cli.Data;
using ResumeBuilder.Cli.Services;

namespace ResumeBuilder.Cli.Cli;

public static class CliApplication
{
    public static int Run(string[] args)
    {
        try
        {
            if (args.Length == 0)
            {
                WriteHelp();
                return 1;
            }

            if (IsHelp(args[0]))
            {
                WriteHelp();
                return 0;
            }

            var command = args[0].Trim().ToLowerInvariant();
            return command switch
            {
                "generate" => RunGenerate(args.Skip(1).ToArray()),
                _ => Fail($"Unknown command '{args[0]}'.")
            };
        }
        catch (ResumeBuilderException ex)
        {
            Console.Error.WriteLine($"Error: {ex.Message}");
            return 1;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Unexpected error: {ex.Message}");
            return 2;
        }
    }

    private static int RunGenerate(string[] args)
    {
        var options = GenerateOptions.Parse(args);
        if (options.ShowHelp)
        {
            WriteHelp();
            return 0;
        }

        if (string.IsNullOrWhiteSpace(options.Input))
        {
            throw new ResumeBuilderException("Missing required option --input.");
        }

        if (!string.IsNullOrWhiteSpace(options.Output) && !string.IsNullOrWhiteSpace(options.OutputRoot))
        {
            throw new ResumeBuilderException("Use either --output or --output-root, not both.");
        }

        var inputPath = Path.GetFullPath(options.Input);
        var loader = new ResumeJsonLoader();
        var loadResult = loader.Load(inputPath);

        var validationErrors = ResumeValidator.Validate(loadResult.Document, loadResult.ShapeErrors);
        if (validationErrors.Count > 0)
        {
            throw new ResumeBuilderException(
                "Input validation failed:" + Environment.NewLine +
                string.Join(Environment.NewLine, validationErrors.Select(error => $"  - {error}")));
        }

        var resume = loadResult.Document;
        var outputService = new OutputFolderService();
        var outputPlan = string.IsNullOrWhiteSpace(options.Output)
            ? outputService.CreateForOutputRoot(options.OutputRoot ?? "./applications", resume.JobPosting!, resume.FullName)
            : outputService.CreateForOutput(options.Output);

        CopyInputJson(inputPath, outputPlan.JsonFilePath);

        var docxGenerator = new DocxResumeGenerator();
        docxGenerator.Generate(resume, outputPlan.ResumeFilePath);

        var trackingService = new ApplicationTrackingService();
        var trackingResult = trackingService.SaveOrUpdate(resume, outputPlan);

        MetadataWriter.Write(resume, outputPlan, inputPath, trackingService.DatabasePath, trackingResult);

        Console.WriteLine("Resume generated.");
        Console.WriteLine($"Output folder: {outputPlan.OutputFolder}");
        Console.WriteLine($"Resume: {outputPlan.ResumeFilePath}");
        Console.WriteLine($"Metadata: {outputPlan.MetadataFilePath}");
        Console.WriteLine($"Tracking database: {trackingService.DatabasePath}");
        Console.WriteLine($"Tracking record: {trackingResult.Id} ({(trackingResult.Created ? "created" : "updated")})");

        return 0;
    }

    private static void CopyInputJson(string inputPath, string destinationPath)
    {
        var destinationDirectory = Path.GetDirectoryName(destinationPath);
        if (!string.IsNullOrWhiteSpace(destinationDirectory))
        {
            Directory.CreateDirectory(destinationDirectory);
        }

        if (PathsAreSame(inputPath, destinationPath))
        {
            return;
        }

        File.Copy(inputPath, destinationPath, overwrite: true);
    }

    private static bool PathsAreSame(string left, string right)
    {
        var comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        return string.Equals(Path.GetFullPath(left), Path.GetFullPath(right), comparison);
    }

    private static int Fail(string message)
    {
        Console.Error.WriteLine($"Error: {message}");
        Console.Error.WriteLine();
        WriteHelp();
        return 1;
    }

    private static bool IsHelp(string arg)
    {
        return arg is "-h" or "--help" or "/?";
    }

    private static void WriteHelp()
    {
        Console.WriteLine("""
ResumeBuilder

Usage:
  ResumeBuilder generate --input <tailored-resume.json> --output-root <applications-folder>
  ResumeBuilder generate --input <tailored-resume.json> --output <resume.docx>

Examples:
  dotnet run --project src/ResumeBuilder.Cli -- generate --input data/tailored-resume.sample.json --output-root ./applications
  ./ResumeBuilder generate --input tailored-resume.json --output-root ./applications
  .\ResumeBuilder.exe generate --input .\tailored-resume.json --output-root .\applications
""");
    }
}
