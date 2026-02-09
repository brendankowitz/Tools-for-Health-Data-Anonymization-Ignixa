<#
.PARAMETER FhirVersion
    Specify FHIR version.
#>

[cmdletbinding()]
param(
    [string]$FhirVersion
)

# Script to run custom activity executable
$AppFolder = "Ignixa.AdfApplication"
Expand-Archive -Path "$AppFolder.zip" -DestinationPath .
&".\Ignixa.Anonymizer.AzureDataFactoryPipeline.exe" --fhir-version $FhirVersion -f
if ($LastExitCode -ne 0)
{
    Write-Host "An error occurred."
    exit 1
}
