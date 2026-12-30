# Downloads the DDS-Unsplitter.exe the installer brings along to installer\redist, from its GitHub release of
# the same version as the DDSUnsplitter library the converter is built with (CgfConverter.csproj).
# Update $Sha256 when that version changes: the release page lists the exe's digest.

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'  # The progress bar slows Windows PowerShell's downloads down a lot
$Sha256 = '6C2693718A587FD9D594261EA4AA4744B287BDA5C9FC68DEE9E02133CAFE3CDD'  # 1.4.0

[xml]$project = Get-Content "$PSScriptRoot\..\CgfConverter\CgfConverter.csproj"
$version = $project.SelectSingleNode("//PackageReference[@Include='DDSUnsplitter']").Version
$exe = "$PSScriptRoot\redist\DDS-Unsplitter.exe"

if ((Test-Path $exe) -and (Get-FileHash $exe).Hash -eq $Sha256) {
    Write-Host "DDS-Unsplitter $version is already there"
    return
}
New-Item -ItemType Directory -Force (Split-Path $exe) | Out-Null
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
Invoke-WebRequest "https://github.com/Markemp/DDS-Unsplitter/releases/download/v$version/DDS-Unsplitter.exe" -OutFile $exe -UseBasicParsing
$found = (Get-FileHash $exe).Hash
if ($found -ne $Sha256) {
    Remove-Item $exe
    throw "DDS-Unsplitter $version has the hash $found, not ${Sha256}: update Get-DDSUnsplitter.ps1 if the version changed"
}
Write-Host "Downloaded DDS-Unsplitter $version"
