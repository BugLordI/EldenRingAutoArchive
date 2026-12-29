using System.IO;
using System.Text.Json;
using AutoArchive.Tools;
using Microsoft.Data.Sqlite;

namespace AutoArchiveNext.Core;

public sealed partial class ArchiveStore
{
    private readonly string connectionString;
    private readonly string images;

    public ArchiveStore(string dataRoot)
    {
        images = Path.Combine(dataRoot, "images");
        Directory.CreateDirectory(images);
        connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(dataRoot, "archive.db"),
            ForeignKeys = true,
            Pooling = false
        }.ToString();
        using var db = Open();
        using var command = Command(db, """
            CREATE TABLE IF NOT EXISTS Games (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL, Save TEXT NOT NULL, Path TEXT NOT NULL, Exe TEXT NOT NULL,
                SteamId TEXT NOT NULL, Patterns TEXT, Cover TEXT NOT NULL, Hero TEXT NOT NULL,
                Interval INTEGER NOT NULL, Auto INTEGER NOT NULL, Favorite INTEGER NOT NULL,
                Current INTEGER REFERENCES Backups(Id) ON DELETE SET NULL
            );
            CREATE TABLE IF NOT EXISTS Backups (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                GameId INTEGER NOT NULL REFERENCES Games(Id) ON DELETE CASCADE,
                Time INTEGER NOT NULL, Kind TEXT NOT NULL, Note TEXT NOT NULL,
                Path TEXT NOT NULL, Bytes INTEGER NOT NULL, Image TEXT NOT NULL, Token TEXT NOT NULL
            );
            CREATE INDEX IF NOT EXISTS BackupHistory ON Backups(GameId, Time DESC, Id DESC);
            CREATE TABLE IF NOT EXISTS Preferences (
                Id INTEGER PRIMARY KEY, Theme TEXT NOT NULL, Key TEXT NOT NULL,
                Notify INTEGER NOT NULL, Capture INTEGER NOT NULL,
                SelectedId INTEGER REFERENCES Games(Id) ON DELETE SET NULL
            );
            """);
        command.ExecuteNonQuery();
    }

    private SqliteConnection Open()
    {
        var db = new SqliteConnection(connectionString);
        db.Open();
        return db;
    }

    private static SqliteCommand Command(SqliteConnection db, string sql, params (string Key, object? Value)[] args)
    {
        var command = new SqliteCommand(sql, db);
        foreach (var (key, value) in args)
            command.Parameters.AddWithValue("$" + key, value ?? DBNull.Value);
        return command;
    }

    public Preferences GetPreferences()
    {
        using var db = Open();
        using var command = Command(db, "SELECT Theme, Key, Notify, Capture, SelectedId FROM Preferences WHERE Id=1");
        using var row = command.ExecuteReader();
        return row.Read()
            ? new Preferences(row.GetString(0), row.GetString(1), row.GetBoolean(2), row.GetBoolean(3),
                row.IsDBNull(4) ? null : row.GetInt32(4))
            : new Preferences();
    }

    public void SavePreferences(Preferences preferences)
    {
        using var db = Open();
        using var command = Command(db, """
            INSERT OR REPLACE INTO Preferences (Id, Theme, Key, Notify, Capture, SelectedId)
            VALUES (1, $theme, $key, $notify, $capture, $selected)
            """, ("theme", preferences.Theme), ("key", preferences.Key), ("notify", preferences.Notify),
            ("capture", preferences.Capture), ("selected", preferences.SelectedId));
        command.ExecuteNonQuery();
    }

    public Game[] GetGames()
    {
        using var db = Open();
        using var command = Command(db, "SELECT * FROM Games ORDER BY Id DESC");
        using var rows = command.ExecuteReader();
        var games = new List<Game>();
        while (rows.Read())
            games.Add(ReadGame(rows));
        return games.ToArray();
    }

    private static Game GetGame(SqliteConnection db, int gameId)
    {
        using var command = Command(db, "SELECT * FROM Games WHERE Id=$id", ("id", gameId));
        using var row = command.ExecuteReader();
        return row.Read() ? ReadGame(row) : throw new InvalidOperationException("游戏已从游戏库移除。");
    }

    private static Game ReadGame(SqliteDataReader row) => new(
        row.GetInt32(0), row.GetString(1), row.GetString(2), row.GetString(3), row.GetString(4),
        row.GetString(5), row.IsDBNull(6) ? null : JsonSerializer.Deserialize<string[]>(row.GetString(6)),
        row.GetString(7), row.GetString(8), row.GetInt32(9), row.GetBoolean(10), row.GetBoolean(11),
        row.IsDBNull(12) ? null : row.GetInt32(12));

    public Game SaveGame(Game game)
    {
        game = NormalizeGame(game);
        using var db = Open();
        // 已恢复的记录只随恢复和删除操作变化，编辑游戏不覆盖它。
        string sql = game.Id == 0
            ? """
              INSERT INTO Games (Name, Save, Path, Exe, SteamId, Patterns, Cover, Hero, Interval, Auto, Favorite)
              VALUES ($name, $save, $path, $exe, $steam, $patterns, $cover, $hero, $interval, $auto, $favorite)
              RETURNING Id, Current
              """
            : """
              UPDATE Games SET Name=$name, Save=$save, Path=$path, Exe=$exe, SteamId=$steam,
                  Patterns=$patterns, Cover=$cover, Hero=$hero, Interval=$interval, Auto=$auto, Favorite=$favorite
              WHERE Id=$id RETURNING Id, Current
              """;
        using var command = Command(db, sql, ("name", game.Name), ("save", game.Save), ("path", game.Path),
            ("exe", game.Exe), ("steam", game.SteamId),
            ("patterns", game.Patterns == null ? null : JsonSerializer.Serialize(game.Patterns)),
            ("cover", game.Cover), ("hero", game.Hero), ("interval", game.Interval),
            ("auto", game.Auto), ("favorite", game.Favorite));
        if (game.Id != 0)
            command.Parameters.AddWithValue("$id", game.Id);
        using var row = command.ExecuteReader();
        if (!row.Read())
            throw new InvalidOperationException("游戏已从游戏库移除。");
        return game with { Id = row.GetInt32(0), Current = row.IsDBNull(1) ? null : row.GetInt32(1) };
    }

    private static Game NormalizeGame(Game game)
    {
        if (string.IsNullOrWhiteSpace(game.Name))
            throw new ArgumentException("请填写游戏名称。");
        if (game.Interval is < 1 or > 86400)
            throw new ArgumentException("定时备份间隔必须为 1 到 86400 秒。");
        string name = game.Name.Trim();
        string save = FullPath(game.Save, "存档目录");
        string path = string.IsNullOrWhiteSpace(game.Path)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "AutoArchive", "Next", FileUtil.SanitizePath(name))
            : FullPath(game.Path, "备份目录");
        if (FileUtil.IsInsideSaveFolder(save, path))
            throw new ArgumentException("请选择存档目录以外的备份位置。");
        string exe = string.IsNullOrWhiteSpace(game.Exe) ? "" : FullPath(game.Exe, "游戏程序");
        if (exe != "" && !exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("请选择游戏的 .exe 文件。");
        if (game.Cover != Path.GetFileName(game.Cover) || game.Hero != Path.GetFileName(game.Hero))
            throw new ArgumentException("游戏图片名称无效。");
        if (game.Patterns != null)
        {
            foreach (string pattern in game.Patterns)
            {
                string file = pattern.StartsWith("**/", StringComparison.Ordinal) ? pattern[3..] : pattern;
                if (string.IsNullOrWhiteSpace(file) || file.IndexOfAny(['/', '\\', ':']) >= 0)
                    throw new ArgumentException("存档文件匹配规则无效，请重新选择存档目录。");
            }
        }
        return game with { Name = name, Save = save, Path = path, Exe = exe };
    }

    private static string FullPath(string value, string field)
    {
        var path = Environment.ExpandEnvironmentVariables(value.Trim().Trim('"'));
        if (!Path.IsPathFullyQualified(path))
            throw new ArgumentException($"请填写完整的{field}路径。");
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
    }

    public void RemoveGame(int gameId)
    {
        using var db = Open();
        using var command = Command(db, "DELETE FROM Games WHERE Id=$id", ("id", gameId));
        command.ExecuteNonQuery();
    }

    public Dictionary<int, int> GetCounts()
    {
        using var db = Open();
        using var command = Command(db, "SELECT GameId, COUNT(*) FROM Backups GROUP BY GameId");
        using var rows = command.ExecuteReader();
        var counts = new Dictionary<int, int>();
        while (rows.Read())
            counts.Add(rows.GetInt32(0), rows.GetInt32(1));
        return counts;
    }

    public Backup[] GetBackups(int gameId)
    {
        using var db = Open();
        using var command = Command(db,
            "SELECT * FROM Backups WHERE GameId=$game ORDER BY Time DESC, Id DESC", ("game", gameId));
        using var rows = command.ExecuteReader();
        var records = new List<Backup>();
        while (rows.Read())
            records.Add(ReadBackup(rows));
        return records.ToArray();
    }

    private static Backup ReadBackup(SqliteDataReader row) => new(
        row.GetInt32(0), row.GetInt32(1), new DateTime(row.GetInt64(2), DateTimeKind.Utc).ToLocalTime(),
        row.GetString(3), row.GetString(4), row.GetString(5), row.GetInt64(6), row.GetString(7));

    private static (Backup Record, string Token) GetBackup(SqliteConnection db, int gameId, int backupId)
    {
        using var command = Command(db, "SELECT * FROM Backups WHERE GameId=$game AND Id=$id",
            ("game", gameId), ("id", backupId));
        using var row = command.ExecuteReader();
        if (!row.Read())
            throw new InvalidOperationException("找不到当前游戏的这份备份。");
        return (ReadBackup(row), row.GetString(8));
    }

    public void EditNote(int gameId, int backupId, string note)
    {
        using var db = Open();
        using var command = Command(db, "UPDATE Backups SET Note=$note WHERE GameId=$game AND Id=$id",
            ("note", note.Trim()), ("game", gameId), ("id", backupId));
        if (command.ExecuteNonQuery() == 0)
            throw new InvalidOperationException("找不到当前游戏的这份备份。");
    }
}
