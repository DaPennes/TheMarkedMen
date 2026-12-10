<#
.SYNOPSIS
Validates The Marked Men mod XML definition files for common issues that cause mod corruption.

.DESCRIPTION
Checks for:
- Well-formed XML
- Required elements (Defs root, ThingDef with defName)
- Valid ParentName references (warns if parent doesn't exist)
- Duplicate defNames
- Common RimWorld XML mistakes
#>

param(
    [string]$ModPath = "C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Mods\The Marked Men"
)

$DefsPath = Join-Path $ModPath "Common\Defs"
$Errors = @()
$Warnings = @()

function Test-XmlWellFormed {
    param($FilePath)
    try {
        $xml = [xml](Get-Content $FilePath -Raw)
        return $true
    }
    catch {
        $Errors += "${FilePath}: XML parse error - $($_.Exception.Message)"
        return $false
    }
}

function Validate-ThingDefs {
    param($Xml, $FilePath)
    $defNames = @{}

    foreach ($thingDef in $Xml.Defs.ThingDef) {
        $defName = $thingDef.defName
        if (-not $defName) {
            $Errors += "${FilePath}: ThingDef missing defName"
            continue
        }

        # Check duplicates
        if ($defNames.ContainsKey($defName)) {
            $Errors += "${FilePath}: Duplicate defName '$defName' (also in $($defNames[$defName]))"
        }
        else {
            $defNames[$defName] = $FilePath
        }

        # Check ParentName exists (basic check - would need full def database for complete validation)
        $parentName = $thingDef.ParentName
        if ($parentName -and -not $parentName.StartsWith("TMM_")) {
            # Could be vanilla parent - warn but don't error
            $Warnings += "${FilePath}: ThingDef '$defName' uses ParentName='$parentName' (verify exists in vanilla/mod)"
        }

        # Check thingClass exists in assembly (basic namespace check)
        $thingClass = $thingDef.thingClass
        if ($thingClass -and -not $thingClass.Contains('.')) {
            $Warnings += "${FilePath}: ThingDef '$defName' thingClass '$thingClass' may need namespace (e.g., TheMarkedMen.Building_RestraintPost)"
        }

        # Check research prerequisites
        if ($thingDef.researchPrerequisites) {
            foreach ($req in $thingDef.researchPrerequisites.li) {
                if (-not $req.StartsWith("TheMarkedMen_") -and -not $req.StartsWith("DrugProduction") -and -not $req.StartsWith("Microelectronics")) {
                    $Warnings += "${FilePath}: ThingDef '$defName' references research '$req' - verify it exists"
                }
            }
        }

        # Check graphicData
        if ($thingDef.graphicData) {
            $texPath = $thingDef.graphicData.texPath
            if ($texPath -and -not (Test-Path (Join-Path $ModPath "Textures" "$texPath.png"))) {
                $Warnings += "${FilePath}: ThingDef '$defName' texture not found: Textures/$texPath.png"
            }
        }
    }
}

function Validate-File {
    param($FilePath)
    Write-Host "Validating: $FilePath" -ForegroundColor Cyan

    if (-not (Test-XmlWellFormed $FilePath)) {
        return
    }

    $xml = [xml](Get-Content $FilePath -Raw)

    # Validate ThingDefs
    if ($xml.Defs.ThingDef) {
        Validate-ThingDefs $xml $FilePath
    }

    # Check for Abstract bases without Name
    foreach ($thingDef in $xml.Defs.ThingDef) {
        if ($thingDef.Abstract -eq "True" -and -not $thingDef.Name) {
            $Errors += "${FilePath}: Abstract ThingDef '$($thingDef.defName)' missing Name attribute"
        }
    }
}

# Main
Write-Host "=== The Marked Men Mod XML Validator ===" -ForegroundColor Green
Write-Host "Mod path: $ModPath" -ForegroundColor Gray

$xmlFiles = Get-ChildItem -Path $DefsPath -Recurse -Filter "*.xml" | Select-Object -ExpandProperty FullName

if (-not $xmlFiles) {
    Write-Host "No XML files found in $DefsPath" -ForegroundColor Red
    exit 1
}

foreach ($file in $xmlFiles) {
    Validate-File $file
}

Write-Host "`n=== Validation Complete ===" -ForegroundColor Green
Write-Host "Files checked: $($xmlFiles.Count)" -ForegroundColor Gray

if ($Warnings.Count -gt 0) {
    Write-Host "`nWARNINGS ($($Warnings.Count)):" -ForegroundColor Yellow
    $Warnings | ForEach-Object { Write-Host "  $_" -ForegroundColor Yellow }
}

if ($Errors.Count -gt 0) {
    Write-Host "`nERRORS ($($Errors.Count)):" -ForegroundColor Red
    $Errors | ForEach-Object { Write-Host "  $_" -ForegroundColor Red }
    exit 1
}
else {
    Write-Host "`nAll XML files valid!" -ForegroundColor Green
    exit 0
}