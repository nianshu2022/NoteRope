$ErrorActionPreference = 'Stop'
$profileRoot = [Environment]::GetFolderPath('LocalApplicationData')
$desktopDirectory = [Environment]::GetFolderPath('Desktop')
$uninstallKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\NoteRope'
$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
if ($env:NOTEROPE_TEST_ID) {
    if ($env:NOTEROPE_TEST_ID -cnotmatch '^[a-f0-9]{32}$') { throw '无效的隔离测试标识' }
    $profileRoot = Join-Path ([IO.Path]::GetTempPath()) ('NoteRope-Test-' + $env:NOTEROPE_TEST_ID)
    $desktopDirectory = Join-Path $profileRoot 'Desktop'
    $uninstallKey = 'HKCU:\Software\NoteRope-Test-' + $env:NOTEROPE_TEST_ID
    $runKey = Join-Path $uninstallKey 'Run'
}
$installPath = [IO.Path]::GetFullPath((Join-Path $profileRoot 'Programs\NoteRope'))
$files = @('NoteRope.exe','NoteRope.exe.config','LICENSE','NOTICE','uninstall.ps1')
if (-not [string]::Equals([IO.Path]::GetFullPath($PSScriptRoot), $installPath, [StringComparison]::OrdinalIgnoreCase)) { throw '卸载程序必须位于 NoteRope 安装目录。' }
if ((Get-Item -LiteralPath $installPath -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw '安装目录不能是目录链接。' }
$exePath = Join-Path $installPath 'NoteRope.exe'
$running = @(Get-CimInstance Win32_Process -Filter "Name = 'NoteRope.exe'" | Where-Object { $_.ExecutablePath -eq $exePath })
if ($running.Count) { throw '请先从托盘退出 NoteRope，再重新运行卸载程序。' }
$shortcutPath = Join-Path $desktopDirectory 'NoteRope.lnk'
if (Test-Path -LiteralPath $shortcutPath) { $shortcut=(New-Object -ComObject WScript.Shell).CreateShortcut($shortcutPath); if ($shortcut.TargetPath -eq $exePath) { Remove-Item -LiteralPath $shortcutPath -Force } }
if ((Get-ItemProperty -LiteralPath $runKey -Name NoteRope -ErrorAction SilentlyContinue).NoteRope -eq ('"' + $exePath + '"')) {
    Remove-ItemProperty -LiteralPath $runKey -Name NoteRope
}
foreach ($file in $files) {
    $target = Join-Path $installPath $file
    if (Test-Path -LiteralPath $target -PathType Leaf) { Remove-Item -LiteralPath $target -Force }
}
if (-not (Get-ChildItem -LiteralPath $installPath -Force)) { [IO.Directory]::Delete($installPath) }
if (Test-Path -LiteralPath $uninstallKey) { Remove-Item -LiteralPath $uninstallKey -Force -Recurse }
Write-Output 'NoteRope 程序已卸载，便签数据保留在 %LocalAppData%\NoteRope。'
