<#
.SYNOPSIS
  Packs the MEDI closure from a dotnet/extensions checkout into the local spike feed (spikes/feed, git-ignored).

.DESCRIPTION
  Consumption mode 2 from plan.md (S0). Every project in the closure is packed with the same unique version,
  so ProjectReferences become package dependencies at that version. Spikes then consume a variant with
    #:package Microsoft.Extensions.DataIngestion@11.1.0-spike.<Variant>

  Run with the checkout's own SDK on PATH (for example after its restore script has installed .dotnet/).

.EXAMPLE
  ./pack.ps1 -Repo <path-to-extensions-checkout> -Variant v7488
#>
param(
    [Parameter(Mandatory)] [string] $Repo,
    [Parameter(Mandatory)] [ValidatePattern('^[a-z0-9]+$')] [string] $Variant,
    [string] $VersionPrefix = '11.1.0-spike',
    [string] $Feed = (Join-Path $PSScriptRoot '..\feed')
)
$ErrorActionPreference = 'Stop'

$projects = @(
    'Microsoft.Extensions.AI.Abstractions'
    'Microsoft.Extensions.AI'
    'Microsoft.Extensions.AI.OpenAI'
    'Microsoft.Extensions.Documents.Abstractions'
    'Microsoft.Extensions.DocumentExtraction.Abstractions'
    'Microsoft.Extensions.DocumentExtraction'
    'Microsoft.Extensions.DataIngestion.Abstractions'
    'Microsoft.Extensions.DataIngestion'
    'Microsoft.Extensions.DataIngestion.Markdig'
    'Microsoft.Extensions.DataIngestion.DocumentExtraction'
)

$version = "$VersionPrefix.$Variant"
New-Item -ItemType Directory -Force -Path $Feed | Out-Null

foreach ($p in $projects) {
    $csproj = Join-Path $Repo "src/Libraries/$p/$p.csproj"
    if (-not (Test-Path $csproj)) { Write-Warning "skip (not in this variant): $p"; continue }
    Write-Host "pack $p $version"
    dotnet pack $csproj -c Release -o $Feed "-p:PackageVersion=$version" -p:IncludeSymbols=false -v q -nologo | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "pack failed: $p" }
}

# Drop cached copies so a re-pack of the same version is picked up.
$cache = if ($env:NUGET_PACKAGES) { $env:NUGET_PACKAGES } else { Join-Path $HOME '.nuget/packages' }
foreach ($p in $projects) {
    $dir = Join-Path $cache "$($p.ToLowerInvariant())/$version"
    if (Test-Path $dir) { Remove-Item -Recurse -Force $dir }
}
Write-Host "done: $version -> $Feed"
