using Ignixa.Abstractions;

namespace Microsoft.Health.Fhir.Anonymizer.Core.Models;

public class ProcessContext
{
    public HashSet<IElement> VisitedNodes { get; set; } = [];
}
