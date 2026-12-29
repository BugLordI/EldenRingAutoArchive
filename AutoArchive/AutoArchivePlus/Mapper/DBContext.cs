/*
 * Copyright (c) 2023-2026 BugZhang(BugLordl). All rights reserved.
 * Licensed under the Apache License(Version 2.0). See LICENSE file in the project root for full license information.
 * Version: v1.0.0
 * Author:  BugZhang(BugLordl)
 * Url:     https://github.com/BugLordI/EldenRingAutoArchive
 */
using AutoArchive.DataBase;
using AutoArchivePlus.Model;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using System.Linq;

namespace AutoArchivePlus.Mapper
{
    public class DBContext : BaseContext
    {
        private static readonly string connectionString = App.ConfigReader["ConnectionStrings:DBConnection"] ?? "Data Source=save.db";

        protected override string ConnectionString => connectionString;

        public DbSet<Config> Configs { get; set; }
        public DbSet<Project> Projects { get; set; }
        public DbSet<Backup> Backups { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Project>()
                .HasMany(project => project.Backups)
                .WithOne()
                .HasForeignKey(backup => backup.ProjectId)
                .OnDelete(DeleteBehavior.Restrict);
        }

        public string[] GetSavePatterns(string projectId)
        {
            var content = Configs.Where(c => c.Type == Constant.SAVE_PATTERNS_TYPE && c.Id == projectId)
                .Select(c => c.Content).FirstOrDefault();
            return content == null ? null : JsonConvert.DeserializeObject<string[]>(content);
        }

        // 与游戏共用项目 ID，旧数据库中没有对应记录的游戏仍按整个目录备份。
        public void SetSavePatterns(string projectId, string[] patterns)
        {
            var config = Configs.FirstOrDefault(c => c.Type == Constant.SAVE_PATTERNS_TYPE && c.Id == projectId);
            if (patterns == null)
            {
                if (config != null)
                {
                    Configs.Remove(config);
                }
                return;
            }
            if (config == null)
            {
                config = new Config { Id = projectId, Type = Constant.SAVE_PATTERNS_TYPE };
                Configs.Add(config);
            }
            config.Content = JsonConvert.SerializeObject(patterns);
        }

        public void DeleteProject(string projectId)
        {
            using var transaction = Database.BeginTransaction();
            Configs.Where(c => c.Type == Constant.SAVE_PATTERNS_TYPE && c.Id == projectId).ExecuteDelete();
            Backups.Where(backup => backup.ProjectId == projectId).ExecuteDelete();
            Projects.Where(project => project.Id == projectId).ExecuteDelete();
            transaction.Commit();
        }
    }
}
