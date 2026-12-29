/*
 * Copyright (c) 2023-2026 BugZhang(BugLordl). All rights reserved.
 * Licensed under the Apache License(Version 2.0). See LICENSE file in the project root for full license information.
 * Version: v1.0.0
 * Author:  BugZhang(BugLordl)
 * Url:     https://github.com/BugLordI/EldenRingAutoArchive
 */
using AutoArchive.DataBase;
using AutoArchivePlus.WindowTools;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Windows.Media;

namespace AutoArchivePlus.Model
{
    [Table("Projects")]
    public class Project : BaseEntity
    {
        private String name;
        private String installPath;
        private String archivePath;
        private String backupPath;
        private String imageLocation;
        private ImageSource icon;
        private List<Backup> backups;
        private bool isSelect;

        public String Name
        {
            get => name;
            set
            {
                name = value;
                if (icon is DrawingImage)
                {
                    icon = null;
                    OnPropertyChanged(nameof(Ico));
                }
                OnPropertyChanged();
            }
        }
        public String ArchivePath { get => archivePath; set { archivePath = value; OnPropertyChanged(); } }
        public String BackupPath { get => backupPath; set { backupPath = value; OnPropertyChanged(); } }
        public String InstallPath { get => installPath; set => installPath = value; }
        public List<Backup> Backups { get => backups; set => backups = value; }
        public string ImageLocation
        {
            get => imageLocation;
            set
            {
                imageLocation = value;
                icon = null;
                OnPropertyChanged(nameof(Ico));
            }
        }

        [NotMapped]
        public ImageSource Ico => icon ??= ProjectIcon.ForGame(ImageLocation, Name);

        [NotMapped]
        public bool IsSelect
        {
            get
            {
                return isSelect;
            }
            set
            {
                isSelect = value;
                OnPropertyChanged();
            }
        }
    }
}
