using System;
using System.Threading.Tasks;
using CommandLine;
using Ignixa.Abstractions;

namespace Microsoft.Health.Fhir.Anonymizer.DataFactoryTool
{
    public class Options
    {
        [Option('f', "force", Required = false, HelpText = "Force overwrite the exist blob files in the output container.")]
        public bool Force { get; set; }
    }

    partial class Program
    {
        private static partial ISchema GetSchema();

        static async Task Main(string[] args)
        {
            var schema = GetSchema();
            await Parser.Default.ParseArguments<Options>(args)
               .MapResult(async option => await new DataFactoryCustomActivity(schema).Run(option.Force).ConfigureAwait(false), _ => Task.FromResult(1)).ConfigureAwait(false);
        }
    }
}
