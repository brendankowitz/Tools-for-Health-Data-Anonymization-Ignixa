using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Health.Fhir.Anonymizer.Core;
using Xunit;

namespace Microsoft.Health.Fhir.Anonymizer.FunctionalTests
{
    public static class FunctionalTestUtility
    {
        public static void VerifySingleJsonResourceFromFile(AnonymizerEngine engine, string testFile, string targetFile)
        {
            Console.WriteLine($"VerifySingleJsonResourceFromFile. TestFile: {testFile}, TargetFile: {targetFile}");
            string testContent = File.ReadAllText(testFile);
            string targetContent = File.ReadAllText(targetFile);
            string resultAfterAnonymize = engine.AnonymizeJson(testContent);
            Assert.Equal(Standardize(targetContent), Standardize(resultAfterAnonymize));
        }

        private static string Standardize(string jsonContent)
        {
            // Parse and re-serialize to normalize formatting
            var node = JsonNode.Parse(jsonContent);
            var options = new JsonSerializerOptions
            {
                WriteIndented = true
            };
            return node.ToJsonString(options);
        }
    }
}
