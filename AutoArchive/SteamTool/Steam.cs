/*
 * Copyright (c) 2023-2026 BugZhang(BugLordl). All rights reserved.
 * Licensed under the Apache License(Version 2.0). See LICENSE file in the project root for full license information.
 * Version: v1.0.0
 * Author:  BugZhang(BugLordl)
 * Url:     https://github.com/BugLordI/EldenRingAutoArchive
 */
using Microsoft.Win32;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Versioning;
using System.Text;

namespace SteamTool
{
    [SupportedOSPlatform("windows")]
    public class Steam
    {
        public const String STEAM_REGISTRY_KEY_PATH = @"HKEY_CURRENT_USER\SOFTWARE\Valve\Steam";
        public const String STEAM_ACTIVE_PROCESS_PATH = @"HKEY_CURRENT_USER\SOFTWARE\Valve\Steam\ActiveProcess";
        public const String STEAM_PATH_KEY = "SteamPath";
        public const String STEAM_ACTIVE_USER_KEY = "ActiveUser";
        public const String STEAM_APPS_INSTALL_PATH = @"\common\";
        public const String STEAM_APPS = @"\steamapps\";
        public const String ACF_FILE = "*.acf";
        public const String LIBRARY_FOLDERS_VDF_FILE = "libraryfolders.vdf";
        public static List<String> EXCLUDE = new List<String>() { "Steamworks Common Redistributables" };
        public static int steamUserId;
        public static String steamPath;
        private static readonly string gameInfoPath = Path.Combine(AppContext.BaseDirectory, "GamesSaveDirectory.json");

        public static List<SteamAppInfo> GetInstalledApps()
        {
            List<SteamAppInfo> steamAppInfos = new List<SteamAppInfo>();
            steamPath = GetSteamPath();
            steamUserId = GetSteamActiveUserId();
            if (!String.IsNullOrEmpty(steamPath))
            {
                var appSaveInfos = readJson(gameInfoPath, Encoding.UTF8).ToLookup(info => info.AppId);
                List<LibraryFolder> Installfolders = GetAppInstalledPath();
                foreach (LibraryFolder folder in Installfolders)
                {
                    String appPath = folder.Path + STEAM_APPS;
                    if (Directory.Exists(appPath))
                    {
                        var fileList = Directory.EnumerateFiles(appPath, ACF_FILE, SearchOption.TopDirectoryOnly);
                        foreach (var file in fileList)
                        {
                            try
                            {
                                var dic = SteamFilePaser.parseACF(file);
                                if (EXCLUDE.Contains(dic["name"]))
                                {
                                    continue;
                                }
                                String installDir = appPath + STEAM_APPS_INSTALL_PATH + (dic["installdir"] as String);
                                SteamAppInfo steamAppInfo = new SteamAppInfo()
                                {
                                    Appid = dic["appid"] as String,
                                    Name = dic["name"] as String,
                                    Installdir = installDir,
                                    ExecutablePath = installDir,
                                };
                                infoFix(appSaveInfos[steamAppInfo.Appid].FirstOrDefault(), steamAppInfo);
                                steamAppInfos.Add(steamAppInfo);

                            }
                            catch { }
                        }
                    }
                }
            }
            return steamAppInfos;
        }

        public static void SaveGameInfos(String content)
        {
            ParseGameInfos(content);
            File.WriteAllText(gameInfoPath, content);
        }

        private static List<AppConfiguration> ParseGameInfos(string content)
        {
            var games = JsonConvert.DeserializeObject<List<AppConfiguration>>(content);
            if (games == null || games.Count == 0 || games.Any(game => string.IsNullOrWhiteSpace(game?.AppId)))
            {
                throw new InvalidDataException("Invalid GamesSaveDirectory.json");
            }
            return games;
        }
        private static String GetSteamPath()
        {
            return (String)Registry.GetValue(STEAM_REGISTRY_KEY_PATH, STEAM_PATH_KEY, "");
        }

        private static int GetSteamActiveUserId()
        {
            var userId = Registry.GetValue(STEAM_ACTIVE_PROCESS_PATH, STEAM_ACTIVE_USER_KEY, "");
            if (userId == null || !int.TryParse(userId.ToString(), out int result))
            {
                result = 0;
            }
            return result;
        }

        private static List<LibraryFolder> GetAppInstalledPath()
        {
            String appPath = steamPath + STEAM_APPS;
            if (File.Exists(appPath + LIBRARY_FOLDERS_VDF_FILE))
            {
                return SteamFilePaser.parseVDF(appPath + LIBRARY_FOLDERS_VDF_FILE);
            }
            return new List<LibraryFolder> { new LibraryFolder { Path = steamPath } };
        }

        internal static IEnumerable<uint> GetAccountIds()
        {
            if (steamUserId != 0)
            {
                yield return (uint)steamUserId;
                yield break;
            }

            // Steam 退出后 ActiveUser 为 0，按本机 userdata 中的账号逐一查找。
            string userdata = Path.Combine(steamPath, "userdata");
            if (Directory.Exists(userdata))
            {
                foreach (var folder in Directory.EnumerateDirectories(userdata))
                {
                    if (uint.TryParse(Path.GetFileName(folder), out uint id))
                    {
                        yield return id;
                    }
                }
            }
        }

        private static void infoFix(AppConfiguration appSaveInfo, SteamAppInfo steamAppInfo)
        {
            if (appSaveInfo != null)
            {
                String savedPath = appSaveInfo.SavedPath;
                if (savedPath != null)
                {
                    if (savedPath.StartsWith("%USERPROFILE%"))
                    {
                        savedPath = savedPath.Replace("%USERPROFILE%", Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
                    }
                    else if (savedPath.StartsWith("%CommonApplicationData%"))
                    {
                        savedPath = savedPath.Replace("%CommonApplicationData%", Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData));
                    }
                    else if (savedPath.StartsWith("%MyDocuments%"))
                    {
                        savedPath = savedPath.Replace("%MyDocuments%", Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
                    }
                    else if (savedPath.StartsWith("%STEAMINSTALL%"))
                    {
                        savedPath = savedPath.Replace("%STEAMINSTALL%",steamPath);
                    }
                    // replace userId
                    if (steamUserId != 0)
                    {
                        if (savedPath.Contains("%Steam3AccountID%"))
                        {
                            savedPath = savedPath.Replace("%Steam3AccountID%", ((uint)steamUserId).ToString());
                        }
                    }
                }
                steamAppInfo.ArchivePath = savedPath;
                steamAppInfo.ExecutablePath += appSaveInfo.Executable;
            }
        }

        private static List<AppConfiguration> readJson(String jsonFile, Encoding encoding)
        {
            try
            {
                string jsonContent = File.ReadAllText(jsonFile, encoding);
                return ParseGameInfos(jsonContent);
            }
            catch
            {
                return new List<AppConfiguration>();
            }
        }
    }
}
