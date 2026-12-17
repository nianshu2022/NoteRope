<h1 align="center">NoteRope · 便签绳</h1>

<p align="center">把常用文字挂在屏幕上沿，需要时取下，写完再挂回去。</p>

<p align="center">
  Windows 10 / 11 x64 &nbsp;·&nbsp; .NET Framework 4.8 &nbsp;·&nbsp; 本地存储
</p>

<p align="center">
  <a href="#安装与升级">安装与升级</a> ·
  <a href="#日常使用">日常使用</a> ·
  <a href="#从源码运行">从源码运行</a> ·
  <a href="#自动构建与发布">自动构建与发布</a> ·
  <a href="docs/releases/NoteRope-1.0.5.md">1.0.5 版本记录</a>
</p>

![便签绳上的三张卡片，鼠标经过信封时信纸展开，中间的便签翻面飞到桌面，又挂回绳上](docs/assets/noterope-demo.gif)

NoteRope 是一款 Windows 桌面便签工具，基于 [PicRope](https://github.com/Renly1994/PicRope) 二次开发。把会议时间、购物清单或常用回复写在便签上，**单击复制全文，双击编辑，点夹子置顶**。鼠标离开后，绳子会自动收回屏幕上沿。

## 安装与升级

**已有安装包**时，使用形如 `NoteRope-1.0.5-windows-x64.zip` 的文件。GitHub 的 **Download ZIP** 下载的是源码，请按[从源码运行](#从源码运行)操作。

1. 如果已安装旧版，先右键系统托盘中的 NoteRope，选择「退出」。升级前无需卸载。
2. 完整解压安装包，保留 `app` 子目录，双击解压目录里的 `Install.cmd`。
3. 安装完成后程序会自动启动并创建桌面快捷方式。按 <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>T</kbd> 展开或收起便签绳。

程序安装在 `%LocalAppData%\Programs\NoteRope`。运行期间再次双击桌面快捷方式，会打开已有实例的便签盒。

## 日常使用

将鼠标移到屏幕上沿中部并稍作停留。绳子右侧从左到右挂着四件小工具。

| 挂件 | 点击后 |
| --- | --- |
| 黄色便签本和铅笔 | 新建空白便签，输入内容会自动保存 |
| 带箭头的剪贴板 | 将剪贴板中的非空文字存成一张独立便签 |
| 信封 | 打开便签盒，查看全部便签。角标显示总数 |
| 绿色拉签 | 立即收起便签绳 |

### 在绳上、桌面和便签盒之间移动

- **绳上**　单击卡片复制全文，双击或点「编辑」修改。卡片较多时，可用滚轮或左右箭头浏览。
- **桌面**　点夹子或「置顶」，便签会浮在其他窗口上方。直接在纸面上编辑，拖动顶部圆点移动，拖动边缘或四角调整大小。点「挂回」返回绳上。
- **便签盒**　右键卡片选择「取下到便签盒」即可暂时收纳。「待挂」包含已收纳的便签和桌面置顶便签。按住 Ctrl 或 Shift 多选后，可批量挂回或删除。删除前会要求确认。

![左侧为带自动保存提示的编辑窗，右侧为可拖动、可挂回的桌面便签](docs/assets/NoteRope-1.0.5.png)

右键托盘图标可以切换五套绳夹主题、选择显示器或跟随鼠标、设置顶部悬停展开和登录时启动。便签会随微风轻摆，收起后停止摆动。关闭 Windows 动画效果后，置顶和挂回会直接切换位置。

### 快捷键

| 位置 | 按键 | 操作 |
| --- | --- | --- |
| 全局 | `Ctrl + Alt + T` | 显示或隐藏便签绳 |
| 编辑窗、桌面便签 | `Ctrl + S` | 立即保存 |
| 编辑窗 | `Ctrl + Enter` | 保存并关闭 |
| 便签盒 | `Ctrl + F` / `Esc` | 聚焦搜索框并选中文字 / 清空搜索 |
| 搜索框 | `↓` | 选中第一条结果 |
| 结果列表 | `Enter` / `Ctrl + C` / `Delete` | 编辑 / 复制全文 / 确认删除 |

如果全局快捷键被占用，可以双击托盘图标，或从托盘菜单显示便签绳。

## 数据与隐私

- 便签正文和设置保存在本机的 `%LocalAppData%\NoteRope\data\notes.json`。这是明文 JSON 文件，请妥善保管。NoteRope 与 PicRope 的数据目录相互独立。
- 只有选择「粘贴成便签」时才读取剪贴板文字。程序不会在后台收集剪贴板历史。
- **备份或恢复**前先从托盘退出程序，再复制或替换 `notes.json`。恢复前建议另存当前文件。
- **保存失败**时保持编辑窗口打开，解除文件占用或恢复目录写入权限后点「重试」。如果启动时提示数据无法读取，先保留原文件。
- **卸载**时先退出程序，再到 Windows 设置的应用列表中卸载「NoteRope · 便签绳」。便签数据会保留，重新安装后可以继续使用。

## 从源码运行

确认 64 位 Windows 10 或 11 已安装 .NET Framework 4.8 后，用 **Windows PowerShell** 打开仓库根目录。构建脚本使用系统自带的 C# 编译器，无需 Visual Studio、Node.js 或额外下载 NuGet 包。

```powershell
.\build.ps1 -BuildOnly
.\build\NoteRope.exe
```

直接运行构建产物会使用当前用户的便签数据。如果已有安装版在运行，请先退出它，以免打开旧实例。

要生成安装包，请在可交互的 Windows 桌面上运行以下命令。

```powershell
.\build.ps1 -Package
```

脚本会运行便签数据测试、检查安装包，并在隔离目录中验证安装、重装和卸载。通过后可在 `releases/` 找到 ZIP 和同名 `.sha256` 文件。更多细节见[目录与测试指南](docs/development.md)。

### 自动构建与发布

GitHub Actions 会在向 main 推送提交、创建面向 main 的 Pull Request 或手动运行 CI 时，在 Windows Runner 上编译程序、运行数据和安装包检查，并保存 ZIP 与 SHA256 文件为构建产物。Runner 不执行需要交互桌面的安装、重装和卸载测试；本地发布前可运行完整的打包验证：

~~~powershell
.\build.ps1 -Package
~~~

发布新版本时，先将 src/App/AssemblyInfo.cs 中的程序集版本、文件版本和产品版本更新为同一版本，再创建并推送匹配标签：

~~~powershell
git tag v1.0.6
git push origin v1.0.6
~~~

推送 vX.Y.Z 标签后，GitHub Actions 会检查标签与程序版本一致，执行构建和安装包检查，然后创建对应的 GitHub Release 并上传安装包及校验文件。重新运行相同标签的工作流时，会替换 Release 中同名附件。

## 致谢与许可

感谢 [Renly1994 / PicRope](https://github.com/Renly1994/PicRope) 的绳夹设计、信封素材和交互动效，以及 [Alejandro Buján / Tendedero](https://github.com/alejandrobujan/tendedero) 的原始创意。NoteRope 使用独立名称和图标，由社区独立维护。

代码采用 [MIT 许可](LICENSE)。修改或分发时请保留 [LICENSE](LICENSE) 和 [NOTICE](NOTICE)，并遵守上游关于名称和图标的约定。
