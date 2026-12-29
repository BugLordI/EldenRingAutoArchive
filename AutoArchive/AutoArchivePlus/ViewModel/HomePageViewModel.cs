/*
 * Copyright (c) 2023-2026 BugZhang(BugLordl). All rights reserved.
 * Licensed under the Apache License(Version 2.0). See LICENSE file in the project root for full license information.
 * Version: v1.0.0
 * Author:  BugZhang(BugLordl)
 * Url:     https://github.com/BugLordI/EldenRingAutoArchive
 */
using AutoArchivePlus.Command;
using AutoArchivePlus.Common;
using AutoArchivePlus.Component;
using AutoArchivePlus.Forms;
using AutoArchivePlus.Language;
using AutoArchivePlus.Mapper;
using AutoArchivePlus.Model;
using AutoArchivePlus.WindowTools;
using Microsoft.EntityFrameworkCore;
using ProjectAutoManagement.Utils;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Tools;
using Window = System.Windows.Window;

namespace AutoArchivePlus.ViewModel
{
    internal class HomePageViewModel : BaseViewModel
    {
        private ObservableCollection<Project> projects;

        private ProjectItem selected;

        private bool startAndOpen = App.AppSetting.AutoCheckStartProgram;

        private bool isRunning;

        public HomePageViewModel()
        {
            initList();
            RunningProjectsManager.OnStopSubscribe(onProjectClosed);
        }

        private void initList()
        {
            using DBContext dbContext = new();
            Projects = new ObservableCollection<Project>(dbContext.Projects.AsNoTracking());
        }


        #region Propertites
        public BitmapImage GetUserPicture
        {
            get
            {
                OS.CreateUserTilePath();
                return ProjectIcon.Load(OS.GetCurrentUserPicturePath());
            }
        }

        public String GetUserName
        {
            get
            {
                return OS.GetCurrentUserName();
            }
        }

        public Project SelectedProject => selected?.Clicked == true ? selected.DataContext as Project : null;

        public bool OpenButtonIsEnabled => SelectedProject != null;

        public string GetGreeting
        {
            get
            {
                var now = DateTime.Now;
                var greetingStr = now.Hour switch
                {
                    int i when i >= 7 && i < 12 => "Morning",
                    int i when i >= 12 && i < 13 => "Noon",
                    int i when i >= 13 && i < 17 => "Afternoon",
                    int i when i >= 17 && i < 24 => "Evening",
                    _ => "Evening"
                };
                return LanguageManager.Instance[greetingStr];
            }
        }

        public ObservableCollection<Project> Projects
        {
            get => projects;
            set
            {
                projects = value;
                OnPropertyChanged();
            }
        }

        public bool StartAndOpen
        {
            get => startAndOpen;
            set
            {
                startAndOpen = value;
                OnPropertyChanged();
            }
        }

        public bool IsRunning
        {
            get => isRunning;
            set
            {
                isRunning = value;
                OnPropertyChanged();
            }
        }

        public String UserIconTip
        {
            get
            {
                String url = App.ConfigReader["ProjectUrl"];
                return url;
            }
        }

        #endregion

        #region commands

        public ICommand NewProject => new ControlCommand(obj =>
        {
            ProjectForm projectForm = new ProjectForm();
            projectForm.Owner = obj as Window;
            if (projectForm.ShowDialog())
            {
                Projects.Add(projectForm.Project);
            }
        });

        public ICommand ProjectSelected => new ControlCommand(obj =>
        {
            if (obj is ProjectItem projectItem)
            {
                if (selected != null && selected != projectItem)
                {
                    selected.Clicked = false;
                }
                selected = projectItem;
                OnPropertyChanged(nameof(SelectedProject));
                OnPropertyChanged(nameof(OpenButtonIsEnabled));
                IsRunning = selected.Clicked && RunningProjectsManager.IsRunning(SelectedProject);
            }
        });

        public ICommand OpenProject => new ControlCommand(obj =>
        {
            Project project = SelectedProject;
            if (project == null)
            {
                return;
            }
            if (IsRunning)
            {
                RunningProjectsManager.ChangeProject(project);
                return;
            }
            if (StartAndOpen)
            {
                Program.execute(project.InstallPath, onProgramExit, onExecuteError);
            }
            IsRunning = true;
            RunningProjectsManager.Add(project);
        });

        public ICommand DeleteProject => new ControlCommand(obj =>
        {
            if (obj is Project project)
            {
                string message = string.Format(LanguageManager.Instance["DeleteProjectTip"], project.Name);
                if (ConfirmDialog.Ask("DeleteGame", message, true))
                {
                    using DBContext dbContext = new();
                    dbContext.DeleteProject(project.Id);
                    if (selected?.DataContext == project)
                    {
                        selected = null;
                        OnPropertyChanged(nameof(SelectedProject));
                        OnPropertyChanged(nameof(OpenButtonIsEnabled));
                        IsRunning = false;
                    }
                    RunningProjectsManager.Remove(project);
                    Projects.Remove(project);
                    App.GlobalMessage(LanguageManager.Instance["DeleteSuccessTip"]);
                }
            }
        });

        public ICommand EditProject => new ControlCommand(obj =>
        {
            if (obj is Project project)
            {
                var projectForm = new ProjectForm
                {
                    Owner = App.GetMainWindow(),
                    Project = project
                };
                projectForm.ShowDialog();
            }
        });

        public ICommand OpenInstallPath => new ControlCommand(obj =>
        {
            if (obj is Project project)
            {
                OS.OpenAndSelect(project.InstallPath);
            }
        });

        public ICommand OpenArchivePath => new ControlCommand(obj =>
        {
            if (obj is Project project)
            {
                OS.OpenAndSelect(project.ArchivePath);
            }
        });

        public ICommand OpenBackupPath => new ControlCommand(obj =>
        {
            if (obj is Project project)
            {
                OS.OpenAndSelect(project.BackupPath);
            }
        });

        public ICommand UserIconClicked => new ControlCommand(_ =>
        {
            if (_ is MouseButtonEventArgs e)
            {
                if (e.ClickCount == 2)
                {
                    String url = App.ConfigReader["ProjectUrl"];
                    if (url != null)
                    {
                        try
                        {
                            Process.Start("explorer.exe", url);
                        }
                        catch { }
                    }
                }
            }
        });

        #endregion

        #region private methods

        private void onProgramExit(object sender, EventArgs args)
        {

        }

        private void onExecuteError(Exception e)
        {
            App.GlobalMessage(LanguageManager.Instance["GameOpenError"], MessageTypeEnum.ERROR);
        }

        private void onProjectClosed(Project project)
        {
            if (selected?.DataContext == project)
            {
                IsRunning = false;
            }
        }
        #endregion
    }
}
