using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows.Threading;
using AutoArchiveNext.Core;
using AutoArchiveNext.Games;
using SteamTool;

namespace AutoArchiveNext;

internal sealed class ArchiveSession
{
    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly ArchiveStore store;
    private readonly Action<object> post;
    private readonly Func<Preferences, string> applySettings;
    private readonly Func<bool> maximized;
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private Game[] games;
    private HashSet<int> running = [];
    private DateTime due;
    private DateTime nextScan;
    private string hotkeyError = "";
    private Job? failed;

    private sealed record Job(int GameId, string Name, string Kind, string Note, int? BackupId);

    public GameServices Games { get; }
    public Preferences Settings { get; private set; }
    public bool Busy { get; private set; }
    private Game? Current => games.FirstOrDefault(g => g.Id == Settings.SelectedId);
    private int Remaining => Current?.Auto == true
        ? Math.Max(0, (int)Math.Ceiling((due - DateTime.UtcNow).TotalSeconds)) : 0;

    public ArchiveSession(string root, Action<object> post, Func<Preferences, string> applySettings,
        Func<bool> maximized)
    {
        this.post = post;
        this.applySettings = applySettings;
        this.maximized = maximized;
        store = new ArchiveStore(root);
        var plus = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AutoArchivePlus");
        var cache = File.Exists(Path.Combine(plus, "Ludusavi.json")) ? plus : root;
        Games = new GameServices(Path.Combine(root, "images"), new LudusaviManifest(cache));
        Settings = store.GetPreferences();
        games = store.GetGames();
        if (Current == null) Settings = Settings with { SelectedId = games.FirstOrDefault()?.Id };
        timer.Tick += Tick;
    }

    private object Snapshot()
    {
        var counts = store.GetCounts();
        return new
        {
            games = games.Select(g => g with { Count = counts.GetValueOrDefault(g.Id), Running = running.Contains(g.Id) }),
            Settings.SelectedId,
            records = Current == null ? [] : store.GetBackups(Current.Id),
            settings = new { Settings.Theme, Settings.Key, Settings.Notify, Settings.Capture },
            remaining = Remaining,
            maximized = maximized(),
            hotkeyError
        };
    }

    private void Refresh()
    {
        games = store.GetGames();
        post(new { type = "state", state = Snapshot() });
    }

    private void Select(int? gameId, int interval)
    {
        Settings = Settings with { SelectedId = gameId };
        store.SavePreferences(Settings);
        due = DateTime.UtcNow.AddSeconds(interval);
        failed = null;
    }

    private Game FindGame(int id) => games.FirstOrDefault(g => g.Id == id)
        ?? throw new InvalidOperationException("请先在游戏库中选择游戏。");

    public async Task<object?> Execute(string method, JsonElement data)
    {
        int GameId() => data.GetProperty("gameId").GetInt32();
        int BackupId() => data.GetProperty("backupId").GetInt32();
        string Note() => data.GetProperty("note").GetString() ?? "";

        if (Busy && method is "saveGame" or "removeGame" or "deleteBackup" or "backup" or "restore" or "retry")
            throw new InvalidOperationException("正在处理存档，请等待操作完成。");

        switch (method)
        {
            case "init":
                hotkeyError = applySettings(Settings);
                due = DateTime.UtcNow.AddSeconds(Current?.Interval ?? 0);
                timer.Start();
                return Snapshot();
            case "select":
                var selected = FindGame(GameId());
                Select(selected.Id, selected.Interval);
                break;
            case "saveGame":
                var saved = store.SaveGame(data.Deserialize<Game>(Json)!);
                Select(saved.Id, saved.Interval);
                nextScan = DateTime.MinValue;
                break;
            case "favorite":
                store.SaveGame(FindGame(GameId()) with { Favorite = data.GetProperty("favorite").GetBoolean() });
                break;
            case "removeGame":
                int removed = GameId();
                store.RemoveGame(removed);
                if (Settings.SelectedId == removed)
                {
                    var next = games.FirstOrDefault(g => g.Id != removed);
                    Select(next?.Id, next?.Interval ?? 0);
                }
                break;
            case "schedule":
                var changed = store.SaveGame(FindGame(GameId()) with
                {
                    Auto = data.GetProperty("auto").GetBoolean(),
                    Interval = data.GetProperty("interval").GetInt32()
                });
                if (changed.Id == Settings.SelectedId) due = DateTime.UtcNow.AddSeconds(changed.Interval);
                break;
            case "settings":
                var updated = data.Deserialize<Preferences>(Json)! with { SelectedId = Settings.SelectedId };
                if (updated.Theme is not ("light" or "dark")) throw new ArgumentException("请选择深色或浅色。");
                var error = applySettings(updated);
                if (updated.Key != Settings.Key && error != "") throw new InvalidOperationException(error);
                hotkeyError = error;
                store.SavePreferences(updated);
                Settings = updated;
                break;
            case "steam":
                return await Task.Run(Games.Installed);
            case "resolveSteam":
                return await Task.Run(() => Games.Resolve(data.GetProperty("steamId").GetString()!));
            case "resolveExe":
                return await Task.Run(() => Games.ResolveExe(data.GetProperty("exe").GetString()!));
            case "matchManifest":
                return await Games.MatchManifestAsync(data.GetProperty("steamId").GetString()!);
            case "openFolder":
                var game = FindGame(GameId());
                var path = data.GetProperty("kind").GetString() switch
                {
                    "save" => game.Save,
                    "path" => game.Path,
                    "backup" => store.GetBackups(game.Id).FirstOrDefault(b => b.Id == BackupId())?.Path,
                    _ => null
                };
                if (!Directory.Exists(path)) throw new DirectoryNotFoundException("找不到目录，请检查路径或先创建备份。");
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
                return null;
            case "backup":
                await StartJob(GameId(), "手动", Note());
                return null;
            case "restore":
                await StartJob(GameId(), "恢复", "", BackupId());
                return null;
            case "retry":
                if (failed == null) throw new InvalidOperationException("请重新选择需要备份的游戏或存档。");
                await Run(failed);
                return null;
            case "deleteBackup":
                await Delete(GameId(), BackupId());
                break;
            case "editNote":
                store.EditNote(GameId(), BackupId(), Note());
                break;
            default:
                throw new ArgumentException("无法识别此操作。");
        }
        Refresh();
        return null;
    }

    private async Task Delete(int gameId, int backupId)
    {
        Busy = true;
        try
        {
            await Task.Run(() => store.DeleteBackup(gameId, backupId));
        }
        finally { Busy = false; }
    }

    private Task StartJob(int id, string kind, string note = "", int? backupId = null)
    {
        var game = FindGame(id);
        return Run(new Job(game.Id, game.Name, kind, note, backupId));
    }

    private async Task Run(Job request)
    {
        var game = FindGame(request.GameId);
        bool capture = Settings.Capture && game.Exe.Length > 0;
        Busy = true;
        failed = null;
        object Status(int progress) => new { request.GameId, request.Name, request.Kind, progress };
        void Report(int value) => post(new { type = "progress", job = Status(value) });
        Report(0);
        IProgress<int> progress = new Progress<int>(Report);
        try
        {
            var recordId = await Task.Run(() =>
            {
                if (request.BackupId is int id)
                {
                    store.Restore(game.Id, id, progress.Report);
                    return id;
                }
                var image = capture ? Games.Capture(game.Exe) : null;
                return store.CreateBackup(game.Id, request.Kind, request.Note, image, progress.Report).Id;
            });
            if (request.Kind == "定时" && Settings.SelectedId == game.Id)
                due = DateTime.UtcNow.AddSeconds(Current!.Interval);
            Refresh();
            post(new { type = "complete", job = Status(100), recordId });
        }
        catch (Exception ex)
        {
            failed = request;
            if (request.Kind == "定时" && Settings.SelectedId == game.Id)
                due = DateTime.UtcNow.AddSeconds(Current!.Interval);
            post(new { type = "failure", job = Status(0), error = ex.Message });
        }
        finally { Busy = false; }
    }

    public async void QuickBackup()
    {
        if (!Busy && Current != null) await StartJob(Current.Id, "快捷");
    }

    private async void Tick(object? sender, EventArgs args)
    {
        if (Current is { Auto: true } active)
        {
            int remaining = Remaining;
            post(new { type = "tick", gameId = active.Id, remaining });
            if (remaining == 0 && !Busy) await StartJob(active.Id, "定时");
        }
        if (DateTime.UtcNow < nextScan) return;
        nextScan = DateTime.UtcNow.AddSeconds(3);
        var list = games;
        var ids = await Task.Run(() => list.Where(g => g.Exe.Length > 0 && Games.IsRunning(g.Exe))
            .Select(g => g.Id).ToHashSet());
        if (!running.SetEquals(ids))
        {
            running = ids;
            post(new { type = "running", ids });
        }
    }

    public void Stop() => timer.Stop();
}
