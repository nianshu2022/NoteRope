param([string]$ArchivePath)
$ErrorActionPreference = 'Stop'
if (-not $ArchivePath) {
    $version = [Diagnostics.FileVersionInfo]::GetVersionInfo((Join-Path $PSScriptRoot '..\build\NoteRope.exe')).ProductVersion
    $ArchivePath = Join-Path $PSScriptRoot ('..\releases\NoteRope-' + $version + '-windows-x64.zip')
}
$checksum = (Get-FileHash -LiteralPath $ArchivePath -Algorithm SHA256).Hash + '  ' + [IO.Path]::GetFileName($ArchivePath)
if ((Get-Content -LiteralPath ($ArchivePath + '.sha256') -Raw).Trim() -ne $checksum) { throw '发布包校验值不匹配' }
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::OpenRead([IO.Path]::GetFullPath($ArchivePath))
try {
    $files = @($archive.Entries | Where-Object { $_.Name } | ForEach-Object { $_.FullName.Replace('\','/') })
    $expected = @('Install.cmd','install.ps1','app/uninstall.ps1','app/NoteRope.exe','app/NoteRope.exe.config','app/LICENSE','app/NOTICE')
    if (Compare-Object ($expected | Sort-Object) ($files | Sort-Object)) { throw '发布包文件清单不符合要求' }
    if ($files -match '(?i)(PicRope|WebView|Filerobot|update\.ps1|(^|/)editor/)') { throw '发布包带入了上游截图程序或图片编辑组件' }
    foreach ($entry in $archive.Entries | Where-Object { $_.Name -match '\.(ps1|cmd|config)$' }) {
        $reader = New-Object IO.StreamReader($entry.Open())
        try { $content = $reader.ReadToEnd() } finally { $reader.Dispose() }
        if ($content -match 'Programs\\PicRope|Uninstall\\PicRope|PicRope\.exe|NoteRope\\data') { throw ('发布脚本触碰了 PicRope 或便签数据目录：' + $entry.FullName) }
    }
    Write-Output ('发布包检查通过：' + $files.Count + ' 个文件；仅包含 NoteRope 程序和必要许可文件。')
}
finally { $archive.Dispose() }
