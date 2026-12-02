<#
.SYNOPSIS
  Blocks publishing secrets, credentials or internal/sensitive information.
.DESCRIPTION
  1. Runs gitleaks over the full git history, plus the working tree.
  2. Greps tracked and staged files for patterns that must never be public.
  Exits non-zero on any finding. Run it before every push.
.PARAMETER Gitleaks
  Path to gitleaks. Defaults to gitleaks on PATH.
#>
param([string]$Gitleaks = 'gitleaks')
$ErrorActionPreference = 'Stop'
$root = git -C $PSScriptRoot rev-parse --show-toplevel
Set-Location $root
$failed = $false

if (-not (Get-Command $Gitleaks -ErrorAction SilentlyContinue)) {
    Write-Error "gitleaks not found. Install it from https://github.com/gitleaks/gitleaks/releases or pass -Gitleaks <path>."
}

Write-Host '== gitleaks: full history =='
& $Gitleaks git . --redact --no-banner
if ($LASTEXITCODE -ne 0) { $failed = $true }

Write-Host '== gitleaks: working tree =='
& $Gitleaks dir . --redact --no-banner
if ($LASTEXITCODE -ne 0) { $failed = $true }

Write-Host '== pattern check: tracked and staged files =='
$patterns = [ordered]@{
    'local user path'          = '[A-Za-z]:\\Users\\|/home/[a-z]|/Users/[A-Za-z]'
    'local dev path'           = '[A-Za-z]:\\(Dev|src|repos)\\'
    'non-public Azure feed'    = 'pkgs\.dev\.azure\.com/(?!dnceng/public)'
    'internal ADO project'     = 'dev\.azure\.com/[^/\s]+/internal|dnceng/internal'
    'short link'               = 'aka\.ms/'
    'Teams/SharePoint link'    = 'teams\.microsoft\.com|sharepoint\.com|1drv\.ms'
    'connection-string secret' = 'AccountKey=|SharedAccessKey=|sig=[A-Za-z0-9%]{10,}'
    'bearer/api key literal'   = 'Bearer\s+[A-Za-z0-9\-_\.]{20,}|(?i)api[-_]?key\s*[:=]\s*["''][^"'']{12,}'
    'private key block'        = '-----BEGIN [A-Z ]*PRIVATE KEY-----'
    'Microsoft email'          = '[A-Za-z0-9._-]+@microsoft\.com'
    '@mention'                 = '(^|[^\w.@/])@[A-Za-z][\w-]*'
}
$self = 'scripts/check-sensitive.ps1'
$files = @(git ls-files) + @(git diff --cached --name-only) | Sort-Object -Unique | Where-Object { $_ -and $_ -ne $self -and (Test-Path $_) }
foreach ($f in $files) {
    # Binary files (images, PDFs) are covered by gitleaks only; text patterns on raw bytes give false positives.
    if ([IO.File]::ReadAllBytes((Resolve-Path -LiteralPath $f)) -contains 0) { continue }
    $lines = @(Get-Content -LiteralPath $f -ErrorAction SilentlyContinue)
    for ($i = 0; $i -lt $lines.Count; $i++) {
        foreach ($p in $patterns.GetEnumerator()) {
            if ($lines[$i] -match $p.Value) {
                Write-Host ("{0}:{1}: [{2}]" -f $f, ($i + 1), $p.Key) -ForegroundColor Red
                $failed = $true
            }
        }
    }
}

if ($failed) { Write-Host 'FAILED: fix findings before pushing. Rotate any exposed credential first.' -ForegroundColor Red; exit 1 }
Write-Host "PASSED: $($files.Count) files checked, history clean." -ForegroundColor Green
