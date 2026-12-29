/*
 * Copyright (c) 2023-2026 BugZhang(BugLordl). All rights reserved.
 * Licensed under the Apache License(Version 2.0). See LICENSE file in the project root for full license information.
 * Version: v1.0.0
 * Author:  BugZhang(BugLordl)
 * Url:     https://github.com/BugLordI/EldenRingAutoArchive
 */
using AutoArchivePlus.Language;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace AutoArchivePlus.Forms
{
    internal partial class ConfirmDialog : Window
    {
        private ConfirmDialog(string actionKey, string message, bool destructive)
        {
            InitializeComponent();
            Title = LanguageManager.Instance[actionKey];
            description.Text = message;
            glyph.Data = TryFindResource($"Action.{actionKey}") as Geometry ?? glyph.Data;
            if (destructive)
            {
                emblem.Background = (Brush)FindResource("DangerTint");
                glyph.Stroke = confirmButton.Background = (Brush)FindResource("DangerInk");
            }
        }

        public static bool Ask(string actionKey, string message, bool destructive = false)
        {
            var dialog = new ConfirmDialog(actionKey, message, destructive)
            {
                Owner = Application.Current.Windows.OfType<Window>().FirstOrDefault(window => window.IsActive) ?? App.GetMainWindow()
            };
            return dialog.ShowDialog() == true;
        }

        private void Confirm_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
        }
    }
}
