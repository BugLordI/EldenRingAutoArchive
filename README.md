<h1 align="center">
  <img src="docs/readme-header.svg" width="100%" alt="老贼的游戏盒 Plus · AutoArchivePlus">
</h1>

<p align="center">
  在 Windows 上管理游戏存档，按时间或备注找回进度。
</p>

<p align="center">
  <a href="https://github.com/BugLordI/EldenRingAutoArchive/releases/tag/AutoArchiveNext-1.0.2.0"><strong>下载 Next</strong></a>
  &nbsp; · &nbsp;
  <a href="https://github.com/BugLordI/EldenRingAutoArchive/releases/tag/AutoArchivePlus-2.1.0.0"><strong>下载 Plus</strong></a>
  &nbsp; · &nbsp;
  <a href="https://dotnet.microsoft.com/zh-cn/download/dotnet/8.0">运行环境</a>
  &nbsp; · &nbsp;
  <a href="https://github.com/BugLordI/EldenRingAutoArchive/issues">反馈问题</a>
</p>

## AutoArchive Next

Next 提供深浅两种主题。打开「游戏库」→「添加游戏」，可以从 Steam 选择已安装的游戏，也可以手动添加。

手动添加时，在「游戏程序」中选择游戏运行时的 `.exe` 文件。Next 优先匹配本机 Steam 游戏。没有匹配到时，依次使用程序的产品名、文件说明或文件名。封面和背景图分别从 Steam 缓存、游戏安装目录和程序图标中获取，缺图时使用内置插画。

从 Steam 选择游戏，或手动选择的程序匹配到 Steam 游戏后，Next 会先按本地规则查找存档。找不到目录时，再用 [Ludusavi Manifest](https://github.com/mtkennerly/ludusavi-manifest) 匹配。首次查询时如无缓存，Next 会从 GitHub 下载清单，之后可离线使用。

核对「存档目录」和下方的备份范围。找到多个位置时，可在「存档目录」右侧切换。没有找到存档时，请先在游戏中保存一次再重新选择程序，或手动指定目录。手动指定目录会备份整个目录及其子目录。确认后点击「添加游戏」。

选中游戏后，点击「立即备份」或按 <kbd>F9</kbd> 保存进度。开启「定时备份」后，倒计时针对当前选中的游戏。

在「备份回放」中用左右方向键切换记录，或到「全部记录」按备注、日期和备份方式筛选。恢复前请退出游戏并备份当前进度。恢复会覆盖同名文件，保留其他文件。

「软件设置」中的「备份时截取游戏窗口」默认关闭。开启后，请在「游戏与存档目录」中选好实际运行的游戏程序。没有可用画面时显示内置插画，记录标有「无截图」。

Next 与 Plus 可分别安装。Next 的游戏库与设置保存在 `%LOCALAPPDATA%\AutoArchiveNext`，默认备份目录为 `%USERPROFILE%\AutoArchive\Next\游戏名`。首次使用 Next 时请添加游戏。

运行 Next 需要 Windows x64、[.NET 8 桌面运行时](https://dotnet.microsoft.com/zh-cn/download/dotnet/8.0) 和 [WebView2 运行时](https://developer.microsoft.com/microsoft-edge/webview2/)。

## AutoArchive Plus 快速开始

1. **安装工具**　安装 [.NET 8 桌面运行时（Windows x64）](https://dotnet.microsoft.com/zh-cn/download/dotnet/8.0)，再运行[Plus 发布页](https://github.com/BugLordI/EldenRingAutoArchive/releases/tag/AutoArchivePlus-2.1.0.0)中的 `AutoArchivePlus-*-setup.exe`。
2. **添加游戏**　在游戏库点击「添加游戏」。选择已安装的 Steam 游戏或输入游戏名称，核对路径后保存。
3. **管理存档**　双击游戏，或选中后点击「管理存档」。如需运行游戏，先勾选「同时启动游戏」。
4. **备份进度**　输入备注，例如「王城首领战前」，点击「备份」。在新记录上点击「打开路径」，核对存档文件。

### 游戏与存档路径

<p align="center">
  <img src="https://img.shields.io/badge/%E9%BB%91%E7%A5%9E%E8%AF%9D%EF%BC%9A%E6%82%9F%E7%A9%BA-Black%20Myth%3A%20Wukong-lightgray?style=flat-square" alt="黑神话：悟空 · Black Myth: Wukong">
  <img src="https://img.shields.io/badge/%E8%89%BE%E5%B0%94%E7%99%BB%E6%B3%95%E7%8E%AF%20%E9%BB%91%E5%A4%9C%E5%90%9B%E4%B8%B4-ELDEN%20RING%20NIGHTREIGN-4069E0?style=flat-square" alt="艾尔登法环 黑夜君临 · ELDEN RING NIGHTREIGN">
  <img src="https://img.shields.io/badge/%E8%89%BE%E5%B0%94%E7%99%BB%E6%B3%95%E7%8E%AF-Elden%20Ring-gold?style=flat-square" alt="艾尔登法环 · Elden Ring">
  <br>
  <img src="https://img.shields.io/badge/%E9%BB%91%E6%9A%97%E4%B9%8B%E9%AD%82-Dark%20Souls-black?style=flat-square" alt="黑暗之魂 · Dark Souls">
  <img src="https://img.shields.io/badge/%E5%8F%AA%E7%8B%BC%EF%BC%9A%E5%BD%B1%E9%80%9D%E4%BA%8C%E5%BA%A6-Sekiro%3A%20Shadows%20Die%20Twice-orange?style=flat-square" alt="只狼：影逝二度 · Sekiro: Shadows Die Twice">
  <img src="https://img.shields.io/badge/%E5%A0%95%E8%90%BD%E4%B9%8B%E4%B8%BB-Lords%20of%20the%20Fallen-darkblue?style=flat-square" alt="堕落之主 · Lords of the Fallen">
  <br>
  <a href="https://store.steampowered.com/app/4767480/Lords_of_the_Fallen_II/"><img src="https://img.shields.io/badge/%E5%A0%95%E8%90%BD%E4%B9%8B%E4%B8%BB%20II-Lords%20of%20the%20Fallen%20II-A53226?style=flat-square" alt="堕落之主 II · Lords of the Fallen II"></a>
  <img src="https://img.shields.io/badge/%E9%A2%84%E8%AE%A1%202027.04.29%20%E5%8F%91%E5%94%AE-454E58?style=flat-square" alt="预计 2027 年 4 月 29 日发售">
</p>

选择 Steam 游戏后，Plus 优先使用[本地规则](AutoArchive/SteamTool/GamesSaveDirectory.json)，再通过 [Ludusavi Manifest](https://github.com/mtkennerly/ludusavi-manifest) 查找缺少的游戏程序或存档路径。首次查询会从 GitHub 下载清单，之后可以离线匹配。

- **找到多个位置**　从「存档路径」下拉框选择要备份的目录。例如《黑神话：悟空》的当前进度位于 `SaveGames`，游戏自带的历史副本位于 `SaveGamesBackup`。
- **找不到存档**　先在游戏里保存一次，重新选择游戏，或点击「选择文件夹」手动指定目录。
- **核对备份范围**　存档路径下方会显示备份范围。文件规则只复制匹配项，例如 `*.sav`。手动选择文件夹时，Plus 会备份整个目录和子目录。

| 设置项 | 选择位置 |
| :--- | :--- |
| **游戏路径** | 游戏的可执行文件（`.exe`） |
| **存档路径** | 游戏写入进度的文件夹 |
| **备份路径** | 存档目录以外的独立文件夹，默认位置为 `%USERPROFILE%\AutoArchive` |

### 备份与恢复

#### 选择备份方式

| 方式 | 操作 |
| :--- | :--- |
| **手动备份** | 填写备注，点击「备份」，方便按剧情节点查找 |
| **快捷备份** | 默认按 <kbd>F12</kbd>。可在「设置 → 快捷备份」中修改，保存后重启工具生效 |
| **定时备份** | 设置间隔并打开「定时备份」，默认间隔为 180 秒。保持工具运行并选中目标游戏，可查看下次备份的倒计时 |

#### 恢复指定进度

先退出游戏并备份当前进度。在历史记录中按日期和备注找到目标存档，点击「打开路径」核对文件，再点击「恢复」并确认。

> [!IMPORTANT]
> 恢复会覆盖同名文件，保留存档目录中的其他文件。使用云存档时，请核对同步方向，避免云端覆盖刚恢复的进度。

#### 管理备份文件

- **删除单条备份**会同时删除记录和对应的备份目录。
- **移除游戏**会清除列表中的游戏和备份记录，原存档和已备份的文件都保留在磁盘上。在游戏库右键游戏或点击该行的「…」即可管理游戏。

### 在线更新

- **更新程序**　在「设置」左下角点击「检查更新」。发现新版后，按提示从 [GitHub Releases](https://github.com/BugLordI/EldenRingAutoArchive/releases/latest) 下载安装包。
- **更新 Ludusavi**　在添加或编辑游戏时点击「更新 Ludusavi」，然后重新选择游戏。Windows 版 Steam 游戏的存档规则缓存在 `%LOCALAPPDATA%\AutoArchivePlus` 目录的 `Ludusavi.json` 中。
- **更新本地规则**　点击「更新本地规则」并确认，Plus 会替换 `GamesSaveDirectory.json`，重启后生效。自行修改过该文件时，请先保留副本。两种规则更新都保留已保存的游戏路径。

## 从源码构建

在 Visual Studio 中安装 **.NET 桌面开发** 工作负载和 .NET 8 SDK。构建 Next 还需要 Node.js 20.19 起的 20.x 版本或 22.12 及以上版本，并安装 npm，首次构建会自动安装前端依赖。使用开发者 PowerShell 获取源码并构建。

```powershell
git clone --depth 1 --branch master https://github.com/BugLordI/EldenRingAutoArchive.git
Set-Location -LiteralPath .\EldenRingAutoArchive
MSBuild.exe .\AutoArchive\AutoArchive.sln -restore -p:Configuration=Release
```

在 Visual Studio 中调试时，打开 [AutoArchive.sln](AutoArchive/AutoArchive.sln)，按需选择 `AutoArchiveNext` 或 `AutoArchivePlus` 作为启动项目。

生成 Windows x64 安装包时，安装 Inno Setup 6.6.1，将 `ISCC.exe` 所在目录加入 PATH。安装包输出到相应项目的 `bin\Release` 目录。

### Next

```powershell
dotnet test .\AutoArchive\AutoArchiveNext.Tests\AutoArchiveNext.Tests.csproj -c Release
dotnet publish .\AutoArchive\AutoArchiveNext\AutoArchiveNext.csproj -c Release -p:PublishProfile=FolderProfile
ISCC.exe .\AutoArchive\AutoArchiveNext\AutoArchiveNext.iss
```

### Plus

```powershell
MSBuild.exe .\AutoArchive\AutoArchivePlus\AutoArchivePlus.csproj -restore -t:Publish -p:Configuration=Release -p:PublishProfile=FolderProfile
ISCC.exe .\AutoArchive\AutoArchivePlus\AutoArchivePlus.iss
```

## 许可证

项目源码采用 [Apache License 2.0](LICENSE)。[第三方许可声明](THIRD-PARTY-NOTICES.txt)包含 Ludusavi Manifest 和 YamlDotNet 的许可条款。
