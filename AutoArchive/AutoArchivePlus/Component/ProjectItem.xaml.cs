/*
 * Copyright (c) 2023-2026 BugZhang(BugLordl). All rights reserved.
 * Licensed under the Apache License(Version 2.0). See LICENSE file in the project root for full license information.
 * Version: v1.0.0
 * Author:  BugZhang(BugLordl)
 * Url:     https://github.com/BugLordI/EldenRingAutoArchive
 */
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Controls.Primitives;

namespace AutoArchivePlus.Component
{
    /// <summary>
    /// ProjectItem.xaml 的交互逻辑
    /// </summary>
    public partial class ProjectItem : UserControl
    {
        #region properties

        public static readonly DependencyProperty projectTitleProperty;
        public static readonly DependencyProperty projectBackupLocationProperty;
        public static readonly DependencyProperty projectIconProperty;
        public static readonly DependencyProperty selectedCommandProperty;
        // context menu
        public static readonly DependencyProperty openInstallPathCommandProperty;
        public static readonly DependencyProperty openArchivePathCommandProperty;
        public static readonly DependencyProperty openBackupPathCommandProperty;
        public static readonly DependencyProperty deleteCommandProperty;
        public static readonly DependencyProperty editCommandProperty;

        #endregion

        public static readonly DependencyProperty ClickedProperty = DependencyProperty.Register(nameof(Clicked), typeof(bool), typeof(ProjectItem));
        public static readonly DependencyProperty OpenCommandProperty = DependencyProperty.Register(nameof(OpenCommand), typeof(ICommand), typeof(ProjectItem));

        static ProjectItem()
        {
            projectTitleProperty = DependencyProperty.Register("ProjectTitle", typeof(string), typeof(ProjectItem));
            projectBackupLocationProperty = DependencyProperty.Register("ProjectBackupLocation", typeof(string), typeof(ProjectItem));
            projectIconProperty = DependencyProperty.Register("ProjectIconLocation", typeof(ImageSource), typeof(ProjectItem));
            selectedCommandProperty = DependencyProperty.Register("SelectedCommand", typeof(ICommand), typeof(ProjectItem));
            // context menu
            openInstallPathCommandProperty = DependencyProperty.Register("OpenInstallPathCommand", typeof(ICommand), typeof(ProjectItem));
            openArchivePathCommandProperty = DependencyProperty.Register("OpenArchivePathCommand", typeof(ICommand), typeof(ProjectItem));
            openBackupPathCommandProperty = DependencyProperty.Register("OpenBackupPathCommand", typeof(ICommand), typeof(ProjectItem));
            deleteCommandProperty = DependencyProperty.Register("DeleteCommand", typeof(ICommand), typeof(ProjectItem));
            editCommandProperty = DependencyProperty.Register("EditCommand", typeof(ICommand), typeof(ProjectItem));
        }

        public ProjectItem()
        {
            InitializeComponent();
        }

        private void self_Loaded(object sender, RoutedEventArgs e)
        {
            deleteMenu.Command = DeleteCommand;
            deleteMenu.CommandParameter = this.DataContext;
            openBackupMenu.Command = OpenBackupPathCommand;
            openBackupMenu.CommandParameter = this.DataContext;
            openArchivMenu.Command = OpenArchivePathCommand;
            openArchivMenu.CommandParameter = this.DataContext;
            openProgramMenu.Command = OpenInstallPathCommand;
            openProgramMenu.CommandParameter = this.DataContext;
            editMenu.Command = EditCommand;
            editMenu.CommandParameter = this.DataContext;
        }

        #region properties

        public string ProjectTitle
        {
            get
            {
                return (string)GetValue(projectTitleProperty);
            }
            set
            {
                SetValue(projectTitleProperty, value);
            }
        }

        public string ProjectBackupLocation
        {
            get
            {
                return (string)GetValue(projectBackupLocationProperty);
            }
            set
            {
                SetValue(projectBackupLocationProperty, value);
            }
        }

        public ImageSource ProjectIconLocation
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

        public ICommand SelectedCommand
        {
            get
            {
                return (ICommand)GetValue(selectedCommandProperty);
            }
            set
            {
                SetValue(selectedCommandProperty, value);
            }
        }

        public bool Clicked
        {
            get => (bool)GetValue(ClickedProperty);
            set => SetValue(ClickedProperty, value);
        }

        public ICommand OpenCommand
        {
            get => (ICommand)GetValue(OpenCommandProperty);
            set => SetValue(OpenCommandProperty, value);
        }

        public ICommand OpenInstallPathCommand
        {
            get
            {
                return (ICommand)GetValue(openInstallPathCommandProperty);
            }
            set
            {
                SetValue(openInstallPathCommandProperty, value);
            }
        }

        public ICommand OpenArchivePathCommand
        {
            get
            {
                return (ICommand)GetValue(openArchivePathCommandProperty);
            }
            set
            {
                SetValue(openArchivePathCommandProperty, value);
            }
        }

        public ICommand OpenBackupPathCommand
        {
            get
            {
                return (ICommand)GetValue(openBackupPathCommandProperty);
            }
            set
            {
                SetValue(openBackupPathCommandProperty, value);
            }
        }

        public ICommand DeleteCommand
        {
            get
            {
                return (ICommand)GetValue(deleteCommandProperty);
            }
            set
            {
                SetValue(deleteCommandProperty, value);
            }
        }

        public ICommand EditCommand
        {
            get
            {
                return (ICommand)GetValue(editCommandProperty);
            }
            set
            {
                SetValue(editCommandProperty, value);
            }
        }

        #endregion

        #region events

        private void self_MouseDown(object sender, MouseButtonEventArgs e)
        {
            Focus();
            SelectProject(e.ClickCount == 2);
        }

        private void self_KeyDown(object sender, KeyEventArgs e)
        {
            if (IsKeyboardFocused && e.Key is Key.Enter or Key.Space)
            {
                SelectProject(e.Key == Key.Enter);
                e.Handled = true;
            }
        }

        private void SelectProject(bool open)
        {
            Clicked = open || !Clicked;
            SelectedCommand.Execute(this);
            if (open)
            {
                OpenCommand.Execute(null);
            }
        }

        private void More_Click(object sender, RoutedEventArgs e)
        {
            ContextMenu.PlacementTarget = (Button)sender;
            ContextMenu.Placement = PlacementMode.Bottom;
            ContextMenu.IsOpen = true;
        }

        #endregion
    }
}
