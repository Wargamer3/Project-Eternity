param(
    [Parameter(Mandatory = $true)][string] $RecipeFile,
    [Parameter(Mandatory = $true)][string] $ContentListFile,
    [string] $ProjectFile = "",
    [string] $ExecutableName = "SorcererStreet.Xbox.exe",
    [string] $GameContentPrefix = ""
)

$ErrorActionPreference = 'Stop'
$GameContentPrefix = $GameContentPrefix.Replace('/', '\')
[xml] $Recipe = Get-Content -LiteralPath $RecipeFile -Raw -Encoding UTF8
$DicPayload = [System.Collections.Generic.Dictionary[string, string]]::new([System.StringComparer]::OrdinalIgnoreCase)
foreach ($Payload in $Recipe.Project.ItemGroup.AppxPackagedFile)
{
    $PackagePath = [System.Uri]::UnescapeDataString([string] $Payload.PackagePath).Replace('/', '\')
    $SourcePath = [System.Uri]::UnescapeDataString([string] $Payload.Include)
    $DicPayload[$PackagePath] = $SourcePath
}

# Debug needs the native CoreCLR launcher at the package root and the managed game under entrypoint.
if ([string] $Recipe.Project.PropertyGroup.SolutionConfiguration -like 'Debug|*')
{
    $LauncherPath = $ExecutableName
    $ManagedPath = 'entrypoint\' + $ExecutableName
    if (!$DicPayload.ContainsKey($LauncherPath) -or !$DicPayload.ContainsKey($ManagedPath))
    {
        Write-Error 'Xbox Debug deployment is missing the CoreCLR launcher or the managed entrypoint. The CoreRuntime payload must be regenerated.'
        exit 1
    }
    foreach ($ExecutablePath in @($LauncherPath, $ManagedPath))
    {
        $ArrayBytes = [IO.File]::ReadAllBytes($DicPayload[$ExecutablePath])
        $HeaderOffset = [BitConverter]::ToInt32($ArrayBytes, 60)
        $OptionalOffset = $HeaderOffset + 24
        $DirectoryOffset = $OptionalOffset + 96
        if ([BitConverter]::ToUInt16($ArrayBytes, $OptionalOffset) -eq 523)
        {
            $DirectoryOffset = $OptionalOffset + 112
        }
        $ManagedHeader = [BitConverter]::ToUInt32($ArrayBytes, $DirectoryOffset + 112)
        if (($ExecutablePath -eq $LauncherPath -and $ManagedHeader -ne 0) -or ($ExecutablePath -eq $ManagedPath -and $ManagedHeader -eq 0))
        {
            Write-Error ('Xbox Debug executable has the wrong runtime layout: ' + $ExecutablePath)
            exit 1
        }
    }
    Write-Output 'Xbox Debug native launcher and managed entrypoint verified.'
}

if (![string]::IsNullOrWhiteSpace($GameContentPrefix))
{
    foreach ($PackagePath in $DicPayload.Keys)
    {
        if ($PackagePath.StartsWith('Content\', [System.StringComparison]::OrdinalIgnoreCase) -and !$PackagePath.StartsWith($GameContentPrefix, [System.StringComparison]::OrdinalIgnoreCase))
        {
            Write-Error ('Another game content directory entered this package: ' + $PackagePath)
            exit 1
        }
    }
}

$SetExpected = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
foreach ($ContentPath in Get-Content -LiteralPath $ContentListFile -Encoding UTF8)
{
    if (![string]::IsNullOrWhiteSpace($ContentPath))
    {
        [void] $SetExpected.Add($ContentPath.Replace('/', '\'))
    }
}
if ([string]::IsNullOrWhiteSpace($ProjectFile))
{
    $ProjectFile = Join-Path $PSScriptRoot 'Sorcerer Street Xbox.csproj'
}
[xml] $Project = Get-Content -LiteralPath $ProjectFile -Raw -Encoding UTF8
foreach ($Item in $Project.Project.ItemGroup.Content)
{
    $ContentPath = [string] $Item.Link
    if ([string]::IsNullOrWhiteSpace($ContentPath))
    {
        $ContentPath = [string] $Item.Include
    }
    $ContentPath = $ContentPath.Replace('/', '\')
    if ($ContentPath.StartsWith('Content\', [System.StringComparison]::OrdinalIgnoreCase) -and !$ContentPath.Contains('$(') -and !$ContentPath.Contains('%(') -and !$ContentPath.Contains('*'))
    {
        [void] $SetExpected.Add($ContentPath)
    }
}
$ListMissing = [System.Collections.Generic.List[string]]::new()
$ContentCount = 0
foreach ($ContentPath in $SetExpected)
{
    $ContentCount++
    $PackagePath = $ContentPath.Replace('/', '\')
    if (!$DicPayload.ContainsKey($PackagePath))
    {
        $ListMissing.Add($PackagePath)
    }
    elseif (!(Test-Path -LiteralPath $DicPayload[$PackagePath] -PathType Leaf))
    {
        $ListMissing.Add($PackagePath + ' (source file missing)')
    }
}
if ($ListMissing.Count -gt 0)
{
    Write-Error ('Xbox F5 deployment recipe is missing runtime content: ' + [string]::Join(', ', $ListMissing))
    exit 1
}
Write-Output ('Xbox F5 deployment content verified: ' + $ContentCount + ' assets.')
