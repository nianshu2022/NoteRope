# NoteRope 1.0.2 · Windows x64 交付记录

## 安装和升级

需要 64 位 Windows 10 或 Windows 11，以及 .NET Framework 4.8。先从系统托盘退出旧版，完整解压 ZIP，双击 Install.cmd。安装后自动启动。旧版用户直接覆盖安装即可。程序运行时再次双击桌面快捷方式，会打开便签盒。

[操作和卸载说明](../../README.md) · [上一版记录](NoteRope-1.0.1.md)

## 这版修复了什么

- 绳子横向滚动时按完整的卡片排版，窄屏下工具栏移至卡片下方。挂回列表后方的便签时，滚动到它所在的位置。
- 便签盒显示纸色、位置和已选数量。新增清空搜索、键盘选中和打开结果、复制、删除。搜索框内的 Delete 只编辑文字。
- 长文从开头显示。普通编辑窗和桌面便签在保存失败时保留正文并显示“重试”。批量挂回一次写入所有位置变化，写入失败则全部恢复。
- 适配 Windows 关闭动画的设置。置顶便签按当前显示器工作区定位。Alt + F4 可将置顶便签挂回。

## 本地安装包

| 项目 | 记录 |
| --- | --- |
| 文件 | NoteRope-1.0.2-windows-x64.zip |
| 大小 | 43,632 字节 |
| SHA256 | 01006afb6dababc0b49d4aad094223b0b608696664ff00b6957499e7c3bf00d7 |
| 清单 | 安装入口、安装脚本、卸载脚本、NoteRope.exe、程序配置、LICENSE、NOTICE |

同名 .sha256 文件与实测值一致。此记录只对应上面列出的 ZIP，重新构建可能改变摘要。

## 实测范围

| 验证入口 | 结果 |
| --- | --- |
| build.ps1 -StickyNoteTests -BuildOnly | 21 项通过。含旧格式、损坏文件、长文、批量挂回失败回滚和重试 |
| build.ps1 -StickyNoteWindowTests | 60 项通过。含 WPF 中文组合输入、快捷键焦点、搜索、多选、编辑、剪贴板、自动保存、错误恢复和布局 |
| build.ps1 -MonitorTests | 21 种模拟布局，511 项通过，其中 42 项验证 NoteRope 的选屏定位。另有 600 项共用窗口边界回归通过 |
| build.ps1 -Package | 46 项上游核心断言通过。清单和校验通过。Windows UI 自动化从解压目录运行 Install.cmd，验证安装、重复启动唤出便签盒、新建、置顶、移动、编辑、退出、重装、挂回、搜索、取消和确认删除。卸载保留数据与无关文件，未产生应用错误日志 |
| tests/InstallerTests.ps1 带 PreviousArchivePath | 隔离安装 1.0.1，新建并置顶中文便签，退出后安装 1.0.2。新版恢复原文和桌面窗口，数据文件 SHA256 一致 |

使用 375、530、640、800、1024、1366 六种 WPF 逻辑宽度验证卡片与工具栏边界。800 宽、302 张便签时，优化前一次创建 302 个卡片视图，首次布局实测 642 毫秒。优化后同一场景只创建 2 个，最终一轮为 200 毫秒。计时含测试窗口创建与布局，属于本机单次对比。

本机有一台物理显示器。多屏位置和缩放采用模拟边界，组合输入通过 WPF 事件验证。没有逐个实测第三方输入法、不同 Windows 版本或实体多屏组合。安装和升级测试使用隔离目录与临时注册表项。交付物保存在本地，未上传或发布。

## 复验

在仓库根目录打开 Windows PowerShell，按顺序执行。最后一条需要两个对应版本的本地 ZIP 和校验文件。

    .\build.ps1 -StickyNoteTests -BuildOnly
    .\build.ps1 -StickyNoteWindowTests
    .\build.ps1 -MonitorTests
    .\build.ps1 -Package
    .\tests\InstallerTests.ps1 -ArchivePath .\releases\NoteRope-1.0.2-windows-x64.zip -PreviousArchivePath .\releases\NoteRope-1.0.1-windows-x64.zip

窗口测试在 build 下输出 ReviewBox、ReviewShelf、ReviewNarrow、ReviewCompact、ReviewEmpty、ReviewEditor、ReviewPin、ReviewRetry 和 ReviewPinRetry 等 PNG。图中均为测试数据。
