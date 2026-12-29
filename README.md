# 老贼的游戏盒 Plus

<p align="center">
    <img src="https://img.shields.io/badge/%E8%89%BE%E5%B0%94%E7%99%BB%E6%B3%95%E7%8E%AF%20%E9%BB%91%E5%A4%9C%E5%90%9B%E4%B8%B4-ELDEN%20RING%20NIGHTREIGN-4069E0" alt="艾尔登法环 黑夜君临 · ELDEN RING NIGHTREIGN">
    <img src="https://img.shields.io/badge/%E9%BB%91%E7%A5%9E%E8%AF%9D%EF%BC%9A%E6%82%9F%E7%A9%BA-Black%20Myth%3A%20Wukong-lightgray" alt="黑神话：悟空 · Black Myth: Wukong">
    <img src="https://img.shields.io/badge/%E8%89%BE%E5%B0%94%E7%99%BB%E6%B3%95%E7%8E%AF-Elden%20Ring-gold" alt="艾尔登法环 · Elden Ring">
    <br>
    <img src="https://img.shields.io/badge/%E9%BB%91%E6%9A%97%E4%B9%8B%E9%AD%82-Dark%20Souls-black" alt="黑暗之魂 · Dark Souls">
    <img src="https://img.shields.io/badge/%E5%8F%AA%E7%8B%BC%EF%BC%9A%E5%BD%B1%E9%80%9D%E4%BA%8C%E5%BA%A6-Sekiro%3A%20Shadows%20Die%20Twice-orange" alt="只狼：影逝二度 · Sekiro: Shadows Die Twice">
    <img src="https://img.shields.io/badge/%E5%A0%95%E8%90%BD%E4%B9%8B%E4%B8%BB-Lords%20of%20the%20Fallen-darkblue" alt="堕落之主 · Lords of the Fallen">
</p>

AutoArchivePlus 是一款 Windows 游戏存档备份工具。挑战首领前可以按 `F12` 保存一份进度，也可以按设定的时间间隔备份。备份目录按游戏名称和时间命名，恢复时可以根据日期和备注选择进度。

[下载安装包](https://github.com/BugLordI/EldenRingAutoArchive/releases/latest) · [下载 .NET 8 桌面运行时](https://dotnet.microsoft.com/zh-cn/download/dotnet/8.0) · [反馈问题](https://github.com/BugLordI/EldenRingAutoArchive/issues)

## 第一次备份

在 Windows x64 上安装 **.NET 8 桌面运行时（x64）**，然后从发布页下载并运行 `AutoArchivePlus-*-setup.exe`。

1. 在首页选择 **点击添加新的游戏**，从列表选择已安装的 Steam 游戏，或手动输入名称。
2. 核对 **游戏路径**、**存档路径** 和 **备份路径**，确认后点击 **保存**。
3. 在首页选中游戏，点击 **打开选择**。勾选 **并启动程序** 会同时启动游戏。
4. 输入容易辨认的备注，例如「王城首领战前」，点击 **备份**。在新记录上点击 **打开路径**，核对存档文件。

| 设置项 | 填写内容 |
| --- | --- |
| 游戏路径 | 游戏的可执行文件（`.exe`） |
| 存档路径 | 游戏实际写入进度的文件夹。工具会复制整个目录及其子目录 |
| 备份路径 | 存放各次备份的独立文件夹，默认为 `%USERPROFILE%\AutoArchive`。请选在存档目录之外 |

工具会尝试根据[游戏信息库](AutoArchive/SteamTool/GamesSaveDirectory.json)填写 Steam 游戏的路径。《黑神话：悟空》需要手动选择游戏和存档路径。其他游戏若未能自动填写，可手动选择或点击 **更新游戏信息库**。

## 备份与恢复

- **快捷备份**　打开游戏项目后按 `F12`。可在 **设置 → 快捷备份** 中修改按键，保存后重启工具生效。
- **定时备份**　在游戏详情页填写间隔秒数，默认值为 `180`，勾选 **开启定时任务**。保持工具运行，并确认当前选中的游戏。
- **恢复进度**　先退出游戏，备份当前进度，再找到目标记录。点击 **打开路径** 核对文件后，点击 **恢复** 并确认。

> 恢复会覆盖同名文件，保留存档目录中的其他文件。使用云存档时，请核对同步方向，避免云端覆盖刚恢复的进度。

右键首页的游戏卡片可以编辑路径或删除项目。删除项目会移除列表中的项目和备份记录，磁盘上的备份目录会保留。删除单条备份会同时删除对应的备份目录。

## 从源码构建

只获取最新源码可使用浅克隆。

```powershell
git clone --depth 1 --branch master https://github.com/BugLordI/EldenRingAutoArchive.git
Set-Location -LiteralPath .\EldenRingAutoArchive
```

使用安装了 **.NET 桌面开发** 工作负载和 .NET 8 SDK 的 Visual Studio 打开 [AutoArchive.sln](AutoArchive/AutoArchive.sln)，还原 NuGet 包，将 `AutoArchivePlus` 设为启动项目。也可以在 Visual Studio 开发者 PowerShell 中构建。

```powershell
MSBuild.exe .\AutoArchive\AutoArchive.sln -restore -p:Configuration=Release
```

## 许可证

项目源码采用 [Apache License 2.0](LICENSE)。第三方组件遵循各自的许可证。
