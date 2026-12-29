namespace AutoArchiveNext;

public sealed record Game(
    int Id, string Name, string Save, string Path, string Exe = "", string SteamId = "",
    string[]? Patterns = null, string Cover = "", string Hero = "",
    int Interval = 180, bool Auto = false, bool Favorite = false, int? Current = null)
{
    public int Count { get; init; }
    public bool Running { get; init; }
}

public sealed record Backup(int Id, int GameId, DateTime Time, string Kind, string Note,
    string Path, long Bytes, string Image = "");

public sealed record Preferences(string Theme = "light", string Key = "F9", bool Notify = true,
    bool Capture = false, int? SelectedId = null);

public sealed record SteamEntry(string Id, string Name);
public sealed record SaveChoice(string Folder, string[]? Patterns);
public sealed record SteamDetails(string Name, string Exe, SaveChoice[] Locations, string Cover, string Hero);
public sealed record ExecutableDetails(string Exe, string Name, string SteamId, string Cover, string Hero);
