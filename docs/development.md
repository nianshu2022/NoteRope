# NoteRope 开发指南

[返回项目首页](../README.md) · [历史版本记录](releases/)

## 从哪里开始看

程序从 [NoteRopeProgram.cs](../src/App/NoteRopeProgram.cs) 启动。它负责单实例和第二次启动时唤出便签盒。[NoteRopeController.cs](../src/App/NoteRopeController.cs) 管理托盘、窗口和便签位置切换。窗口共用一份便签集合。

| 目录 | 职责 |
| --- | --- |
| [src/App](../src/App/) | 启动入口、版本号、窗口协调、托盘菜单 |
| [src/Notes](../src/Notes/) | 便签模型、集合操作、JSON 读写与失败回滚 |
| [src/Windows](../src/Windows/) | 编辑窗、桌面置顶窗口、便签盒及共用保存逻辑 |
| [src/Shelf](../src/Shelf/) | 屏幕上沿的绳子、夹子、挂件、滚动和飞行动画 |
| [src/UI](../src/UI/) | 纸色、主题、窗口标题栏、按钮和列表样式 |
| [src/Platform](../src/Platform/) | Windows 显示器、快捷键、窗口位置和鼠标穿透 |
| [src/assets](../src/assets/) | NoteRope 图标、五套信封和信纸资源 |
| [tests](../tests/) | 数据、动画、窗口、多屏、安装包和安装流程测试 |
| [packaging](../packaging/) | 资源处理、安装和卸载脚本 |
| [docs/assets](assets/) · [docs/releases](releases/) | 演示素材和历史版本记录 |

便签有三种位置，分别是绳上、桌面和便签盒。便签盒的「全部」会列出三种位置的便签，「待挂」会列出后两种。位置变化通过 [StickyNoteCollection](../src/Notes/StickyNoteCollection.cs) 一次提交，写入成功后通知窗口更新。动画中断不会撤销已经保存的位置。

## 构建

在 Windows PowerShell 5.1 中进入仓库根目录。构建使用 .NET Framework 4.8 自带的 64 位 C# 编译器和 WPF 程序集，源码请使用该编译器支持的语法。PowerShell 脚本含中文时，请保存为带 BOM 的 UTF-8。

```powershell
.\build.ps1 -BuildOnly
.\build\NoteRope.exe
```

[build.ps1](../build.ps1) 会递归收集 `src` 中的 C# 文件。测试或临时探针请放在 `tests` 或本地构建目录。信封资源在构建时缩放并嵌入程序，资源名称保留了 PicRope 前缀。

## 测试

以下命令会写入同一个 `build` 目录，请按顺序运行。无参数的 `.\build.ps1` 会编译应用并执行数据测试。

| 命令 | 覆盖范围 |
| --- | --- |
| `.\build.ps1 -StickyNoteTests` | 读写、兼容旧格式、异常文件、批量操作和回滚 |
| `.\build.ps1 -EnvelopeMotionTests` | 弹簧轨迹和五套信封的展开、收回、遮挡 |
| `.\build.ps1 -StickyNoteWindowTests` | 编辑、中文输入、快捷键消息、窗口布局、动画和错误恢复 |
| `.\build.ps1 -MonitorTests` | 模拟 21 种显示器布局，验证便签定位、缩放、屏幕移除后的回退及窗口边界 |
| `.\build.ps1 -Package` | 数据测试、安装包文件与摘要检查、隔离安装、重装和卸载 |

窗口测试和安装测试需要可交互的 Windows 桌面。窗口测试会短暂使用剪贴板，内容未被其他程序修改时会尝试恢复。多屏测试在 `build` 内生成替换系统调用的测试副本。旧版本记录中包含原版图片工具的回归项目，断言数量不能直接与当前测试比较。

## 打包与升级验证

[package.ps1](../package.ps1) 只把程序、配置、安装卸载脚本、LICENSE 和 NOTICE 放进安装包。ZIP 和同名 SHA256 文件生成在本地 `releases` 目录。重复打包会覆盖同版本的本地文件，请先保留需要分发的原始包和摘要。

测试两个版本之间的升级时，准备好两份 ZIP 和各自的校验文件，再运行以下命令。

```powershell
.\tests\InstallerTests.ps1 -ArchivePath .\releases\NoteRope-1.0.5-windows-x64.zip -PreviousArchivePath .\releases\NoteRope-1.0.4-windows-x64.zip
```

安装测试为每次运行创建独立的临时目录、数据文件和注册表项。直接执行 `Install.cmd` 会安装到当前用户的程序目录。

`build/`、`releases/` 和 `.local/` 均由 Git 忽略。运行时的便签保存在用户目录，请勿将个人便签或测试数据提交到仓库。
