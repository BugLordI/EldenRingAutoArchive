/*
 * Copyright (c) 2023-2026 BugZhang(BugLordl). All rights reserved.
 * Licensed under the Apache License(Version 2.0). See LICENSE file in the project root for full license information.
 * Version: v1.0.0
 * Author:  BugZhang(BugLordl)
 * Url:     https://github.com/BugLordI/EldenRingAutoArchive
 */
using AutoArchivePlus.ViewModel;
using System.Windows;

namespace AutoArchivePlus.Forms
{
    /// <summary>
    /// AppSettingForm.xaml 的交互逻辑
    /// </summary>
    public partial class AppSettingForm : Window
    {
        public AppSettingForm()
        {
            InitializeComponent();
        }

        private void ClearShortcut_Click(object sender, RoutedEventArgs e)
        {
            ((AppSettingViewModel)DataContext).AppSetting.QuickBackupKeyString = null;
            ShortcutKeyTB.Focus();
        }
    }
}
