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

        public void DeleteProject(string projectId)
        {
            using var transaction = Database.BeginTransaction();
            Backups.Where(backup => backup.ProjectId == projectId).ExecuteDelete();
            Projects.Where(project => project.Id == projectId).ExecuteDelete();
            transaction.Commit();
        }
    }
}
