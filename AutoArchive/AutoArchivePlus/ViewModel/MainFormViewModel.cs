/*
 * Copyright (c) 2023-2026 BugZhang(BugLordl). All rights reserved.
 * Licensed under the Apache License(Version 2.0). See LICENSE file in the project root for full license information.
 * Version: v1.0.0
 * Author:  BugZhang(BugLordl)
 * Url:     https://github.com/BugLordI/EldenRingAutoArchive
 */
using AutoArchive.Tools;
using AutoArchivePlus.Command;
using AutoArchivePlus.Common;
using AutoArchivePlus.Forms;
using AutoArchivePlus.Language;
using AutoArchivePlus.Mapper;
using AutoArchivePlus.Model;
using Microsoft.EntityFrameworkCore;
using SteamTool;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Tools;

namespace AutoArchivePlus.ViewModel
{
    public class MainFormViewModel : BaseViewModel
    {
        private bool showProjectInfo;

        private bool showHomePage = true;

        private string mainFormTitle;

        private Project currentProject;

        private ObservableCollection<Object> backups;

        public MainFormViewModel()
        {
            RunningProjectsManager.OnRunningSubscribe(OnChangedProject);
            RunningProjectsManager.OnChangedSubscribe(OnChangedProject);
            MainFormTitle = LanguageManager.Instance["MainFormTitle"];
        }

        #region Propertites

        public bool ShowProjectInfo
        {
            get
            {
                return showProjectInfo;
            }
            set
            {
                showProjectInfo = value;
                showHomePage = !value;
                OnPropertyChanged("ShowHomePage");
                OnPropertyChanged();
            }
        }

        public bool ShowHomePage
        {
            get
            {
                return showHomePage;
            }
            set
            {
                showHomePage = value;
                showProjectInfo = !value;
                OnPropertyChanged();
            }
        }

        public Project CurrentProject
        {
            get => currentProject;
            set
            {
                currentProject = value;
                OnPropertyChanged();
            }
        }

        public ObservableCollection<Object> Backups
        {
            get => backups;
            set
            {
                backups = value;
                OnPropertyChanged();
            }
        }

        public string MainFormTitle
        {
            get => mainFormTitle;
            set
            {
                mainFormTitle = value;
                OnPropertyChanged();
            }
        }

        #endregion

        #region Commands

        public ICommand BackupCommand => new ControlCommand(obj =>
        {
            if (CurrentProject == null)
            {
                return;
            }

            DateTime now = DateTime.Now;
            string destination = GetBackupDirectory(CurrentProject, now);
            if (FileUtil.IsInsideSaveFolder(CurrentProject.ArchivePath, destination))
            {
                App.GlobalMessage(LanguageManager.Instance["BackupInsideSaveTip"], MessageTypeEnum.ERROR);
                return;
            }
            using DBContext dbContext = new();
            var patterns = dbContext.GetSavePatterns(CurrentProject.Id);
            var files = patterns == null ? null : new SaveLocation(CurrentProject.ArchivePath, patterns).GetFiles();
            if (!FileUtil.copyDirectory(CurrentProject.ArchivePath, destination, files: files))
            {
                App.GlobalMessage(LanguageManager.Instance["BackupFailedTip"], MessageTypeEnum.ERROR);
                return;
            }
            dbContext.Backups.Add(new Backup
            {
                Id = Guid.NewGuid().ToString(),
                Path = destination,
                Remark = obj as string,
                ProjectId = CurrentProject.Id,
                DateTimeStamp = DateUtil.toUnixTimestamp(now)
            });
            dbContext.SaveChanges();
            readBackups(CurrentProject.Id);
            App.GlobalMessage(LanguageManager.Instance["BackupSaved"]);
        });

        public ICommand RecoverCommand => new ControlCommand(obj =>
        {
            if (obj is Backup backup)
            {
                if (ConfirmDialog.Ask("RestoreBackup", FormatBackupPrompt("ArchiveRecoverTip", backup), true))
                {
                    if (FileUtil.copyDirectory(backup.Path, CurrentProject.ArchivePath))
                    {
                        App.GlobalMessage(LanguageManager.Instance["ArchiveRecoverSuccessTip"]);
                    }
                    else
                    {
                        App.GlobalMessage(LanguageManager.Instance["ArchiveRecoverFailedTip"], MessageTypeEnum.ERROR);
                    }
                }
            }
        });

        public ICommand OpenBackupPathCommand => new ControlCommand(obj =>
        {
            if (obj is Backup backup)
            {
                OS.OpenAndSelect(backup.Path);
            }
        });

        public ICommand DeleteBackupCommand => new ControlCommand(obj =>
        {
            if (obj is Backup backup)
            {
                if (ConfirmDialog.Ask("DeleteBackup", FormatBackupPrompt("DeleteBackupTip", backup), true))
                {
                    DirectoryInfo dir = new DirectoryInfo(backup.Path);
                    if (dir.Exists)
                    {
                        dir.Delete(true);
                    }
                    using DBContext dbContext = new();
                    dbContext.Backups.Remove(backup);
                    dbContext.SaveChanges();
                    App.GlobalMessage(LanguageManager.Instance["DeleteBackupSuccessTip"]);
                    readBackups(CurrentProject.Id);
                }
            }
        });
        #endregion

        #region private Methods

        private static string FormatBackupPrompt(string key, Backup backup)
        {
            string label = DateUtil.getDateTime(backup.DateTimeStamp).ToString("yyyy-MM-dd HH:mm:ss");
            if (!string.IsNullOrWhiteSpace(backup.Remark))
            {
                label += " · " + backup.Remark;
            }
            return string.Format(LanguageManager.Instance[key], label);
        }

        private static string GetBackupDirectory(Project project, DateTime now)
        {
            string path = Path.Combine(project.BackupPath, FileUtil.SanitizePath(project.Name), now.ToString("yyyyMMddHHmmss"));
            string destination = path;
            for (int i = 2; Directory.Exists(destination); i++)
            {
                destination = $"{path}-{i}";
            }
            return destination;
        }

        private void OnChangedProject(Project project)
        {
            ShowProjectInfo = project.Id != Constant.HOME_PAGE_ID;
            CurrentProject = ShowProjectInfo ? project : null;
            MainFormTitle = LanguageManager.Instance["MainFormTitle"];
            if (ShowProjectInfo)
            {
                MainFormTitle += $"  ·  {project.Name}";
            }
            readBackups(project.Id);
        }

        private void readBackups(string id)
        {
            if (id == Constant.HOME_PAGE_ID)
            {
                Backups = null;
                return;
            }

            using DBContext dbContext = new();
            var history = dbContext.Backups.AsNoTracking()
                .Where(backup => backup.ProjectId == id)
                .OrderByDescending(backup => backup.DateTimeStamp)
                .ThenByDescending(backup => backup.Path);
            Backups = new ObservableCollection<Object>(history);
        }

        #endregion
    }
}
