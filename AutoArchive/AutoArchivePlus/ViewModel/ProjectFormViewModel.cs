/*
 * Copyright (c) 2023-2026 BugZhang(BugLordl). All rights reserved.
 * Licensed under the Apache License(Version 2.0). See LICENSE file in the project root for full license information.
 * Version: v1.0.0
 * Author:  BugZhang(BugLordl)
 * Url:     https://github.com/BugLordI/EldenRingAutoArchive
 */
using AutoArchive.Tools;
using AutoArchivePlus.Command;
using AutoArchivePlus.Forms;
using AutoArchivePlus.Language;
using AutoArchivePlus.Mapper;
using AutoArchivePlus.Model;
using AutoArchivePlus.WindowTools;
using SteamTool;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Tools;

namespace AutoArchivePlus.ViewModel
{
    internal class ProjectFormViewModel : BaseViewModel
    {
        private String gameName;

        private String gameNameErrorTip;

        private String gameInstallPath;

        private String gameInstallPathErrorTip;

        private String gameArchivePath;

        private String gameArchivePathErrorTip;

        private String gameBackupPath;
        private string gameBackupPathErrorTip;

        private ObservableCollection<String> dataList;

        private SteamAppInfo selected;
        private SaveLocation[] candidates = [];
        private SaveLocation selectedSave;
        private string detectionMessage;
        private bool isUpdating;

        public ProjectFormViewModel()
        {
            DataList = new ObservableCollection<String>(App.InstalledApps.Select(e=>e.Name));
        }

        #region Commands

        public ICommand SaveProject => new ControlCommand(_ =>
        {
            if (_ is not ProjectForm projectForm || !dataCheck())
            {
                return;
            }

            using DBContext dbContext = new();
            Project project = projectForm.Project;
            if (project != null)
            {
                dbContext.Projects.Attach(project);
            }
            else
            {
                project = new Project { Id = Guid.NewGuid().ToString() };
                dbContext.Projects.Add(project);
            }

            if (project.InstallPath != GameInstallPath || !File.Exists(project.ImageLocation))
            {
                project.ImageLocation = ProjectIcon.Extract(GameInstallPath, project.Id);
            }
            project.Name = GameName.Trim();
            project.InstallPath = GameInstallPath;
            project.ArchivePath = GameArchivePath;
            project.BackupPath = GameBackupPath;
            dbContext.SetSavePatterns(project.Id, SelectedSave?.Patterns);
            dbContext.SaveChanges();
            projectForm.Project = project;
            App.GlobalMessage(LanguageManager.Instance["DataSavedSuccess"]);
            projectForm.dataHasChanged = true;
            projectForm.Close();
        });

        public ICommand ProjectSeletionChanged => new ControlCommand(async selectedItem =>
        {
            GameNameErrorTip = null;
            selected = selectedItem is string name ? App.InstalledApps.FirstOrDefault(e => e.Name == name) : null;
            // 编辑显示名也会取消下拉选中，此时保留已填写的路径。
            if (selected == null)
            {
                DetectionMessage = null;
                return;
            }

            var app = selected;
            GameInstallPath = File.Exists(app.ExecutablePath) ? Path.GetFullPath(app.ExecutablePath) : null;
            Candidates = [];
            SelectedSave = Directory.Exists(app.ArchivePath) ? new SaveLocation(Path.GetFullPath(app.ArchivePath)) : null;
            var localFolder = GameArchivePath;
            if (GameInstallPath != null && localFolder != null)
            {
                DetectionMessage = LanguageManager.Instance["LocalGameMatch"];
                return;
            }

            DetectionMessage = LanguageManager.Instance["LookingUpSaves"];
            try
            {
                var match = await App.Manifest.FindAsync(app);
                // 下载期间可以切换游戏或手动填写路径。
                if (selected != app)
                {
                    return;
                }
                GameInstallPath ??= match.Executable;
                if (GameArchivePath != null)
                {
                    DetectionMessage = GameArchivePath == localFolder ? LanguageManager.Instance["LocalGameMatch"] : null;
                    return;
                }
                Candidates = match.Saves;
                if (Candidates.Length == 1)
                {
                    SelectedSave = Candidates[0];
                }
                DetectionMessage = LanguageManager.Instance[Candidates.Length switch
                {
                    0 => "NoSaveMatch",
                    1 => "ManifestMatch",
                    _ => "MultipleSaveMatches"
                }];
            }
            catch (Exception)
            {
                if (selected == app)
                {
                    DetectionMessage = LanguageManager.Instance["ManifestUnavailable"];
                }
            }
        });

        public ICommand RefreshManifest => new ControlCommand(async _ =>
        {
            IsUpdating = true;
            DetectionMessage = LanguageManager.Instance["UpdatingManifest"];
            try
            {
                await App.Manifest.LoadAsync(true);
                DetectionMessage = LanguageManager.Instance["ManifestUpdated"];
            }
            catch (Exception)
            {
                DetectionMessage = LanguageManager.Instance["ManifestUpdateFailed"];
            }
            finally
            {
                IsUpdating = false;
            }
        });

        public ICommand UpdateGameInfoLibary => new ControlCommand(async _ =>
        {
            if (!ConfirmDialog.Ask("UpdateGameInfoLibary", LanguageManager.Instance["UpdateGameInfoLiabaryTip"]))
            {
                return;
            }

            const string url = "https://raw.githubusercontent.com/BugLordI/EldenRingAutoArchive/master/AutoArchive/SteamTool/GamesSaveDirectory.json";
            try
            {
                Steam.SaveGameInfos(await NetWorkTool.GetWebPageContent(url));
            }
            catch (Exception)
            {
                MessageBox.Show(LanguageManager.Instance["GameInfoFailed"], LanguageManager.Instance["GameInfoTitle"],
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            if (ConfirmDialog.Ask("Restart", LanguageManager.Instance["GameInfoUpdated"]))
            {
                Process.Start(Environment.ProcessPath);
                Application.Current.Shutdown();
            }
        });

        public ICommand ChooseGamePath => new ControlCommand(obj =>
        {
            Window window = obj as Window;
            using var openFileDialog = new System.Windows.Forms.OpenFileDialog();
            openFileDialog.Filter = $"{LanguageManager.Instance["RunnableProgram"]}|*.exe";
            if (selected != null)
            {
                openFileDialog.InitialDirectory = new DirectoryInfo(selected.Installdir).FullName;
                openFileDialog.FileName = File.Exists(selected.ExecutablePath) ? Path.GetFileName(selected.ExecutablePath) : null;
            }
            var result = openFileDialog.ShowDialog(window.GetIWin32Window());
            if (result == System.Windows.Forms.DialogResult.OK)
            {
                GameInstallPath = openFileDialog.FileName;
            }
        });

        public ICommand ChooseArchivePath => new ControlCommand(obj =>
        {
            Window window = obj as Window;
            using var folderBrowser = new System.Windows.Forms.FolderBrowserDialog();
            folderBrowser.SelectedPath = GameArchivePath ?? selected?.ArchivePath ?? selected?.Installdir ?? string.Empty;
            var result = folderBrowser.ShowDialog(window.GetIWin32Window());
            if (result == System.Windows.Forms.DialogResult.OK)
            {
                Candidates = [];
                SelectedSave = new SaveLocation(folderBrowser.SelectedPath);
                DetectionMessage = null;
            }
        });

        public ICommand ChooseBackupPath => new ControlCommand(obj =>
        {
            Window window = obj as Window;
            using var folderBrowser = new System.Windows.Forms.FolderBrowserDialog();
            var result = folderBrowser.ShowDialog(window.GetIWin32Window());
            if (result == System.Windows.Forms.DialogResult.OK)
            {
                GameBackupPath = folderBrowser.SelectedPath;
            }
        });

        public ICommand TextChanged => new ControlCommand(obj =>
        {
            TextBox textBox = obj as TextBox;
            if (!String.IsNullOrEmpty(textBox.Text))
            {
                if (textBox.Name == "gameArchivePath")
                {
                    GameArchivePathErrorTip = String.Empty;
                }
                else if (textBox.Name == "gameInstallPath")
                {
                    GameInstallPathErrorTip = String.Empty;
                    if (!File.Exists(textBox.Text.Trim().Trim('"')))
                    {
                        GameInstallPathErrorTip = LanguageManager.Instance["GameInstallPathNotExistTip"];
                    }
                }
            }
        });


        public ICommand GameArchivePathHelp => new ControlCommand(_ =>
        {
            String url = App.ConfigReader["GameArchivePathHelpUrl"];
            if (url != null)
            {
                try
                {
                    Process.Start("explorer.exe", url);
                }
                catch { }
            }
        });

        public ICommand CloseWindow => new ControlCommand(_ =>
        {
            if (_ is ProjectForm projectForm)
            {
                projectForm.Close();
            }
        });

        #endregion

        private bool dataCheck()
        {
            bool result = true;
            if (string.IsNullOrWhiteSpace(gameName))
            {
                GameNameErrorTip = LanguageManager.Instance["ProjectNameCannotEmpty"];
                result = false;
            }
            gameInstallPath = gameInstallPath?.Trim().Trim('"');
            if (string.IsNullOrEmpty(gameInstallPath))
            {
                GameInstallPathErrorTip = LanguageManager.Instance["ProjectInstallPathCannotEmpty"];
                result = false;
            }
            if (string.IsNullOrWhiteSpace(gameArchivePath))
            {
                GameArchivePathErrorTip = LanguageManager.Instance["ChooseDataSourcePath"];
                result = false;
            }
            if (string.IsNullOrWhiteSpace(gameBackupPath))
            {
                GameBackupPathErrorTip = LanguageManager.Instance["ChooseBackupSavePath"];
                result = false;
            }
            else if (result && FileUtil.IsInsideSaveFolder(gameArchivePath, gameBackupPath))
            {
                GameBackupPathErrorTip = LanguageManager.Instance["BackupInsideSaveTip"];
                result = false;
            }
            return result;
        }

        #region Propertites

        public SaveLocation[] Candidates
        {
            get => candidates;
            private set
            {
                candidates = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(HasCandidates));
            }
        }

        public bool HasCandidates => Candidates.Length > 1;

        public SaveLocation SelectedSave
        {
            get => selectedSave;
            set
            {
                selectedSave = value;
                GameArchivePath = value?.Folder;
                GameArchivePathErrorTip = null;
                if (value != null && HasCandidates)
                {
                    DetectionMessage = LanguageManager.Instance["ManifestMatch"];
                }
                OnPropertyChanged();
                OnPropertyChanged(nameof(SaveScope));
            }
        }

        public string SaveScope => SelectedSave?.Patterns is { } patterns
            ? string.Format(LanguageManager.Instance["SaveFileScope"], string.Join(", ", patterns))
            : SelectedSave == null ? null : LanguageManager.Instance["SaveFolderScope"];

        public string DetectionMessage
        {
            get => detectionMessage;
            set
            {
                detectionMessage = value;
                OnPropertyChanged();
            }
        }

        public bool IsUpdating
        {
            get => isUpdating;
            set
            {
                isUpdating = value;
                OnPropertyChanged();
            }
        }

        public String GameName
        {
            get
            {
                return gameName;
            }
            set
            {
                gameName = value;
                GameNameErrorTip = null;
                OnPropertyChanged();
            }
        }

        public string GameInstallPath
        {
            get => gameInstallPath;
            set
            {
                gameInstallPath = value;
                OnPropertyChanged();
            }
        }

        public string GameArchivePath
        {
            get => gameArchivePath;
            set
            {
                gameArchivePath = value;
                GameBackupPathErrorTip = null;
                OnPropertyChanged();
            }
        }

        public string GameBackupPath
        {
            get => gameBackupPath;
            set
            {
                gameBackupPath = value;
                GameBackupPathErrorTip = null;
                OnPropertyChanged();
            }
        }

        public string GameBackupPathErrorTip
        {
            get => gameBackupPathErrorTip;
            set
            {
                gameBackupPathErrorTip = value;
                OnPropertyChanged();
            }
        }

        public ObservableCollection<String> DataList
        {
            get => dataList;
            set
            {
                dataList = value;
                OnPropertyChanged();
            }
        }

        public string GameArchivePathErrorTip
        {
            get => gameArchivePathErrorTip;
            set
            {
                gameArchivePathErrorTip = value;
                OnPropertyChanged();
            }
        }

        public string GameInstallPathErrorTip
        {
            get => gameInstallPathErrorTip;
            set
            {
                gameInstallPathErrorTip = value;
                OnPropertyChanged();
            }
        }

        public string GameNameErrorTip
        {
            get => gameNameErrorTip;
            set
            {
                gameNameErrorTip = value;
                OnPropertyChanged();
            }
        }
        #endregion
    }
}
