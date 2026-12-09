param([switch]$NoLaunch)

$ErrorActionPreference = 'Stop'

$root   = $PSScriptRoot
$src    = Join-Path $root 'dist\DeskMemo.exe'
$dir    = Join-Path $env:LOCALAPPDATA 'Programs\DeskMemo'
$dst    = Join-Path $dir 'DeskMemo.exe'
$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'

Write-Host "[1/5] Closing running instance ..."
Get-Process DeskMemo -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 800

if (-not (Test-Path $src)) { throw "DeskMemo.exe not found: $src" }

Write-Host "[2/5] Copying to $dir ..."
New-Item -ItemType Directory -Force -Path $dir | Out-Null
Copy-Item $src $dst -Force
Write-Host "      [OK] $dst"

Write-Host "[3/5] Migrating data ..."
$srcData = Join-Path $root 'dist\data'
$dstData = Join-Path $dir 'data'
if ((Test-Path $srcData) -and (-not (Test-Path (Join-Path $dstData 'memos.json')))) {
    New-Item -ItemType Directory -Force -Path $dstData | Out-Null
    Copy-Item (Join-Path $srcData '*') $dstData -Force
    Write-Host "      [OK] memos migrated from $srcData"
} else {
    Write-Host "      [--] keep existing data in $dstData"
}

Write-Host "[4/5] Registering autostart ..."
Set-ItemProperty -Path $runKey -Name 'DeskNote' -Value ('"' + $dst + '"')
$check = (Get-ItemProperty -Path $runKey -Name 'DeskNote' -ErrorAction SilentlyContinue).DeskNote
if ($check -eq ('"' + $dst + '"')) {
    Write-Host "      [OK] $check"
} else {
    Write-Host "      [!] registry value is '$check'"
}

Write-Host "[5/5] Desktop shortcut ..."
$lnk = Join-Path ([Environment]::GetFolderPath('Desktop')) '桌面备忘录.lnk'
$shell = New-Object -ComObject WScript.Shell
$sc = $shell.CreateShortcut($lnk)
$sc.TargetPath = $dst
$sc.WorkingDirectory = $dir
$sc.IconLocation = $dst + ',0'
$sc.Description = '桌面备忘录 - 桌面挂件'
$sc.Save()
Write-Host "      [OK] $lnk"

if (-not $NoLaunch) {
    Start-Process -FilePath $dst
    Write-Host ""
    Write-Host "Done. Memo card should appear on your desktop now."
} else {
    Write-Host ""
    Write-Host "Done (launch skipped)."
}
