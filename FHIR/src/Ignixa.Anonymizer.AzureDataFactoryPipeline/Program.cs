using System.CommandLine;
using Ignixa.Abstractions;
using Ignixa.Specification.Generated;

namespace Ignixa.Anonymizer.AzureDataFactoryPipeline;

class Program
{
    static async Task<int> Main(string[] args)
    {
        var rootCommand = new RootCommand("FHIR data anonymization pipeline for Azure Data Factory");

        AddFhirVersionCommand(rootCommand, "stu3", new STU3CoreSchemaProvider());
        AddFhirVersionCommand(rootCommand, "r4", new R4CoreSchemaProvider());
        AddFhirVersionCommand(rootCommand, "r4b", new R4BCoreSchemaProvider());
        AddFhirVersionCommand(rootCommand, "r5", new R5CoreSchemaProvider());
        AddFhirVersionCommand(rootCommand, "r6", new R6CoreSchemaProvider());

        return await rootCommand.Parse(args).InvokeAsync();
    }

    private static void AddFhirVersionCommand(RootCommand root, string versionCode, ISchema schema)
    {
        var command = new Command(versionCode, $"Process FHIR {versionCode.ToUpperInvariant()} resources");

        var forceOption = new Option<bool>("--force")
        {
            Description = "Force overwrite existing blob files in the output container",
            DefaultValueFactory = _ => false
        };
        command.Options.Add(forceOption);

        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var force = parseResult.GetValue(forceOption);
            System.Net.ServicePointManager.DefaultConnectionLimit = 128;
            await new DataFactoryCustomActivity(schema).Run(force).ConfigureAwait(false);
        });

        root.Subcommands.Add(command);
    }
}
