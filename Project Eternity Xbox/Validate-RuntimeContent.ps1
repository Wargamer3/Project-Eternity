param(
    [Parameter(Mandatory = $true)]
    [string]$ContentListFile
)

$ErrorActionPreference = 'Stop'
$ListDataExtensions = @('.pec', '.peb', '.pesc', '.pefx', '.pem', '.bin', '.json', '.txt')
foreach ($ContentPath in Get-Content -LiteralPath $ContentListFile) {
    if ([string]::IsNullOrWhiteSpace($ContentPath)) {
        continue
    }
    $ContentExtension = [System.IO.Path]::GetExtension($ContentPath).ToLowerInvariant()
    if ($ContentExtension -eq '.csx') {
        Write-Error "Xbox packages require compiled effect DLLs. Compile this source script before packaging: $ContentPath"
    }
    if (!$ListDataExtensions.Contains($ContentExtension)) {
        continue
    }
    $ArrayContentBytes = [System.IO.File]::ReadAllBytes($ContentPath)
    $Utf8Content = [System.Text.Encoding]::UTF8.GetString($ArrayContentBytes)
    $UnicodeContent = [System.Text.Encoding]::Unicode.GetString($ArrayContentBytes)
    if ($Utf8Content.Contains('//C#') -or $UnicodeContent.Contains('//C#')) {
        Write-Error "Xbox packages support arithmetic formulas and compiled effects. Replace the runtime C# formula in: $ContentPath"
    }
}
