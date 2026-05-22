# ResumeBuilder

ResumeBuilder is a cross-platform C#/.NET CLI for generating ATS-friendly DOCX resumes from a structured `tailored-resume.json` file.

The tool:

- Runs on Windows and Linux.
- Uses Open XML SDK for DOCX generation.
- Uses Microsoft.Data.Sqlite for local tracking.
- Does not use Microsoft Office Interop.
- Does not require Microsoft Word.
- Supports relative paths on both Windows and Linux.

## Build

```bash
dotnet build src/ResumeBuilder.Cli/ResumeBuilder.Cli.csproj
```

## Run During Development

```bash
dotnet run --project src/ResumeBuilder.Cli -- generate --input data/tailored-resume.sample.json --output-root ./applications
```

## Published Usage

Linux:

```bash
./ResumeBuilder generate --input tailored-resume.json --output-root ./applications
```

Windows:

```powershell
.\ResumeBuilder.exe generate --input .\tailored-resume.json --output-root .\applications
```

Optional direct output path:

```bash
./ResumeBuilder generate --input ./data/tailored-resume.json --output ./output/resume.docx
```

## Publish

```bash
dotnet publish src/ResumeBuilder.Cli/ResumeBuilder.Cli.csproj -c Release -r linux-x64 -p:PublishSingleFile=true --self-contained true -o publish/linux-x64
dotnet publish src/ResumeBuilder.Cli/ResumeBuilder.Cli.csproj -c Release -r win-x64 -p:PublishSingleFile=true --self-contained true -o publish/win-x64
```

Expected artifacts:

```text
publish/linux-x64/ResumeBuilder
publish/win-x64/ResumeBuilder.exe
```

