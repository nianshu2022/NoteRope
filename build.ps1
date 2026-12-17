param(
    [switch]$BuildOnly,
    [switch]$StickyNoteTests,
    [switch]$StickyNoteWindowTests,
    [switch]$EnvelopeMotionTests,
    [switch]$MonitorTests,
    [switch]$Package,
    [switch]$SkipInstallerTests
)
$ErrorActionPreference = 'Stop'
$projectRoot = $PSScriptRoot
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
$build = Join-Path $projectRoot 'build'
$src = Join-Path $projectRoot 'src'
$tests = Join-Path $projectRoot 'tests'
if (!(Test-Path -LiteralPath $compiler)) { throw '需要 64 位 Windows 和 .NET Framework 4.8。' }
New-Item -ItemType Directory -Path $build -Force | Out-Null
& (Join-Path $projectRoot 'packaging\prepare-assets.ps1')

$icon = Join-Path $src 'assets\NoteRope.ico'
$options = @(
    '/nologo', '/platform:x64', '/codepage:65001',
    "/r:$framework\WPF\PresentationCore.dll", "/r:$framework\WPF\PresentationFramework.dll",
    "/r:$framework\WPF\WindowsBase.dll", "/r:$framework\System.Xaml.dll",
    "/r:$framework\System.Web.Extensions.dll", '/r:System.dll', '/r:System.Core.dll',
    '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll',
    "/win32manifest:$src\app.manifest", "/win32icon:$icon", "/resource:$icon,NoteRope.Icon"
)
# Only embed the resources declared by the current source tree, even after a previous build.
foreach ($asset in Get-ChildItem -LiteralPath (Join-Path $src 'assets') -Filter 'envelope-*.png' -File) {
    $file = Join-Path $build ('runtime-assets\' + $asset.Name)
    $options += '/resource:' + $file + ',PicRope.Envelope.' + $asset.BaseName.Substring(9)
}
$sources = @(Get-ChildItem -LiteralPath $src -Recurse -File -Filter '*.cs' | Sort-Object FullName | Select-Object -ExpandProperty FullName)
$config = Join-Path $src 'App.config'
& $compiler @options /target:winexe /optimize+ "/out:$build\NoteRope.exe" @sources
if ($LASTEXITCODE -ne 0) { throw 'NoteRope 构建失败' }
Copy-Item -LiteralPath $config -Destination (Join-Path $build 'NoteRope.exe.config')
Copy-Item -LiteralPath (Join-Path $projectRoot 'LICENSE'), (Join-Path $projectRoot 'NOTICE') -Destination $build
Write-Output "构建完成：$build\NoteRope.exe"

function Invoke-NoteRopeTest([string]$Entry, [string[]]$Files, [string[]]$AppFiles = $sources) {
    $output = Join-Path $build ($Entry + '.exe')
    $testFiles = @($Files | ForEach-Object { Join-Path $tests $_ })
    & $compiler @options /target:exe "/main:ScreenLine.Tests.$Entry" "/out:$output" @AppFiles @testFiles
    if ($LASTEXITCODE -ne 0) { throw "$Entry 编译失败" }
    Copy-Item -LiteralPath $config -Destination ($output + '.config')
    & $output
    if ($LASTEXITCODE -ne 0) { throw "$Entry 未通过" }
}

# Default and package builds check the note store. Explicit suites also work with -BuildOnly.
if ($StickyNoteTests -or $Package -or !($BuildOnly -or $StickyNoteWindowTests -or $EnvelopeMotionTests -or $MonitorTests)) {
    Invoke-NoteRopeTest 'StickyNoteTests' 'StickyNoteTests.cs'
}
if ($StickyNoteWindowTests) {
    Invoke-NoteRopeTest 'StickyNoteWindowTests' @('StickyNoteWindowTests.cs','NoteVisualTests.cs')
}
if ($EnvelopeMotionTests) {
    Invoke-NoteRopeTest 'EnvelopeMotionTests' 'EnvelopeMotionTests.cs'
}
if ($MonitorTests) {
    $fixture = & (Join-Path $tests 'MonitorFixture.ps1')
    $monitorSources = @($sources | Where-Object { (Split-Path $_ -Leaf) -ne 'WindowsNative.cs' }) + $fixture
    Invoke-NoteRopeTest 'MultiMonitorChecks' 'MonitorTests.cs' $monitorSources
    & (Join-Path $tests 'CaptionButtonTests.ps1')
}
if ($Package) {
    & (Join-Path $projectRoot 'package.ps1') -SkipInstallerTests:$SkipInstallerTests
}
