using System.Runtime.Serialization;
using System.Text.Json.Serialization;

namespace Microsoft.Health.Fhir.Anonymizer.Core.AnonymizerConfigurations;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum DateShiftScope
{
    [EnumMember(Value = "resource")]
    Resource,
    [EnumMember(Value = "file")]
    File,
    [EnumMember(Value = "folder")]
    Folder
}
