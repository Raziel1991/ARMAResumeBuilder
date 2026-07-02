using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using ResumeBuilder.Cli.Models;
using ResumeBuilder.Cli.Templates;

namespace ResumeBuilder.Cli.Services;

public sealed class DocxResumeGenerator
{
    private const int BulletNumberingId = 1;

    public void Generate(ResumeDocument resume, string outputPath)
    {
        var fullOutputPath = Path.GetFullPath(outputPath);
        var outputDirectory = Path.GetDirectoryName(fullOutputPath);
        if (!string.IsNullOrWhiteSpace(outputDirectory))
        {
            Directory.CreateDirectory(outputDirectory);
        }

        if (File.Exists(fullOutputPath))
        {
            File.Delete(fullOutputPath);
        }

        using var document = WordprocessingDocument.Create(fullOutputPath, WordprocessingDocumentType.Document);
        var mainPart = document.AddMainDocumentPart();
        mainPart.Document = new Document(new Body());
        AddNumbering(mainPart);

        var body = mainPart.Document.Body ?? throw new ResumeBuilderException("DOCX body could not be created.");

        body.Append(CreateParagraph(Value(resume.FullName).ToUpperInvariant(), AtsBasicTemplate.NameFontSize, bold: true, JustificationValues.Center, after: 40));
        body.Append(CreateParagraph(BuildContactLine(resume), AtsBasicTemplate.ContactFontSize, bold: false, JustificationValues.Center, after: 220));

        AddSectionHeading(body, "PROFESSIONAL SUMMARY");
        body.Append(CreateParagraph(Value(resume.ProfessionalSummary), AtsBasicTemplate.BodyFontSize));

        AddSectionHeading(body, "TECHNICAL SKILLS");
        body.Append(CreateParagraph(string.Join(", ", CleanList(resume.TechnicalSkills)), AtsBasicTemplate.BodyFontSize));

        AddSectionHeading(body, "PROFESSIONAL EXPERIENCE");
        foreach (var item in resume.Experience ?? Enumerable.Empty<ExperienceItem>())
        {
            body.Append(CreateParagraph($"{Value(item.Company)} - {Value(item.JobTitle)}", AtsBasicTemplate.BodyFontSize, bold: true, after: 20));
            body.Append(CreateParagraph($"{Value(item.Location)} | {Value(item.DateRange)}", AtsBasicTemplate.BodyFontSize, italic: true, after: 40));
            foreach (var bullet in CleanList(item.Bullets))
            {
                body.Append(CreateBulletParagraph(bullet));
            }
        }

        if (resume.Projects?.Count > 0)
        {
            AddSectionHeading(body, "PROJECTS");
            foreach (var project in resume.Projects)
            {
                body.Append(CreateParagraph(Value(project.Name), AtsBasicTemplate.BodyFontSize, bold: true, after: 20));
                body.Append(CreateParagraph(Value(project.Description), AtsBasicTemplate.BodyFontSize, after: 40));
                foreach (var bullet in CleanList(project.Bullets))
                {
                    body.Append(CreateBulletParagraph(bullet));
                }
            }
        }

        if (resume.Education?.Count > 0)
        {
            AddSectionHeading(body, "EDUCATION");
            foreach (var education in CleanList(resume.Education))
            {
                body.Append(CreateParagraph(education, AtsBasicTemplate.BodyFontSize, after: 60));
            }
        }

        if (resume.Certifications?.Count > 0)
        {
            AddSectionHeading(body, "CERTIFICATIONS");
            foreach (var certification in CleanList(resume.Certifications))
            {
                body.Append(CreateParagraph(certification, AtsBasicTemplate.BodyFontSize, after: 60));
            }
        }

        body.Append(new SectionProperties(
            new PageSize
            {
                Width = 12240,
                Height = 15840
            },
            new PageMargin
            {
                Top = 720,
                Right = 720,
                Bottom = 720,
                Left = 720,
                Header = 0,
                Footer = 0,
                Gutter = 0
            }));

        mainPart.Document.Save();
    }

    private static void AddSectionHeading(Body body, string heading)
    {
        body.Append(CreateParagraph(heading, AtsBasicTemplate.SectionFontSize, bold: true, after: 80, before: 220));
    }

    private static string BuildContactLine(ResumeDocument resume)
    {
        var parts = new[]
        {
            resume.Email,
            resume.Phone,
            resume.LinkedIn,
            resume.GitHub,
            resume.Location
        };

        return string.Join(" | ", parts.Where(part => !string.IsNullOrWhiteSpace(part)).Select(Value));
    }

    private static Paragraph CreateBulletParagraph(string text)
    {
        var paragraphProperties = new ParagraphProperties(
            new NumberingProperties(
                new NumberingLevelReference { Val = 0 },
                new NumberingId { Val = BulletNumberingId }),
            new SpacingBetweenLines { After = "60", Line = "240", LineRule = LineSpacingRuleValues.Auto });

        return new Paragraph(paragraphProperties, CreateRun(text, AtsBasicTemplate.BodyFontSize));
    }

    private static Paragraph CreateParagraph(
        string text,
        string fontSize,
        bool bold = false,
        JustificationValues? justification = null,
        int after = 120,
        int before = 0,
        bool italic = false)
    {
        var paragraphProperties = new ParagraphProperties(
            new SpacingBetweenLines
            {
                Before = before.ToString(CultureInfo.InvariantCulture),
                After = after.ToString(CultureInfo.InvariantCulture),
                Line = "240",
                LineRule = LineSpacingRuleValues.Auto
            });

        if (justification.HasValue)
        {
            paragraphProperties.Append(new Justification { Val = justification.Value });
        }

        return new Paragraph(paragraphProperties, CreateRun(text, fontSize, bold, italic));
    }

    private static Run CreateRun(string text, string fontSize, bool bold = false, bool italic = false)
    {
        var runProperties = new RunProperties(
            new RunFonts
            {
                Ascii = AtsBasicTemplate.FontName,
                HighAnsi = AtsBasicTemplate.FontName,
                ComplexScript = AtsBasicTemplate.FontName
            },
            new FontSize { Val = fontSize });

        if (bold)
        {
            runProperties.Append(new Bold());
        }

        if (italic)
        {
            runProperties.Append(new Italic());
        }

        return new Run(runProperties, new Text(text) { Space = SpaceProcessingModeValues.Preserve });
    }

    private static void AddNumbering(MainDocumentPart mainPart)
    {
        var numberingPart = mainPart.AddNewPart<NumberingDefinitionsPart>();
        numberingPart.Numbering = new Numbering(
            new AbstractNum(
                new Level(
                    new StartNumberingValue { Val = 1 },
                    new NumberingFormat { Val = NumberFormatValues.Bullet },
                    new LevelText { Val = "\u2022" },
                    new LevelJustification { Val = LevelJustificationValues.Left },
                    new ParagraphProperties(new Indentation { Left = "360", Hanging = "180" }))
                {
                    LevelIndex = 0
                })
            {
                AbstractNumberId = 1
            },
            new NumberingInstance(new AbstractNumId { Val = 1 })
            {
                NumberID = BulletNumberingId
            });

        numberingPart.Numbering.Save();
    }

    private static IEnumerable<string> CleanList(IEnumerable<string>? values)
    {
        return values?
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(Value) ?? Enumerable.Empty<string>();
    }

    private static string Value(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
    }
}
