# NoteRope 1.0.1 · Windows x64

这版保留顶部便签绳、夹子和五种主题，支持单击复制全文、双击编辑、置顶、取下和批量挂回。便签较多时可以横向滚动。便签盒新增“待挂”筛选。关闭编辑器、挂回和退出前会保存尚未写入的内容，保存失败时可保留草稿重试。

## 安装与升级

使用 64 位 Windows 10 或 Windows 11，安装 .NET Framework 4.8。先从系统托盘退出正在运行的 NoteRope，完整解压 ZIP，双击 Install.cmd。安装完成后会自动启动。手动覆盖安装保留现有便签，无需先卸载。卸载时从系统托盘退出，再在 Windows 设置中卸载 NoteRope。卸载后数据仍保存在 %LocalAppData%\NoteRope\data\notes.json。

## 本地发布候选包

- 文件为 NoteRope-1.0.1-windows-x64.zip，39,986 字节。
- SHA256 为 f5fa29e36eb4ed8818ca391fb5ca7db771c0961fdc745cbaead015b9d05da768。
- 已使用 Get-FileHash 核对 ZIP 与同名 .sha256。ZIP 内共 7 个文件，包含启动脚本、安装和卸载脚本、NoteRope.exe 及配置、LICENSE 和 NOTICE。程序集只引用系统组件。没有上游自动更新器或图片编辑依赖。

## 验证记录

在 Windows x64 本机使用 .NET Framework 编译器验证。测试命令均从仓库根目录执行。

| 命令 | 已验证结果 |
| --- | --- |
| .\build.ps1 -BuildOnly | 编译成功 |
| .\build.ps1 -StickyNoteTests -BuildOnly | 20 项通过，覆盖重复与空白正文、长文、旧格式、损坏记录、保存失败、回滚和重试 |
| .\build.ps1 -StickyNoteWindowTests | 39 项通过，覆盖 WPF 组合输入、复制与粘贴、编辑焦点、自动保存、滚动、批量挂回、窗口复用和删除清理 |
| .\build.ps1 -MonitorTests | 21 个模拟场景共 511 项通过，42 项直接验证 NoteRope 的固定屏幕和跟随鼠标定位。另有 600 项上游窗口边界判断通过 |
| .\build.ps1 -TopHoverTests | 9 项上游桌面回归通过 |
| .\build.ps1 -UpdateTests | 19 项上游更新回归通过，仅用于上游代码检查 |
| .\build.ps1 -Package | 46 项上游核心回归通过，ZIP 清单、摘要和隔离安装测试通过 |

安装回归直接解压候选 ZIP，运行 Install.cmd，通过 Windows UI 自动化新建、输入中文、置顶、移动、编辑、退出、覆盖安装、卸载、重装、挂回、搜索、取消与确认删除。检查了单实例、正在运行时拒绝卸载、快捷方式和卸载项、安装程序与构建文件一致、数据保留、无关文件保留和错误日志。每轮使用独立临时目录和注册表项。

本机只有一台物理显示器。多屏位置和缩放使用模拟边界验证。中文组合输入通过 WPF 组合事件验证，未逐一实测第三方输入法候选窗。未逐版本实测 Windows 10 和 Windows 11。

以上是本地候选包记录。正式分发时按仓库约定先核验夸克网盘，再将同一份 ZIP 和 SHA256 用于 NoteRope 的 GitHub Release。
