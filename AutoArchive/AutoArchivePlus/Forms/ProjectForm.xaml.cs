/*
 * Copyright (c) 2023-2026 BugZhang(BugLordl). All rights reserved.
 * Licensed under the Apache License(Version 2.0). See LICENSE file in the project root for full license information.
 * Version: v1.0.0
 * Author:  BugZhang(BugLordl)
 * Url:     https://github.com/BugLordI/EldenRingAutoArchive
 */
using AutoArchivePlus.Language;
using AutoArchivePlus.Mapper;
using AutoArchivePlus.Model;
using SteamTool;
using System;
using System.Windows;

namespace AutoArchivePlus.Forms
{
    /// <summary>
    /// ProjectForm.xaml 的交互逻辑
    /// </summary>
    public partial class ProjectForm : Window
    {
        public bool dataHasChanged;

        public Project Project { get; internal set; }

        public ProjectForm()
        {
            InitializeComponent();
        }

        public new bool ShowDialog()
        {
            base.ShowDialog();
            return dataHasChanged;
        }

        private void projectForm_Loaded(object sender, RoutedEventArgs e)
        {
            if (Project != null)
            {
                titleBar.Title = LanguageManager.Instance["EditProject"];
                dc.GameName = Project.Name;
                dc.GameInstallPath = Project.InstallPath;
                using var db = new DBContext();
                dc.SelectedSave = new SaveLocation(Project.ArchivePath, db.GetSavePatterns(Project.Id));
                dc.GameBackupPath = Project.BackupPath;
            }
            if (String.IsNullOrEmpty(dc.GameBackupPath))
            {
                dc.GameBackupPath = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AutoArchive");
            }
            gameName.SelectionChanged += (_, _) => dc.ProjectSeletionChanged.Execute(gameName.SelectedItem);
            gameName.Focus();
        }
    }
}
