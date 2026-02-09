using System.CommandLine;
using Ignixa.Specification.Generated;

namespace Ignixa.Anonymizer.CommandLineTool;

class Program
{
    static async Task<int> Main(string[] args)
    {
        var rootCommand = new RootCommand("FHIR data anonymization tool supporting multiple FHIR versions");

        AddFhirVersionCommands(rootCommand, "stu3", new STU3CoreSchemaProvider());
        AddFhirVersionCommands(rootCommand, "r4", new R4CoreSchemaProvider());
        AddFhirVersionCommands(rootCommand, "r4b", new R4BCoreSchemaProvider());
        AddFhirVersionCommands(rootCommand, "r5", new R5CoreSchemaProvider());
        AddFhirVersionCommands(rootCommand, "r6", new R6CoreSchemaProvider());

        return await rootCommand.Parse(args).InvokeAsync();
    }

    private static void AddFhirVersionCommands(RootCommand root, string versionCode, Ignixa.Abstractions.IFhirSchemaProvider schema)
    {
        var command = new Command(versionCode, $"Anonymize FHIR {versionCode.ToUpperInvariant()} resources");
        command.Subcommands.Add(AnonymizeCommand.Create(schema));
        root.Subcommands.Add(command);
    }
}
