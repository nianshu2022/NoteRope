param([Parameter(Mandatory=$true)][string]$ArchivePath, [string]$PreviousArchivePath)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem,UIAutomationClient,UIAutomationTypes
Add-Type -Name TestWindow -Namespace NoteRope -MemberDefinition '[System.Runtime.InteropServices.DllImport("user32.dll")] public static extern bool PostMessage(System.IntPtr hwnd, int msg, System.IntPtr wp, System.IntPtr lp);'
$previous = $env:NOTEROPE_TEST_ID
$id = [guid]::NewGuid().ToString('N')
$tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$root = Join-Path $tempRoot ('NoteRope-Test-' + $id)
$bundle = Join-Path $root '解压 安装包'
$install = Join-Path $root 'Programs\NoteRope'
$exe = Join-Path $install 'NoteRope.exe'
$shortcut = Join-Path $root 'Desktop\NoteRope.lnk'
$data = Join-Path $root 'NoteRope\data\notes.json'
$registry = 'HKCU:\Software\NoteRope-Test-' + $id
$upstream = Join-Path $root 'PicRope\data\state.json'
function Get-TestInstances {
    Get-Process -Name NoteRope -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe }
}
function Wait-TestWindow([string]$title) {
    $limit = [datetime]::UtcNow.AddSeconds(10)
    do {
        $instances = @(Get-TestInstances)
        if ($instances.Count -eq 1) {
            $condition = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ProcessIdProperty, $instances[0].Id)
            $windows = [Windows.Automation.AutomationElement]::RootElement.FindAll([Windows.Automation.TreeScope]::Children, $condition)
            foreach ($window in $windows) {
                if ($window.Current.Name -eq $title) { return $window }
                if ($title -eq '删除便签' -and $window.Current.Name -eq '便签盒 · NoteRope') {
                    $byName = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::NameProperty,$title)
                    $dialog = $window.FindFirst([Windows.Automation.TreeScope]::Descendants,$byName)
                    if ($dialog) { return $dialog }
                }
            }
        }
        Start-Sleep -Milliseconds 120
    } while ([datetime]::UtcNow -lt $limit)
    throw ("没有找到窗口 " + $title + ' ' + ($windows | ForEach-Object { $_.Current.Name }))
}
function Wait-TestControl($Window,$Condition,[string]$ExpectedValue) {
    # A window can enter the UI Automation tree before WPF publishes the
    # editor or realizes its virtualized list. Wait for the actual result.
    $deadline = [datetime]::UtcNow.AddSeconds(4)
    do {
        $control = $Window.FindFirst([Windows.Automation.TreeScope]::Descendants,$Condition)
        if ($control) {
            if (!$ExpectedValue) { return $control }
            $pattern = $control.GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern)
            if ($pattern.Current.Value -eq $ExpectedValue) { return $control }
        }
        Start-Sleep -Milliseconds 80
    } while ([datetime]::UtcNow -lt $deadline)
    throw ("窗口控件未就绪或内容错误 " + $Window.Current.Name + " 预期 " + $ExpectedValue)
}
function Invoke-TestButton($Window,[string]$Label) {
    $condition = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::NameProperty,$Label)
    $button = $Window.FindAll([Windows.Automation.TreeScope]::Descendants,$condition) | Where-Object { $_.Current.ControlType -eq [Windows.Automation.ControlType]::Button } | Select-Object -First 1
    if (!$button) { throw ("找不到按钮 " + $Label) }
    $button.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
    Start-Sleep -Milliseconds 180
}
function Close-TestInstance {
    $window = Wait-TestWindow 'NoteRope · 便签绳'
    $process = Get-TestInstances
    $null = $process.Handle
    if (-not [NoteRope.TestWindow]::PostMessage([IntPtr]$window.Current.NativeWindowHandle, 0x10, [IntPtr]::Zero, [IntPtr]::Zero)) { throw '无法关闭隔离测试窗口' }
    if (-not $process.WaitForExit(5000) -or $process.ExitCode -ne 0) { throw ('程序未正常退出，退出码=' + $process.ExitCode + '，已退出=' + $process.HasExited) }
}
function Install-TestBundle([string]$Directory = $bundle) {
    $cmd = Join-Path $Directory 'Install.cmd'
    $installer = Start-Process -FilePath $cmd -WindowStyle Hidden -PassThru
    if (-not $installer.WaitForExit(20000) -or $installer.ExitCode -ne 0) { throw 'Install.cmd 执行失败' }
    $null = Wait-TestWindow 'NoteRope · 便签绳'
}
function Invoke-TestUninstall {
    $entry = Get-ItemProperty -LiteralPath $registry
    $script = Join-Path $install 'uninstall.ps1'
    if ($entry.UninstallString -ne ('powershell.exe -NoProfile -ExecutionPolicy Bypass -File "' + $script + '"')) { throw '卸载命令错误' }
    $process = Start-Process -FilePath powershell.exe -ArgumentList $entry.UninstallString.Substring(15) -WindowStyle Hidden -PassThru
    if (-not $process.WaitForExit(15000)) { throw '卸载超时' }
    return $process.ExitCode
}
if ((Test-Path -LiteralPath $root) -or (Test-Path -LiteralPath $registry)) { throw '测试路径被占用' }
try {
    $env:NOTEROPE_TEST_ID = $id
    [IO.Compression.ZipFile]::ExtractToDirectory([IO.Path]::GetFullPath($ArchivePath), $bundle)
    foreach ($name in 'install.ps1','app\uninstall.ps1') {
        if (-not ([IO.File]::ReadAllText((Join-Path $bundle $name))).Contains('NOTEROPE_TEST_ID')) { throw '安装包不支持隔离验证' }
    }
    New-Item -ItemType Directory -Path (Join-Path $root 'Desktop'),(Split-Path $upstream) -Force | Out-Null
    [IO.File]::WriteAllText($upstream,'原有图片记录')
    if ($PreviousArchivePath) {
        & (Join-Path $PSScriptRoot 'PackageTests.ps1') -ArchivePath $PreviousArchivePath
        $priorDirectory = Join-Path $root '旧版'
        [IO.Compression.ZipFile]::ExtractToDirectory([IO.Path]::GetFullPath($PreviousArchivePath), $priorDirectory)
        if (-not ([IO.File]::ReadAllText((Join-Path $priorDirectory 'install.ps1'))).Contains('NOTEROPE_TEST_ID')) { throw '旧版不支持隔离安装' }
        Install-TestBundle $priorDirectory
        $beforeVersion = (Get-ItemProperty -LiteralPath $registry).DisplayVersion
        $shelf = Wait-TestWindow 'NoteRope · 便签绳'
        Invoke-TestButton $shelf '＋ 新建'
        $editor = Wait-TestWindow '编辑便签'
        $byType = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ControlTypeProperty,[Windows.Automation.ControlType]::Edit)
        (Wait-TestControl $editor $byType).GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).SetValue('旧版交付记录')
        Invoke-TestButton $editor '完成'
        Invoke-TestButton $shelf '置顶'
        $null = Wait-TestWindow '桌面便签 · NoteRope'
        Close-TestInstance
        $before = (Get-FileHash -LiteralPath $data).Hash
        Install-TestBundle
        $afterVersion = (Get-ItemProperty -LiteralPath $registry).DisplayVersion
        $pin = Wait-TestWindow '桌面便签 · NoteRope'
        $edit = Wait-TestControl $pin $byType '旧版交付记录'
        if ([version]$afterVersion -le [version]$beforeVersion -or $edit.GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).Current.Value -ne '旧版交付记录') { throw '覆盖升级未恢复旧版便签' }
        Close-TestInstance
        if ((Get-FileHash -LiteralPath $data).Hash -ne $before -or (Invoke-TestUninstall) -ne 0) { throw '升级前后数据不一致或卸载失败' }
        Write-Output ("通过：$beforeVersion 升级至 $afterVersion，置顶便签自动恢复，数据文件 SHA256 一致")
        return
    }
    Install-TestBundle
    $entry = Get-ItemProperty -LiteralPath $registry
    $link = (New-Object -ComObject WScript.Shell).CreateShortcut($shortcut)
    $version = [Diagnostics.FileVersionInfo]::GetVersionInfo($exe)
    if ($link.TargetPath -ne $exe -or $entry.InstallLocation -ne $install -or $entry.DisplayVersion -ne $version.ProductVersion -or $entry.DisplayName -ne 'NoteRope · 便签绳' -or $version.ProductName -ne 'NoteRope') { throw '安装信息错误' }
    if ((Get-FileHash -LiteralPath $exe).Hash -ne (Get-FileHash -LiteralPath (Join-Path $PSScriptRoot '..\build\NoteRope.exe')).Hash) { throw '安装的程序与构建产物不一致' }
    if (Test-Path -LiteralPath $data) { throw '首次启动不应导入任何数据' }
    Write-Output ('通过：Install.cmd 安装、快捷方式、版本 ' + $version.ProductVersion + ' 和首次启动')
    $second = Start-Process -FilePath $exe -WindowStyle Hidden -PassThru
    if (-not $second.WaitForExit(5000) -or $second.ExitCode -ne 0 -or @(Get-TestInstances).Count -ne 1) { throw '单实例失效' }
    $reopened = Wait-TestWindow '便签盒 · NoteRope'
    $reopened.GetCurrentPattern([Windows.Automation.WindowPattern]::Pattern).Close()
    Write-Output '通过：再次启动唤出已有实例的便签盒'
    if ((Invoke-TestUninstall) -eq 0 -or !(Test-Path -LiteralPath $exe)) { throw '运行中卸载保护失效' }
    $byType = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ControlTypeProperty,[Windows.Automation.ControlType]::Edit)
    $shelf = Wait-TestWindow 'NoteRope · 便签绳'
    Invoke-TestButton $shelf '＋ 新建'
    $editor = Wait-TestWindow '编辑便签'
    (Wait-TestControl $editor $byType).GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).SetValue('重启恢复中文')
    Invoke-TestButton $editor '完成'
    $deadline = [datetime]::UtcNow.AddSeconds(4)
    while (([IO.File]::ReadAllText($data) | ConvertFrom-Json).Notes[0].Content -ne '重启恢复中文') {
        if ([datetime]::UtcNow -gt $deadline) { throw '首次编辑没有保存正文' }
        Start-Sleep -Milliseconds 80
    }
    Invoke-TestButton $shelf '置顶'
    $null = Wait-TestWindow '桌面便签 · NoteRope'
    Close-TestInstance
    Write-Output '通过：单实例、运行中拒绝卸载、新建、输入中文、置顶、正常退出'
    Install-TestBundle
    $pin = Wait-TestWindow '桌面便签 · NoteRope'
    $edit = Wait-TestControl $pin $byType '重启恢复中文'
    $value = $edit.GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern)
    if ($value.Current.Value -ne '重启恢复中文') { throw ("未恢复原文，窗口文本=[" + $value.Current.Value + "] 数据文本=[" + ([IO.File]::ReadAllText($data) | ConvertFrom-Json).Notes[0].Content + "]") }
    $initial = $pin.Current.BoundingRectangle
    $move = $pin.GetCurrentPattern([Windows.Automation.TransformPattern]::Pattern)
    $move.Move($initial.Left - 24, $initial.Top + 20)
    Start-Sleep -Milliseconds 120
    if ($pin.Current.BoundingRectangle.Left -ge $initial.Left -or $pin.Current.BoundingRectangle.Top -le $initial.Top) { throw '桌面便签未移动' }
    Write-Output '通过：桌面便签可移动'
    $move.Resize($initial.Width - 24, $initial.Height - 16)
    Start-Sleep -Milliseconds 140
    if ($pin.Current.BoundingRectangle.Width -ge $initial.Width -or $pin.Current.BoundingRectangle.Height -ge $initial.Height) { throw '桌面便签未调整尺寸' }
    Write-Output '通过：桌面便签无可见手柄时仍能调整大小'
    $value.SetValue('桌面编辑后立即退出')
    Close-TestInstance
    $hash = (Get-FileHash -LiteralPath $data).Hash
    if (([IO.File]::ReadAllText($data) | ConvertFrom-Json).Notes[0].Content -ne '桌面编辑后立即退出') { throw '退出未写入便签' }
    Write-Output '通过：覆盖安装、桌面便签恢复、实际编辑和退出保存'
    if ((Invoke-TestUninstall) -ne 0 -or (Test-Path -LiteralPath $install) -or (Test-Path -LiteralPath $shortcut) -or (Test-Path -LiteralPath $registry) -or (Get-FileHash -LiteralPath $data).Hash -ne $hash) { throw '卸载或数据保留失败' }
    Install-TestBundle
    $pin = Wait-TestWindow '桌面便签 · NoteRope'
    $edit = Wait-TestControl $pin $byType '桌面编辑后立即退出'
    if ($edit.GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).Current.Value -ne '桌面编辑后立即退出') { throw '重新安装后正文错误' }
    Invoke-TestButton $pin '挂回'
    $shelf = Wait-TestWindow 'NoteRope · 便签绳'
    Invoke-TestButton $shelf '便签盒'
    $box = Wait-TestWindow '便签盒 · NoteRope'
    $search = Wait-TestControl $box $byType
    $search.GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).SetValue('桌面编辑')
    Start-Sleep -Milliseconds 200
    $byItem = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ControlTypeProperty,[Windows.Automation.ControlType]::ListItem)
    $row = Wait-TestControl $box $byItem
    $row.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Select()
    Invoke-TestButton $box '删除所选'
    $confirm = Wait-TestWindow '删除便签'
    $byNo = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::AutomationIdProperty,'7')
    $confirm.FindFirst([Windows.Automation.TreeScope]::Descendants,$byNo).GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
    Start-Sleep -Milliseconds 150
    if (([IO.File]::ReadAllText($data) | ConvertFrom-Json).Notes.Count -ne 1) { throw '取消删除后数据丢失' }
    Invoke-TestButton $box '删除所选'
    $confirm = Wait-TestWindow '删除便签'
    $byYes = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::AutomationIdProperty,'6')
    $confirm.FindFirst([Windows.Automation.TreeScope]::Descendants,$byYes).GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
    Start-Sleep -Milliseconds 200
    if (([IO.File]::ReadAllText($data) | ConvertFrom-Json).Notes.Count -ne 0) { throw '确认删除未生效' }
    Write-Output '通过：重装后挂回、便签盒搜索、取消和确认删除'
    Close-TestInstance
    $extra = Join-Path $install 'personal.txt'
    [IO.File]::WriteAllText($extra,'保留')
    if ((Invoke-TestUninstall) -ne 0 -or !(Test-Path -LiteralPath $extra) -or (Test-Path -LiteralPath $exe)) { throw '卸载范围错误' }
    if ([IO.File]::ReadAllText($upstream) -ne '原有图片记录' -or (Test-Path -LiteralPath (Join-Path (Split-Path $data) 'error.log'))) { throw '上游数据变化或发生运行错误' }
    Write-Output '通过：卸载保留数据、重装恢复、无关文件保留、无错误日志'
}
catch { Write-Output $_.ScriptStackTrace
    throw
}
finally {
    $env:NOTEROPE_TEST_ID = $previous
    foreach ($instance in Get-TestInstances) {
        Stop-Process -InputObject $instance -Force
        $null = $instance.WaitForExit(5000)
    }
    if ($registry -eq ('HKCU:\Software\NoteRope-Test-' + $id) -and (Test-Path -LiteralPath $registry)) { Remove-Item -LiteralPath $registry -Recurse -Force }
    if (Test-Path -LiteralPath $root) {
        $resolved = (Resolve-Path -LiteralPath $root).ProviderPath
        if ($resolved -eq (Join-Path $tempRoot ('NoteRope-Test-' + $id)) -and !((Get-Item -LiteralPath $resolved).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            Remove-Item -LiteralPath $resolved -Recurse -Force
        }
    }
}
