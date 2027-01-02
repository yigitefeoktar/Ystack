$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$gac = Join-Path $env:WINDIR 'Microsoft.NET\assembly\GAC_MSIL'
$refs = @('System.dll', 'System.Core.dll', 'System.Windows.Forms.dll', 'System.Drawing.dll')
foreach ($name in 'UIAutomationClient', 'UIAutomationTypes', 'WindowsBase') {
    $refs += (Get-ChildItem -Path (Join-Path $gac $name) -Recurse -Filter "$name.dll" | Select-Object -First 1).FullName
}
$sources = 'Native.cs', 'Selection.cs', 'ClipboardLease.cs', 'Replace.cs' | ForEach-Object {
    Join-Path $PSScriptRoot "..\src\$_"
}
& $compiler /nologo /target:exe /platform:x64 /codepage:65001 "/out:$PSScriptRoot\WindowsSmoke.exe" ($refs | ForEach-Object { "/reference:$_" }) $sources (Join-Path $PSScriptRoot '..\src\EditStatus.cs') (Join-Path $PSScriptRoot 'WindowsSmoke.cs')
if ($LASTEXITCODE) { throw 'Smoke test compilation failed.' }
& $compiler /nologo /target:exe /platform:x64 /codepage:65001 "/out:$PSScriptRoot\ClipboardSmoke.exe" ($refs | ForEach-Object { "/reference:$_" }) $sources (Join-Path $PSScriptRoot 'ClipboardSmoke.cs')
if ($LASTEXITCODE) { throw 'Clipboard smoke test compilation failed.' }
& $compiler /nologo /target:exe /platform:x64 /codepage:65001 "/out:$PSScriptRoot\ClipboardRetrySmoke.exe" ($refs | ForEach-Object { "/reference:$_" }) $sources (Join-Path $PSScriptRoot 'ClipboardRetrySmoke.cs')
if ($LASTEXITCODE) { throw 'Clipboard retry test compilation failed.' }
& $compiler /nologo /target:exe /platform:x64 /codepage:65001 "/out:$PSScriptRoot\RichEditorSmoke.exe" ($refs | ForEach-Object { "/reference:$_" }) /reference:System.Web.Extensions.dll $sources (Join-Path $PSScriptRoot 'RichEditorSmoke.cs')
if ($LASTEXITCODE) { throw 'Rich editor smoke test compilation failed.' }
& $compiler /nologo /target:exe /platform:x64 /codepage:65001 "/out:$PSScriptRoot\ShortcutSmoke.exe" ($refs | ForEach-Object { "/reference:$_" }) $sources (Join-Path $PSScriptRoot '..\src\Shortcuts.cs') (Join-Path $PSScriptRoot 'ShortcutSmoke.cs')
if ($LASTEXITCODE) { throw 'Shortcut smoke test compilation failed.' }
& $compiler /nologo /target:exe /platform:x64 /codepage:65001 "/out:$PSScriptRoot\RecoverySmoke.exe" ($refs | ForEach-Object { "/reference:$_" }) (Join-Path $PSScriptRoot '..\src\Recovery.cs') (Join-Path $PSScriptRoot 'RecoverySmoke.cs')
if ($LASTEXITCODE) { throw 'Recovery smoke test compilation failed.' }
& $compiler /nologo /target:exe /platform:x64 /codepage:65001 "/out:$PSScriptRoot\AuthWarmSmoke.exe" ($refs | ForEach-Object { "/reference:$_" }) /reference:System.Web.Extensions.dll /reference:System.Security.dll $sources (Join-Path $PSScriptRoot '..\src\Auth.cs') (Join-Path $PSScriptRoot 'AuthWarmSmoke.cs')
if ($LASTEXITCODE) { throw 'Auth warmup smoke test compilation failed.' }
