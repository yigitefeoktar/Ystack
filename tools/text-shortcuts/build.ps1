param(
    [string]$Destination = (Join-Path $PSScriptRoot 'dist'),
    [switch]$SkipInstall
)
$ErrorActionPreference = 'Stop'

$node = (Get-Command node.exe -ErrorAction Stop).Source
$nodeVersion = (& $node --version).Trim()
if ([int]($nodeVersion.TrimStart('v').Split('.')[0]) -lt 22) {
    throw 'Build requires Node.js 22 or newer.'
}
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$gac = Join-Path $env:WINDIR 'Microsoft.NET\assembly\GAC_MSIL'
$refs = @('System.dll', 'System.Core.dll', 'System.Windows.Forms.dll', 'System.Drawing.dll', 'System.Security.dll', 'System.Web.Extensions.dll', 'Microsoft.CSharp.dll')
foreach ($name in 'UIAutomationClient', 'UIAutomationTypes', 'WindowsBase') {
    $refs += (Get-ChildItem -Path (Join-Path $gac $name) -Recurse -Filter "$name.dll" | Select-Object -First 1).FullName
}
New-Item -ItemType Directory -Force -Path $Destination | Out-Null
$exe = Join-Path $Destination 'Text Shortcuts.exe'
$nativeSources = (Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs').FullName
& $compiler /nologo /target:winexe /platform:x64 /codepage:65001 /optimize+ "/out:$exe" ($refs | ForEach-Object { "/reference:$_" }) $nativeSources
if ($LASTEXITCODE) { throw 'Windows compilation failed.' }

$auth = Join-Path $PSScriptRoot 'auth'
Push-Location $auth
try {
    if (!$SkipInstall) {
        & npm.cmd ci --ignore-scripts --no-audit --no-fund
        if ($LASTEXITCODE) { throw 'Dependency installation failed.' }
    }
    & npm.cmd run build
    if ($LASTEXITCODE) { throw 'Authentication worker compilation failed.' }
}
finally { Pop-Location }

$runtime = Join-Path $Destination 'auth'
New-Item -ItemType Directory -Force -Path $runtime | Out-Null
Copy-Item -LiteralPath $node -Destination (Join-Path $Destination 'node.exe') -Force
$nodeLicense = Join-Path (Split-Path $node) 'LICENSE'
if (!(Test-Path -LiteralPath $nodeLicense) -and $nodeVersion -eq 'v26.13.0') {
    $nodeLicense = Join-Path $PSScriptRoot 'Node.js LICENSE.txt'
}
if (!(Test-Path -LiteralPath $nodeLicense)) { throw 'The installed Node.js distribution must include its LICENSE.' }
Copy-Item -LiteralPath $nodeLicense -Destination (Join-Path $Destination 'Node.js LICENSE.txt') -Force
foreach ($item in 'package.json', 'package-lock.json', 'worker.mjs', 'devkit') {
    Copy-Item -LiteralPath (Join-Path $auth $item) -Destination $runtime -Recurse -Force
}
foreach ($notice in 'LICENSE', 'THIRD_PARTY_NOTICES.md') {
    Copy-Item -LiteralPath (Join-Path $auth "vendor\$notice") -Destination (Join-Path $runtime 'devkit') -Force
}
Copy-Item -LiteralPath (Join-Path $auth 'vendor\docs') -Destination (Join-Path $runtime 'devkit') -Recurse -Force
Push-Location $runtime
try {
    & npm.cmd ci --omit=dev --ignore-scripts --no-audit --no-fund
    if ($LASTEXITCODE) { throw 'Runtime dependency installation failed.' }
}
finally { Pop-Location }
foreach ($document in 'README.md', 'LICENSE') {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $document) -Destination $Destination -Force
}
