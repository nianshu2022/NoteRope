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
$sourcePath = Join-Path $PSScriptRoot 'app'
if (-not [Environment]::Is64BitOperatingSystem) { throw '需要 64 位 Windows。' }
foreach ($file in $files) {
    if (-not (Test-Path -LiteralPath (Join-Path $sourcePath $file) -PathType Leaf)) { throw '安装文件不完整，请先完整解压安装包。' }
}
$framework = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full'
if ($framework.Release -lt 528040) { throw '请先安装 .NET Framework 4.8。' }
$running = @(Get-CimInstance Win32_Process -Filter "Name = 'NoteRope.exe'" | Where-Object { $_.ExecutablePath -eq (Join-Path $installPath 'NoteRope.exe') })
if ($running.Count) { throw '请先从托盘退出 NoteRope，再重新安装。' }
if ((Test-Path -LiteralPath $installPath) -and ((Get-Item -LiteralPath $installPath -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw '安装目录不能是目录链接。' }
New-Item -ItemType Directory -Path $installPath -Force | Out-Null
foreach ($file in $files) { Copy-Item -LiteralPath (Join-Path $sourcePath $file) -Destination $installPath -Force }
$exePath = Join-Path $installPath 'NoteRope.exe'
$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut((Join-Path $desktopDirectory 'NoteRope.lnk'))
$shortcut.TargetPath = $exePath; $shortcut.WorkingDirectory = $installPath; $shortcut.IconLocation = $exePath + ',0'; $shortcut.Description = 'NoteRope：把便签挂在屏幕上沿，随手记录与查看。'; $shortcut.Save()
New-Item -Path $uninstallKey -Force | Out-Null
New-ItemProperty -Path $uninstallKey -Name DisplayName -Value 'NoteRope · 便签绳' -PropertyType String -Force | Out-Null
New-ItemProperty -Path $uninstallKey -Name DisplayVersion -Value ([Diagnostics.FileVersionInfo]::GetVersionInfo($exePath).ProductVersion) -PropertyType String -Force | Out-Null
New-ItemProperty -Path $uninstallKey -Name InstallLocation -Value $installPath -PropertyType String -Force | Out-Null
New-ItemProperty -Path $uninstallKey -Name DisplayIcon -Value ($exePath + ',0') -PropertyType String -Force | Out-Null
New-ItemProperty -Path $uninstallKey -Name UninstallString -Value ('powershell.exe -NoProfile -ExecutionPolicy Bypass -File "' + (Join-Path $installPath 'uninstall.ps1') + '"') -PropertyType String -Force | Out-Null
New-ItemProperty -Path $uninstallKey -Name NoModify -Value 1 -PropertyType DWord -Force | Out-Null
New-ItemProperty -Path $uninstallKey -Name NoRepair -Value 1 -PropertyType DWord -Force | Out-Null
Start-Process -FilePath $exePath -WorkingDirectory $installPath -WindowStyle Hidden
Write-Output 'NoteRope 安装完成，桌面已创建快捷方式。'
