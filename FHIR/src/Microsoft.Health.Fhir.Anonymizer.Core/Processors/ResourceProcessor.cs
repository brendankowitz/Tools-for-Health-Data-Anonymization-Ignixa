using System.Text.Json.Nodes;
using Ignixa.Abstractions;
using Ignixa.Serialization.SourceNodes;
using Microsoft.Extensions.Logging;
using Microsoft.Health.Fhir.Anonymizer.Core.AnonymizerConfigurations;
using Microsoft.Health.Fhir.Anonymizer.Core.Exceptions;
using Microsoft.Health.Fhir.Anonymizer.Core.Extensions;
using Microsoft.Health.Fhir.Anonymizer.Core.Models;

namespace Microsoft.Health.Fhir.Anonymizer.Core.Processors;

public class ResourceProcessor
{
    private readonly AnonymizationFhirPathRule[] _rules;
    private readonly Dictionary<string, IAnonymizerProcessor> _processors;
    private readonly ILogger _logger = AnonymizerLogging.CreateLogger<ResourceProcessor>();

    private readonly HashSet<IElement> _visitedNodes = [];
    private readonly Dictionary<string, List<IElement>> _typeToNodeLookUp = [];
    private readonly Dictionary<string, List<IElement>> _nameToNodeLookUp = [];

    public ResourceProcessor(AnonymizationFhirPathRule[] rules, Dictionary<string, IAnonymizerProcessor> processors)
    {
        _rules = rules;
        _processors = processors;
    }

    public ProcessResult Process(ResourceJsonNode resource, IElement node, ProcessContext? context = null, Dictionary<string, object>? settings = null)
    {
        InitializeNodeCache(node);

        var result = new ProcessResult();
        var resourceRules = GetRulesByType(node.InstanceType);

        foreach (var rule in resourceRules)
        {
            var ruleResult = new ProcessResult();
            var method = rule.Method.ToUpperInvariant();
            var ruleContext = new ProcessContext
            {
                VisitedNodes = _visitedNodes
            };

            if (!_processors.ContainsKey(method))
            {
                throw new AnonymizerConfigurationException($"Anonymization method {method} not supported.");
            }

            var matchNodes = GetMatchNodes(rule, node);

            foreach (var matchNode in matchNodes)
            {
                ruleResult.Update(ProcessNodeRecursive(resource, matchNode, _processors[method], ruleContext, rule.RuleSettings));
            }

            LogProcessResult(node, rule, ruleResult);

            result.Update(ruleResult);
        }

        return result;
    }

    public void AddSecurityTag(ResourceJsonNode resource, IElement node, ProcessResult result)
    {
        if (node is null || result.ProcessRecords.Count == 0)
        {
            return;
        }

        var mutableNode = resource.MutableNode;

        // Ensure meta object exists
        if (mutableNode["meta"] is not JsonObject metaObj)
        {
            metaObj = new JsonObject();
            mutableNode["meta"] = metaObj;
        }

        // Ensure security array exists
        if (metaObj["security"] is not JsonArray securityArr)
        {
            securityArr = new JsonArray();
            metaObj["security"] = securityArr;
        }

        AddSecurityLabelIfNeeded(securityArr, result.IsRedacted, SecurityLabels.REDACT);
        AddSecurityLabelIfNeeded(securityArr, result.IsAbstracted, SecurityLabels.ABSTRED);
        AddSecurityLabelIfNeeded(securityArr, result.IsCryptoHashed, SecurityLabels.CRYTOHASH);
        AddSecurityLabelIfNeeded(securityArr, result.IsEncrypted, SecurityLabels.MASKED);
        AddSecurityLabelIfNeeded(securityArr, result.IsPerturbed, SecurityLabels.PERTURBED);
        AddSecurityLabelIfNeeded(securityArr, result.IsSubstituted, SecurityLabels.SUBSTITUTED);
        AddSecurityLabelIfNeeded(securityArr, result.IsGeneralized, SecurityLabels.GENERALIZED);

        resource.InvalidateCaches();
    }

    private static void AddSecurityLabelIfNeeded(JsonArray securityArr, bool condition, SecurityLabels.SecurityLabel label)
    {
        if (!condition)
        {
            return;
        }

        // Check if the label already exists
        foreach (var item in securityArr)
        {
            if (item is JsonObject obj &&
                obj["code"]?.GetValue<string>() is string code &&
                string.Equals(code, label.Code, StringComparison.InvariantCultureIgnoreCase))
            {
                return;
            }
        }

        securityArr.Add(label.ToJsonObject());
    }

    private void InitializeNodeCache(IElement node)
    {
        _typeToNodeLookUp.Clear();
        _nameToNodeLookUp.Clear();
        InitializeNodeCacheRecursive(node);
    }

    private void InitializeNodeCacheRecursive(IElement node)
    {
        foreach (var child in node.Children())
        {
            if (!_typeToNodeLookUp.TryGetValue(child.InstanceType, out var typeList))
            {
                typeList = [];
                _typeToNodeLookUp[child.InstanceType] = typeList;
            }
            typeList.Add(child);

            if (!_nameToNodeLookUp.TryGetValue(child.Name, out var nameList))
            {
                nameList = [];
                _nameToNodeLookUp[child.Name] = nameList;
            }
            nameList.Add(child);

            if (!child.IsFhirResource())
            {
                InitializeNodeCacheRecursive(child);
            }
        }
    }

    private IEnumerable<AnonymizationFhirPathRule> GetRulesByType(string typeString)
    {
        return _rules.Where(r => r.ResourceType.Equals(typeString)
                                 || string.IsNullOrEmpty(r.ResourceType)
                                 || string.Equals(Constants.GeneralResourceType, r.ResourceType)
                                 || string.Equals(Constants.GeneralDomainResourceType, r.ResourceType));
    }

    private IEnumerable<IElement> GetMatchNodes(AnonymizationFhirPathRule rule, IElement node)
    {
        var typeMatch = AnonymizationFhirPathRule.TypeRuleRegex.Match(rule.Path);
        var nameMatch = AnonymizationFhirPathRule.NameRuleRegex.Match(rule.Path);

        if (typeMatch.Success)
        {
            return GetMatchNodesFromLookUp(_typeToNodeLookUp, typeMatch.Groups["type"].Value, typeMatch.Groups["expression"].Value);
        }

        if (nameMatch.Success)
        {
            return GetMatchNodesFromLookUp(_nameToNodeLookUp, nameMatch.Groups["name"].Value, nameMatch.Groups["expression"].Value);
        }

        return rule.IsResourceTypeRule
            ? [node]
            : node.Select(rule.Expression);
    }

    private static IEnumerable<IElement> GetMatchNodesFromLookUp(Dictionary<string, List<IElement>> lookUp, string key, string expression)
    {
        if (!lookUp.TryGetValue(key, out var nodes))
        {
            return [];
        }

        if (string.IsNullOrEmpty(expression))
        {
            return nodes;
        }

        var matchNodes = new List<IElement>();
        foreach (var node in nodes)
        {
            matchNodes.AddRange(node.Select(expression));
        }
        return matchNodes;
    }

    private void LogProcessResult(IElement node, AnonymizationFhirPathRule rule, ProcessResult resultOnRule)
    {
        if (_logger.IsEnabled(LogLevel.Debug))
        {
            string resourceId = node.GetNodeId();
            foreach (var processRecord in resultOnRule.ProcessRecords)
            {
                foreach (var matchNode in processRecord.Value)
                {
                    _logger.LogDebug("[{ResourceId}]: Rule '{Path}' matches '{Location}' and perform operation '{Operation}'",
                        resourceId, rule.Path, matchNode.Location, processRecord.Key);
                }
            }
        }
    }

    public ProcessResult ProcessNodeRecursive(ResourceJsonNode resource, IElement node, IAnonymizerProcessor processor, ProcessContext context, Dictionary<string, object>? settings)
    {
        var result = new ProcessResult();
        if (_visitedNodes.Contains(node))
        {
            return result;
        }

        result = processor.Process(resource, node, context, settings);
        _visitedNodes.Add(node);

        foreach (var child in node.Children())
        {
            if (child.IsFhirResource())
            {
                continue;
            }

            result.Update(ProcessNodeRecursive(resource, child, processor, context, settings));
        }

        return result;
    }
}
