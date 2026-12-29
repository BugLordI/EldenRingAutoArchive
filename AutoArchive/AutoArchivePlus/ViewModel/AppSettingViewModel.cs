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
using AutoArchivePlus.Mapper;
using AutoArchivePlus.Model;
using AutoUpdaterDotNET;
using KeyboardTool;
using KeyboardTool.Enums;
using Newtonsoft.Json;
using System;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Tools;

namespace AutoArchivePlus.ViewModel
{
    public class AppSettingViewModel : BaseViewModel
    {

        private AppConfig appSetting;

        private bool isEnable;

        private String hookId;

        static AppSettingViewModel()
        {
            AutoUpdater.RunUpdateAsAdmin = false;
            AutoUpdater.OpenDownloadPage = false;
            AutoUpdater.ShowSkipButton = true;
            AutoUpdater.ShowRemindLaterButton = true;
            AutoUpdater.LetUserSelectRemindLater = true;
            AutoUpdater.Synchronous = false;
            AutoUpdater.UpdateMode = Mode.ForcedDownload;
            AutoUpdater.CheckForUpdateEvent += OnUpdateChecked;
        }

        public AppSettingViewModel()
        {
            AppSetting = App.AppSetting.DeepCopyByBinary();
            if (AppSetting.QuickBackupKeyCode == (int)KeysEnum.NONE)
            {
                AppSetting.QuickBackupKeyString = null;
            }
            else
            {
                var key = (KeysEnum)AppSetting.QuickBackupKeyCode;
                var modifier = (ModifierKeysEnum)AppSetting.QuickBackupModifierKeyCode;
                AppSetting.QuickBackupKeyString = modifier == ModifierKeysEnum.NONE ? key.ToString() : $"{modifier}+{key}";
            }
            AppSetting.PropertyChanged += AppSetting_PropertyChanged;
        }

        private void AppSetting_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            IsEnable = !AppSetting.Equals(App.AppSetting);
        }

        public AppConfig AppSetting
        {
            get
            {
                return appSetting;
            }
            set
            {
                appSetting = value;
                OnPropertyChanged();
            }
        }

        public bool IsEnable
        {
            get
            {
                return isEnable;
            }
            private set
            {
                isEnable = value;
                OnPropertyChanged();
            }
        }

        public ICommand SaveSettings => new ControlCommand(obj =>
        {
            using DBContext dbContext = new();
            Config config = dbContext.Configs.FirstOrDefault(e => e.Type == Constant.APP_CONFIG_TYPE);
            if (String.IsNullOrEmpty(AppSetting.QuickBackupKeyString))
            {
                AppSetting.EnableQuickBackup = false;
                AppSetting.QuickBackupKeyCode = (int)KeysEnum.NONE;
                AppSetting.QuickBackupModifierKeyCode = (int)ModifierKeysEnum.NONE;
                AppSetting.QuickBackupKeyString = null;
            }
            if (config == null)
            {
                AppSetting.EnableQuickBackup = true;
                AppSetting.QuickBackupKeyCode = (int)KeysEnum.F12;
                AppSetting.QuickBackupKeyString = KeysEnum.F12.ToString();
                config = new Config()
                {
                    Id = Guid.NewGuid().ToString(),
                    Type = Constant.APP_CONFIG_TYPE
                };
                dbContext.Configs.Add(config);
            }
            config.Content = JsonConvert.SerializeObject(AppSetting);
            dbContext.SaveChanges();
            IsEnable = false;
            if (ConfirmDialog.Ask("Restart", LanguageManager.Instance["SettingRestartTip"]))
            {
                Process.Start(Process.GetCurrentProcess().MainModule.FileName);
                Application.Current.Shutdown();
            }
        });

        public Version AppVersion => typeof(App).Assembly.GetName().Version;

        public ICommand VersionClicked => new ControlCommand(_ =>
        {
            String url = App.ConfigReader["UpdateUrl"];
            if (url != null)
            {
                try
                {
                    AutoUpdater.Start(url);
                }
                catch
                {
                    MessageBox.Show(
                                   LanguageManager.Instance["UpdateCheckFail"],
                                   LanguageManager.Instance["UpdateCheck"],
                                   MessageBoxButton.OK,
                                   MessageBoxImage.Information
                               );
                    // 出错时回退到打开版本列表 URL
                    string fallbackUrl = App.ConfigReader["AppVersionListUrl"];
                    if (!string.IsNullOrEmpty(fallbackUrl))
                    {
                        try
                        {
                            Process.Start(new ProcessStartInfo
                            {
                                FileName = fallbackUrl,
                                UseShellExecute = true
                            });
                        }
                        catch { }
                    }
                }
            }
        });

        private static void OnUpdateChecked(UpdateInfoEventArgs args)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                if (args.Error != null)
                {
                    MessageBox.Show(args.Error.Message, LanguageManager.Instance["UnexpectedErrorTip"],
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
                else if (args.IsUpdateAvailable)
                {
                    AutoUpdater.ShowUpdateForm(args);
                }
                else
                {
                    MessageBox.Show(LanguageManager.Instance["NoUpdatesAvailable"], LanguageManager.Instance["UpdateCheck"],
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            });
        }

        public ICommand SetShortcutKey => new ControlCommand(o =>
        {
            hookId ??= KeyboardFactory.OnKeyPressed(o =>
                {
                    KeysEvent keysEvent = o as KeysEvent;
                    if (keysEvent.Key is KeysEnum.TAB or KeysEnum.ESCAPE)
                    {
                        return;
                    }
                    if (keysEvent.KeysAction is KeysActionEnum.KEYDOWN or KeysActionEnum.WM_SYSKEYDOWN)
                    {
                        AppSetting.QuickBackupKeyString = keysEvent.Key.ToString();
                        AppSetting.QuickBackupKeyCode = (int)keysEvent.Key;
                        if (keysEvent.ModifierKey != ModifierKeysEnum.NONE)
                        {
                            AppSetting.QuickBackupKeyString = $"{keysEvent.ModifierKey}+{keysEvent.Key}";
                        }
                        AppSetting.QuickBackupModifierKeyCode = (int)keysEvent.ModifierKey;
                    }
                });
        });

        public ICommand RemoveShortcutKey => new ControlCommand(_ =>
        {
            KeyboardFactory.UnRegisterKey(hookId);
            hookId = null;
        });

    }
}
