/*
 * Copyright (c) 2023-2026 BugZhang(BugLordl). All rights reserved.
 * Licensed under the Apache License(Version 2.0). See LICENSE file in the project root for full license information.
 * Version: v1.0.0
 * Author:  BugZhang(BugLordl)
 * Url:     https://github.com/BugLordI/EldenRingAutoArchive
 */
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Versioning;

namespace SteamTool
{
    [SupportedOSPlatform("windows")]
    public record SaveLocation(string Folder, string[] Patterns = null)
    {
        // 文件规则在每次备份时重新匹配，以包含新建的存档槽位。
        public IEnumerable<string> GetFiles()
        {
            return Patterns.SelectMany(pattern =>
            {
                bool recursive = pattern.StartsWith("**/", StringComparison.Ordinal);
                return Directory.EnumerateFiles(Folder, recursive ? pattern[3..] : pattern,
                    new EnumerationOptions { RecurseSubdirectories = recursive, AttributesToSkip = FileAttributes.ReparsePoint, IgnoreInaccessible = false });
            }).Distinct(StringComparer.OrdinalIgnoreCase);
        }

        internal static SaveLocation[] Find(SteamAppInfo app, string[] rules)
        {
            var folders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var files = new List<(string Folder, string Pattern)>();
            foreach (var path in rules.SelectMany(rule => Expand(rule, app)))
            {
                bool recursive = path.Contains("/**/", StringComparison.Ordinal);
                var parent = Path.GetDirectoryName(path.Replace("/**/", "/"));
                var name = Path.GetFileName(path);
                foreach (var directory in MatchDirectories(parent))
                {
                    if (!recursive)
                    {
                        foreach (var folder in MatchDirectories(Path.Combine(directory, name)))
                        {
                            folders.Add(folder);
                        }
                    }
                    files.Add((directory, recursive ? "**/" + name : name));
                }
            }

            var matches = files.GroupBy(x => x.Folder, StringComparer.OrdinalIgnoreCase)
                .Where(group => !folders.Contains(group.Key))
                .Select(group => new SaveLocation(group.Key, group.Select(x => x.Pattern).Distinct().ToArray()))
                .Where(location => location.GetFiles().Any());
            return matches.Concat(folders.Select(folder => new SaveLocation(folder))).ToArray();
        }

        private static IEnumerable<string> MatchDirectories(string path)
        {
            if (!path.Contains('*') && !path.Contains('?'))
            {
                if (Directory.Exists(path))
                {
                    yield return Path.GetFullPath(path);
                }
                yield break;
            }

            var name = Path.GetFileName(path);
            foreach (var parent in MatchDirectories(Path.GetDirectoryName(path)))
            {
                foreach (var folder in Directory.EnumerateDirectories(parent, name, new EnumerationOptions()))
                {
                    yield return folder;
                }
            }
        }

        private static IEnumerable<string> Expand(string rule, SteamAppInfo app)
        {
            var parts = rule.Split('/', 2);
            if (parts.Length < 2 || parts[1] is "*" or "**" or "*.*" || parts[1].Contains(':') || parts[1].Contains('\\')
                || parts[1].Split('/').Any(segment => segment is "" or "." or ".."))
            {
                yield break;
            }
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string root = parts[0] switch
            {
                "<base>" => app.Installdir,
                "<root>" => Steam.steamPath,
                "<home>" => home,
                "<winAppData>" => Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "<winLocalAppData>" => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "<winLocalAppDataLow>" or "<winLocalAppData>Low" or "<winLocalAppData>low" => Path.Combine(home, "AppData", "LocalLow"),
                "<winDocuments>" => Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "<winPublic>" => Environment.GetEnvironmentVariable("PUBLIC"),
                "<winProgramData>" => Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                "<winDir>" => Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                _ => null
            };
            if (string.IsNullOrEmpty(root))
            {
                yield break;
            }
            var path = parts[1].Replace("<storeGameId>", app.Appid)
                .Replace("<game>", Path.GetFileName(app.Installdir))
                .Replace("<osUserName>", Environment.UserName);
            if (path.Replace("<storeUserId>", "").Contains('<'))
            {
                yield break;
            }
            path = root.TrimEnd('\\', '/') + "/" + path;
            if (!path.Contains("<storeUserId>"))
            {
                yield return path;
                yield break;
            }
            foreach (var account in Steam.GetAccountIds())
            {
                // Steam userdata 使用 AccountID，部分游戏在自己的目录中使用 SteamID64。
                yield return path.Replace("<storeUserId>", account.ToString());
                yield return path.Replace("<storeUserId>", (76561197960265728L + account).ToString());
            }
        }
    }
}
