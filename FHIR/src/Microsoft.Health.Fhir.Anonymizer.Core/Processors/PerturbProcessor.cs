using EnsureThat;
using Ignixa.Abstractions;
using Ignixa.Serialization.SourceNodes;
using MathNet.Numerics.Distributions;
using Microsoft.Health.Fhir.Anonymizer.Core.Extensions;
using Microsoft.Health.Fhir.Anonymizer.Core.Models;
using Microsoft.Health.Fhir.Anonymizer.Core.Processors.Settings;
using Microsoft.Health.Fhir.Anonymizer.Core.Utility;

namespace Microsoft.Health.Fhir.Anonymizer.Core.Processors;

public class PerturbProcessor : IAnonymizerProcessor
{
    private readonly HashSet<string> _quantityTypeNames;

    private static readonly HashSet<string> s_primitiveValueTypeNames = new(StringComparer.InvariantCultureIgnoreCase)
    {
        "decimal",
        "integer",
        "positiveInt",
        "unsignedInt"
    };

    private static readonly HashSet<string> s_integerValueTypeNames = new(StringComparer.InvariantCultureIgnoreCase)
    {
        "integer",
        "positiveInt",
        "unsignedInt"
    };

    private static readonly HashSet<string> s_r4QuantityTypeNames = new(StringComparer.InvariantCultureIgnoreCase)
    {
        "Age", "Count", "Duration", "Distance", "Money", "MoneyQuantity", "Quantity", "SimpleQuantity"
    };

    private static readonly HashSet<string> s_stu3QuantityTypeNames = new(StringComparer.InvariantCultureIgnoreCase)
    {
        "Age", "Count", "Duration", "Distance", "Money", "Quantity", "SimpleQuantity"
    };

    public PerturbProcessor(FhirVersion fhirVersion = FhirVersion.R4)
    {
        _quantityTypeNames = fhirVersion switch
        {
            FhirVersion.Stu3 => s_stu3QuantityTypeNames,
            _ => s_r4QuantityTypeNames
        };
    }

    public ProcessResult Process(ResourceJsonNode resource, IElement node, ProcessContext? context = null, Dictionary<string, object>? settings = null)
    {
        EnsureArg.IsNotNull(node);
        EnsureArg.IsNotNull(context?.VisitedNodes);
        EnsureArg.IsNotNull(settings);

        var result = new ProcessResult();

        IElement? valueNode = null;
        if (s_primitiveValueTypeNames.Contains(node.InstanceType))
        {
            valueNode = node;
        }
        else if (_quantityTypeNames.Contains(node.InstanceType))
        {
            valueNode = node.Children(Constants.ValueNodeName).FirstOrDefault();
        }

        if (valueNode?.Value is null || context.VisitedNodes.Contains(valueNode))
        {
            return result;
        }

        var perturbSetting = PerturbSetting.CreateFromRuleSettings(settings);

        AddNoise(valueNode, perturbSetting);
        context.VisitedNodes.UnionWith(node.Descendants());
        result.AddProcessRecord(AnonymizationOperations.Perturb, node);
        return result;
    }

    private static void AddNoise(IElement node, PerturbSetting perturbSetting)
    {
        if (s_integerValueTypeNames.Contains(node.InstanceType))
        {
            perturbSetting.RoundTo = 0;
        }

        var originValue = decimal.Parse(node.Value!.ToString()!);
        var span = perturbSetting.Span;
        if (perturbSetting.RangeType == PerturbRangeType.Proportional)
        {
            span = (double)originValue * perturbSetting.Span;
        }

        var noise = (decimal)ContinuousUniform.Sample(-1 * span / 2, span / 2);
        var perturbedValue = decimal.Round(originValue + noise, perturbSetting.RoundTo);

        if (perturbedValue <= 0 && string.Equals("positiveInt", node.InstanceType, StringComparison.InvariantCultureIgnoreCase))
        {
            perturbedValue = 1;
        }
        if (perturbedValue < 0 && string.Equals("unsignedInt", node.InstanceType, StringComparison.InvariantCultureIgnoreCase))
        {
            perturbedValue = 0;
        }

        ElementMutationHelper.SetValue(node, perturbedValue);
    }
}
