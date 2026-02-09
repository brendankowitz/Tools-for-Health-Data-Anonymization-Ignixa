using Ignixa.Abstractions;
using Ignixa.Specification.Generated;

namespace Microsoft.Health.Fhir.Anonymizer.Tool
{
    internal static partial class AnonymizationLogic
    {
        private static partial ISchema GetSchema()
        {
            return new STU3CoreSchemaProvider();
        }
    }
}
