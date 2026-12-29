using AutoArchiveNext.Core;
using Microsoft.Data.Sqlite;
using Xunit;

namespace AutoArchiveNext.Tests;

public sealed class ArchiveStoreTests : IDisposable
{
    private readonly DirectoryInfo root = Directory.CreateTempSubdirectory("AutoArchiveNext-");
    private readonly string dataRoot;
    private readonly ArchiveStore store;
    private readonly Game game;

    public ArchiveStoreTests()
    {
        dataRoot = Path.Combine(root.FullName, "本地数据");
        store = new ArchiveStore(dataRoot);
        game = store.SaveGame(new Game(0, "测试游戏", root.CreateSubdirectory("原存档").FullName,
            Path.Combine(root.FullName, "备份 [1]")));
    }

    public void Dispose() => root.Delete(recursive: true);

    [Fact]
    public void BackupAndRestorePreserveRelativeFilesAndLeaveOtherSavesUntouched()
    {
        byte[] bytes = new byte[450000];
        new Random(7).NextBytes(bytes);
        string nested = Directory.CreateDirectory(Path.Combine(game.Save, "账号", "角色")).FullName;
        string slot = Path.Combine(nested, "1.sav");
        string config = Path.Combine(game.Save, "设置");
        File.WriteAllBytes(slot, bytes);
        File.WriteAllText(config, "old");
        byte[] screenshot = [0xff, 0xd8, 0xff, 0xd9];
        var progress = new List<int>();
        var record = store.CreateBackup(game.Id, "手动", "  第 1 关  ", screenshot, progress.Add);

        Assert.Equal(0, progress.First());
        Assert.Equal(100, progress.Last());
        Assert.True(progress.SequenceEqual(progress.Order()));
        Assert.Equal(bytes.Length + 3, record.Bytes);
        Assert.Equal("第 1 关", record.Note);
        Assert.Equal(game.Path, Path.GetDirectoryName(record.Path));
        Assert.Equal(record.Image, Path.GetFileName(record.Image));
        Assert.Equal(screenshot, File.ReadAllBytes(Path.Combine(dataRoot, "images", record.Image)));
        Assert.Equal(record, Assert.Single(new ArchiveStore(dataRoot).GetBackups(game.Id)));

        File.WriteAllText(slot, "new");
        File.Delete(config);
        string other = Path.Combine(game.Save, "新存档.sav");
        File.WriteAllText(other, "keep");
        progress.Clear();
        store.Restore(game.Id, record.Id, progress.Add);

        Assert.Equal(bytes, File.ReadAllBytes(slot));
        Assert.Equal("old", File.ReadAllText(config));
        Assert.Equal("keep", File.ReadAllText(other));
        Assert.Equal(3, Directory.GetFiles(game.Save, "*", SearchOption.AllDirectories).Length);
        Assert.Equal(100, progress.Last());
        Assert.Equal(record.Id, Assert.Single(store.GetGames()).Current);
        Assert.Equal(record.Id, store.SaveGame(game with { Name = "新名称" }).Current);
    }

    [Fact]
    public void RulesAreReevaluatedForNewSlotsButDoNotRestrictExistingBackups()
    {
        store.SaveGame(game with { Patterns = ["*.sav", "**/*.sav"] });
        string first = Path.Combine(game.Save, "1.sav");
        string second = Path.Combine(Directory.CreateDirectory(Path.Combine(game.Save, "子目录")).FullName, "2.sav");
        string excluded = Path.Combine(game.Save, "设置.ini");
        File.WriteAllText(first, "one");
        File.WriteAllText(excluded, "old");
        var old = store.CreateBackup(game.Id, "快捷", "", null, _ => { });
        File.WriteAllText(second, "two");
        var latest = store.CreateBackup(game.Id, "定时", "", null, _ => { });
        Assert.Equal(3, old.Bytes);
        Assert.Equal(6, latest.Bytes);
        Assert.NotEqual(old.Path, latest.Path);
        Assert.Equal([latest, old], store.GetBackups(game.Id));
        Assert.Equal(2, store.GetCounts()[game.Id]);

        store.SaveGame(game with { Patterns = ["*.dat"] });
        File.Delete(second);
        File.WriteAllText(excluded, "new");
        store.Restore(game.Id, latest.Id, _ => { });
        Assert.Equal("two", File.ReadAllText(second));
        Assert.Equal("new", File.ReadAllText(excluded));
    }

    [Fact]
    public void GamePreferencesAndNotesSurviveRestart()
    {
        Assert.Equal(new Preferences(), store.GetPreferences());
        var updated = store.SaveGame(game with
        {
            Name = " 测试：续作 ", Interval = 86400, Auto = true, Favorite = true,
            SteamId = "345", Cover = "345.jpg", Hero = "345-hero.jpg", Patterns = ["*.dat"]
        });
        var preferences = new Preferences("dark", "Ctrl+Shift+2", false, true, game.Id);
        store.SavePreferences(preferences);
        File.WriteAllText(Path.Combine(game.Save, "slot.dat"), "save");
        var item = store.CreateBackup(game.Id, "手动", "", null, _ => { });
        store.EditNote(game.Id, item.Id, "  备注 '关卡'  ");

        var restarted = new ArchiveStore(dataRoot);
        var actual = Assert.Single(restarted.GetGames());
        Assert.Equal("测试：续作", updated.Name);
        Assert.Equal(updated.Patterns, actual.Patterns);
        Assert.Equal(updated with { Patterns = null }, actual with { Patterns = null });
        Assert.Equal(preferences, restarted.GetPreferences());
        Assert.Equal(item with { Note = "备注 '关卡'" }, Assert.Single(restarted.GetBackups(game.Id)));
    }

    [Fact]
    public void DeleteOneBackupAndRemoveGameHaveDifferentFileEffects()
    {
        string slot = Path.Combine(game.Save, "进度.sav");
        File.WriteAllText(slot, "active");
        var other = store.SaveGame(game with { Id = 0, Name = "另一个游戏" });
        var first = store.CreateBackup(game.Id, "手动", "", [1], _ => { });
        var second = store.CreateBackup(game.Id, "定时", "", [2], _ => { });
        store.Restore(game.Id, first.Id, _ => { });
        store.SavePreferences(new Preferences(SelectedId: game.Id));
        Assert.Throws<InvalidOperationException>(() => store.DeleteBackup(other.Id, first.Id));
        Assert.True(Directory.Exists(first.Path));
        Assert.Empty(store.GetBackups(other.Id));

        store.DeleteBackup(game.Id, first.Id);
        Assert.False(Directory.Exists(first.Path));
        Assert.False(File.Exists(Path.Combine(dataRoot, "images", first.Image)));
        Assert.Null(store.GetGames().Single(g => g.Id == game.Id).Current);
        Assert.Equal(second, Assert.Single(store.GetBackups(game.Id)));

        store.Restore(game.Id, second.Id, _ => { });
        store.RemoveGame(game.Id);
        Assert.Equal(other, Assert.Single(store.GetGames()));
        Assert.Empty(store.GetCounts());
        Assert.Empty(store.GetBackups(game.Id));
        Assert.Null(store.GetPreferences().SelectedId);
        Assert.True(Directory.Exists(second.Path));
        Assert.True(File.Exists(Path.Combine(dataRoot, "images", second.Image)));
        Assert.Equal("active", File.ReadAllText(slot));
    }

    [Fact]
    public void AReplacedDirectoryIsNeverDeletedOrRestored()
    {
        File.WriteAllText(Path.Combine(game.Save, "slot"), "a");
        var record = store.CreateBackup(game.Id, "手动", "", null, _ => { });
        Directory.Move(record.Path, Path.Combine(root.FullName, "已转移的备份"));
        Directory.CreateDirectory(record.Path);
        string unrelated = Path.Combine(record.Path, "保留.txt");
        File.WriteAllText(unrelated, "other");
        Assert.Throws<InvalidOperationException>(() => store.DeleteBackup(game.Id, record.Id));
        Assert.Throws<InvalidOperationException>(() => store.Restore(game.Id, record.Id, _ => { }));
        Assert.Equal("other", File.ReadAllText(unrelated));
        Assert.Equal(record, Assert.Single(store.GetBackups(game.Id)));
        Assert.Null(Assert.Single(store.GetGames()).Current);
    }

    [Fact]
    public void NoFilesOrNoMatchesDoNotProduceAnEmptyBackup()
    {
        Assert.Throws<InvalidOperationException>(() => store.CreateBackup(game.Id, "手动", "", null, _ => { }));
        File.WriteAllText(Path.Combine(game.Save, "无关.txt"), "a");
        store.SaveGame(game with { Patterns = ["**/*.sav"] });
        Assert.Throws<InvalidOperationException>(() => store.CreateBackup(game.Id, "定时", "", null, _ => { }));
        Assert.Empty(store.GetBackups(game.Id));
        Assert.False(Directory.Exists(game.Path));
    }

    [Fact]
    public void FailedCopyCleansUpStagingDirectory()
    {
        string file = Path.Combine(game.Save, "locked.sav");
        File.WriteAllText(file, "data");
        using var locked = File.Open(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        Assert.ThrowsAny<IOException>(() => store.CreateBackup(game.Id, "手动", "", [3], _ => { }));
        Assert.Empty(store.GetBackups(game.Id));
        Assert.Empty(Directory.EnumerateFileSystemEntries(game.Path));
        Assert.Empty(Directory.EnumerateFiles(Path.Combine(dataRoot, "images")));
    }

    [Fact]
    public void FailedDatabaseInsertLeavesNoBackupOrScreenshot()
    {
        File.WriteAllText(Path.Combine(game.Save, "slot"), "data");
        using var db = new SqliteConnection($"Data Source={Path.Combine(dataRoot, "archive.db")};Pooling=False");
        db.Open();
        using var command = db.CreateCommand();
        command.CommandText = """
            CREATE TRIGGER reject BEFORE INSERT ON Backups BEGIN
                SELECT RAISE(ABORT, 'test error');
            END;
            """;
        command.ExecuteNonQuery();
        var failure = Assert.Throws<InvalidOperationException>(() => store.CreateBackup(game.Id, "快捷", "", [3], _ => { }));
        Assert.IsType<SqliteException>(failure.InnerException);
        Assert.Empty(store.GetBackups(game.Id));
        Assert.Empty(Directory.EnumerateFileSystemEntries(game.Path));
        Assert.Empty(Directory.EnumerateFiles(Path.Combine(dataRoot, "images")));
    }

    [Fact]
    public void BackupPathCanBeCorrectedAfterAWriteFailure()
    {
        string slot = Path.Combine(game.Save, "slot.sav");
        File.WriteAllText(slot, "active");
        File.WriteAllText(game.Path, "other");
        Assert.ThrowsAny<IOException>(() => store.CreateBackup(game.Id, "手动", "", null, _ => { }));
        Assert.Equal("other", File.ReadAllText(game.Path));
        Assert.Empty(store.GetBackups(game.Id));
        string destination = Path.Combine(root.FullName, "新备份位置");
        store.SaveGame(game with { Path = destination });
        var backup = store.CreateBackup(game.Id, "手动", "", null, _ => { });
        Assert.Equal(destination, Path.GetDirectoryName(backup.Path));
        Assert.Equal(backup, Assert.Single(store.GetBackups(game.Id)));
    }

    [Fact]
    public void EmptyBackupPathUsesSanitizedGameNameAndOptionalExe()
    {
        var saved = store.SaveGame(game with { Name = "角色:第一章.", Path = "" });
        Assert.Equal(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "AutoArchive", "Next", "角色 第一章"), saved.Path);
        Assert.Equal("", saved.Exe);
    }

    [Fact]
    public void LockedRestoreTargetLeavesBothOriginalFilesIntact()
    {
        string first = Path.Combine(game.Save, "1.sav");
        string second = Path.Combine(game.Save, "2.sav");
        File.WriteAllText(first, "old");
        File.WriteAllText(second, "old");
        var record = store.CreateBackup(game.Id, "手动", "", null, _ => { });
        File.WriteAllText(first, "new");
        File.WriteAllText(second, "new");
        using (File.Open(second, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            Assert.ThrowsAny<IOException>(() => store.Restore(game.Id, record.Id, _ => { }));
        Assert.Equal("new", File.ReadAllText(first));
        Assert.Equal("new", File.ReadAllText(second));
        Assert.Null(Assert.Single(store.GetGames()).Current);
    }

    [Fact]
    public void InvalidGameInputIsRejectedBeforeSaving()
    {
        Assert.Throws<ArgumentException>(() => store.SaveGame(game with { Path = game.Save }));
        Assert.Throws<ArgumentException>(() => store.SaveGame(game with { Path = Path.Combine(game.Save, "备份") }));
        Assert.Throws<ArgumentException>(() => store.SaveGame(game with { Interval = 0 }));
        Assert.Throws<ArgumentException>(() => store.SaveGame(game with { Interval = 86401 }));
        Assert.Throws<ArgumentException>(() => store.SaveGame(game with { Patterns = ["../*.sav"] }));
        Assert.Equal(game, Assert.Single(store.GetGames()));
    }
}
