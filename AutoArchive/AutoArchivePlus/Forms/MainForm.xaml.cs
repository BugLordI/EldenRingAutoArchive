/*
 * Copyright (c) 2023-2026 BugZhang(BugLordl). All rights reserved.
 * Licensed under the Apache License(Version 2.0). See LICENSE file in the project root for full license information.
 * Version: v1.0.0
 * Author:  BugZhang(BugLordl)
 * Url:     https://github.com/BugLordI/EldenRingAutoArchive
 */
using AutoArchivePlus.Language;
using System;
using System.Windows;
using AutoArchivePlus.WindowTools;
using Window = System.Windows.Window;
using System.Windows.Threading;
using AutoArchivePlus.Common;
using System.Windows.Media.Effects;
using System.Windows.Media;
using KeyboardTool.Enums;
using KeyboardTool;
using System.Windows.Interop;

namespace AutoArchivePlus.Forms
{
    /// <summary>
    /// MainForm.xaml 的交互逻辑
    /// </summary>
    public partial class MainForm : Window
    {
        private const int WM_SETCURSOR = 0x20;
        private static String hookId = "QuickBackUp";
        private readonly DispatcherTimer messageTimer = new();

        public MainForm()
        {
            InitializeComponent();
            messageTimer.Tick += HideMessage;
            titleBar.MinimizeButtonToolTip = LanguageManager.Instance["MinimizeBtnName"];
            titleBar.MaximizeButtonToolTip = LanguageManager.Instance["MaximizeBtnName"];
            titleBar.CloseButtonToolTip = LanguageManager.Instance["CloseBtnName"];
        }

        public void Message(String message, MessageTypeEnum messageType = MessageTypeEnum.INFO)
        {
            Dispatcher.Invoke(() =>
            {
                messageTimer.Stop();
                (messageIcon.Text, messageIcon.Foreground) = messageType switch
                {
                    MessageTypeEnum.ERROR => ("\uEA39", Brushes.Firebrick),
                    MessageTypeEnum.WARNING => ("\uE7BA", Brushes.DarkGoldenrod),
                    _ => ("\uE73E", Brushes.SeaGreen)
                };
                messageText.Text = message;
                globalMessagePanel.Visibility = Visibility.Visible;
                messageTimer.Interval = TimeSpan.FromSeconds(messageType == MessageTypeEnum.ERROR ? 6 : 3);
                messageTimer.Start();
            });
        }

        private void HideMessage(object sender, EventArgs args)
        {
            messageTimer.Stop();
            globalMessagePanel.Visibility = Visibility.Collapsed;
        }

        private void mainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if(App.AppSetting.ShowEffectShadow)
            {
                shadow.Effect = new DropShadowEffect
                {
                    BlurRadius = 10,
                    Opacity = 0.24,
                    ShadowDepth = 1,
                    Color = Color.FromRgb(50, 50, 88)
                };
            }
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            HwndSource.FromHwnd(hwnd).AddHook(new HwndSourceHook(WndProc));
            if (App.AppSetting.EnableQuickBackup)
            {
                KeysEnum key = (KeysEnum)App.AppSetting.QuickBackupKeyCode;
                ModifierKeysEnum modifierKeys = (ModifierKeysEnum)App.AppSetting.QuickBackupModifierKeyCode;
                hookId = KeyListener.RegisterHotKey(key, onKeyDown, modifierKeys);
            }
        }

        IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_SETCURSOR)
            {
                if (lParam.ToInt32() == 0x202fffe || lParam.ToInt32() == 0x201fffe)
                {
                    foreach (Window child in this.OwnedWindows)
                    {
                        child.Blink();
                    }
                }
            }
            return IntPtr.Zero;
        }

        private void onKeyDown(Object sender, Object o)
        {
            KeysEvent keysEvent = (KeysEvent)sender;
            dc.BackupCommand.Execute(LanguageManager.Instance["QuickBackupRemark"]);
        }


        /// <summary>
        /// close window
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void titleBar_CloseButtonClick(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void mainWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (App.AppSetting.AlwaysAskWhenExits)
            {
                if (!ConfirmDialog.Ask("Exit", LanguageManager.Instance["CloseAppConfirmation"]))
                {
                    e.Cancel = true;
                    return;
                }
            }
            messageTimer.Stop();
            KeyListener.RemoveKeyListener(hookId);
        }

        private void grid_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            grid.Clip = new RectangleGeometry(new Rect(e.NewSize), 13, 13);
        }

        private void mainWindow_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            Window window = sender as Window;
            if (window.WindowState == WindowState.Maximized)
            {
                titleBar.MaximizeButtonToolTip = LanguageManager.Instance["RestoreBtnName"];
            }
            else
            {
                titleBar.MaximizeButtonToolTip = LanguageManager.Instance["MaximizeBtnName"];
            }
        }
    }
}
