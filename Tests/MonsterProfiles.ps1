# Read the cached Workshop definitions without loading provider assemblies.
# Use -GiantCreatures after fetching items 3846640934 and 3846126389.
param([switch] $GiantCreatures)
$ErrorActionPreference = 'Stop'
$items = @('1541721856','2751849453','2026992161')
if ($GiantCreatures) { $items += '3846640934','3846126389' }
$mods = & "$PSScriptRoot/CreatureDownloads.ps1" -Offline -Items $items
$profiles = foreach ($file in Get-ChildItem "$PSScriptRoot/../Defs" -Filter '*.xml') {
    $xml = [xml](Get-Content $file.FullName -Raw)
    $xml.SelectNodes('/Defs/RimDND.CreatureProfileDef[race]')
}
foreach ($mod in $mods) {
    # Dragons Descent declares 1.7 but ships its current definitions in 1.6.
    $version = if (Test-Path -LiteralPath "$($mod.Path)/1.7/Defs") { '1.7' } else { '1.6' }
    $names = @{}
    foreach ($file in Get-ChildItem "$($mod.Path)/$version/Defs" -Filter '*.xml' -Recurse) {
        $xml = [xml](Get-Content $file.FullName -Raw)
        foreach ($node in $xml.SelectNodes('/Defs/ThingDef[defName and race]')) {
            if ($node.Abstract -eq 'true') { continue }
            $names[$node.defName] = $true
        }
    }
    $mine = @($profiles | Where-Object packageId -eq $mod.Package)
    $seen = @{}
    foreach ($profile in $mine) {
        $race = $profile.race
        if ($seen[$race] -or !$names[$race]) { throw "Duplicate or missing $race in $($mod.Package)" }
        if ($profile.resistance -or $profile.immunity) { throw "Unexpected additional defense on $race" }
        if ($mod.Item -in '3846640934','3846126389' -and $profile.denyForms -ne 'true') {
            throw "GCF rig must stay with the provider: $race"
        }
        $seen[$race] = $true
    }
    $expected = switch ($mod.Item) {
        '2026992161' { 11 }
        '2751849453' { 1 }
        '1541721856' { 2 }
        '3846640934' { 1 }
        '3846126389' { 1 }
    }
    $count = @($mine | Where-Object types -eq Dragon).Count
    if ($count -ne $expected) { throw "Expected $expected dragon profiles in $($mod.Package)" }
    if ($mod.Item -ne '1541721856' -and $mine.Count -ne $names.Count) {
        throw "Review newly introduced species in $($mod.Package)"
    }
    Write-Output "PASS $($mod.Package) $version · $($mine.Count) mapped species · dragon profiles $count"
}
