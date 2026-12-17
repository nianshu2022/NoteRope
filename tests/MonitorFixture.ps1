$ErrorActionPreference = 'Stop'
$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$outputPath = Join-Path $projectRoot 'build\monitor-tests'
New-Item -ItemType Directory -Path $outputPath -Force | Out-Null
$simulation = 'ScreenLine.Tests.MultiMonitorChecks'
$native = [IO.File]::ReadAllText((Join-Path $projectRoot 'src\Platform\WindowsNative.cs'))

# 仅在隔离测试副本中替换系统边界，保留便签绳的原始业务代码。
$replacements = @(
    @('public static Forms.Screen[] Screens { get { return Forms.Screen.AllScreens; } }', "public static Forms.Screen[] Screens { get { return $simulation.Simulating ? $simulation.Screens : Forms.Screen.AllScreens; } }"),
    @('public static Forms.Screen ScreenAtPointer()', "public static Forms.Screen ScreenAtPointer() { return $simulation.Simulating ? $simulation.ScreenAtPointer() : OriginalScreenAtPointer(); }`n        static Forms.Screen OriginalScreenAtPointer()"),
    @('public static double MonitorScale(Forms.Screen screen)', "public static double MonitorScale(Forms.Screen screen) { return $simulation.Simulating ? $simulation.Scales[screen.DeviceName] : OriginalMonitorScale(screen); }`n        static double OriginalMonitorScale(Forms.Screen screen)"),
    @('[DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);', "[DllImport(`"user32.dll`", EntryPoint = `"SetWindowPos`")] static extern bool OriginalSetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);`n        public static bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags) { return $simulation.Simulating ? $simulation.SetWindowPos(window, x, y, width, height) : OriginalSetWindowPos(window, after, x, y, width, height, flags); }")
)
foreach ($replacement in $replacements) {
    if ($native.Split([string[]]@($replacement[0]), [StringSplitOptions]::None).Count -ne 2) { throw ('系统边界签名已变化：' + $replacement[0]) }
    $native = $native.Replace($replacement[0], $replacement[1])
}
$nativePath = Join-Path $outputPath 'WindowsNative.TestCopy.cs'
[IO.File]::WriteAllText($nativePath, $native, [Text.UTF8Encoding]::new($false))
$nativePath
