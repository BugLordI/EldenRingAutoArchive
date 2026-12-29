using System.IO;
using Newtonsoft.Json;
using SteamTool;

namespace AutoArchiveNext.Games;

public sealed partial class GameServices(string imagesRoot)
{
    private static readonly string CacheFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AutoArchivePlus");
    private LudusaviManifest manifest = new(CacheFolder);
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

    public SteamDetails Resolve(string steamId)
    {
        var app = installed.FirstOrDefault(item => item.Appid == steamId)
            ?? throw new InvalidOperationException("请重新选择已安装的 Steam 游戏。");
        var exe = File.Exists(app.ExecutablePath) ? Path.GetFullPath(app.ExecutablePath) : "";
        SaveChoice[] saves = Directory.Exists(app.ArchivePath)
            ? [new(Path.GetFullPath(app.ArchivePath), null)] : [];
        if (exe.Length == 0 || saves.Length == 0)
        {
            var cached = MatchCached(app);
            if (exe.Length == 0)
                exe = cached.Executable ?? "";
            if (saves.Length == 0)
                saves = cached.Saves.Select(save => new SaveChoice(save.Folder, save.Patterns)).ToArray();
        }
        var (cover, hero) = SteamArtwork(Steam.steamPath, app.Appid);
        return new SteamDetails(app.Name, exe, saves, cover, hero);
    }

    private (string? Executable, SaveLocation[] Saves) MatchCached(SteamAppInfo app)
    {
        string path = Path.Combine(CacheFolder, "Ludusavi.json");
        if (!File.Exists(path))
            return (null, []);

        try
        {
            // Plus 在缓存缺失或为 JSON null 时会下载清单。保持只读句柄直到本地匹配结束。
            using var file = File.OpenText(path);
            using var json = new JsonTextReader(file);
            if (json.Read() && json.TokenType == JsonToken.StartObject)
                return manifest.FindAsync(app).GetAwaiter().GetResult();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException
            or ArgumentException or NullReferenceException)
        {
            // SteamTool 会把缺少 Games 的无效清单也留在内存中，下次选择时重新读取。
            manifest = new(CacheFolder);
        }
        return (null, []);
    }
}
