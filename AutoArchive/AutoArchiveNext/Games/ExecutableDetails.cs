using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using SteamTool;

namespace AutoArchiveNext.Games;

public sealed partial class GameServices
{
    public ExecutableDetails ResolveExe(string path)
    {
        try
        {
            if (installed.Length == 0)
                installed = ReadInstalledApps();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or Newtonsoft.Json.JsonException
            or FormatException)
        {
            Trace.TraceWarning("读取 Steam 库失败，改用本地游戏信息。{0}", ex.Message);
        }
        return ResolveExe(path, installed, Steam.steamPath);
    }

    internal ExecutableDetails ResolveExe(string path, IEnumerable<SteamAppInfo> apps, string steamPath)
    {
        path = Environment.ExpandEnvironmentVariables(path.Trim().Trim('"'));
        if (!Path.IsPathFullyQualified(path) || !path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || !File.Exists(path))
            throw new ArgumentException("请选择存在的游戏程序（.exe）。");

        string exe = Path.GetFullPath(path);
        var app = FindSteamGame(exe, apps);
        var (cover, hero) = app == null ? ("", "") : SteamArtwork(steamPath, app.Appid);
        if (cover == "" || hero == "")
        {
            var pictures = LocalPictures(exe, app?.Installdir).ToArray();
            if (cover == "") cover = LocalArtwork(pictures, true);
            if (hero == "") hero = LocalArtwork(pictures, false);
        }
        if (cover == "" || hero == "")
        {
            string icon = ExtractIcon(exe);
            if (cover == "") cover = icon;
            if (hero == "") hero = icon;
        }
        return new ExecutableDetails(exe, app?.Name ?? ExecutableName(exe), app?.Appid ?? "", cover, hero, LocalSave(app));
    }

    private static SteamAppInfo? FindSteamGame(string exe, IEnumerable<SteamAppInfo> apps)
    {
        // Steam 规则可能指向启动器。手选的实际进程也可以位于游戏目录深处。
        SteamAppInfo? match = null;
        int longest = 0;
        foreach (var app in apps)
        {
            if (!string.IsNullOrEmpty(app.ExecutablePath)
                && exe.Equals(Path.GetFullPath(app.ExecutablePath), StringComparison.OrdinalIgnoreCase))
                return app;
            var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(app.Installdir)) + Path.DirectorySeparatorChar;
            if (root.Length > longest && exe.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            {
                match = app;
                longest = root.Length;
            }
        }
        return match;
    }

    private static string ExecutableName(string exe)
    {
        var version = FileVersionInfo.GetVersionInfo(exe);
        if (!string.IsNullOrWhiteSpace(version.ProductName)) return version.ProductName.Trim();
        if (!string.IsNullOrWhiteSpace(version.FileDescription)) return version.FileDescription.Trim();
        return Path.GetFileNameWithoutExtension(exe);
    }

    private static readonly string[] BinaryFolders = ["bin", "bin32", "bin64", "binaries", "win32", "win64", "x64", "x86"];
    private static readonly string[] ArtworkFolders =
        ["images", "artwork", "art", "assets", "resources", "data", "splash", @"Content\Splash", @"assets\images"];
    private static readonly string[] CoverNames = ["cover", "poster", "boxart", "portrait", "library_600x900", "封面", "海报"];
    private static readonly string[] HeroNames = ["hero", "banner", "background", "splash", "header", "wallpaper", "背景", "横幅"];

    private static IEnumerable<Picture> LocalPictures(string exe, string? installDir)
    {
        var folder = new FileInfo(exe).Directory!;
        var roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { folder.FullName };
        while (BinaryFolders.Contains(folder.Name, StringComparer.OrdinalIgnoreCase) && folder.Parent?.Parent != null)
        {
            folder = folder.Parent;
            roots.Add(folder.FullName);
        }
        if (installDir != null) roots.Add(Path.GetFullPath(installDir));

        foreach (var root in roots)
        {
            foreach (var dir in ArtworkFolders.Select(child => Path.Combine(root, child)).Prepend(root))
            {
                if (!Directory.Exists(dir)) continue;
                string[] files;
                try { files = Directory.GetFiles(dir); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { continue; }
                foreach (string file in files)
                {
                    string name = Path.GetFileNameWithoutExtension(file);
                    if (name.Contains("logo", StringComparison.OrdinalIgnoreCase) ||
                        name.Contains("icon", StringComparison.OrdinalIgnoreCase)) continue;
                    if (ReadPicture(file) is { } picture) yield return picture;
                }
            }
        }
    }

    private string LocalArtwork(Picture[] pictures, bool portrait)
    {
        var names = portrait ? CoverNames : HeroNames;
        var candidates = pictures
            .Where(p => portrait ? p.Height >= p.Width : p.Width > p.Height)
            .OrderByDescending(p => names.Any(key => Path.GetFileNameWithoutExtension(p.Path).Contains(key, StringComparison.OrdinalIgnoreCase)))
            .ThenByDescending(p => (long)p.Width * p.Height)
            .ThenBy(p => p.Path, StringComparer.OrdinalIgnoreCase);
        foreach (var picture in candidates)
        {
            string file = CachePicture(picture, LocalImageKey(picture.Path) + ".jpg");
            if (file != "") return file;
        }
        return "";
    }

    private static string LocalImageKey(string file)
    {
        string identity = $"{file.ToUpperInvariant()}|{File.GetLastWriteTimeUtc(file).Ticks}";
        return "local-" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)))[..24];
    }

    private string ExtractIcon(string exe)
    {
        try
        {
            string name = LocalImageKey(exe) + "-icon.png";
            string file = Path.Combine(imagesRoot, name);
            if (File.Exists(file)) return name;
            using var icon = Icon.ExtractIcon(exe, 0, 256);
            if (icon == null) return "";
            using var bitmap = icon.ToBitmap();
            bitmap.Save(file, ImageFormat.Png);
            return name;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or ExternalException)
        {
            return "";
        }
    }
}
