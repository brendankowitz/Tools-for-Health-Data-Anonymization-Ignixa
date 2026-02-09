using Ignixa.Abstractions;
using Ignixa.Serialization.SourceNodes;
using Microsoft.Health.Fhir.Anonymizer.Core.Visitors;

namespace Microsoft.Health.Fhir.Anonymizer.Core.Extensions;

public static class ElementNodeVisitorExtensions
{
    public static void Accept(this IElement node, ResourceJsonNode resource, AbstractElementNodeVisitor visitor)
    {
        bool shouldVisitChild = visitor.Visit(resource, node);

        if (shouldVisitChild)
        {
            foreach (var child in node.Children())
            {
                child.Accept(resource, visitor);
            }
        }

        visitor.EndVisit(resource, node);
    }
}
