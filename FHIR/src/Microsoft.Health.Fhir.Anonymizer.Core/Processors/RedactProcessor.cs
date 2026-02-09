using Ignixa.Abstractions;
using Ignixa.Serialization.SourceNodes;
using Microsoft.Health.Fhir.Anonymizer.Core.AnonymizerConfigurations;
using Microsoft.Health.Fhir.Anonymizer.Core.Extensions;
using Microsoft.Health.Fhir.Anonymizer.Core.Models;
using Microsoft.Health.Fhir.Anonymizer.Core.Utility;

namespace Microsoft.Health.Fhir.Anonymizer.Core.Processors;

public class RedactProcessor : IAnonymizerProcessor
{
    public bool EnablePartialDatesForRedact { get; set; }

    public bool EnablePartialAgesForRedact { get; set; }

    public bool EnablePartialZipCodesForRedact { get; set; }

    public List<string>? RestrictedZipCodeTabulationAreas { get; set; }

    public RedactProcessor(bool enablePartialDatesForRedact, bool enablePartialAgesForRedact, bool enablePartialZipCodesForRedact, List<string>? restrictedZipCodeTabulationAreas)
    {
        EnablePartialDatesForRedact = enablePartialDatesForRedact;
        EnablePartialAgesForRedact = enablePartialAgesForRedact;
        EnablePartialZipCodesForRedact = enablePartialZipCodesForRedact;
        RestrictedZipCodeTabulationAreas = restrictedZipCodeTabulationAreas;
    }

    public static RedactProcessor Create(AnonymizerConfigurationManager configurationManager)
    {
        var parameters = configurationManager.GetParameterConfiguration();
        return new RedactProcessor(
            parameters.EnablePartialDatesForRedact,
            parameters.EnablePartialAgesForRedact,
            parameters.EnablePartialZipCodesForRedact,
            parameters.RestrictedZipCodeTabulationAreas);
    }

    public ProcessResult Process(ResourceJsonNode resource, IElement node, ProcessContext? context = null, Dictionary<string, object>? settings = null)
    {
        if (string.IsNullOrEmpty(node?.Value?.ToString()))
        {
            return new ProcessResult();
        }

        if (node.IsDateNode())
        {
            return DateTimeUtility.RedactDateNode(node, EnablePartialDatesForRedact);
        }

        if (node.IsDateTimeNode() || node.IsInstantNode())
        {
            return DateTimeUtility.RedactDateTimeAndInstantNode(node, EnablePartialDatesForRedact);
        }

        if (node.IsAgeDecimalNode(parent: null))
        {
            return DateTimeUtility.RedactAgeDecimalNode(node, EnablePartialAgesForRedact);
        }

        if (node.IsPostalCodeNode())
        {
            return PostalCodeUtility.RedactPostalCode(node, EnablePartialZipCodesForRedact, RestrictedZipCodeTabulationAreas);
        }

        ElementMutationHelper.ClearValue(node);
        var result = new ProcessResult();
        result.AddProcessRecord(AnonymizationOperations.Redact, node);
        return result;
    }
}
