#nullable enable

using Cysharp.Threading.Tasks;
using Deenote.Core;
using Deenote.Core.Project;
using Deenote.Library;
using Deenote.Library.Collections;
using Deenote.Library.Components;
using Deenote.CoreB.Localization;
using Deenote.UI.Dialogs;
using Deenote.UI.Dialogs.Elements;
using Deenote.UI.Views.Elements;
using Deenote.UIFramework.Controls;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Deenote.CoreB.Notification;
using Deenote.Systems;
using Deenote.Core.Unity;
using Deenote.Project;
using Deenote.EditorModels;
using Deenote.Editing;

namespace Deenote.UI.Views
{
    public sealed class MenuNavigationPageView : MonoBehaviour
    {
        private const int MaxRecentFilesCount = 5;

        [SerializeField] Button _newButton = default!;
        [SerializeField] Button _openButton = default!;
        [SerializeField] Button _saveButton = default!;
        [SerializeField] Button _saveAsButton = default!;
        [SerializeField] Collapsable _recentFilesCollapsable = default!;

        [SerializeField] Button _preferenceButton = default!;

        [SerializeField] Button _aboutDevelopersButton = default!;
        [SerializeField] Button _turorialsButton = default!;
        [SerializeField] Button _updateHistoryButton = default!;

        [SerializeField] Button _checkUpdateButton = default!;

        [Header("Prefabs")]
        [SerializeField] RecentFileListItem _recentFilePrefab = default!;
        private PooledObjectListView<RecentFileListItem> _recentFiles = default!;

        internal IEnumerable<string>? GetRecentFiles()
            => _recentFiles?.Select(item => item.FilePath);

        #region MessageBoxArgs

        private static readonly MessageBoxArgs _newProjectOnOpenMsgBoxArgs = new(
            LocalizableText.Localized("NewProject_MsgBox_Title"),
            LocalizableText.Localized("NewProjectOnOpen_MsgBox_Content"),
            LocalizableText.Localized("NewProjectOnOpen_MsgBox_Y"),
            LocalizableText.Localized("NewProjectOnOpen_MsgBox_N"));
        private static readonly MessageBoxArgs _newProjectOnUnsavedOpenMsgBoxArgs = new(
            LocalizableText.Localized("NewProject_MsgBox_Title"),
            LocalizableText.Localized("NewProjectOnUnsavedOpen_MsgBox_Content"),
            LocalizableText.Localized("NewProjectOnOpen_MsgBox_Y"),
            LocalizableText.Localized("NewProjectOnOpen_MsgBox_N"));

        private static readonly MessageBoxArgs _openProjOnOpenMsgBoxArgs = new(
            LocalizableText.Localized("OpenProject_MsgBox_Title"),
            LocalizableText.Localized("OpenProjectOnOpen_MsgBox_Content"),
            LocalizableText.Localized("OpenProjectOnOpen_MsgBox_Y"),
            LocalizableText.Localized("OpenProjectOnOpen_MsgBox_N"));
        private static readonly MessageBoxArgs _openProjOnUnsavedOpenMsgBoxArgs = new(
            LocalizableText.Localized("OpenProject_MsgBox_Title"),
            LocalizableText.Localized("OpenProjectOnUnsavedOpen_MsgBox_Content"),
            LocalizableText.Localized("OpenProjectOnOpen_MsgBox_Y"),
            LocalizableText.Localized("OpenProjectOnOpen_MsgBox_N"));

        private static readonly MessageBoxArgs _loadProjFailedMsgBoxArgs = new(
            LocalizableText.Localized("OpenProject_MsgBox_Title"),
            LocalizableText.Localized("LoadProjectFailed_MsgBox_Content"),
            LocalizableText.Localized("LoadProjectFailed_MsgBox_Y"),
            LocalizableText.Localized("LoadProjectFailed_MsgBox_N"));

        private static readonly MessageBoxArgs _saveProjDirExistsMsgBoxArgs = new(
            LocalizableText.Localized("SaveProject_MsgBox_Title"),
            LocalizableText.Localized("DirExists_MsgBox_Content"),
            LocalizableText.Localized("DirExists_MsgBox_Y"));

        private static readonly MessageBoxArgs _saveProjFileExistsMsgBoxArgs = new(
            LocalizableText.Localized("SaveProject_MsgBox_Title"),
            LocalizableText.Localized("FileExistsOverwrite_MsgBox_Content"),
            LocalizableText.Localized("FileExistsOverwrite_MsgBox_Y"),
            LocalizableText.Localized("FileExistsOverwrite_MsgBox_N"));

        private static readonly MessageBoxArgs _verUpdMsgBoxArgs = new(
            LocalizableText.Localized("NewVersion_MsgBox_Title"),
            LocalizableText.Localized("NewVersion_MsgBox_Content"),
            LocalizableText.Localized("NewVersion_MsgBox_2"),
            LocalizableText.Localized("NewVersion_MsgBox_1"),
            LocalizableText.Localized("NewVersion_MsgBox_N"));

        #endregion

        #region LocalizedTextKeys

        private const string OpenProjectFileExplorerTitleKey = "OpenProject_FileExplorer_Title";
        private const string OpenProjectLoadingStatusKey = "OpenProject_Status_Loading";
        private const string OpenProjectLoadedStatusKey = "OpenProject_Status_Loaded";
        private const string OpenProjectFailedStatusKey = "OpenProject_Status_LoadFailed";
        private const string SaveAsFileExplorerTitleKey = "SaveAsProject_FileExplorer_Title";
        private const string SaveProjectSavingStatusKey = "SaveProject_Status_Saving";
        private const string SaveProjectSavedStatusKey = "SaveProject_Status_Saved";

        private const string VersionCheckNoInternetToastKey = "Version_NoInternet_Toast";
        private const string VersionCheckUpdateToDateToastKey = "Version_UpToDate_Toast";
        private const string VersionCheckingStatusKey = "NewVersion_Status_Checking";

        #endregion

        private const float SaveStatusMessageDuration = 10f;

        private ProjectManager2 _projectManager;
        private EditingManager _editingManager;

        private void Awake()
        {
            _recentFiles = new(Deenote.Library.UnityUtils.CreateObjectPool(
                _recentFilePrefab, _recentFilesCollapsable.Content,
                item => item.OnInstantiate(this), defaultCapacity: 0, maxSize: MaxRecentFilesCount));
            _projectManager = App.ProjectManager;
            _editingManager = App.EditingManager;
        }

        private void Start()
        {
            if (MainWindow._configtmpRecentFiles is { } inits) {
                foreach (var file in inits) {
                    _recentFiles.Add(out var item);
                    item.Initialize(file);
                }
            }
            // Register
            {
                _newButton.Clicked += UniTaskUtils.Action(MenuCreateNewProjectAsync);
                _openButton.Clicked += UniTaskUtils.Action(MenuOpenProjectAsync);
                _saveButton.Clicked += () =>
                {
                    _ = MenuSaveProjectAsync();
                    MainSystem.SaveSystem.SaveConfigurations();
                };
                _saveAsButton.Clicked += () =>
                {
                    _ = MenuSaveProjectAsAsync();
                    MainSystem.SaveSystem.SaveConfigurations();
                };
                _preferenceButton.Clicked += () => MainWindow.DialogManager.PreferencesDialog.Open();

                // Abouts

                _aboutDevelopersButton.Clicked += () => MainWindow.DialogManager.AboutDialog.Open(AboutDialog.Page.Developers);
                _turorialsButton.Clicked += () => MainWindow.DialogManager.AboutDialog.Open(AboutDialog.Page.Tutorials);
                _updateHistoryButton.Clicked += () => MainWindow.DialogManager.AboutDialog.Open(AboutDialog.Page.UpdateHistory);

                _checkUpdateButton.Clicked += UniTask.Action(async () =>
                {
                    MainWindow.StatusBar.SetLocalizedStatusMessage(VersionCheckingStatusKey);

                    try {
                        var res = await App.Current.VersionManager.CheckUpdateAsync();
                        switch (res.Kind) {
                            case VersionManager.UpdateCheckResultKind.NoInternet:
                                _ = MainWindow.ToastManager.ShowLocalizedToastAsync(VersionCheckNoInternetToastKey, 3f);
                                break;
                            case VersionManager.UpdateCheckResultKind.UpToDate:
                                _ = MainWindow.ToastManager.ShowLocalizedToastAsync(VersionCheckUpdateToDateToastKey, 3f);
                                break;
                            case VersionManager.UpdateCheckResultKind.UpdateAvailable:
                                var clicked = await MainWindow.DialogManager.OpenMessageBoxAsync(_verUpdMsgBoxArgs, App.Current.VersionManager.CurrentVersion.ToString(), res.LatestVersion.ToString());
                                switch (clicked) {
                                    case 0: App.Current.VersionManager.OpenReleasePage(); break;
                                    case 1: App.Current.VersionManager.OpenDownloadPage(res.LatestVersion); break;
                                }
                                break;
                        }
                    } finally {
                        MainWindow.StatusBar.SetReadyStatusMessage();
                    }
                });

                _projectManager.RegisterPropertyChangedAndInvoke((s, e) =>
                {
                    if (e.Match(nameof(s.CurrentProject2))) {
                        bool active = s.CurrentProject2 is not null;
                        _saveButton.IsInteractable = active;
                        _saveAsButton.IsInteractable = active;
                    }
                    if (e.Match(nameof(s.IsProjectLoading))) {
                        bool active = !s.IsProjectLoading;
                        _newButton.IsInteractable = active;
                        _openButton.IsInteractable = active;
                    }
                }).UnregisterWhenGameObjectDestroyed(this);
            }
        }

        #region Notification Listener

        public async UniTask MenuCreateNewProjectAsync()
        {
            if (_projectManager.CurrentProject2 is not null) {
                var res = await MainWindow.DialogManager.OpenMessageBoxAsync(
                    _editingManager.OperationMemento.HasUnsavedChange
                        ? _newProjectOnUnsavedOpenMsgBoxArgs
                        : _newProjectOnOpenMsgBoxArgs);
                if (res != 0)
                    return;
            }
            var nresult = await MainWindow.DialogManager.NewProjectDialog.OpenCreateNewAsync();
            if (nresult is { } result) {
                _projectManager.OpenProjectModel(new ProjectEditorModel(result.Project, result.AudioClip));
            }
        }

        public async UniTask MenuOpenProjectAsync()
        {
            if (_projectManager.CurrentProject2 is not null) {
                var res = await MainWindow.DialogManager.OpenMessageBoxAsync(
                    _editingManager.OperationMemento.HasUnsavedChange
                        ? _openProjOnUnsavedOpenMsgBoxArgs
                        : _openProjOnOpenMsgBoxArgs);
                if (res != 0) return;
            }

        SelectFile:
            var feRes = await MainWindow.DialogManager.OpenFileExplorerSelectFileAsync(
                LocalizableText.Localized(OpenProjectFileExplorerTitleKey),
                MainSystem.Args.SupportLoadProjectFileExtensions);
            if (feRes.IsCancelled)
                return;

            MainWindow.StatusBar.SetLocalizedStatusMessage(OpenProjectLoadingStatusKey);
            _projectManager.UnloadCurrentProject();
            bool isLoaded = await _projectManager.OpenLoadProjectFileAsync(feRes.Path);
            if (isLoaded) {
                AddOrTouchRecentFiles(feRes.Path);
                MainWindow.StatusBar.SetLocalizedStatusMessage(OpenProjectLoadedStatusKey);
            }
            else {
                MainWindow.StatusBar.SetReadyStatusMessage();
                var res = await MainWindow.DialogManager.OpenMessageBoxAsync(_loadProjFailedMsgBoxArgs);
                if (res == 0)
                    goto SelectFile;
                else
                    return;
            }
        }

        public async UniTask MenuSaveProjectAsync()
        {
            Asserts.NotNull(_projectManager.CurrentProject2, "Unexpected interactable save button when current project is null");
            var proj = _projectManager.CurrentProject2;

            MainWindow.StatusBar.SetLocalizedStatusMessage(SaveProjectSavingStatusKey);
            await _projectManager.SaveCurrentProjectAsync();
            MainWindow.StatusBar.SetLocalizedStatusMessage(SaveProjectSavedStatusKey, duration: SaveStatusMessageDuration);
            AddOrTouchRecentFiles(proj.ProjectFilePath);
        }

        public async UniTask MenuSaveProjectAsAsync()
        {
            Asserts.NotNull(_projectManager.CurrentProject2, "Unexpected interactable save button when current project is null");
        SelectFile:
            var proj = _projectManager.CurrentProject2;
            var feRes = await MainWindow.DialogManager.OpenFileExplorerInputFileAsync(
                LocalizableText.Localized(SaveAsFileExplorerTitleKey),
                proj.MusicName,
                MainSystem.Args.DeenotePreferFileExtension);
            if (feRes.IsCancelled)
                return;

            if (Directory.Exists(feRes.Path)) {
                await MainWindow.DialogManager.OpenMessageBoxAsync(_saveProjDirExistsMsgBoxArgs);
                goto SelectFile;
            }
            if (File.Exists(feRes.Path)) {
                var res = await MainWindow.DialogManager.OpenMessageBoxAsync(_saveProjFileExistsMsgBoxArgs);
                if (res != 0) return;
            }

            MainWindow.StatusBar.SetLocalizedStatusMessage(SaveProjectSavingStatusKey);
            await _projectManager.SaveCurrentProjectToAsync(feRes.Path);
            MainWindow.StatusBar.SetLocalizedStatusMessage(SaveProjectSavedStatusKey, duration: SaveStatusMessageDuration);
            AddOrTouchRecentFiles(proj.ProjectFilePath);
        }

        #endregion

        #region Recent Files

        public void AddOrTouchRecentFiles(string filePath)
        {
            int findIndex = _recentFiles.FindIndex(filePath, static (item, fp) => item.FilePath == fp);
            if (findIndex >= 0) {
                _recentFiles.MoveTo(findIndex, 0);
                return;
            }

            if (_recentFiles.Count >= MaxRecentFilesCount) {
                _recentFiles.MoveTo(^1, 0);
                var item = _recentFiles[0];
                item.Initialize(filePath);
                item.transform.SetAsFirstSibling();
            }
            else {
                _recentFiles.Insert(0, out var item);
                item.Initialize(filePath);
                item.transform.SetAsFirstSibling();
            }
        }

        internal void RemoveRecentFile(RecentFileListItem item)
        {
            _recentFiles.Remove(item);
        }

        /// <summary>
        /// Move the item to the top of the list.
        /// </summary>
        /// <param name="item"></param>
        internal void TouchRecentFile(RecentFileListItem item)
        {
            var index = _recentFiles.IndexOf(item);
            Debug.Assert(index >= 0);
            _recentFiles.MoveTo(index, 0);
            item.transform.SetAsFirstSibling();
        }

        #endregion
    }
}