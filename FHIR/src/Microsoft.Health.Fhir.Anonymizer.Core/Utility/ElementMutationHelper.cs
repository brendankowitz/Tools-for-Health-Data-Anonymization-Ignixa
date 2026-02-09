using System.Text.Json.Nodes;
using Ignixa.Abstractions;

namespace Microsoft.Health.Fhir.Anonymizer.Core.Utility;

/// <summary>
/// Helper for mutating IElement values through the underlying JsonNode tree.
/// IElement is read-only; all mutations go through the mutable JsonNode backing store.
/// </summary>
internal static class ElementMutationHelper
{
    /// <summary>
    /// Sets the value of a primitive element by mutating the parent JsonObject.
    /// </summary>
    public static void SetValue(IElement node, object? value)
    {
        var jsonNode = node.Meta<JsonNode>();
        if (jsonNode?.Parent is JsonObject parentObj)
        {
            parentObj[node.Name] = value switch
            {
                null => null,
                JsonNode jn => jn.DeepClone(),
                string s => JsonValue.Create(s),
                bool b => JsonValue.Create(b),
                int i => JsonValue.Create(i),
                long l => JsonValue.Create(l),
                decimal d => JsonValue.Create(d),
                double dbl => JsonValue.Create(dbl),
                _ => JsonValue.Create(value.ToString())
            };
        }
    }

    /// <summary>
    /// Clears the value of a primitive element (sets it to null in JSON).
    /// </summary>
    public static void ClearValue(IElement node)
    {
        var jsonNode = node.Meta<JsonNode>();
        if (jsonNode?.Parent is JsonObject parentObj)
        {
            parentObj[node.Name] = null;
        }
    }

    /// <summary>
    /// Removes a property entirely from its parent JsonObject.
    /// </summary>
    public static void RemoveProperty(IElement node)
    {
        var jsonNode = node.Meta<JsonNode>();
        if (jsonNode?.Parent is JsonObject parentObj)
        {
            parentObj.Remove(node.Name);
        }
    }

    /// <summary>
    /// Gets the current string value of a primitive element.
    /// </summary>
    public static string? GetStringValue(IElement node)
    {
        return node.Value?.ToString();
    }
}
