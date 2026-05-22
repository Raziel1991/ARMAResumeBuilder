namespace ResumeBuilder.Cli;

public sealed class ResumeBuilderException : Exception
{
    public ResumeBuilderException(string message)
        : base(message)
    {
    }
}

