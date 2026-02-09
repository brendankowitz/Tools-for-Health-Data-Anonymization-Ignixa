using Ignixa.Abstractions;
using Microsoft.Health.Fhir.Anonymizer.Core.Processors;

namespace Microsoft.Health.Fhir.Anonymizer.Core;

public static class Stu3AnonymizerEngine
{
    public static AnonymizerEngine Create(string configFilePath, IAnonymizerProcessorFactory? customProcessorFactory = null)
    {
        return AnonymizerEngine.CreateFromVersion(configFilePath, FhirVersion.Stu3, customProcessorFactory);
    }

    public static AnonymizerEngine CreateWithFileContext(string configFilePath, string fileName, string inputFolderName, IAnonymizerProcessorFactory? customProcessorFactory = null)
    {
        return AnonymizerEngine.CreateWithFileContext(configFilePath, FhirVersion.Stu3, fileName, inputFolderName, customProcessorFactory);
    }
}
