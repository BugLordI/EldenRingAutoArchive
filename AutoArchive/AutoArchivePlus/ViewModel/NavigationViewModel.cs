/*
 * Copyright (c) 2023-2026 BugZhang(BugLordl). All rights reserved.
 * Licensed under the Apache License(Version 2.0). See LICENSE file in the project root for full license information.
 * Version: v1.0.0
 * Author:  BugZhang(BugLordl)
 * Url:     https://github.com/BugLordI/EldenRingAutoArchive
 */
using AutoArchivePlus.Command;
using AutoArchivePlus.Forms;
using AutoArchivePlus.Language;
using AutoArchivePlus.Model;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace AutoArchivePlus.ViewModel
{
    public class NavigationViewModel : BaseViewModel
    {
        private ObservableCollection<Project> projects;

        public NavigationViewModel()
        {
            projects = new ObservableCollection<Project>
            {
                new Project
                {
                    Name = LanguageManager.Instance["GameLibrary"],
                    ImageLocation="pack://application:,,,/Resources/img/home.png",
                    IsSelect = true,
                    Id=Constant.HOME_PAGE_ID
                }
            };
            RunningProjectsManager.OnRunningSubscribe(OnRunningProject);
            RunningProjectsManager.OnChangedSubscribe(SelectProject);
            RunningProjectsManager.OnStopSubscribe(OnProjectClosed);
        }

        #region Propertites

        public ObservableCollection<Project> Projects
        {
            get => projects;
            set
            {
                projects = value;
                OnPropertyChanged();
            }
        }

        #endregion

        #region Commands

        public ICommand ItemClicked => new ControlCommand(obj =>
        {
            if (obj is Project project)
            {
                RunningProjectsManager.ChangeProject(project);
            }
        });

        public ICommand ClosePeoject => new ControlCommand(obj =>
        {
            if (obj is Project project)
            {
                RunningProjectsManager.Remove(project);
            }
        });

        public ICommand Setting => new ControlCommand(obj =>
        {
            AppSettingForm appSettingForm = new AppSettingForm();
            appSettingForm.Owner = App.GetMainWindow();
            appSettingForm.ShowDialog();
        });

        #endregion

        private void OnProjectClosed(Project project)
        {
            Projects.Remove(project);
            if (project.IsSelect)
            {
                project.IsSelect = false;
                RunningProjectsManager.ChangeProject(Projects[^1]);
            }
        }

        private void OnRunningProject(Project project)
        {
            Projects.Add(project);
            SelectProject(project);
        }

        private void SelectProject(Project project)
        {
            foreach (var item in Projects)
            {
                item.IsSelect = item.Id == project.Id;
            }
        }
    }
}
