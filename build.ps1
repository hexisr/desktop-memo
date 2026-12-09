$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
$csc   = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$dist  = Join-Path $root 'dist'
$out   = Join-Path $dist 'DeskMemo.exe'
$ico   = Join-Path $root 'app.ico'
$man   = Join-Path $root 'app.manifest'

if (-not (Test-Path $dist)) { New-Item -ItemType Directory -Force $dist | Out-Null }

$src  = @(Get-ChildItem (Join-Path $root 'src\*.cs') | ForEach-Object { $_.FullName })
$refs = @(
    '/r:System.dll',
    '/r:System.Core.dll',
    '/r:System.Drawing.dll',
    '/r:System.Windows.Forms.dll',
    '/r:System.Runtime.Serialization.dll'
)
$common = @('/nologo', '/target:winexe', '/platform:anycpu', '/optimize+')

Write-Host "[1/3] compile (icon tool pass) ..."
& $csc @common /out:$out /win32manifest:$man @refs @src
if ($LASTEXITCODE -ne 0) { throw 'csc failed (pass 1)' }

Write-Host "[2/3] build app.ico ..."
& $out --make-icon $ico
if ($LASTEXITCODE -ne 0) { throw 'icon generation failed' }

Write-Host "[3/3] compile (with icon) ..."
& $csc @common /out:$out /win32manifest:$man /win32icon:$ico @refs @src
if ($LASTEXITCODE -ne 0) { throw 'csc failed (pass 2)' }

Write-Host ""
Write-Host "OK -> $out"
Get-Item $out | Select-Object Name, Length, LastWriteTime | Format-List
