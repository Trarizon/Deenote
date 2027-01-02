#nullable enable

using Cysharp.Threading.Tasks;
using Deenote.Core;
using Deenote.Core.GamePlay;
using Deenote.CoreB.Helpers;
using Deenote.CoreB.Localization;
using Deenote.CoreB.Notification;
using Deenote.Editing;
using Deenote.EditorModels;
using Deenote.Entities;
using Deenote.Entities.Models;
using Deenote.Library;
using Deenote.Library.Collections;
using Deenote.Library.Components;
using Deenote.Project;
using Deenote.UI.Dialogs.Elements;
using Deenote.UI.Views.Elements;
using Deenote.UIFramework.Controls;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Deenote.UI.Views
{
    public sealed class ProjectInfoNavigationPageView : MonoBehaviour
    {
        [Header("Project")]
        [SerializeField] RectTransform _projectInfoGroup = default!;
        [SerializeField] Button _audioButton = default!;
        [SerializeField] TextBox _musicNameInput = default!;
        [SerializeField] TextBox _composerInput = default!;
        [SerializeField] TextBox _chartDesignerInput = default!;
        [SerializeField] Collapsable _chartsCollapsable = default!;
        [SerializeField] Button _addChartButton = default!;
        [SerializeField] Button _loadChartButton = default!;
        [Header("Chart")]
        [SerializeField] RectTransform _chartInfoGroup = default!;
        [SerializeField] TextBox _chartNameInput = default!;
        [SerializeField] Dropdown _chartDifficultyDropdown = default!;
        [SerializeField] TextBox _chartLevelInput = default!;
        [SerializeField] TextBox _chartSpeedInput = default!;
        [SerializeField] TextBox _chartRemapMinVolumeInput = default!;
        [SerializeField] TextBox _chartRemapMaxVolumeInput = default!;
        [SerializeField] TextBox _chartConcatOffsetInput = default!;
        [SerializeField] TextBox _chartConcatMultiplierInput = default!;
        [SerializeField] Button _chartConcatLoadButton = default!;

        [Header("Prefabs")]
        [SerializeField] ProjectInfoChartListItem _chartListItemPrefab = default!;
        private PooledObjectListView<ProjectInfoChartListItem> _chartItems = default!;

        private ResetableCancellationTokenSource _rcts = default!;

        #region MessageBoxArgs

        private static readonly MessageBoxArgs _loadAudioFailedMsgBoxArgs = new(
            LocalizableText.Localized("LoadAudio_MsgBox_Title"),
            LocalizableText.Localized("LoadAudioFailed_MsgBox_Content"),
            LocalizableText.Localized("LoadAudioFailed_MsgBox_Y"));

        private static readonly MessageBoxArgs _loadChartFailedMsgBoxArgs = new(
            LocalizableText.Localized("LoadChart_MsgBox_Title"),
            LocalizableText.Localized("LoadChartFailed_MsgBox_Content"),
            LocalizableText.Localized("LoadChartFailed_MsgBox_Y"));

        #endregion

        #region LocalizedTextKey

        private const string SelectAudioFileExplorerTitleKey = "SelectAudio_FileExplorer_Title";
        private const string SelectChartFileExplorerTitleKey = "SelectChart_FileExplorer_Title";
        private const string ChartLoadedStatusKey = "LoadChart_Status_Loaded";
        private const string LoadAudioLoadingStatusKey = "LoadAudio_Status_Loading";
        private const string LoadAudioLoadedStatusKey = "LoadAudio_Status_Loaded";

        #endregion

        private float _chartConcatOffset = 0f;
        private float _chartConcatMultiplier = 1f;

        private ProjectManager2 _projectManager;
        private EditingManager _editingManager;

        private void Awake()
        {
            _chartItems = new(UnityUtils.CreateObjectPool(_chartListItemPrefab, _chartsCollapsable.Content,
                item => item.OnInstantiate(this), defaultCapacity: 0));
            _rcts = new();

            _projectManager = App.ProjectManager;
            _editingManager = App.EditingManager;

            #region Project
            {
                _audioButton.Clicked += UniTask.Action(async () =>
                {
                    Asserts.NotNull(_projectManager.CurrentProject2);
                    var project = _projectManager.CurrentProject2;
                    _rcts.Reset();
                    var cancellationToken = _rcts.Token;

                    using var ctr = cancellationToken.Register(() => MainWindow.StatusBar.SetReadyStatusMessage());

                    while (true) {
                        var res = await MainWindow.DialogManager.OpenFileExplorerSelectFileAsync(
                            LocalizableText.Localized(SelectAudioFileExplorerTitleKey),
                            MainSystem.Args.SupportLoadAudioFileExtensions);
                        if (res.IsCancelled)
                            return;

                        var fileName = Path.GetFileName(res.Path);
                        MainWindow.StatusBar.SetLocalizedStatusMessage(LoadAudioLoadingStatusKey, fileName);

                        using var fs = File.OpenRead(res.Path);
                        var clip = await AudioUtils.TryLoadAsync(fs, Path.GetExtension(res.Path), cancellationToken);
                        if (clip is null) {
                            MainWindow.StatusBar.SetReadyStatusMessage();

                            cancellationToken.ThrowIfCancellationRequested();
                            var btn = await MainWindow.DialogManager.OpenMessageBoxAsync(_loadAudioFailedMsgBoxArgs);
                            if (btn != 0)
                                return;
                            continue; // Re-select file
                        }

                        var bytes = new byte[fs.Length];
                        fs.Seek(0, SeekOrigin.Begin);
                        fs.Read(bytes);

                        project.SetAudio(bytes, res.Path, clip);

                        MainWindow.StatusBar.SetLocalizedStatusMessage(LoadAudioLoadedStatusKey, fileName, 3f);

                        break;
                    }
                });
                _musicNameInput.EditSubmitted += v => App.ProjectManager.CurrentProject2!.MusicName = v;
                _composerInput.EditSubmitted += v => App.ProjectManager.CurrentProject2!.Composer = v;
                _chartDesignerInput.EditSubmitted += v => App.ProjectManager.CurrentProject2!.ChartDesigner = v;
                _addChartButton.Clicked += () =>
                {
                    var newChart = new ChartModel(new()) {
                        Difficulty = Difficulty.Hard,
                        Level = "10",
                    };
                    var chartModel = new ChartEditorModel(newChart);
                    App.ProjectManager.CurrentProject2!.Charts.Add(chartModel);
                    LoadChartModelToStage(chartModel);
                };
                _loadChartButton.Clicked += UniTask.Action(async () =>
                {
                    var res = await MainWindow.DialogManager.OpenFileExplorerSelectFileAsync(
                        LocalizableText.Localized(SelectChartFileExplorerTitleKey),
                        MainSystem.Args.SupportLoadChartFileExtensions);
                    if (res.IsCancelled)
                        return;

                    if (!ChartModel.TryParse(await File.ReadAllTextAsync(res.Path), out var chart)) {
                        await MainWindow.DialogManager.OpenMessageBoxAsync(_loadChartFailedMsgBoxArgs);
                        return;
                    }

                    chart.Difficulty = Difficulty.Hard;
                    chart.Level = "10";
                    var chartModel = new ChartEditorModel(chart);

                    App.ProjectManager.CurrentProject2!.Charts.Add(chartModel);
                    LoadChartModelToStage(chartModel);
                });

                _projectManager.RegisterPropertyChangedAndInvoke((s, e, t) =>
                {
                    // Project Properties

                    if (e.Match(nameof(s.CurrentProject2))) {
                        _projectInfoGroup.gameObject.SetActive(s.CurrentProject2 is not null);
                    }
                    s.CurrentProject2.AsNestedRegisterPropertyChangedAndInvoke(nameof(s.CurrentProject2), e, t, (s, e, t) =>
                    {
                        if (s is null)
                            return;
                        if (e.Match(nameof(s.AudioFileRelativePath))) {
                            SetAudio(s.AudioFileRelativePath);
                        }
                        if (e.Match(nameof(s.MusicName))) {
                            SetProjectName(s.MusicName);
                        }
                        if (e.Match(nameof(s.Composer))) {
                            SetComposer(s.Composer);
                        }
                        if (e.Match(nameof(s.ChartDesigner))) {
                            SetCharter(s.ChartDesigner);
                        }
                        s.Charts.AsNestedRegisterCollectionChangedAndInvoke(nameof(s.Charts), e, t, (s, e) =>
                        {
                            SetCharts(s);
                        });
                    });

                    // Chart Properties

                    if (e.Match(nameof(s.CurrentChart))) {
                        _chartInfoGroup.gameObject.SetActive(s.CurrentChart is not null);
                    }
                    s.CurrentChart.AsNestedRegisterPropertyChangedAndInvoke(nameof(s.CurrentChart), e, t, (s, e, t) =>
                    {
                        if (s is null)
                            return;
                        if (e.Match(nameof(s.Name))) {
                            SetChartName(s.Name);
                        }
                        if (e.Match(nameof(s.Difficulty))) {
                            SetDifficulty(s.Difficulty);
                        }
                        if (e.Match(nameof(s.Level))) {
                            SetLevel(s.Level);
                        }
                        if (e.Match(nameof(s.Speed))) {
                            SetSpeed(s.Speed);
                        }
                        if (e.Match(nameof(s.RemapMinVolume))) {
                            SetRemapMinVolume(s.RemapMinVolume);
                        }
                        if (e.Match(nameof(s.RemapMaxVolume))) {
                            SetRemapMaxVolume(s.RemapMaxVolume);
                        }
                    });
                }).UnregisterWhenGameObjectDestroyed(this);

                void SetAudio(string audioPath) => _audioButton.Text.SetRawText(Path.GetFileName(audioPath));
                void SetProjectName(string name) => _musicNameInput.SetValueWithoutNotify(name);
                void SetComposer(string composer) => _composerInput.SetValueWithoutNotify(composer);
                void SetCharter(string charter) => _chartDesignerInput.SetValueWithoutNotify(charter);
                void SetCharts(IReadOnlyList<ChartEditorModel> charts)
                {
                    using (var resetter = _chartItems.Resetting(charts.Count)) {
                        foreach (var chart in charts) {
                            resetter.Add(out var item);
                            item.Initialize(chart);
                        }
                    }
                    _chartItems.SetSiblingIndicesInOrder();
                }

                void SetChartName(string name) => _chartNameInput.SetValueWithoutNotify(name);
                void SetDifficulty(Difficulty difficulty)
                {
                    _chartNameInput.SetPlaceHolderText(LocalizableText.Raw(difficulty.ToDisplayString()));
                    _chartDifficultyDropdown.SetValueWithoutNotify(difficulty.ToDropdownIndex());
                }
                void SetLevel(string level) => _chartLevelInput.SetValueWithoutNotify(level);
                void SetSpeed(float speed) => _chartSpeedInput.SetValueWithoutNotify(speed.ToString("F3"));
                void SetRemapMinVolume(int vol) => _chartRemapMinVolumeInput.SetValueWithoutNotify(vol.ToString());
                void SetRemapMaxVolume(int vol) => _chartRemapMaxVolumeInput.SetValueWithoutNotify(vol.ToString());
            }
            #endregion

            #region Chart
            {
                _chartNameInput.EditSubmitted += v => App.ProjectManager.CurrentChart!.Name = v;
                _chartDifficultyDropdown.ResetOptions(DifficultyExt.DropdownOptions.AsSpan());
                _chartDifficultyDropdown.SelectedIndexChanged += val =>
                {
                    var diff = DifficultyExt.FromDropdownIndex(val);
                    App.ProjectManager.CurrentChart!.Difficulty = diff;
                    _chartNameInput.SetPlaceHolderText(LocalizableText.Raw(diff.ToDisplayString()));
                };
                _chartLevelInput.EditSubmitted += v => App.ProjectManager.CurrentChart!.Level = v;
                _chartSpeedInput.EditSubmitted += val =>
                {
                    if (float.TryParse(val, out var speed))
                        App.ProjectManager.CurrentChart!.Speed = speed;
                    else
                        _chartSpeedInput.SetValueWithoutNotify(App.ProjectManager.CurrentChart?.Speed.ToString("F3"));
                };
                _chartRemapMinVolumeInput.EditSubmitted += val =>
                {
                    if (int.TryParse(val, out var vol))
                        App.ProjectManager.CurrentChart!.RemapMinVolume = vol;
                    else
                        _chartRemapMinVolumeInput.SetValueWithoutNotify(App.ProjectManager.CurrentChart?.RemapMinVolume.ToString());
                };
                _chartRemapMaxVolumeInput.EditSubmitted += val =>
                {
                    if (int.TryParse(val, out var vol))
                        App.ProjectManager.CurrentChart!.RemapMaxVolume = vol;
                    else
                        _chartRemapMaxVolumeInput.SetValueWithoutNotify(App.ProjectManager.CurrentChart?.RemapMaxVolume.ToString());
                };

                _chartConcatOffsetInput.EditSubmitted += val =>
                {
                    if (float.TryParse(val, out var offset))
                        _chartConcatOffset = offset;
                    _chartConcatOffsetInput.SetValueWithoutNotify(_chartConcatOffset.ToString("F3"));
                };
                _chartConcatMultiplierInput.EditSubmitted += val =>
                {
                    if (float.TryParse(val, out var multiplier))
                        _chartConcatMultiplier = multiplier;
                    if (_chartConcatMultiplier <= 0)
                        _chartConcatMultiplier = 0.1f;
                    _chartConcatMultiplierInput.SetValueWithoutNotify(_chartConcatMultiplier.ToString("F3"));
                };
                _chartConcatLoadButton.Clicked += [Obsolete] async () =>
                {
                    if (_projectManager.CurrentChart is null)
                        return;

                Reselect:
                    var fileRes = await MainWindow.DialogManager.OpenFileExplorerSelectFileAsync(
                        LocalizableText.Raw("Select file to concatenate"),
                        MainSystem.Args.SupportLoadChartFileExtensions);
                    if (fileRes.IsCancelled)
                        return;
                    var file = fileRes.Path;

                    if (!ChartModel.TryParse(File.ReadAllText(file), out var chart)) {
                        var button = await MainWindow.DialogManager.OpenMessageBoxAsync(new MessageBoxArgs(
                            LocalizableText.Raw("Load chart failed."),
                            LocalizableText.Raw("Failed to parse chart file, please select another file."),
                            LocalizableText.Raw("Reselect"),
                            LocalizableText.Raw("Cancel")));
                        if (button != 0)
                            return;
                        goto Reselect;
                    }

                    _editingManager.ChartEditor.ConcatNotes(_projectManager.CurrentChart!, new ChartEditorModel(chart), _chartConcatOffset, _chartConcatMultiplier);
                };
            }
            #endregion
        }

        private void RefreshChartListUI()
        {
            foreach (var item in _chartItems) {
                item.RefreshUI();
            }
        }

        #region Chart List Item Callbacks

        internal void LoadChartToStage(ProjectInfoChartListItem item)
            => LoadChartModelToStage(item.ChartModel);

        internal void RemoveChart(ProjectInfoChartListItem item)
        {
            Asserts.NotNull(App.ProjectManager.CurrentProject2, "Project is not loaded");

            int findIndex = _chartItems.IndexOf(item);
            Debug.Assert(findIndex >= 0, $"Try to remove a {nameof(ProjectInfoChartListItem)} that is not in the list");
            _chartItems.RemoveAt(findIndex);
            Debug.Assert(ReferenceEquals(item.ChartModel, App.ProjectManager.CurrentProject2.Charts[findIndex]),
                "Chart in ProjectInfo page and in current project not match");

            var charts = App.ProjectManager.CurrentProject2.Charts;
            if (charts.Count > 1) {
                charts.RemoveAt(findIndex);
            }
            else {
                charts[0] = new ChartEditorModel(new ChartModel());
            }
        }

        #endregion

        private void LoadChartModelToStage(ChartEditorModel chart)
        {
            _projectManager.LoadChartInCurrentProject(chart);
            MainWindow.StatusBar.SetLocalizedStatusMessage(ChartLoadedStatusKey);
        }
    }
}