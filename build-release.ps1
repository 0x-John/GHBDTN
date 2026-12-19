param([string]$Iscc)
$ErrorActionPreference = 'Stop'
if (!$Iscc) { $Iscc = (Get-Command ISCC.exe -ErrorAction Stop).Source }
$Iscc = (Resolve-Path -LiteralPath $Iscc).Path
& (Join-Path $PSScriptRoot 'source\build.ps1')
$binary = Get-Item -LiteralPath (Join-Path $PSScriptRoot 'GHBDTN.exe')
if ($binary.VersionInfo.FileVersion.Trim() -ne '1.0.0.0') { throw 'Unexpected application version' }
& $Iscc /Q ("/O" + $PSScriptRoot) (Join-Path $PSScriptRoot 'source\installer.iss')
if ($LASTEXITCODE -ne 0) { throw 'Inno Setup build failed.' }
$setup = Get-Item -LiteralPath (Join-Path $PSScriptRoot 'GHBDTN-1.0.0-Setup.exe')
if ($setup.VersionInfo.FileVersion.Trim() -ne '1.0.0.0') { throw 'Unexpected setup version' }
Write-Host $setup.FullName
