# NoteRope 1.0.3 · Windows x64

[使用说明](../../README.md) · [1.0.2 交付记录](NoteRope-1.0.2.md)

## 安装或升级

支持 64 位 Windows 10 和 Windows 11，需要 .NET Framework 4.8。升级前先右键托盘中的 NoteRope，选择“退出”。完整解压 ZIP 后双击 Install.cmd，安装后会自动启动。旧版便签保存在 %LocalAppData%\NoteRope\data，升级无需先卸载。

## 动效预览

![便签绳展开、置顶、挂回、删除](../assets/NoteRope-1.0.3.gif)

预览由 WPF 测试窗口在示例背景上渲染，共 120 帧，时长 4.8 秒。为方便观察，预览中调整了绳子宽度和桌面便签位置。实际运行时绳子会跟随所选显示器的工作区。

- 展开后便签随微风依次轻摆，鼠标悬停时减弱。收起后停止微风计时。
- 增减便签时，绳子随重量下垂或回弹，夹子和纸张一起移动，相邻便签平滑补位。
- 点击夹子或“置顶”后，便签翻面飞向桌面。点击“挂回”后，便签绳会展开并接住纸张。支持从便签盒批量挂回。
- 确认删除且数据保存成功后，可见的便签会旋转下落，离开相邻文字后淡出。
- 关闭 Windows 动画效果后直接切换位置。批量操作最多同时播放 6 张便签的飞行动画。起点或落点不可见、跨屏动画区域过大时会跳过飞行，数据操作照常完成。

## 本地交付物

| 文件 | 大小 | SHA256 |
| --- | ---: | --- |
| NoteRope-1.0.3-windows-x64.zip | 48,848 字节 | c358abfeea27018f0fab8a153ed6274c6b500349587a9e0895f000710e4135de |

ZIP 校验值与同名 .sha256 文件一致，压缩包内的 NoteRope.exe 与本次构建产物逐字节一致。保留 1.0.2 安装包。两个版本都只在隔离目录中执行安装验证，未替换用户安装或对外发布。

## 验证记录

| 测试 | 本轮结果 |
| --- | --- |
| build.ps1 -StickyNoteTests -BuildOnly | 21 项通过，涵盖读写、旧版兼容、写入失败和恢复 |
| build.ps1 -StickyNoteWindowTests | Windows 动画开启时 81 项通过，包含绳子回弹、摆动、补位、重复切换、批量挂回、飞行中删除、便签盒删除、退出清理及原有编辑和布局检查 |
| build.ps1 -MonitorTests | 21 种模拟布局共 511 项通过，另有 600 项窗口边界检查通过 |
| build.ps1 -Package | 46 项核心检查通过，安装包内 7 个文件通过清单检查。Windows UI 自动化验证安装、重复启动、新建、中文编辑、置顶、移动、退出保存、重装、挂回、搜索、取消与确认删除、卸载保留数据，未产生应用错误日志 |
| tests/InstallerTests.ps1 带 PreviousArchivePath | 1.0.2 升级至 1.0.3，原置顶便签自动恢复，升级前后数据文件 SHA256 相同 |

本机只有一台实体显示器。多屏位置和缩放使用模拟环境验证，未实测不同物理屏幕间的飞行动画、所有 Windows 版本或关闭系统动画后的实际显示效果。

可在仓库根目录用 Windows PowerShell 复验升级流程。

    .\tests\InstallerTests.ps1 -ArchivePath .\releases\NoteRope-1.0.3-windows-x64.zip -PreviousArchivePath .\releases\NoteRope-1.0.2-windows-x64.zip
