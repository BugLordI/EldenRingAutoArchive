using System.Drawing;
using System.Drawing.Imaging;
using AutoArchiveNext.Games;
using SteamTool;
using Xunit;

namespace AutoArchiveNext.Tests;

public sealed class ExecutableDetailsTests : IDisposable
{
    private readonly DirectoryInfo root = Directory.CreateTempSubdirectory("AutoArchiveNext-Exe-");
    private readonly GameServices games;
    private readonly string images;
    private readonly string exe;

    public ExecutableDetailsTests()
    {
        images = root.CreateSubdirectory("cache").FullName;
        games = new GameServices(images, new LudusaviManifest(root.FullName));
        exe = Path.Combine(root.CreateSubdirectory(@"游戏 A\bin\x64").FullName, "Play.exe");
        File.Copy(Path.Combine(AppContext.BaseDirectory, "AutoArchiveNext.exe"), exe);
    }

    public void Dispose() => root.Delete(recursive: true);

    private void Picture(string relativePath, int width, int height)
    {
        var path = Path.Combine(root.FullName, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var bitmap = new Bitmap(width, height);
        bitmap.Save(path, ImageFormat.Png);
    }

    private Size CachedSize(string file)
    {
        using var image = Image.FromFile(Path.Combine(images, file));
        return image.Size;
    }

    [Fact]
    public void SteamInstallDirectoryWinsEvenWhenSelectedExeIsNotTheLauncher()
    {
        string save = root.CreateSubdirectory(@"存档\当前进度").FullName;
        var app = new SteamAppInfo
        {
            Appid = "100", Name = "Steam 游戏", Installdir = Path.Combine(root.FullName, "游戏 A"),
            ExecutablePath = Path.Combine(root.FullName, "游戏 A", "Starter.exe"), ArchivePath = save
        };
        Picture(@"appcache\librarycache\100_library_600x900.png", 240, 360);
        Picture(@"appcache\librarycache\100\banner.png", 480, 200);
        Picture(@"游戏 A\poster.png", 600, 900);
        Picture(@"游戏 A\hero.png", 1000, 500);

        var details = games.ResolveExe(exe, [app], root.FullName);

        Assert.Equal("100", details.SteamId);
        Assert.Equal("Steam 游戏", details.Name);
        Assert.Equal(exe, details.Exe);
        Assert.Equal(save, details.Save);
        Assert.Equal(new Size(240, 360), CachedSize(details.Cover));
        Assert.Equal(new Size(480, 200), CachedSize(details.Hero));
    }

    [Fact]
    public async Task MissingLocalSaveUsesCachedManifestLocationsAndFilePatterns()
    {
        var app = new SteamAppInfo
        {
            Appid = "2358720", Name = "黑神话：悟空", Installdir = Path.Combine(root.FullName, "游戏 A"),
            ArchivePath = Path.Combine(root.FullName, "不存在的存档")
        };

        var slots = Directory.CreateDirectory(Path.Combine(app.Installdir, "SaveGames"));
        var history = Directory.CreateDirectory(Path.Combine(app.Installdir, "SaveGamesBackup"));
        File.WriteAllText(Path.Combine(slots.FullName, "slot.sav"), "进度");
        File.WriteAllText(Path.Combine(root.FullName, "Ludusavi.json"), """
            {"Games":{"2358720":{
              "Saves":["<base>/SaveGames/*.sav","<base>/SaveGamesBackup","<base>/Missing/*.sav"],
              "Executables":["bin/x64/Play.exe"]
            }}}
            """);

        var details = games.ResolveExe(exe, [app], root.FullName);
        var match = await games.MatchManifestAsync(app);

        Assert.Equal(app.Appid, details.SteamId);
        Assert.Empty(details.Save);
        Assert.Equal(exe, match.Exe);
        Assert.Equal(2, match.Locations.Length);
        var current = Assert.Single(match.Locations, x => x.Folder == slots.FullName);
        Assert.Equal("*.sav", Assert.Single(current.Patterns!));
        Assert.Null(Assert.Single(match.Locations, x => x.Folder == history.FullName).Patterns);
    }

    [Fact]
    public void MissingSteamBannerUsesLocalSplashAndKeepsSteamCover()
    {
        var app = new SteamAppInfo { Appid = "123", Name = "星球", Installdir = Path.Combine(root.FullName, "游戏 A") };
        Picture(@"appcache\librarycache\123\cover.png", 180, 260);
        Picture(@"游戏 A\Content\Splash\Splash.png", 640, 320);
        Picture(@"游戏 A\images\cover.png", 460, 600);

        var details = games.ResolveExe(exe, [app], root.FullName);

        Assert.Equal(new Size(180, 260), CachedSize(details.Cover));
        Assert.Equal(new Size(640, 320), CachedSize(details.Hero));
    }

    [Fact]
    public void SimilarSteamPathDoesNotMatchAndNamedLocalArtWinsOverLargerUnrelatedPictures()
    {
        var app = new SteamAppInfo
        {
            Appid = "404", Name = "另一款游戏", Installdir = Path.Combine(root.FullName, "游戏"),
            ExecutablePath = Path.Combine(root.FullName, "游戏", "Play.exe"),
            ArchivePath = root.CreateSubdirectory("其他游戏存档").FullName
        };
        Picture(@"游戏 A\ARTWORK\poster.png", 200, 320);
        Picture(@"游戏 A\bin\x64\background.png", 480, 240);
        Picture(@"游戏 A\textures.png", 900, 1080);
        Picture(@"游戏 A\other.png", 900, 420);
        File.WriteAllText(Path.Combine(root.FullName, "游戏 A", "banner.png"), "broken");

        var details = games.ResolveExe(exe, [app], root.FullName);

        Assert.Empty(details.SteamId);
        Assert.Empty(details.Save);
        Assert.Equal("AutoArchive Next", details.Name);
        Assert.Equal(new Size(200, 320), CachedSize(details.Cover));
        Assert.Equal(new Size(480, 240), CachedSize(details.Hero));
        Assert.Equal(details, games.ResolveExe(exe, [], root.FullName));
        Assert.Equal(2, Directory.GetFiles(images).Length);
    }

    [Fact]
    public void MissingImagesShareOneEmbeddedIcon()
    {
        var details = games.ResolveExe(exe, [], root.FullName);
        Assert.Equal("AutoArchive Next", details.Name);
        Assert.EndsWith("-icon.png", details.Cover);
        Assert.Equal(details.Cover, details.Hero);
        Assert.Equal(new Size(256, 256), CachedSize(details.Hero));
        Assert.Single(Directory.GetFiles(images));
    }

    [Fact]
    public void IconOnlyFillsTheMissingSlot()
    {
        Picture(@"游戏 A\cover.png", 160, 240);
        var details = games.ResolveExe(exe, [], root.FullName);
        Assert.Equal(new Size(160, 240), CachedSize(details.Cover));
        Assert.EndsWith("-icon.png", details.Hero);
    }

    [Fact]
    public void NoMetadataOrIconUsesFileNameAndLeavesBothImagesForTheBuiltInDefault()
    {
        File.WriteAllBytes(exe, []);
        var details = games.ResolveExe(exe, [], root.FullName);
        Assert.Equal("Play", details.Name);
        Assert.Empty(details.Cover);
        Assert.Empty(details.Hero);
        Assert.Empty(Directory.GetFiles(images));
    }
}
