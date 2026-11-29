# Builds ARC Timers into a single .exe.
# Requires the .NET SDK (for the Roslyn compiler); the resulting app only
# needs .NET Framework 4.8, which is built into Windows 10 and 11.

param(
    [switch]$Debug
)

$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
$src = Join-Path $root 'src'
$dist = Join-Path $root 'dist'
$icon = Join-Path $root 'assets\app.ico'
$manifest = Join-Path $src 'app.manifest'
$output = Join-Path $dist 'ArcTimers.exe'

if (-not (Test-Path $icon)) {
    throw "Missing icon: $icon. Run tools\make-icon.ps1 first."
}

$sdkRoot = Join-Path $env:ProgramFiles 'dotnet\sdk'
$csc = Get-ChildItem $sdkRoot -Directory -ErrorAction SilentlyContinue |
    Sort-Object Name -Descending |
    ForEach-Object { Join-Path $_.FullName 'Roslyn\bincore\csc.dll' } |
    Where-Object { Test-Path $_ } |
    Select-Object -First 1

if (-not $csc) {
    throw "Roslyn csc.dll was not found. Install the .NET SDK to build ARC Timers."
}

$frameworkDirectory = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
if (-not (Test-Path (Join-Path $frameworkDirectory 'mscorlib.dll'))) {
    $frameworkDirectory = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319'
}

if (-not (Test-Path (Join-Path $frameworkDirectory 'mscorlib.dll'))) {
    throw '.NET Framework 4.8 is required to build and run ARC Timers.'
}

$references = @(
    'mscorlib.dll',
    'System.dll',
    'System.Core.dll',
    'System.Drawing.dll',
    'System.Windows.Forms.dll',
    'System.Web.Extensions.dll',
    'System.Net.Http.dll',
    'System.Xml.dll'
) | ForEach-Object { "/r:$(Join-Path $frameworkDirectory $_)" }

$sources = Get-ChildItem $src -Filter '*.cs' | Sort-Object Name | ForEach-Object { $_.FullName }

New-Item -ItemType Directory -Force $dist | Out-Null

$arguments = @(
    '/nologo',
    '/target:winexe',
    '/platform:anycpu',
    '/langversion:latest',
    '/codepage:65001'
)
if (-not $Debug) {
    $arguments += '/optimize+'
} else {
    $arguments += '/debug:portable'
    $arguments += '/optimize-'
}

$arguments += "/win32icon:$icon"
$arguments += "/win32manifest:$manifest"
$arguments += "/resource:$icon,ArcTimers.app.ico"
$arguments += "/out:$output"
$arguments += $references
$arguments += $sources

Write-Host 'Compiling ARC Timers...'
& dotnet $csc @arguments

if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE."
}

if (Test-Path (Join-Path $root 'README.md')) {
    Copy-Item (Join-Path $root 'README.md') (Join-Path $dist 'README.md') -Force
}

$file = Get-Item $output
Write-Host ("Built {0} ({1:N0} bytes)" -f $file.FullName, $file.Length)
