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

$ErrorActionPreference = 'Stop'

$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$assemblyPath = Join-Path $repositoryRoot 'bin\Release\mb_Enhanced_Lyrics.dll'

if (-not (Test-Path -LiteralPath $assemblyPath -PathType Leaf)) {
    throw "Release assembly not found at '$assemblyPath'. Build the Release configuration first."
}

$assemblyVersion = [System.Reflection.AssemblyName]::GetAssemblyName($assemblyPath).Version
$version = '{0}.{1}.{2}' -f $assemblyVersion.Major, $assemblyVersion.Minor, $assemblyVersion.Build
$artifactDirectory = Join-Path $repositoryRoot 'artifacts'
$archivePath = Join-Path $artifactDirectory "mb_Enhanced_Lyrics-v$version-win-anycpu.zip"
$checksumDirectory = Join-Path $artifactDirectory ('.release-package-' + [guid]::NewGuid().ToString('N'))
$checksumPath = Join-Path $checksumDirectory 'SHA256SUMS.txt'

$files = @(
    $assemblyPath
    (Join-Path $repositoryRoot 'README.md')
    (Join-Path $repositoryRoot 'LICENSE')
    (Join-Path $repositoryRoot 'CHANGELOG.md')
)

foreach ($file in $files) {
    if (-not (Test-Path -LiteralPath $file -PathType Leaf)) {
        throw "Required release package file not found: '$file'."
    }
}

New-Item -ItemType Directory -Path $artifactDirectory -Force | Out-Null
New-Item -ItemType Directory -Path $checksumDirectory | Out-Null
try {
    $assemblyHash = (Get-FileHash -LiteralPath $assemblyPath -Algorithm SHA256).Hash.ToLowerInvariant()
    $checksumContents = "$assemblyHash  mb_Enhanced_Lyrics.dll`n"
    [System.IO.File]::WriteAllText($checksumPath, $checksumContents, [System.Text.UTF8Encoding]::new($false))

    Compress-Archive -LiteralPath ($files + $checksumPath) -DestinationPath $archivePath -CompressionLevel Optimal -Force
}
finally {
    Remove-Item -LiteralPath $checksumDirectory -Recurse -Force
}

Write-Output "Created $archivePath"
