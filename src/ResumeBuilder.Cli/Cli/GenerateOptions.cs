namespace ResumeBuilder.Cli.Cli;

public sealed class GenerateOptions
{
    public string? Input { get; private init; }
    public string? OutputRoot { get; private init; }
    public string? Output { get; private init; }
    public bool ShowHelp { get; private init; }

    public static GenerateOptions Parse(string[] args)
    {
        var input = default(string);
        var outputRoot = default(string);
        var output = default(string);
        var showHelp = false;

        for (var index = 0; index < args.Length; index++)
        {
            var arg = args[index];

            if (arg is "-h" or "--help" or "/?")
            {
                showHelp = true;
                continue;
            }

            var option = arg;
            var value = default(string);
            var equalsIndex = arg.IndexOf('=', StringComparison.Ordinal);
            if (equalsIndex > 0)
            {
                option = arg[..equalsIndex];
                value = arg[(equalsIndex + 1)..];
            }

            switch (option)
            {
                case "--input":
                    input = value ?? ReadValue(args, ref index, option);
                    break;
                case "--output-root":
                    outputRoot = value ?? ReadValue(args, ref index, option);
                    break;
                case "--output":
                    output = value ?? ReadValue(args, ref index, option);
                    break;
                default:
                    throw new ResumeBuilderException($"Unknown option '{arg}'.");
            }
        }

        return new GenerateOptions
        {
            Input = input,
            OutputRoot = outputRoot,
            Output = output,
            ShowHelp = showHelp
        };
    }

    private static string ReadValue(string[] args, ref int index, string option)
    {
        if (index + 1 >= args.Length || args[index + 1].StartsWith("--", StringComparison.Ordinal))
        {
            throw new ResumeBuilderException($"Missing value for {option}.");
        }

        index++;
        return args[index];
    }
}

