[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$ScanJson,
    [Parameter(Mandatory)][string[]]$ItemIds,
    [string]$OutputPath,
    [switch]$AcceptCaution,
    [switch]$UserConfirmed
)

# Creates a cleanup plan from a previous scan. It does not delete anything.
# The executor trusts only item IDs and re-derives roots from its built-in catalog.
Set-StrictMode -Version 2.0
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '_lib.ps1')

if (-not $UserConfirmed) {
    throw "Refusing to create a cleanup plan: first obtain the user's explicit approval for the selected items, then pass -UserConfirmed."
}

$scanPath = Resolve-ExistingPath -Path $ScanJson
$scan = Read-JsonFile -Path $scanPath
if ($null -eq $scan -or $null -eq $scan.PSObject.Properties['SchemaVersion'] -or $scan.SchemaVersion -ne 1 -or
    $null -eq $scan.PSObject.Properties['Kind'] -or $scan.Kind -ne 'windows-c-drive-cleanup-scan') {
    throw "Not a supported scan.json from windows-c-drive-cleanup: $scanPath"
}
if ($null -eq $scan.PSObject.Properties['Candidates'] -or $null -eq $scan.PSObject.Properties['MinimumAgeDays'] -or
    $null -eq $scan.PSObject.Properties['ScanId']) {
    throw "scan.json is missing required fields: $scanPath"
}

$wanted = New-Object 'System.Collections.Generic.List[string]'
$seenWanted = @{}
foreach ($entry in @($ItemIds)) {
    foreach ($part in ([string]$entry -split ',')) {
        $id = $part.Trim().ToLowerInvariant()
        if (-not $id) { continue }
        if (-not $seenWanted.ContainsKey($id)) {
            $seenWanted[$id] = $true
            [void]$wanted.Add($id)
        }
    }
}
if ($wanted.Count -eq 0) { throw 'No item IDs were supplied.' }

$byId = @{}
foreach ($candidate in @($scan.Candidates)) {
    $key = ([string]$candidate.Id).ToLowerInvariant()
    $byId[$key] = $candidate
}

$selected = New-Object 'System.Collections.Generic.List[object]'
$warnings = New-Object 'System.Collections.Generic.List[string]'
foreach ($id in $wanted) {
    if (-not $byId.ContainsKey($id)) {
        throw "Item '$id' is not an available candidate in scan '$($scan.ScanId)'. Run a fresh scan and use an exact ID from report.md."
    }
    $item = $byId[$id]
    if (@('safe', 'caution') -notcontains [string]$item.Tier) {
        throw "Item '$id' is not an allowed cleanup tier ('$($item.Tier)')."
    }
    if ([long]$item.EligibleBytes -le 0) {
        throw "Item '$id' has no files eligible at the scan's age threshold. Nothing to approve for this item."
    }
    if ([string]$item.Tier -eq 'caution' -and -not $AcceptCaution) {
        throw "Item '$id' is in the caution tier. Confirm its tradeoff with the user, then pass -AcceptCaution explicitly for that item."
    }
    if ([int]$item.EligibleFiles -eq 0) {
        throw "Item '$id' has zero eligible files; nothing to approve."
    }
    if ([bool]$item.RequiresAdmin -and -not [bool]$scan.IsAdministrator) {
        [void]$warnings.Add("Item '$id' requires administrator rights; it will be skipped unless the cleanup is run elevated.")
    }
    if (@($item.ProcessesRunning).Count -gt 0) {
        [void]$warnings.Add("Item '$id' has a running process ($((@($item.ProcessesRunning)) -join ', ')); the executor will skip it until the app is closed.")
    }
    [void]$selected.Add([pscustomobject]@{
        Id = [string]$item.Id
        Title = [string]$item.Title
        Tier = [string]$item.Tier
        ExpectedEligibleBytes = [long]$item.EligibleBytes
        ExpectedEligibleFiles = [long]$item.EligibleFiles
    })
}

$minimumAgeDays = [int]$scan.MinimumAgeDays
if ($minimumAgeDays -lt 1 -or $minimumAgeDays -gt 3650) {
    throw "scan.json has an invalid MinimumAgeDays value: $minimumAgeDays"
}

$plan = [pscustomobject]@{
    SchemaVersion = 1
    Kind = 'windows-c-drive-cleanup-plan'
    ScanId = [string]$scan.ScanId
    ScanCreatedAt = [string]$scan.CreatedAt
    CreatedAt = (Get-Date).ToString('o')
    ComputerName = $env:COMPUTERNAME
    UserName = $env:USERNAME
    MinimumAgeDays = $minimumAgeDays
    AcceptCaution = [bool]$AcceptCaution
    UserConfirmed = $true
    Items = @($selected.ToArray())
    Warnings = @($warnings.ToArray())
}

if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    $scanDir = Split-Path -Parent $scanPath
    $OutputPath = Get-UniqueOutputPath -Directory $scanDir -BaseName ('cleanup-plan-' + $scan.ScanId) -Extension '.json'
} else {
    $OutputPath = Resolve-OutputPath -Path $OutputPath
}
Write-JsonFile -Path $OutputPath -Object $plan

Write-Output "Plan: $OutputPath"
Write-Output "ScanId: $($plan.ScanId)"
Write-Output ("Selected: " + $selected.Count + " item(s); minimum age " + $minimumAgeDays + " day(s)")
foreach ($item in @($plan.Items)) {
    Write-Output ("  - " + $item.Id + " [" + $item.Tier + "] " + $item.Title + " (~" + (Format-ByteSize $item.ExpectedEligibleBytes) + ")")
}
foreach ($warning in @($plan.Warnings)) { Write-Output ("WARNING: " + $warning) }
Write-Output 'Plan created. Creating it did not delete anything; Invoke-Cleanup.ps1 defaults to a preview unless -ConfirmClean is passed.'
