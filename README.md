<h1 align="center">
  <img src="docs/readme-header.svg" width="100%" alt="老贼的游戏盒 Plus · AutoArchivePlus">
</h1>

<p align="center">
  在 Windows 上管理游戏存档。按 <kbd>F12</kbd> 备份当前进度，按时间或备注找回存档。
</p>

<p align="center">
  <a href="https://github.com/BugLordI/EldenRingAutoArchive/releases/latest"><strong>下载 Plus</strong></a>
  &nbsp; · &nbsp;
  <a href="https://dotnet.microsoft.com/zh-cn/download/dotnet/8.0">运行环境</a>
  &nbsp; · &nbsp;
  <a href="https://github.com/BugLordI/EldenRingAutoArchive/issues">反馈问题</a>
</p>

## 快速开始

1. **安装工具**　安装 [.NET 8 桌面运行时（Windows x64）](https://dotnet.microsoft.com/zh-cn/download/dotnet/8.0)，再运行[发布页](https://github.com/BugLordI/EldenRingAutoArchive/releases/latest)中的 `AutoArchivePlus-*-setup.exe`。
2. **添加游戏**　在首页选择「点击添加新的游戏」。选择已安装的 Steam 游戏或输入游戏名称，核对路径后保存。
3. **打开项目**　选中游戏卡片，点击「打开选择」。如需同时启动游戏，勾选「并启动程序」。
4. **备份进度**　输入备注，例如「王城首领战前」，点击「备份」。在新记录上点击「打开路径」，核对存档文件。

## 游戏与存档路径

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

AutoArchivePlus 会根据[游戏信息库](AutoArchive/SteamTool/GamesSaveDirectory.json)尝试填写 Steam 游戏的路径。《黑神话：悟空》需要手动选择路径。其他游戏若未能自动填写，可点击「更新游戏信息库」或手动选择。

| 设置项 | 选择位置 |
| :--- | :--- |
| **游戏路径** | 游戏的可执行文件（`.exe`） |
| **存档路径** | 游戏写入进度的文件夹，备份时会复制整个目录及其子目录 |
| **备份路径** | 存档目录以外的独立文件夹，默认位置为 `%USERPROFILE%\AutoArchive` |

## 备份与恢复

### 选择备份方式

| 方式 | 操作 |
| :--- | :--- |
| **手动备份** | 填写备注，点击「备份」，方便按剧情节点查找 |
| **快捷备份** | 默认按 <kbd>F12</kbd>。可在「设置 → 快捷备份」中修改，保存后重启工具生效 |
| **定时备份** | 设置间隔并勾选「开启定时任务」，默认间隔为 180 秒。保持工具运行并选中目标游戏 |

### 恢复指定进度

先退出游戏并备份当前进度。在历史记录中按日期和备注找到目标存档，点击「打开路径」核对文件，再点击「恢复」并确认。

> [!IMPORTANT]
> 恢复会覆盖同名文件，保留存档目录中的其他文件。使用云存档时，请核对同步方向，避免云端覆盖刚恢复的进度。

### 管理备份文件

- **删除单条备份**会同时删除记录和对应的备份目录。
- **删除游戏项目**会移除项目及其备份记录，保留磁盘上的备份文件。右键首页的游戏卡片可编辑或删除项目。

## 从源码构建

在 Visual Studio 中安装 **.NET 桌面开发** 工作负载和 .NET 8 SDK。使用开发者 PowerShell 获取最新源码并构建。

```powershell
git clone --depth 1 --branch master https://github.com/BugLordI/EldenRingAutoArchive.git
Set-Location -LiteralPath .\EldenRingAutoArchive
MSBuild.exe .\AutoArchive\AutoArchive.sln -restore -p:Configuration=Release
```

在 Visual Studio 中调试时，打开 [AutoArchive.sln](AutoArchive/AutoArchive.sln)，将 `AutoArchivePlus` 设为启动项目。

## 许可证

项目源码采用 [Apache License 2.0](LICENSE)。第三方组件遵循各自的许可证。
