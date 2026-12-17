param([string]$ExecutablePath = (Join-Path $PSScriptRoot 'build\NoteRope.exe'), [switch]$SkipInstallerTests)
$ErrorActionPreference = 'Stop'
$projectRoot = [IO.Path]::GetFullPath($PSScriptRoot)
$stagePath = [IO.Path]::GetFullPath((Join-Path $projectRoot 'build\package'))
if (-not $stagePath.StartsWith($projectRoot + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw '打包目录超出项目范围' }
if (Test-Path -LiteralPath $stagePath) { Remove-Item -LiteralPath $stagePath -Recurse -Force }
$appPath = Join-Path $stagePath 'app'
New-Item -ItemType Directory -Path $appPath -Force | Out-Null
Copy-Item -LiteralPath $ExecutablePath -Destination (Join-Path $appPath 'NoteRope.exe')
Copy-Item -LiteralPath (Join-Path $projectRoot 'build\NoteRope.exe.config'),(Join-Path $projectRoot 'LICENSE'),(Join-Path $projectRoot 'NOTICE'),(Join-Path $projectRoot 'packaging\uninstall.ps1') -Destination $appPath
Copy-Item -LiteralPath (Join-Path $projectRoot 'packaging\Install.cmd'),(Join-Path $projectRoot 'packaging\install.ps1') -Destination $stagePath
$releasePath = Join-Path $projectRoot 'releases'
New-Item -ItemType Directory -Path $releasePath -Force | Out-Null
$version = [Diagnostics.FileVersionInfo]::GetVersionInfo([IO.Path]::GetFullPath($ExecutablePath)).ProductVersion
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw '程序版本号无效' }
$archivePath = Join-Path $releasePath ('NoteRope-' + $version + '-windows-x64.zip')
Compress-Archive -LiteralPath $appPath,(Join-Path $stagePath 'Install.cmd'),(Join-Path $stagePath 'install.ps1') -DestinationPath $archivePath -Force
$checksum = (Get-FileHash -LiteralPath $archivePath -Algorithm SHA256).Hash.ToLowerInvariant() + '  ' + [IO.Path]::GetFileName($archivePath)
Set-Content -LiteralPath ($archivePath + '.sha256') -Value $checksum -Encoding ASCII
& (Join-Path $projectRoot 'tests\PackageTests.ps1') -ArchivePath $archivePath
if (-not $SkipInstallerTests) {
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $projectRoot 'tests\InstallerTests.ps1') -ArchivePath $archivePath
    if ($LASTEXITCODE -ne 0) { throw '安装包端到端验证失败' }
}
Write-Output ('发布包：' + $archivePath)
