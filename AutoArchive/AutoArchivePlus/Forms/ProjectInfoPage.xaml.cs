/*
 * Copyright (c) 2023-2026 BugZhang(BugLordl). All rights reserved.
 * Licensed under the Apache License(Version 2.0). See LICENSE file in the project root for full license information.
 * Version: v1.0.0
 * Author:  BugZhang(BugLordl)
 * Url:     https://github.com/BugLordI/EldenRingAutoArchive
 */
using AutoArchivePlus.Language;
using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Tools;

namespace AutoArchivePlus.Forms
{
    /// <summary>
    /// ProjectInfoPage.xaml 的交互逻辑
    /// </summary>
    public partial class ProjectInfoPage : UserControl
    {
        #region properties

        public static readonly DependencyProperty projectIdProperty;
        public static readonly DependencyProperty projectNameProperty;
        public static readonly DependencyProperty backupPathProperty;
        public static readonly DependencyProperty archivePathProperty;
        public static readonly DependencyProperty projectIconProperty;
        public static readonly DependencyProperty backupsProperty;
        public static readonly DependencyProperty backupButtonCommandProperty;
        public static readonly DependencyProperty recoverButtonCommandProperty;
        public static readonly DependencyProperty openPathButtonCommandProperty;
        public static readonly DependencyProperty deleteButtonCommandProperty;
        #endregion

        private DispatcherTimer timer;

        private int timing = 0;

        private int taskInterval;

        static ProjectInfoPage()
        {
            projectIdProperty = DependencyProperty.Register("ProjectId", typeof(String), typeof(ProjectInfoPage));
            projectNameProperty = DependencyProperty.Register("ProjectName", typeof(String), typeof(ProjectInfoPage));
            backupPathProperty = DependencyProperty.Register("BackupPath", typeof(String), typeof(ProjectInfoPage));
            archivePathProperty = DependencyProperty.Register("ArchivePath", typeof(String), typeof(ProjectInfoPage));
            projectIconProperty = DependencyProperty.Register("ProjectIcon", typeof(ImageSource), typeof(ProjectInfoPage));
            backupsProperty= DependencyProperty.Register("Backups", typeof(ObservableCollection<Object>), typeof(ProjectInfoPage));
            backupButtonCommandProperty = DependencyProperty.Register("BackupButtonCommand", typeof(ICommand), typeof(ProjectInfoPage));
            recoverButtonCommandProperty = DependencyProperty.Register("RecoverButtonCommand", typeof(ICommand), typeof(ProjectInfoPage));
            openPathButtonCommandProperty = DependencyProperty.Register("OpenPathButtonCommand", typeof(ICommand), typeof(ProjectInfoPage));
            deleteButtonCommandProperty = DependencyProperty.Register("DeleteButtonCommand", typeof(ICommand), typeof(ProjectInfoPage));
        }

        public ProjectInfoPage()
        {
            InitializeComponent();
            timer = new DispatcherTimer();
            timer.Interval = new TimeSpan(0, 0, 1);
            timer.Tick += Timer_Tick;
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            timing++;
            if (timing == taskInterval)
            {
                timing = 0;
                BackupButtonCommand?.Execute(LanguageManager.Instance["AutoBackupRemark"]);
            }
            UpdateScheduleDisplay();
        }

        private void UpdateScheduleDisplay()
        {
            progress.Value = timing * 100.0 / taskInterval;
            int remaining = taskInterval - timing;
            countdown.Text = remaining < 3600
                ? $"{remaining / 60:00}:{remaining % 60:00}"
                : $"{remaining / 3600:00}:{remaining / 60 % 60:00}:{remaining % 60:00}";
        }

        #region properties

        public String ProjectId
        {
            get
            {
                return (String)GetValue(projectIdProperty);
            }
            set
            {
                SetValue(projectIdProperty, value);
            }
        }

        public String ProjectName
        {
            get
            {
                return (String)GetValue(projectNameProperty);
            }
            set
            {
                SetValue(projectNameProperty, value);
            }
        }

        public String BackupPath
        {
            get
            {
                return (String)GetValue(backupPathProperty);
            }
            set
            {
                SetValue(backupPathProperty, value);
            }
        }

        public String ArchivePath
        {
            get
            {
                return (String)GetValue(archivePathProperty);
            }
            set
            {
                SetValue(archivePathProperty, value);
            }
        }

        public ImageSource ProjectIcon
        {
            get
            {
                return (ImageSource)GetValue(projectIconProperty);
            }
            set
            {
                SetValue(projectIconProperty, value);
            }
        }

        public ObservableCollection<Object> Backups
        {
            get
            {
                return (ObservableCollection<Object>)GetValue(backupsProperty);
            }
            set
            {
                SetValue(backupsProperty, value);
            }
        }

        public ICommand BackupButtonCommand
        {
            get
            {
                return (ICommand)GetValue(backupButtonCommandProperty);
            }
            set
            {
                SetValue(backupButtonCommandProperty, value);
            }
        }

        public ICommand RecoverButtonCommand
        {
            get
            {
                return (ICommand)GetValue(recoverButtonCommandProperty);
            }
            set
            {
                SetValue(recoverButtonCommandProperty, value);
            }
        }

        public ICommand OpenPathButtonCommand
        {
            get
            {
                return (ICommand)GetValue(openPathButtonCommandProperty);
            }
            set
            {
                SetValue(openPathButtonCommandProperty, value);
            }
        }

        public ICommand DeleteButtonCommand
        {
            get
            {
                return (ICommand)GetValue(deleteButtonCommandProperty);
            }
            set
            {
                SetValue(deleteButtonCommandProperty, value);
            }
        }
        #endregion

        #region events

        private void openPath_Click(object sender, RoutedEventArgs e)
        {
            OS.OpenAndSelect((string)((Button)sender).Content);
        }

        private void scheduledTask_Checked(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(intervalText.Text, out taskInterval) || taskInterval <= 0)
            {
                intervalText.Text = "180";
                taskInterval = 180;
            }
            UpdateScheduleDisplay();
            timer.Start();
        }

        private void scheduledTask_UnChecked(object sender, RoutedEventArgs e)
        {
            timer.Stop();
            timing = 0;
            progress.Value = 0;
        }

        #endregion
    }
}
