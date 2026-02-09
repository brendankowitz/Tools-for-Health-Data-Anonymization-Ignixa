using System.Text.RegularExpressions;
using Ignixa.Abstractions;

namespace Microsoft.Health.Fhir.Anonymizer.Core.Extensions;

public static class ElementExtensions
{
    private static readonly string s_locationToFhirPathRegex = @"\[.*?\]";

    public static bool IsDateNode(this IElement node)
    {
        return node is not null && string.Equals(node.InstanceType, Constants.DateTypeName, StringComparison.InvariantCultureIgnoreCase);
    }

    public static bool IsDateTimeNode(this IElement node)
    {
        return node is not null && string.Equals(node.InstanceType, Constants.DateTimeTypeName, StringComparison.InvariantCultureIgnoreCase);
    }

    public static bool IsInstantNode(this IElement node)
    {
        return node is not null && string.Equals(node.InstanceType, Constants.InstantTypeName, StringComparison.InvariantCultureIgnoreCase);
    }

    public static bool IsAgeNode(this IElement node)
    {
        return node is not null && string.Equals(node.InstanceType, Constants.AgeTypeName, StringComparison.InvariantCultureIgnoreCase);
    }

    public static bool IsBundleNode(this IElement node)
    {
        return node is not null && string.Equals(node.InstanceType, Constants.BundleTypeName, StringComparison.InvariantCultureIgnoreCase);
    }

    public static bool IsReferenceNode(this IElement node)
    {
        return node is not null && string.Equals(node.InstanceType, Constants.ReferenceTypeName, StringComparison.InvariantCultureIgnoreCase);
    }

    public static bool IsPostalCodeNode(this IElement node)
    {
        return node is not null && string.Equals(node.Name, Constants.PostalCodeNodeName, StringComparison.InvariantCultureIgnoreCase);
    }

    public static bool IsEntryNode(this IElement node)
    {
        return node is not null && string.Equals(node.Name, Constants.EntryNodeName, StringComparison.InvariantCultureIgnoreCase);
    }

    public static bool IsContainedNode(this IElement node)
    {
        return node is not null && string.Equals(node.Name, Constants.ContainedNodeName, StringComparison.InvariantCultureIgnoreCase);
    }

    public static bool HasContainedNode(this IElement node)
    {
        return node is not null && node.Children(Constants.ContainedNodeName).Count > 0;
    }

    public static bool IsFhirResource(this IElement node)
    {
        return node?.Type?.Info.IsResource == true;
    }

    public static string GetFhirPath(this IElement node)
    {
        return node is null ? string.Empty : Regex.Replace(node.Location, s_locationToFhirPathRegex, string.Empty);
    }

    public static string GetNodeId(this IElement node)
    {
        var id = node.Children("id").FirstOrDefault();
        return id?.Value?.ToString() ?? string.Empty;
    }

    public static IElement? GetMeta(this IElement node)
    {
        return node?.Children("meta").FirstOrDefault();
    }

    /// <summary>
    /// Checks if this element is an Age.value decimal node.
    /// Since IElement has no Parent, we infer from the parent parameter or from Location.
    /// </summary>
    public static bool IsAgeDecimalNode(this IElement node, IElement? parent)
    {
        if (node is null)
        {
            return false;
        }

        // If parent is provided, use it directly
        if (parent is not null)
        {
            return parent.IsAgeNode() &&
                   string.Equals(node.InstanceType, Constants.DecimalTypeName, StringComparison.InvariantCultureIgnoreCase);
        }

        // Fall back to checking Location if no parent provided
        if (node.Location is not null && node.Location.Contains("Age", StringComparison.Ordinal))
        {
            return string.Equals(node.InstanceType, Constants.DecimalTypeName, StringComparison.InvariantCultureIgnoreCase);
        }

        return false;
    }

    /// <summary>
    /// Checks if this element is a Reference.reference string node.
    /// </summary>
    public static bool IsReferenceStringNode(this IElement node, IElement? parent)
    {
        if (node is null)
        {
            return false;
        }

        // If parent is provided, use it directly
        if (parent is not null)
        {
            return parent.IsReferenceNode() &&
                   string.Equals(node.Name, Constants.ReferenceStringNodeName, StringComparison.InvariantCultureIgnoreCase);
        }

        // Fall back to checking Location if no parent provided
        if (node.Location is not null && node.Location.Contains("Reference", StringComparison.Ordinal))
        {
            return string.Equals(node.Name, Constants.ReferenceStringNodeName, StringComparison.InvariantCultureIgnoreCase);
        }

        return false;
    }

    /// <summary>
    /// Overload for IsReferenceStringNode that infers parent from Location.
    /// </summary>
    public static bool IsReferenceStringNode(this IElement node)
    {
        return node.IsReferenceStringNode(parent: null);
    }

    /// <summary>
    /// Enumerates all descendants of a node.
    /// </summary>
    public static IEnumerable<IElement> Descendants(this IElement node)
    {
        foreach (var child in node.Children())
        {
            yield return child;
            foreach (var descendant in child.Descendants())
            {
                yield return descendant;
            }
        }
    }

    /// <summary>
    /// Checks whether an element's type is a FHIR primitive type.
    /// Uses the Ignixa IType.Info.IsPrimitive property.
    /// </summary>
    public static bool IsPrimitiveType(this IElement node)
    {
        return node?.Type?.Info.IsPrimitive == true;
    }
}
