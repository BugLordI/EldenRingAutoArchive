using System.IO;
using Microsoft.Data.Sqlite;
using SteamTool;

namespace AutoArchiveNext.Core;

public sealed partial class ArchiveStore
{
    public Backup CreateBackup(int gameId, string kind, string note, byte[]? screenshot, Action<int> progress)
    {
        if (kind is not ("手动" or "快捷" or "定时"))
            throw new ArgumentException("备份方式无效。");
        using var db = Open();
        var game = GetGame(db, gameId);
        var time = DateTime.Now;
        string token = Guid.NewGuid().ToString("N");
        string image = screenshot is { Length: > 0 } ? token + ".jpg" : "";
        string path = Path.Combine(game.Path, "." + token + ".tmp");
        note = note.Trim();
        progress(0);
        Backup result;
        try
        {
            long bytes = CopySaves(game.Save, Path.Combine(path, "files"), game.Patterns, false, progress);
            File.WriteAllText(Path.Combine(path, ".autoarchive"), token);
            if (image != "")
                File.WriteAllBytes(Path.Combine(images, image), screenshot!);

            // 目录和截图写完后才发布这份备份，同一秒创建的记录分别保留。
            string stamp = Path.Combine(game.Path, time.ToString("yyyy-MM-dd_HH-mm-ss"));
            string destination = stamp;
            for (int i = 2; Directory.Exists(destination); i++)
                destination = $"{stamp}-{i}";
            Directory.Move(path, destination);
            path = destination;
            using var command = Command(db, """
                INSERT INTO Backups (GameId, Time, Kind, Note, Path, Bytes, Image, Token)
                VALUES ($game, $time, $kind, $note, $path, $bytes, $image, $token)
                RETURNING Id
                """, ("game", gameId), ("time", time.ToUniversalTime().Ticks), ("kind", kind),
                ("note", note), ("path", path), ("bytes", bytes), ("image", image), ("token", token));
            int id = Convert.ToInt32(command.ExecuteScalar());
            result = new Backup(id, gameId, time, kind, note, path, bytes, image);
        }
        catch (Exception error)
        {
            if (Directory.Exists(path))
                Directory.Delete(path, recursive: true);
            if (image != "")
                File.Delete(Path.Combine(images, image));
            if (error is SqliteException)
                throw new InvalidOperationException("无法保存备份记录，请检查本地数据目录的可用空间和写入权限。", error);
            if (error is IOException or UnauthorizedAccessException)
                throw new IOException($"备份失败，请检查存档是否被占用及备份目录是否可写。{error.Message}", error);
            throw;
        }
        progress(100);
        return result;
    }

    public void Restore(int gameId, int backupId, Action<int> progress)
    {
        using var db = Open();
        var game = GetGame(db, gameId);
        var (record, token) = GetBackup(db, gameId, backupId);
        CheckBackupFolder(record.Path, token);
        progress(0);
        try
        {
            // 恢复这份备份创建时的内容，后续修改的匹配规则只影响新备份。
            CopySaves(Path.Combine(record.Path, "files"), game.Save, null, true, progress);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new IOException($"恢复未完成，请检查备份和存档目录。{error.Message}", error);
        }
        using var command = Command(db, "UPDATE Games SET Current=$backup WHERE Id=$game",
            ("backup", backupId), ("game", gameId));
        command.ExecuteNonQuery();
        progress(100);
    }

    public void DeleteBackup(int gameId, int backupId)
    {
        using var db = Open();
        var (record, token) = GetBackup(db, gameId, backupId);
        try
        {
            if (Directory.Exists(record.Path))
            {
                CheckBackupFolder(record.Path, token);
                Directory.Delete(record.Path, recursive: true);
            }
            if (record.Image != "")
                File.Delete(Path.Combine(images, record.Image));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new IOException("无法删除备份文件，请检查目录权限及文件是否被占用。", error);
        }
        using var command = Command(db, "DELETE FROM Backups WHERE GameId=$game AND Id=$id",
            ("game", gameId), ("id", backupId));
        command.ExecuteNonQuery();
    }

    private static void CheckBackupFolder(string path, string token)
    {
        var marker = Path.Combine(path, ".autoarchive");
        if (!File.Exists(marker) || File.ReadAllText(marker) != token)
            throw new InvalidOperationException("找不到对应的备份目录或标识不匹配，请核对备份位置。");
    }

    private static long CopySaves(string source, string destination, string[]? patterns, bool restore, Action<int> progress)
    {
        if (!Directory.Exists(source))
            throw new DirectoryNotFoundException(restore ? "备份文件夹不存在。" : "找不到存档目录，请核对游戏的存档位置。");
        var files = new SaveLocation(source, patterns ?? ["**/*"]).GetFiles()
            .Select(path => (Source: new FileInfo(path), Target: Path.Combine(destination, Path.GetRelativePath(source, path))))
            .ToArray();
        if (files.Length == 0)
            throw new InvalidOperationException(restore ? "备份内没有可恢复的存档。" : "没有匹配的存档文件，请先在游戏内保存进度并核对备份范围。");
        if (restore)
            CheckWritable(files.Select(file => file.Target));

        long total = files.Sum(file => file.Source.Length);
        long copied = 0;
        int reported = 0;
        var buffer = new byte[128 * 1024];
        foreach (var (file, target) in files)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            using var input = file.OpenRead();
            using (var output = File.Create(target))
            {
                int count;
                while ((count = input.Read(buffer)) > 0)
                {
                    output.Write(buffer, 0, count);
                    copied += count;
                    int percent = (int)Math.Min(99, copied * 100 / total);
                    if (percent != reported)
                        progress(reported = percent);
                }
            }
            File.SetLastWriteTimeUtc(target, file.LastWriteTimeUtc);
        }
        return copied;
    }

    private static void CheckWritable(IEnumerable<string> targets)
    {
        foreach (string target in targets.Where(File.Exists))
        {
            try
            {
                using var file = File.Open(target, FileMode.Open, FileAccess.Write, FileShare.None);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                throw new IOException($"无法覆盖“{Path.GetFileName(target)}”。请先退出游戏，检查存档是否只读或被占用。", error);
            }
        }
    }
}
