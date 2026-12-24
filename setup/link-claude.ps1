# Link installed Ystack skills into Claude Code on Windows.
[CmdletBinding(SupportsShouldProcess)]
param(
    [string]$CodexHome = (Join-Path ([Environment]::GetFolderPath('UserProfile')) '.codex'),
    [string]$ClaudeHome = (Join-Path ([Environment]::GetFolderPath('UserProfile')) '.claude')
)

$ErrorActionPreference = 'Stop'
if ($env:OS -ne 'Windows_NT') {
    throw 'This helper creates Windows junctions. On other systems, use the native link or install the skills for Claude Code.'
}

$packages = Join-Path (Split-Path -Parent $PSScriptRoot) 'skills'
$codexSkills = Join-Path $CodexHome 'skills'
$claudeSkills = Join-Path $ClaudeHome 'skills'
$existing = @{}
if (Test-Path -LiteralPath $claudeSkills) {
    if (-not (Test-Path -LiteralPath $claudeSkills -PathType Container)) {
        throw "Claude's skills path is not a directory: $claudeSkills"
    }
    Get-ChildItem -LiteralPath $claudeSkills -Force | ForEach-Object { $existing[$_.Name] = $_ }
}

$missing = @(
    foreach ($package in Get-ChildItem -LiteralPath $packages -Directory) {
        $source = Join-Path $codexSkills $package.Name
        if (-not (Test-Path -LiteralPath (Join-Path $source 'SKILL.md') -PathType Leaf)) {
            continue
        }
        $source = (Get-Item -LiteralPath $source).FullName
        $link = Join-Path $claudeSkills $package.Name
        $item = $existing[$package.Name]
        if ($null -ne $item) {
            if ($item.LinkType -ne 'Junction' -or @($item.Target)[0] -ne $source) {
                throw "Review the existing Claude skill before linking: $link"
            }
            continue
        }
        [pscustomobject]@{ Link = $link; Source = $source }
    }
)

foreach ($entry in $missing) {
    if ($PSCmdlet.ShouldProcess($entry.Link, "Create junction to $($entry.Source)")) {
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($claudeSkills))
        New-Item -ItemType Junction -Path $entry.Link -Target $entry.Source | Out-Null
    }
}
