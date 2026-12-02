<#
.SYNOPSIS
  Runs one spike file against one MEDI variant.

.EXAMPLE
  ./run.ps1 s1-readerless/faults.cs -Variant v7488
  ./run.ps1 probe.cs -Variant v0

.NOTES
  Variants: v0 = published 11.0.1-preview.1 from NuGet; port = Preview 2 branch ported onto main (S7);
  v7488 / v7454 / v7904 = port + that PR. Non-v0 variants must be packed first (s0-harness/pack.ps1).
  -Ctk picks the CommunityToolkit provider build (ctk = main at S6 time; ctk102 = main + CommunityToolkit/AI#102).
  The spike file receives MSBuild properties Medi (package version) and Variant, and the compile constant VARIANT_<variant>.
#>
param(
    [Parameter(Mandatory, Position = 0)] [string] $File,
    [ValidateSet('v0', 'port', 'v7488', 'v7454', 'v7904', 'v7963', 'p7994')] [string] $Variant = 'port',
    [ValidateSet('ctk', 'ctk102')] [string] $Ctk = 'ctk',
    [Parameter(ValueFromRemainingArguments)] [string[]] $Rest
)
$ErrorActionPreference = 'Stop'
$published = '11.0.1-preview.1.26570.2'
$version = if ($Variant -eq 'v0') { $published } else { "11.1.0-spike.$Variant" }
$config = Join-Path $PSScriptRoot 'local/nuget.config'
if (-not (Test-Path $config)) { $config = Join-Path $PSScriptRoot 'nuget.config' }
$path = Join-Path $PSScriptRoot $File

$env:SPIKE_VARIANT = $Variant
$env:SPIKE_CTK = $Ctk
Push-Location (Split-Path $path)
try {
    dotnet run --no-cache --file (Split-Path $path -Leaf) "-p:Medi=$version" "-p:Variant=$Variant" "-p:Ctk=1.0.0-spike.$Ctk" "-p:CtkTag=$Ctk" "-p:RestoreConfigFile=$config" -- $Rest
}
finally { Pop-Location }
