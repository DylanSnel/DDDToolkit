# Registers the link scheme dts-vs for the current Windows user. A link dts-vs://open?repo=<owner>/<name>&branch=<branch>
# then starts Open-InVisualStudio.ps1, which checks out the branch in an existing clone and opens Visual Studio.
# The registration writes to HKEY_CURRENT_USER only and needs no administrator.
#
# Install:   .\Install-OpenInVisualStudio.ps1 -Roots 'E:\Repos'
# Uninstall: .\Install-OpenInVisualStudio.ps1 -Uninstall

param(
    # Folders that hold the clones. Open-InVisualStudio.ps1 looks in each folder and two levels below it.
    [string[]] $Roots,
    [switch] $Uninstall
)

$ErrorActionPreference = 'Stop'
$installFolder = Join-Path $env:LOCALAPPDATA 'DtsOpenInVisualStudio'
$key = 'HKCU:\Software\Classes\dts-vs'

if ($Uninstall) {
    if (Test-Path $key) { Remove-Item $key -Recurse }
    if (Test-Path $installFolder) { Remove-Item $installFolder -Recurse }
    Write-Host 'Removed the scheme dts-vs.'
    return
}

if (-not $Roots) { throw 'Give the folders with the clones, for example -Roots E:\Repos.' }
foreach ($root in $Roots) { if (-not (Test-Path $root)) { throw "The folder $root does not exist." } }

New-Item $installFolder -ItemType Directory -Force | Out-Null
Copy-Item (Join-Path $PSScriptRoot 'Open-InVisualStudio.ps1') $installFolder -Force
Set-Content (Join-Path $installFolder 'roots.txt') $Roots

$script = Join-Path $installFolder 'Open-InVisualStudio.ps1'
$command = "powershell.exe -NoProfile -ExecutionPolicy Bypass -File `"$script`" -Link `"%1`""

New-Item "$key\shell\open\command" -Force | Out-Null
Set-ItemProperty $key -Name '(default)' -Value 'URL:Open in Visual Studio'
Set-ItemProperty $key -Name 'URL Protocol' -Value ''
Set-ItemProperty "$key\shell\open\command" -Name '(default)' -Value $command

Write-Host "Registered dts-vs. Clones are looked up below: $($Roots -join ', ')"
