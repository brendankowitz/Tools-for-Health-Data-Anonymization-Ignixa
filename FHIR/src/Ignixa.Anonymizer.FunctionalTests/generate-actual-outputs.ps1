$testFiles = @(
    "R4OnlyResource/OrganizationAffiliation.json",
    "R4OnlyResource/MedicinalProduct.json",
    "R4OnlyResource/ServiceRequest.json",
    "R4OnlyResource/Contract-R4.json",
    "R4OnlyResource/Account-R4.json",
    "R4OnlyResource/Claim-R4.json",
    "Stu3OnlyResource/DeviceComponent.json",
    "Stu3OnlyResource/ProcessRequest.json",
    "Stu3OnlyResource/ProcessResponse.json",
    "Stu3OnlyResource/Claim-Stu3.json",
    "Stu3OnlyResource/Account-Stu3.json",
    "Stu3OnlyResource/Contract-Stu3.json"
)

$r4Config = "r4-configuration-sample.json"
$stu3Config = "stu3-configuration-sample.json"

Add-Type -Path "bin/Debug/net9.0/Ignixa.Anonymizer.dll"
Add-Type -Path "bin/Debug/net9.0/Ignixa.Specification.dll"

$r4Schema = New-Object Ignixa.Specification.Generated.R4CoreSchemaProvider
$stu3Schema = New-Object Ignixa.Specification.Generated.STU3CoreSchemaProvider

foreach ($testFile in $testFiles) {
    $inputPath = "TestResources/$testFile"
    $outputPath = "TestResources/$($testFile -replace '\.json$','-target.json')"
    
    if ($testFile -like "R4OnlyResource/*" -or $testFile -like "*/Contract-R4.json" -or $testFile -like "*/Account-R4.json" -or $testFile -like "*/Claim-R4.json") {
        $engine = New-Object Ignixa.Anonymizer.AnonymizerEngine($r4Config, $r4Schema)
    } else {
        $engine = New-Object Ignixa.Anonymizer.AnonymizerEngine($stu3Config, $stu3Schema)
    }
    
    $json = Get-Content $inputPath -Raw
    $result = $engine.AnonymizeJson($json)
    Set-Content -Path $outputPath -Value $result -NoNewline
    Write-Host "Generated: $outputPath"
}
