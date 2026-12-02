<#
.SYNOPSIS
  S2: compiles each consumer against each variant and records every diagnostic ID it produces.
.EXAMPLE
  ./s2-surface/s2.ps1
#>
param([string[]] $Variants = @('port', 'v7904'))
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$config = Join-Path $root 'local/nuget.config'
if (-not (Test-Path $config)) { $config = Join-Path $root 'nuget.config' }
$consumers = 'classic', 'var-only', 'custom-chunker', 'custom-reader', 'extraction'

$rows = foreach ($variant in $Variants) {
    foreach ($c in $consumers) {
        if ($c -eq 'extraction' -and $variant -ne 'v7904') { continue }
        Push-Location $PSScriptRoot
        try {
            $out = dotnet build "$c.cs" "-p:Medi=11.1.0-spike.$variant" "-p:Variant=$variant" "-p:RestoreConfigFile=$config" -nologo 2>&1 | Out-String
        }
        finally { Pop-Location }
        $ids = [regex]::Matches($out, ': (warning|error) ([A-Z]+[0-9]+)') | ForEach-Object { "$($_.Groups[2].Value) ($($_.Groups[1].Value))" } | Sort-Object -Unique
        $first = [regex]::Match($out, ': (?:warning|error) ([A-Z]+[0-9]+): ([^\[\r\n]+)')
        $message = if ($first.Success) { ($first.Groups[2].Value -replace '\s*\(https?://.*$', '').Trim() } else { '' }
        [pscustomobject]@{
            Variant     = $variant
            Consumer    = $c
            Diagnostics = if ($ids) { $ids -join ', ' } else { 'none' }
            Example     = if ($first.Success) { "$($first.Groups[1].Value): $message" } else { '' }
        }
    }
}

$md = @('| Variant | Consumer | Diagnostics | First message |', '|---|---|---|---|')
$md += $rows | ForEach-Object { "| $($_.Variant) | $($_.Consumer) | $($_.Diagnostics) | $($_.Example -replace '\|', '/') |" }
$md | Set-Content (Join-Path $PSScriptRoot 'results.md') -Encoding utf8
$md
