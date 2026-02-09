using System.Collections.Generic;
using Ignixa.Abstractions;
using Ignixa.Serialization.SourceNodes;
using Ignixa.Specification.Generated;
using Microsoft.Health.Fhir.Anonymizer.Core.Extensions;
using Microsoft.Health.Fhir.Anonymizer.Core.Visitors;
using Xunit;

namespace Microsoft.Health.Fhir.Anonymizer.Core.UnitTests.Extensions
{
    public class ElementNodeVisitorExtensionsTests
    {
        private readonly R4CoreSchemaProvider _schema = new();

        [Fact]
        public void GivenAPatientNode_WhenVisit_AllNodesShouldBeVisited()
        {
            var json = """{"resourceType":"Patient","active":true,"address":[{"city":"Test"},{}]}""";
            var resourceNode = ResourceJsonNode.Parse(json);
            var element = resourceNode.ToElement(_schema);
            var result = new HashSet<string>();
            element.Accept(resourceNode, new TestVisitor(result));

            Assert.Contains("Patient", result);
            Assert.Contains("Patient.active[0]", result);
            Assert.Contains("Patient.address[0]", result);
            Assert.Contains("Patient.address[0].city[0]", result);
            Assert.Contains("Patient.address[1]", result);
        }

        [Fact]
        public void GivenAPatientNodeWithContained_WhenVisit_AllNodesShouldBeVisited()
        {
            var json = """{"resourceType":"Patient","active":true,"address":[{"city":"Test"},{}],"contained":[{"resourceType":"Observation","status":"unknown"}]}""";
            var resourceNode = ResourceJsonNode.Parse(json);
            var element = resourceNode.ToElement(_schema);
            var result = new HashSet<string>();
            element.Accept(resourceNode, new TestVisitor(result));

            Assert.Contains("Patient", result);
            Assert.Contains("Patient.active[0]", result);
            Assert.Contains("Patient.address[0]", result);
            Assert.Contains("Patient.address[0].city[0]", result);
            Assert.Contains("Patient.address[1]", result);
            Assert.Contains("Patient.contained[0]", result);
            Assert.Contains("Patient.contained[0].status[0]", result);
        }

        [Fact]
        public void GivenABundleNode_WhenVisit_AllNodesShouldBeVisited()
        {
            var json = """{"resourceType":"Bundle","type":"document","entry":[{"fullUrl":"http://example.org/fhir/Patient/1","resource":{"resourceType":"Patient","active":true}}]}""";
            var resourceNode = ResourceJsonNode.Parse(json);
            var element = resourceNode.ToElement(_schema);
            var result = new HashSet<string>();
            element.Accept(resourceNode, new TestVisitor(result));

            Assert.Contains("Bundle", result);
            Assert.Contains("Bundle.type[0]", result);
            Assert.Contains("Bundle.entry[0]", result);
            Assert.Contains("Bundle.entry[0].fullUrl[0]", result);
            Assert.Contains("Bundle.entry[0].resource[0]", result);
            Assert.Contains("Bundle.entry[0].resource[0].active[0]", result);
        }

        private class TestVisitor : AbstractElementNodeVisitor
        {
            private readonly HashSet<string> _result;
            public TestVisitor(HashSet<string> result)
            {
                _result = result;
            }

            public override bool Visit(ResourceJsonNode resource, IElement node)
            {
                _result.Add(node.Location);
                return true;
            }
        }
    }
}
