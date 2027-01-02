$ErrorActionPreference = 'Stop'

& (Join-Path $PSScriptRoot 'build-smoke.ps1')

foreach ($test in 'ShortcutSmoke.exe', 'WindowsSmoke.exe', 'RecoverySmoke.exe') {
    & (Join-Path $PSScriptRoot $test)
    if ($LASTEXITCODE) { throw "Release verification failed in $test." }
}

& node (Join-Path $PSScriptRoot 'cancellation-wire.mjs')
if ($LASTEXITCODE) { throw 'Release verification failed in the worker cancellation test.' }
