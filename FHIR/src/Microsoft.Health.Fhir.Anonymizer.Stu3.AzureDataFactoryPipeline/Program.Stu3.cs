using Ignixa.Abstractions;
using Ignixa.Specification.Generated;

namespace Microsoft.Health.Fhir.Anonymizer.DataFactoryTool
{
    partial class Program
    {
        private static partial ISchema GetSchema()
        {
            return new STU3CoreSchemaProvider();
        }
    }
}
