using System.Text.RegularExpressions;
using Ignixa.Abstractions;
using Microsoft.Health.Fhir.Anonymizer.Core.Extensions;
using Microsoft.Health.Fhir.Anonymizer.Core.Models;
using Microsoft.Health.Fhir.Anonymizer.Core.Processors;

namespace Microsoft.Health.Fhir.Anonymizer.Core.Utility;

public class PostalCodeUtility
{
    private static readonly string s_replacementDigit = "0";
    private static readonly int s_initialDigitsCount = 3;

    public static ProcessResult RedactPostalCode(IElement node, bool enablePartialZipCodesForRedact = false, List<string>? restrictedZipCodeTabulationAreas = null)
    {
        var processResult = new ProcessResult();
        if (!node.IsPostalCodeNode() || string.IsNullOrEmpty(node?.Value?.ToString()))
        {
            return processResult;
        }

        var valueStr = node.Value.ToString()!;

        if (enablePartialZipCodesForRedact)
        {
            if (restrictedZipCodeTabulationAreas is not null && restrictedZipCodeTabulationAreas.Any(x => valueStr.StartsWith(x)))
            {
                ElementMutationHelper.SetValue(node, Regex.Replace(valueStr, @"\d", s_replacementDigit));
            }
            else if (valueStr.Length >= s_initialDigitsCount)
            {
                var suffix = valueStr[s_initialDigitsCount..];
                ElementMutationHelper.SetValue(node, $"{valueStr[..s_initialDigitsCount]}{Regex.Replace(suffix, @"\d", s_replacementDigit)}");
            }
            processResult.AddProcessRecord(AnonymizationOperations.Abstract, node);
        }
        else
        {
            ElementMutationHelper.ClearValue(node);
            processResult.AddProcessRecord(AnonymizationOperations.Redact, node);
        }

        return processResult;
    }
}
