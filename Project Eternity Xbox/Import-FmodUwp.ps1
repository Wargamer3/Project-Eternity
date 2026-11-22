param(
    [Parameter(Mandatory = $true)]
    [string]$SdkPath
)

$ErrorActionPreference = 'Stop'
$TaskSdkRoot = (Resolve-Path -LiteralPath $SdkPath).Path
$TaskSourceLibrary = Join-Path $TaskSdkRoot 'api\core\lib\x64\fmod.dll'
$TaskSourceHeader = Join-Path $TaskSdkRoot 'api\core\inc\fmod_common.h'
if (!(Test-Path -LiteralPath $TaskSourceLibrary) -or !(Test-Path -LiteralPath $TaskSourceHeader)) {
    throw 'Select the FMOD Engine 2.03.15 Universal Windows Platform SDK root containing api/core/lib/x64/fmod.dll and api/core/inc/fmod_common.h.'
}
if ((Get-Content -LiteralPath $TaskSourceHeader -Raw) -notmatch 'FMOD_VERSION\s+0x00020315') {
    throw 'The Xbox test uses FMOD 2.03.15 bindings. Install the matching 2.03.15 UWP SDK.'
}

# Reject the desktop binary by checking the IMAGE_DLLCHARACTERISTICS_APPCONTAINER flag.
$TaskLibraryBytes = [System.IO.File]::ReadAllBytes($TaskSourceLibrary)
$TaskPeOffset = [System.BitConverter]::ToInt32($TaskLibraryBytes, 60)
$TaskMachine = [System.BitConverter]::ToUInt16($TaskLibraryBytes, $TaskPeOffset + 4)
$TaskDllCharacteristics = [System.BitConverter]::ToUInt16($TaskLibraryBytes, $TaskPeOffset + 24 + 70)
if ($TaskMachine -ne 0x8664 -or ($TaskDllCharacteristics -band 0x1000) -eq 0) {
    throw 'The selected DLL must be an x64 AppContainer/UWP binary. Desktop FMOD binaries cannot be used.'
}

$TaskDestination = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\External\FMOD 2.03 UWP\x64'))
New-Item -ItemType Directory -Force -Path $TaskDestination | Out-Null
Copy-Item -LiteralPath $TaskSourceLibrary -Destination (Join-Path $TaskDestination 'fmod.dll') -Force
Get-FileHash -LiteralPath (Join-Path $TaskDestination 'fmod.dll') -Algorithm SHA256
Write-Output 'Installed FMOD 2.03.15 UWP x64. Rebuild Project Eternity Xbox.'
