using Ignixa.Abstractions;
using Microsoft.Health.Fhir.Anonymizer.Core.Processors;

namespace Microsoft.Health.Fhir.Anonymizer.Core;

public static class R4AnonymizerEngine
{
    public static AnonymizerEngine Create(string configFilePath, IAnonymizerProcessorFactory? customProcessorFactory = null)
    {
        return AnonymizerEngine.CreateFromVersion(configFilePath, FhirVersion.R4, customProcessorFactory);
    }

    public static AnonymizerEngine CreateWithFileContext(string configFilePath, string fileName, string inputFolderName, IAnonymizerProcessorFactory? customProcessorFactory = null)
    {
        return AnonymizerEngine.CreateWithFileContext(configFilePath, FhirVersion.R4, fileName, inputFolderName, customProcessorFactory);
    }
}
