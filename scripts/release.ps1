# Builds the two files of a release in src/Xivid.Plugin/bin/Release/Xivid:
#   latest.zip  the plugin with its text
#   repo.json   what Dalamud reads to list, install and update the plugin
param(
    [Parameter(Mandatory)]
    [ValidatePattern('^\d+\.\d+\.\d+$')]
    [string] $Version
)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot '../src/Xivid.Plugin'
$output = Join-Path $project 'bin/Release'

# Text files that were deleted from the repository would otherwise stay in the zip.
if (Test-Path $output) {
    Remove-Item $output -Recurse -Force
}

dotnet build $project -c Release "-p:Version=$Version"
if ($LASTEXITCODE -ne 0) {
    throw 'The build failed.'
}

$manifest = Get-Content (Join-Path $output 'Xivid/Xivid.json') -Raw -Encoding UTF8 | ConvertFrom-Json
if ($manifest.AssemblyVersion -ne "$Version.0") {
    throw "The plugin was built as $($manifest.AssemblyVersion) instead of $Version.0."
}

$download = "$($manifest.RepoUrl)/releases/download/v$Version/latest.zip"
$manifest | Add-Member ([ordered]@{
    DownloadLinkInstall = $download
    DownloadLinkUpdate = $download
    DownloadLinkTesting = $download
    LastUpdate = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
})

$repo = Join-Path (Resolve-Path (Join-Path $output 'Xivid')) 'repo.json'
[IO.File]::WriteAllText($repo, (ConvertTo-Json -InputObject @($manifest) -Depth 5))
Write-Host "Ready: $repo and latest.zip beside it."
