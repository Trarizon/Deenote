using CommunityToolkit.Diagnostics;
using Cysharp.Threading.Tasks;
using Deenote.Core;
using Deenote.CoreB.Notification;
using Deenote.CoreB.Notification.Collections;
using Deenote.EditorModels;
using Deenote.Entities.Models;
using Deenote.Entities.Storage;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Deenote.Project
{
    public sealed partial class ProjectManager2 : INotifyPropertyChanged<ProjectManager2>
    {
        private ProjectModel? _currentProject;
        public string? ProjectFilePath => CurrentProject?.ProjectFilePath;

        public ProjectModel? CurrentProject
        {
            get => CurrentProject2?._model;
        }

        private ProjectEditorModel? _currentProject2;
        public ProjectEditorModel? CurrentProject2
        {
            get => _currentProject2;
            private set {
                if (_currentProject2 != value) {
                    App.Logger.LogTrace($"[ProjectManager] CurrentProject2 changed: {value?.MusicName ?? "<null>"}");
                    if (_currentProject2 is not null)
                        _currentProject2.Charts.CollectionChanged -= _OnChartsChanged;
                    _currentProject2 = value;
                    if (_currentProject2 is not null)
                        _currentProject2.Charts.CollectionChanged += _OnChartsChanged;
                    else
                        CurrentChart = null;
                    PropertyChanged?.Invoke(this, new(nameof(CurrentProject)));
                    PropertyChanged?.Invoke(this, new(nameof(CurrentProject2)));
                }
            }
        }

        // private ChartModel? _currentChart;
        // public ChartModel? CurrentChart
        // {
        //     get => _currentChart;
        //     [Obsolete("temp public for old GamePlayManager")]
        //     internal set {
        //         if (_currentChart != value) {
        //             _currentChart = value;
        //             PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentChart)));
        //         }
        //     }
        // }

        private ChartEditorModel? _currentChart;
        public ChartEditorModel? CurrentChart
        {
            get => _currentChart;
            private set {
                if (_currentChart != value) {
                    _currentChart = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentChart)));
                }
            }
        }

        public event Action<ProjectManager2, PropertyChangedEventArgs>? PropertyChanged;

        private void _OnChartsChanged(ObservableList<ChartEditorModel> s, ObservableListChangedEventArgs<ChartEditorModel> e)
        {
            foreach (var item in e.RemovedItems) {
                if (item == CurrentChart) {
                    this.CurrentChart = null;
                    return;
                }
            }
        }

        private CancellationTokenSource? _openLoadCts = new();
        private CancellationTokenSource _saveCts = new();

        private bool _loading_bf = false;
        public bool IsProjectLoading
        {
            get => _loading_bf;
            private set {
                if (_loading_bf != value) {
                    _loading_bf = value;
                    PropertyChanged?.Invoke(this, nameof(IsProjectLoading));
                }
            }
        }
        public bool IsProjectSaving { get; private set; }
        public event Action<ProjectSaveEventArgs>? ProjectSaved;

        public void OpenProjectModel(ProjectEditorModel model, bool openFirstChart = true)
        {
            if (_openLoadCts is not null) {
                _openLoadCts?.Cancel();
                _openLoadCts?.Dispose();
                _openLoadCts = null;
            }

            CurrentProject2 = model;
            if (openFirstChart && model.Charts.Count > 0) {
                CurrentChart = model.Charts[0];
            }
            else {
                CurrentChart = null;
            }
        }

        public void LoadChartInCurrentProject(ChartEditorModel chart)
        {
            Debug.Assert(CurrentProject2?.Charts.Contains(chart) is true);
            CurrentChart = chart;
        }

        public async UniTask<bool> OpenLoadProjectFileAsync(string filePath, CancellationToken cancellationToken = default)
        {
            _openLoadCts?.Cancel();
            _openLoadCts?.Dispose();
            _openLoadCts = new();

            IsProjectLoading = true;
            try {

                using var lcts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _openLoadCts.Token);

                var proj = await ProjectIO.LoadAsync(filePath, lcts.Token);
                if (proj == null)
                    return false;

                OpenProjectModel(new ProjectEditorModel(proj));
            } finally {
                IsProjectLoading = false;
            }

            return true;
        }

        public void UnloadCurrentProject()
        {
            OpenProjectModel(null!);
        }

        private async UniTask SaveCurrentProjectAsyncInternal(string targetFilePath, CancellationToken cancellationToken)
        {
            IsProjectSaving = true;
            try {
                Asserts.NotNull(CurrentProject);

                string? backupDir = null;
                if (MainSystem.GlobalSettings.BackupProjectFileBeforeOverwrite) {
                    // HACK: Backup original file before overwrite
#if UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX
                    var appDir = Path.GetDirectoryName(UnityEngine.Application.dataPath);
                    backupDir = Path.Combine(appDir, "Temp");
#else
                    // I don't know how to get the path on mac os, so just save at current directory temporarily
                    backupDir = "Temp";
#endif
                }

                await ProjectIO.SaveAsync(CurrentProject, targetFilePath, backupDir, cancellationToken);
                ProjectSaved?.Invoke(new ProjectSaveEventArgs(ProjectSaveContents.Project, targetFilePath));
            } finally {
                IsProjectSaving = false;
            }
        }

        public async UniTask SaveCurrentProjectToAsync(string targetFilePath, CancellationToken cancellationToken = default)
        {
            Guard.IsNotNull(CurrentProject);

            _saveCts?.Cancel();
            _saveCts?.Dispose();
            _saveCts = new();

            using var lcts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _saveCts.Token);
            await SaveCurrentProjectAsyncInternal(targetFilePath, lcts.Token);
        }

        public async UniTask SaveCurrentProjectAsync(CancellationToken cancellationToken = default)
        {
            Guard.IsNotNull(CurrentProject);

            _saveCts?.Cancel();
            _saveCts?.Dispose();
            _saveCts = new();

            using var lcts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _saveCts.Token);
            await SaveCurrentProjectAsyncInternal(CurrentProject.ProjectFilePath, lcts.Token);
        }

        private async UniTask SaveCurrentProjectChartJsonsToAsyncInternal(string targetDirectory, IChartJsonSaveStrategy strategy, IProgress<bool>? progress, CancellationToken cancellationToken)
        {
            Asserts.NotNull(CurrentProject);
            try {
                var time = DateTime.Now;
                if (!Directory.Exists(targetDirectory))
                    Directory.CreateDirectory(targetDirectory);

                progress?.Report(false);

                var tasks = new Task[CurrentProject.Charts.Count];
                for (int i = 0; i < CurrentProject.Charts.Count; i++) {
                    var chart = CurrentProject.Charts[i];
                    var chartName = strategy.GetFileName(CurrentProject, chart, time);

                    tasks[i] = File.WriteAllTextAsync(
                        Path.Combine(targetDirectory, chartName),
                        chart.ToJsonString(),
                        cancellationToken
                    );
                }
                await Task.WhenAll(tasks);
                progress?.Report(true);

                ProjectSaved?.Invoke(new ProjectSaveEventArgs(ProjectSaveContents.ChartJsons, targetDirectory));
            } finally {
                IsProjectSaving = false;
            }
        }

        public UniTask SaveCurrentProjectChartJsonsToAsync(string targetDirectory, CancellationToken cancellationToken = default)
        {
            return SaveCurrentProjectChartJsonsToAsync(targetDirectory, null, null, cancellationToken);
        }

        public UniTask SaveCurrentProjectChartJsonsToAsync(string targetDirectory, IChartJsonSaveStrategy? strategy, IProgress<bool>? progress = null, CancellationToken cancellationToken = default)
        {
            return SaveCurrentProjectChartJsonsToAsyncInternal(targetDirectory, strategy ?? ChartJsonSaveStrategy.Default, progress, cancellationToken);
        }
    }
}
