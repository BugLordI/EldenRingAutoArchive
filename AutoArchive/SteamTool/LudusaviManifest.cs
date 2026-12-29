/*
 * Copyright (c) 2023-2026 BugZhang(BugLordl). All rights reserved.
 * Licensed under the Apache License(Version 2.0). See LICENSE file in the project root for full license information.
 * Version: v1.0.0
 * Author:  BugZhang(BugLordl)
 * Url:     https://github.com/BugLordI/EldenRingAutoArchive
 */
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.Versioning;
using System.Threading.Tasks;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace SteamTool
{
    [SupportedOSPlatform("windows")]
    public sealed class LudusaviManifest(string cacheDirectory)
    {
        private const string Source = "https://raw.githubusercontent.com/mtkennerly/ludusavi-manifest/refs/heads/data/data/manifest.yaml";
        private static readonly HttpClient client = new(new HttpClientHandler { AutomaticDecompression = DecompressionMethods.All });
        private readonly string cachePath = Path.Combine(cacheDirectory, "Ludusavi.json");
        private Catalog catalog;
        private Task<Catalog> loading;

        public async Task<(string Executable, SaveLocation[] Saves)> FindAsync(SteamAppInfo app)
        {
            await LoadAsync();
            if (!catalog.Games.TryGetValue(app.Appid, out var game))
            {
                return (null, []);
            }
            return await Task.Run(() =>
            {
                var executable = game.Executables.Select(path => Path.GetFullPath(path, app.Installdir)).FirstOrDefault(File.Exists);
                return (executable, SaveLocation.Find(app, game.Saves));
            });
        }

        public async Task LoadAsync(bool refresh = false)
        {
            if (!refresh && catalog != null)
            {
                return;
            }

            // 切换下拉框选项时，共用正在加载的同一份清单。
            loading ??= Task.Run(() => LoadCatalogAsync(refresh));
            try
            {
                catalog = await loading;
            }
            finally
            {
                loading = null;
            }
        }

        private async Task<Catalog> LoadCatalogAsync(bool refresh)
        {
            var cached = catalog;
            if (cached == null && File.Exists(cachePath))
            {
                using var reader = File.OpenText(cachePath);
                cached = JsonSerializer.CreateDefault().Deserialize<Catalog>(new JsonTextReader(reader));
            }
            if (cached != null && !refresh)
            {
                return cached;
            }

            using var request = new HttpRequestMessage(HttpMethod.Get, Source);
            if (cached?.ETag != null)
            {
                request.Headers.IfNoneMatch.ParseAdd(cached.ETag);
            }
            using var response = await client.SendAsync(request);
            if (response.StatusCode == HttpStatusCode.NotModified)
            {
                return cached;
            }
            response.EnsureSuccessStatusCode();
            using var yaml = new StreamReader(await response.Content.ReadAsStreamAsync());
            var updated = new Catalog(response.Headers.ETag?.ToString(), Parse(yaml));
            Directory.CreateDirectory(cacheDirectory);
            using (var writer = File.CreateText(cachePath + ".tmp"))
            {
                JsonSerializer.CreateDefault().Serialize(writer, updated);
            }
            File.Move(cachePath + ".tmp", cachePath, true);
            return updated;
        }

        private static Dictionary<string, Game> Parse(TextReader yaml)
        {
            var parser = new DeserializerBuilder()
                .WithNamingConvention(CamelCaseNamingConvention.Instance)
                .IgnoreUnmatchedProperties()
                .Build();
            var entries = parser.Deserialize<Dictionary<string, Entry>>(yaml);
            var games = new Dictionary<string, Game>();
            foreach (var entry in entries.Values)
            {
                if (entry.Steam?.Id == null && entry.Id?.SteamExtra == null)
                {
                    continue;
                }
                var saves = entry.Files?
                    .Where(x => x.Value.Tags?.Contains("save") == true && x.Value.MatchesWindowsSteam)
                    .Select(x => x.Key).ToArray() ?? [];
                var executables = entry.Launch?
                    .Where(x => x.Key.StartsWith("<base>/", StringComparison.Ordinal)
                        && x.Key.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                        && !x.Key.Contains("..") && !Path.IsPathRooted(x.Key[7..]) && x.Value.Any(r => r.MatchesWindowsSteam))
                    .Select(x => x.Key[7..]).ToArray() ?? [];
                if (saves.Length == 0 && executables.Length == 0)
                {
                    continue;
                }
                var game = new Game(saves, executables);
                if (entry.Steam?.Id != null)
                {
                    games[entry.Steam.Id] = game;
                }
                foreach (var id in entry.Id?.SteamExtra ?? [])
                {
                    games.TryAdd(id, game);
                }
            }
            if (games.Count == 0)
            {
                throw new InvalidDataException("Invalid Ludusavi manifest");
            }
            return games;
        }

        private record Catalog(string ETag, Dictionary<string, Game> Games);
        private record Game(string[] Saves, string[] Executables);

        private class Entry
        {
            public SteamId Steam { get; set; }
            public ExtraIds Id { get; set; }
            public Dictionary<string, Rule> Files { get; set; }
            public Dictionary<string, Rule[]> Launch { get; set; }
        }

        private class SteamId { public string Id { get; set; } }
        private class ExtraIds { public string[] SteamExtra { get; set; } }
        private class Rule
        {
            public string[] Tags { get; set; }
            public Condition[] When { get; set; }
            public bool MatchesWindowsSteam => When == null || When.Any(c =>
                (c.Os is null or "windows") && (c.Store is null or "steam"));
        }

        private class Condition
        {
            public string Os { get; set; }
            public string Store { get; set; }
        }
    }
}
