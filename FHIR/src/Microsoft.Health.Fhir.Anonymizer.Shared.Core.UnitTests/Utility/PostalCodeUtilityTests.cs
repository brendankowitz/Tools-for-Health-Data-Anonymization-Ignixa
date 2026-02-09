using System.Collections.Generic;
using System.Linq;
using Ignixa.Serialization.SourceNodes;
using Ignixa.Specification.Generated;
using Microsoft.Health.Fhir.Anonymizer.Core.Utility;
using Xunit;

namespace Microsoft.Health.Fhir.Anonymizer.Core.UnitTests.Utility
{
    public class PostalCodeUtilityTests
    {
        private readonly R4CoreSchemaProvider _schema = new();

        public static IEnumerable<object[]> GetPostalCodeDataForRedact()
        {
            yield return new object[] { "98052" };
            yield return new object[] { "10104" };
            yield return new object[] { "00000" };
            yield return new object[] { "98028-1830" };
        }

        public static IEnumerable<object[]> GetPostalCodeDataForPartialRedact()
        {
            yield return new object[] { "98052", "98000" };
            yield return new object[] { "10104", "10100" };
            yield return new object[] { "20301", "00000" };
            yield return new object[] { "55602", "00000" };
            yield return new object[] { "98028-1830", "98000-0000" };
            yield return new object[] { "20301-1830", "00000-0000" };
        }

        [Theory]
        [MemberData(nameof(GetPostalCodeDataForRedact))]
        public void GivenAPostalCode_WhenRedact_ThenDigitsShouldBeRedacted(string postalCode)
        {
            var json = $$$"""{"resourceType":"Patient","address":[{"postalCode":"{{{postalCode}}}"}]}""";
            var resourceNode = ResourceJsonNode.Parse(json);
            var element = resourceNode.ToElement(_schema);
            var node = element.Children("address").First().Children("postalCode").First();
            var processResult = PostalCodeUtility.RedactPostalCode(node, false, null);

            Assert.Null(node.Value);
            Assert.True(processResult.IsRedacted);
        }

        [Theory]
        [MemberData(nameof(GetPostalCodeDataForPartialRedact))]
        public void GivenAPostalCode_WhenPartialRedact_ThenPartialDigitsShouldBeRedacted(string postalCode, string expectedPostalCode)
        {
            var json = $$$"""{"resourceType":"Patient","address":[{"postalCode":"{{{postalCode}}}"}]}""";
            var resourceNode = ResourceJsonNode.Parse(json);
            var element = resourceNode.ToElement(_schema);
            var node = element.Children("address").First().Children("postalCode").First();
            var processResult = PostalCodeUtility.RedactPostalCode(node, true, new List<string>() { "203", "556" });

            Assert.Equal(expectedPostalCode, node.Value.ToString());
            Assert.True(processResult.IsAbstracted);
        }
    }
}
