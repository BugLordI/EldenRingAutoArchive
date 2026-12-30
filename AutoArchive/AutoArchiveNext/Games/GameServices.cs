using System.IO;
using SteamTool;

namespace AutoArchiveNext.Games;

public sealed partial class GameServices(string imagesRoot, LudusaviManifest manifest)
{
    private SteamAppInfo[] installed = [];

    private static SteamAppInfo[] ReadInstalledApps() =>
        Steam.GetInstalledApps()
            .Where(app => uint.TryParse(app.Appid, out _) && Directory.Exists(app.Installdir))
            .DistinctBy(app => app.Appid)
            .OrderBy(app => app.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();

    public SteamEntry[] Installed()
    {
        installed = ReadInstalledApps();
        return installed.Select(app => new SteamEntry(app.Appid, app.Name)).ToArray();
    }

    private SteamAppInfo InstalledApp(string steamId) =>
        installed.FirstOrDefault(item => item.Appid == steamId)
            ?? throw new InvalidOperationException("请重新选择已安装的 Steam 游戏。");

    private static string LocalSave(SteamAppInfo? app) =>
        Directory.Exists(app?.ArchivePath) ? Path.GetFullPath(app.ArchivePath) : "";

    public ExecutableDetails Resolve(string steamId)
    {
        var app = InstalledApp(steamId);
        var exe = File.Exists(app.ExecutablePath) ? Path.GetFullPath(app.ExecutablePath) : "";
        var (cover, hero) = SteamArtwork(Steam.steamPath, app.Appid);
        return new ExecutableDetails(exe, app.Name, app.Appid, cover, hero, LocalSave(app));
    }

    public Task<SteamPaths> MatchManifestAsync(string steamId) => MatchManifestAsync(InstalledApp(steamId));

    internal async Task<SteamPaths> MatchManifestAsync(SteamAppInfo app)
    {
        var match = await manifest.FindAsync(app);
        return new SteamPaths(match.Executable ?? "",
            match.Saves.Select(save => new SaveChoice(save.Folder, save.Patterns)).ToArray());
    }
}
