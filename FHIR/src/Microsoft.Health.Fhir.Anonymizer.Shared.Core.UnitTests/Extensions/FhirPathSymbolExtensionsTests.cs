using System.Linq;
using Ignixa.Serialization.SourceNodes;
using Ignixa.Specification.Generated;
using Microsoft.Health.Fhir.Anonymizer.Core.Extensions;
using Xunit;

namespace Microsoft.Health.Fhir.Anonymizer.Core.UnitTests.Extensions
{
    /// <summary>
    /// FhirPathSymbolExtensions was emptied in the Ignixa migration since
    /// nodesByType/nodesByName are now built into Ignixa FhirPath.
    /// These tests verify the FhirPath expressions work directly via IElement.Select.
    /// </summary>
    public class FhirPathSymbolExtensionsTests
    {
        private readonly R4CoreSchemaProvider _schema = new();

        [Fact]
        public void GivenAPatient_WhenNavigateWithNodesByName_MatchNodeShouldBeReturned()
        {
            var json = """{"resourceType":"Patient","active":true,"address":[{"city":"Test0"}],"contact":[{"address":{"city":"Test1"}}]}""";
            var resourceNode = ResourceJsonNode.Parse(json);
            var element = resourceNode.ToElement(_schema);

            var results = element.Select("Patient.nodesByName('address')").ToList();
            Assert.Equal(2, results.Count);
        }

        [Fact]
        public void GivenAPatient_WhenNavigateWithNodesByType_MatchNodeShouldBeReturned()
        {
            var json = """{"resourceType":"Patient","active":true,"address":[{"city":"Test0"}],"contact":[{"address":{"city":"Test1"}}]}""";
            var resourceNode = ResourceJsonNode.Parse(json);
            var element = resourceNode.ToElement(_schema);

            var results = element.Select("Patient.nodesByType('Address')").ToList();
            Assert.Equal(2, results.Count);
        }
    }
}
