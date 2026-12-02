# Downloads corpus files that may not be redistributed into the git-ignored fetched/ folder.
# Add entries as @{ Name = '...'; Url = 'https://...' }. Use public URLs only, never signed or authenticated ones.
$ErrorActionPreference = 'Stop'
$items = @()
$dest = Join-Path $PSScriptRoot 'fetched'
New-Item -ItemType Directory -Force -Path $dest | Out-Null
foreach ($i in $items) {
    $out = Join-Path $dest $i.Name
    if (-not (Test-Path $out)) { Invoke-WebRequest -Uri $i.Url -OutFile $out }
}
Write-Host "Corpus ready: $dest ($($items.Count) items)"
