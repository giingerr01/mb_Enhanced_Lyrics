#
# Copyright (C) 2026 Aditya Sharma (giingerr01)
#
# This file is part of mb_Enhanced_Lyrics.
#
# mb_Enhanced_Lyrics is free software: you can redistribute it and/or modify
# it under the terms of the GNU General Public License as published by
# the Free Software Foundation, either version 3 of the License, or
# (at your option) any later version.
#
# mb_Enhanced_Lyrics is distributed in the hope that it will be useful,
# but WITHOUT ANY WARRANTY; without even the implied warranty of
# MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
# GNU General Public License for more details.
#
# You should have received a copy of the GNU General Public License
# along with mb_Enhanced_Lyrics. If not, see <http://www.gnu.org/licenses/>.
#

param(
    [string]$ExpectedTag
)

$ErrorActionPreference = 'Stop'

$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
[xml]$project = Get-Content -LiteralPath (Join-Path $repositoryRoot 'MB_Enhanced_Lyrics.csproj') -Raw
$namespaceManager = [System.Xml.XmlNamespaceManager]::new($project.NameTable)
$namespaceManager.AddNamespace('msb', 'http://schemas.microsoft.com/developer/msbuild/2003')

$assemblyNameNode = $project.SelectSingleNode('/msb:Project/msb:PropertyGroup/msb:AssemblyName', $namespaceManager)
$releasePropertyGroup = @(
    $project.SelectNodes('/msb:Project/msb:PropertyGroup', $namespaceManager) |
        Where-Object { $_.GetAttribute('Condition') -match 'Release\|AnyCPU' }
) | Select-Object -First 1

if ($null -eq $assemblyNameNode -or $null -eq $releasePropertyGroup) {
    throw 'Could not determine the assembly name and Release output configuration from the project file.'
}

$outputPathNode = $releasePropertyGroup.SelectSingleNode('msb:OutputPath', $namespaceManager)
if ($null -eq $outputPathNode) {
    throw 'Could not determine the Release output directory from the project file.'
}

$assemblyName = $assemblyNameNode.InnerText
$assemblyPath = Join-Path $repositoryRoot (Join-Path $outputPathNode.InnerText "$assemblyName.dll")
if (-not (Test-Path -LiteralPath $assemblyPath -PathType Leaf)) {
    throw "Compiled Release assembly not found at '$assemblyPath'."
}

$version = [System.Reflection.AssemblyName]::GetAssemblyName($assemblyPath).Version
$versionString = '{0}.{1}.{2}' -f $version.Major, $version.Minor, $version.Build
$pluginSource = Get-Content -LiteralPath (Join-Path $repositoryRoot 'Enhanced_lyrics\Plugin\Plugin.Configuration.cs') -Raw
$pluginVersionValues = @(
    [regex]::Matches($pluginSource, 'about\.(?:VersionMajor|VersionMinor|Revision)\s*=\s*(\d+)\s*;') |
        ForEach-Object { $_.Groups[1].Value }
)
if ($pluginVersionValues.Count -ne 3 -or ($pluginVersionValues -join '.') -ne $versionString) {
    throw "Plugin version metadata '$($pluginVersionValues -join '.')' does not match assembly version $versionString."
}

if ($ExpectedTag) {
    if ($ExpectedTag -notmatch '^v(?<version>\d+\.\d+\.\d+)$') {
        throw "Release tag '$ExpectedTag' must use the vMAJOR.MINOR.PATCH format."
    }

    if ($Matches.version -ne $versionString) {
        throw "Release tag $ExpectedTag does not match assembly version $versionString."
    }
}

$embeddedResources = [System.Reflection.Assembly]::LoadFrom($assemblyPath).GetManifestResourceNames()
foreach ($resource in @('costura.costura.dll.compressed', 'costura.newtonsoft.json.dll.compressed')) {
    if ($embeddedResources -notcontains $resource) {
        throw "The Release assembly is missing its embedded runtime dependency '$resource'."
    }
}

$artifactDirectory = Join-Path $repositoryRoot 'artifacts'
$archives = @(Get-ChildItem -LiteralPath $artifactDirectory -Filter '*.zip' -File)
if ($archives.Count -ne 1) {
    throw "Expected exactly one release ZIP in '$artifactDirectory'; found $($archives.Count)."
}

$expectedArchiveName = '{0}-v{1}-win-anycpu.zip' -f $assemblyName, $versionString
if ($archives[0].Name -ne $expectedArchiveName) {
    throw "Expected '$expectedArchiveName', found '$($archives[0].Name)'."
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [System.IO.Compression.ZipFile]::OpenRead($archives[0].FullName)
try {
    $expectedEntries = @("$assemblyName.dll", 'README.md', 'LICENSE', 'CHANGELOG.md', 'SHA256SUMS.txt') | Sort-Object
    $actualEntries = @($archive.Entries | ForEach-Object FullName | Sort-Object)
    if (Compare-Object -ReferenceObject $expectedEntries -DifferenceObject $actualEntries) {
        throw "Unexpected ZIP contents. Expected: $($expectedEntries -join ', '); found: $($actualEntries -join ', ')."
    }

    $assemblyEntry = $archive.GetEntry("$assemblyName.dll")
    $checksumEntry = $archive.GetEntry('SHA256SUMS.txt')
    $assemblyStream = $assemblyEntry.Open()
    $sha256 = [System.Security.Cryptography.SHA256]::Create()
    try {
        $packagedHash = [BitConverter]::ToString($sha256.ComputeHash($assemblyStream)).Replace('-', '')
    }
    finally {
        $assemblyStream.Dispose()
        $sha256.Dispose()
    }

    $checksumStream = $checksumEntry.Open()
    $checksumReader = [System.IO.StreamReader]::new($checksumStream)
    try {
        $checksumContents = $checksumReader.ReadToEnd().Trim()
    }
    finally {
        $checksumReader.Dispose()
        $checksumStream.Dispose()
    }

    $expectedChecksumContents = '{0}  {1}' -f $packagedHash.ToLowerInvariant(), "$assemblyName.dll"
    if ($checksumContents -ne $expectedChecksumContents) {
        throw "The checksum manifest does not match the packaged '$assemblyName.dll'."
    }
}
finally {
    $archive.Dispose()
}

$buildHash = (Get-FileHash -LiteralPath $assemblyPath -Algorithm SHA256).Hash
if ($packagedHash -ne $buildHash) {
    throw 'The packaged DLL does not match the compiled Release assembly.'
}

Write-Output "Validated $($archives[0].FullName) for assembly version $versionString."
