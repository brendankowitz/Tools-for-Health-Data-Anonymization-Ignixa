using System.Text.Json;
using System.Text.Json.Nodes;
using EnsureThat;
using Ignixa.Abstractions;
using Ignixa.Serialization.SourceNodes;
using Microsoft.Health.Fhir.Anonymizer.Core.Exceptions;
using Microsoft.Health.Fhir.Anonymizer.Core.Extensions;
using Microsoft.Health.Fhir.Anonymizer.Core.Models;
using Microsoft.Health.Fhir.Anonymizer.Core.Processors.Settings;
using Microsoft.Health.Fhir.Anonymizer.Core.Utility;

namespace Microsoft.Health.Fhir.Anonymizer.Core.Processors;

public class SubstituteProcessor : IAnonymizerProcessor
{
    public ProcessResult Process(ResourceJsonNode resource, IElement node, ProcessContext? context = null, Dictionary<string, object>? settings = null)
    {
        EnsureArg.IsNotNull(node);
        EnsureArg.IsNotNull(context?.VisitedNodes);
        EnsureArg.IsNotNull(settings);

        var substituteSetting = SubstituteSetting.CreateFromRuleSettings(settings);

        if (node.Type?.Info.IsPrimitive == true)
        {
            return SubstitutePrimitive(resource, node, substituteSetting, context);
        }

        return SubstituteComplex(resource, node, substituteSetting, context);
    }

    private static ProcessResult SubstitutePrimitive(ResourceJsonNode resource, IElement node, SubstituteSetting substituteSetting, ProcessContext context)
    {
        var processResult = new ProcessResult();

        if (context.VisitedNodes.Contains(node))
        {
            return processResult;
        }

        if (substituteSetting.ReplaceWith is null)
        {
            ElementMutationHelper.ClearValue(node);
        }
        else
        {
            ElementMutationHelper.SetValue(node, substituteSetting.ReplaceWith);
        }

        processResult.AddProcessRecord(AnonymizationOperations.Substitute, node);
        return processResult;
    }

    private static ProcessResult SubstituteComplex(ResourceJsonNode resource, IElement node, SubstituteSetting substituteSetting, ProcessContext context)
    {
        var processResult = new ProcessResult();

        if (context.VisitedNodes.Contains(node))
        {
            return processResult;
        }

        var replaceWith = substituteSetting.ReplaceWith ?? "{}";
        JsonNode? replacementJson;
        try
        {
            replacementJson = JsonNode.Parse(replaceWith);
        }
        catch (JsonException)
        {
            throw new AnonymizerProcessingException($"Invalid replacement JSON at path {node.GetFhirPath()}.");
        }

        if (replacementJson is not JsonObject replacementObj)
        {
            throw new AnonymizerProcessingException($"Replacement value must be a JSON object for complex types at path {node.GetFhirPath()}.");
        }

        var nodeJson = node.Meta<JsonNode>();
        if (nodeJson?.Parent is not JsonObject parentObj)
        {
            return processResult;
        }

        // Build set of keep nodes: nodes that were previously visited (modified by earlier rules)
        var keepNodeNames = new HashSet<string>();
        CollectKeepNodeNames(node, context.VisitedNodes, keepNodeNames);

        // Get the current node's JsonObject
        JsonObject? currentObj = nodeJson as JsonObject;
        if (currentObj is null)
        {
            return processResult;
        }

        // Replace children that exist in replacement
        var replacementChildNames = new HashSet<string>();
        foreach (var (key, value) in replacementObj)
        {
            replacementChildNames.Add(key);
            currentObj[key] = value?.DeepClone();
        }

        // Remove children not in replacement, unless they need to be kept
        var keysToRemove = new List<string>();
        foreach (var (key, _) in currentObj)
        {
            if (replacementChildNames.Contains(key))
            {
                continue;
            }

            if (keepNodeNames.Contains(key))
            {
                // Keep the node but clear its value
                if (currentObj[key] is JsonValue)
                {
                    currentObj[key] = null;
                }
            }
            else
            {
                keysToRemove.Add(key);
            }
        }

        foreach (var key in keysToRemove)
        {
            currentObj.Remove(key);
        }

        resource.InvalidateCaches();
        context.VisitedNodes.UnionWith(node.Descendants());

        processResult.AddProcessRecord(AnonymizationOperations.Substitute, node);
        return processResult;
    }

    private static bool CollectKeepNodeNames(IElement node, HashSet<IElement> visitedNodes, HashSet<string> keepNames)
    {
        var shouldKeep = false;

        foreach (var child in node.Children())
        {
            if (CollectKeepNodeNames(child, visitedNodes, keepNames))
            {
                shouldKeep = true;
                keepNames.Add(child.Name);
            }
        }

        if (shouldKeep || visitedNodes.Contains(node))
        {
            return true;
        }

        return false;
    }
}
