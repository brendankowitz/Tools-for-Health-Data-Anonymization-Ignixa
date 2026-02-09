using System.Text.Json.Serialization;

namespace Microsoft.Health.Fhir.Anonymizer.Core.AnonymizerConfigurations;

public class AnonymizerConfiguration
{
    [JsonPropertyName("fhirVersion")]
    public string? FhirVersion { get; set; }

    [JsonPropertyName("processingErrors")]
    public ProcessingErrorsOption processingErrors { get; set; } = ProcessingErrorsOption.Raise;

    [JsonPropertyName("fhirPathRules")]
    public Dictionary<string, object>[] FhirPathRules { get; set; } = [];

    [JsonPropertyName("parameters")]
    public ParameterConfiguration ParameterConfiguration { get; set; } = new();

    private static readonly Lazy<string> s_defaultCryptoKey = new(() => Guid.NewGuid().ToString("N"));

    public void GenerateDefaultParametersIfNotConfigured()
    {
        if (ParameterConfiguration is null)
        {
            ParameterConfiguration = new ParameterConfiguration
            {
                DateShiftKey = Guid.NewGuid().ToString("N"),
                CryptoHashKey = s_defaultCryptoKey.Value,
                EncryptKey = s_defaultCryptoKey.Value
            };
            return;
        }

        if (string.IsNullOrEmpty(ParameterConfiguration.DateShiftKey))
        {
            ParameterConfiguration.DateShiftKey = Guid.NewGuid().ToString("N");
        }

        if (string.IsNullOrEmpty(ParameterConfiguration.CryptoHashKey))
        {
            ParameterConfiguration.CryptoHashKey = s_defaultCryptoKey.Value;
        }

        if (string.IsNullOrEmpty(ParameterConfiguration.EncryptKey))
        {
            ParameterConfiguration.EncryptKey = s_defaultCryptoKey.Value;
        }
    }
}
