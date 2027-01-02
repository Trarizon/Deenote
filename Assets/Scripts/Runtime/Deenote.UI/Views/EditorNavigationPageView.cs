#nullable enable

using Deenote.Core;
using Deenote.Core.Editing;
using Deenote.Core.GamePlay;
using Deenote.CoreB.Notification;
using Deenote.Editing;
using Deenote.Editing.Grids;
using Deenote.Entities;
using Deenote.GamePlay;
using Deenote.GameStage;
using Deenote.Library.Collections;
using Deenote.Library.Components;
using Deenote.Library.Mathematics;
using Deenote.Project;
using Deenote.UIFramework.Controls;
using System;
using System.Collections.Immutable;
using System.Linq;
using UnityEngine;

namespace Deenote.UI.Views
{
    public sealed class EditorNavigationPageView : MonoBehaviour
    {
        [SerializeField] TextBox _highlightNoteSpeedInput = default!;
        [SerializeField] ToggleButton _applySpeedDiffToggle = default!;
        [SerializeField] ToggleButton _filterNoteSpeedToggle = default!;

        [SerializeField] NumericStepper _musicSpeedNumericStepper = default!;
        [SerializeField] TextBox _horizontalGridCountInput = default!;
        [SerializeField] TextBox _verticalGridCountInput = default!;
        [SerializeField] Button _horizontalGridCountDecButton = default!;
        [SerializeField] Button _horizontalGridCountIncButton = default!;
        [SerializeField] Button _verticalGridCountDecButton = default!;
        [SerializeField] Button _verticalGridCountIncButton = default!;
        [SerializeField] ToggleButton _horizontalGridSnapToggle = default!;
        [SerializeField] ToggleButton _horizontalGridVisibleToggle = default!;
        [SerializeField] ToggleButton _verticalGridSnapToggle = default!;
        [SerializeField] ToggleButton _verticalGridVisibleToggle = default!;

        [SerializeField] ToggleButton _soundedNoteModeToggle = default!;
        [SerializeField] RadioButton _noteModeRadio = default!;
        [SerializeField] RadioButton _speedWarningModeRadio = default!;
        //[SerializeField] RadioButtonGroup _curveKindRadioGroup = default!;
        [SerializeField] RadioButton _linearCurveRadio = default!;
        [SerializeField] RadioButton _cubicCurveRadio = default!;
        [SerializeField] Button _generateCurveButton = default!;
        [SerializeField] Button _disableCurveButton = default!;
        [SerializeField] TextBox _fillCurveAmountInput = default!;
        [SerializeField] Button _fillCurveButton = default!;
        [SerializeField] ToggleSwitch _curveAutoApplySizeToggle = default!;
        [SerializeField] ToggleSwitch _curveAutoApplySpeedToggle = default!;
        [SerializeField] Button _curveApplySizeButton = default!;
        [SerializeField] Button _curveApplySpeedButton = default!;

        [SerializeField] TextBox _bpmStartTimeInput = default!;
        [SerializeField] TextBox _bpmEndTimeInput = default!;
        [SerializeField] TextBox _bpmValueInput = default!;
        [SerializeField] Button _bpmFillButton = default!;

        private const int MinCurveFillAmount = 0;
        private const int MaxCurveFillAmount = 256;
        private static readonly int[] _predefinedHorizontalGridCount = { 1, 2, 3, 4, 6, 8, 12, 16, 24, 32, 48, 64 };

        private CurveKind _currentCurveKind;
        private int _curveFillAmount;
        private bool _curveAutoApplySize;
        private bool _curveAutoApplySpeed;
        private float _bpmStartTime;
        private float _bpmEndTime;
        private float _bpmValue;

        private GamePlayManager2 _gamePlayManager;
        private GameStageManager _stageManager;
        private ProjectManager2 _projectManager;
        private EditingManager _editingManager;

        private void Awake()
        {
            _gamePlayManager = App.GamePlayManager;
            _stageManager = App.GameStageManager;
            _projectManager = App.ProjectManager;
            _editingManager = App.EditingManager;
        }

        private void Start()
        {
            RegisterNotifications();
            _linearCurveRadio.SetChecked();
        }

        internal void RegisterNotifications()
        {
            // Stage
            {
                _highlightNoteSpeedInput.EditSubmitted += text =>
                {
                    if (float.TryParse(text, out var value))
                        _stageManager.PlacementNoteSpeed = value;
                    else
                        _highlightNoteSpeedInput.SetValueWithoutNotify(_stageManager.PlacementNoteSpeed.ToString("F2"));
                };
                _applySpeedDiffToggle.IsCheckedChanged += val => _stageManager.IsApplySpeedDifference = val;
                _filterNoteSpeedToggle.IsCheckedChanged += val => _stageManager.HighlightedNoteSpeed = val ? _stageManager.PlacementNoteSpeed : null;
                _stageManager.RegisterPropertyChangedAndInvoke((s, e) =>
                {
                    if (e.Match(nameof(s.PlacementNoteSpeed))) {
                        _highlightNoteSpeedInput.SetValueWithoutNotify(_stageManager.PlacementNoteSpeed.ToString("F2"));
                    }
                    if (e.Match(nameof(s.IsApplySpeedDifference))) {
                        _applySpeedDiffToggle.SetIsCheckedWithoutNotify(_stageManager.IsApplySpeedDifference);
                    }
                    if (e.Match(nameof(s.HighlightedNoteSpeed))) {
                        _filterNoteSpeedToggle.SetIsCheckedWithoutNotify(_stageManager.HighlightedNoteSpeed != null);
                    }
                }).UnregisterWhenGameObjectDestroyed(this);

                // GamePlay

                _musicSpeedNumericStepper.Initialize(GamePlayManager2.MinMusicSpeed, GamePlayManager2.MaxMusicSpeed);
                _musicSpeedNumericStepper.SetInputParser(static input => float.TryParse(input, out var val) ? Mathf.RoundToInt(val * 10f) : null);
                _musicSpeedNumericStepper.SetDisplayerTextSelector(static ival => $"{ival / 10}.{ival % 10}");
                _musicSpeedNumericStepper.ValueChanged += val => _gamePlayManager.MusicSpeed = val;
                _gamePlayManager.RegisterPropertyChangedAndInvoke((s, e) =>
                {
                    if (e.Match(nameof(s.MusicSpeed))) {
                        _musicSpeedNumericStepper.SetValueWithoutNotify(_gamePlayManager.MusicSpeed);
                    }
                }).UnregisterWhenGameObjectDestroyed(this);

                _soundedNoteModeToggle.IsCheckedChanged += val => _editingManager.NotesPlacer.PlaceSoundedNote = val;
                _noteModeRadio.Checked += () => _editingManager.NotesPlacer.PlaceSpeedWarningNote = false;
                _speedWarningModeRadio.Checked += () => _editingManager.NotesPlacer.PlaceSpeedWarningNote = true;
                _editingManager.NotesPlacer.RegisterPropertyChangedAndInvoke((s, e) =>
                {
                    if (e.Match(nameof(s.PlaceSoundedNote))) {
                        _soundedNoteModeToggle.SetIsCheckedWithoutNotify(s.PlaceSoundedNote);
                    }
                    if (e.Match(nameof(s.PlaceSpeedWarningNote))) {
                        if (s.PlaceSpeedWarningNote)
                            _speedWarningModeRadio.SetCheckedWithoutNotify();
                        else
                            _noteModeRadio.SetCheckedWithoutNotify();
                    }
                }).UnregisterWhenGameObjectDestroyed(this);
            }

            // Grids
            {
                void SyncHorizontal(int subdivisionCount)
                {
                    _horizontalGridCountInput.SetValueWithoutNotify(subdivisionCount.ToString());
                    _horizontalGridCountDecButton.gameObject.SetActive(subdivisionCount > _predefinedHorizontalGridCount[0]);
                    _horizontalGridCountIncButton.gameObject.SetActive(subdivisionCount < _predefinedHorizontalGridCount[^1]);
                }

                void SyncVertical(int subdivisionCount)
                {
                    _verticalGridCountInput.SetValueWithoutNotify(subdivisionCount.ToString());
                }

                _horizontalGridCountInput.EditSubmitted += val =>
                {
                    if (int.TryParse(val, out var ival))
                        _editingManager.Grids.TimeGrid.SubBeatCount = ival;
                    SyncHorizontal(_editingManager.Grids.TimeGrid.SubBeatCount);
                };
                _editingManager.Grids.TimeGrid.RegisterPropertyChangedAndInvoke((s, e) =>
                {
                    if (e.Match(nameof(s.SubBeatCount)))
                        SyncHorizontal(_editingManager.Grids.TimeGrid.SubBeatCount);
                }).UnregisterWhenGameObjectDestroyed(this);
                _verticalGridCountInput.EditSubmitted += val =>
                {
                    if (int.TryParse(val, out var ival))
                        _editingManager.Grids.PositionGrid.Count = ival;
                    SyncVertical(_editingManager.Grids.PositionGrid.Count);
                };
                _editingManager.Grids.PositionGrid.RegisterPropertyChangedAndInvoke((s, e) =>
                {
                    if (e.Match(nameof(s.Count)))
                        SyncVertical(_editingManager.Grids.PositionGrid.Count);
                }).UnregisterWhenGameObjectDestroyed(this);

                _horizontalGridCountDecButton.Clicked += () =>
                {
                    var index = _predefinedHorizontalGridCount.AsSpan().FindLowerBoundIndex(_editingManager.Grids.TimeGrid.SubBeatCount);
                    if (index == 0) return;
                    _editingManager.Grids.TimeGrid.SubBeatCount = _predefinedHorizontalGridCount[index - 1];
                };
                _horizontalGridCountIncButton.Clicked += () =>
                {
                    var index = _predefinedHorizontalGridCount.AsSpan().FindUpperBoundIndex(_editingManager.Grids.TimeGrid.SubBeatCount);
                    if (index >= _predefinedHorizontalGridCount.Length) return;
                    _editingManager.Grids.TimeGrid.SubBeatCount = _predefinedHorizontalGridCount[index];
                };

                _horizontalGridSnapToggle.IsCheckedChanged += val => _editingManager.NotesPlacer.SnapToTimeGrids = val;
                _verticalGridSnapToggle.IsCheckedChanged += val => _editingManager.NotesPlacer.SnapToPositionGrids = val;
                _editingManager.NotesPlacer.RegisterPropertyChangedAndInvoke((s, e) =>
                {
                    if (e.Match(nameof(s.SnapToTimeGrids)))
                        _horizontalGridSnapToggle.SetIsCheckedWithoutNotify(s.SnapToTimeGrids);
                    if (e.Match(nameof(s.SnapToPositionGrids)))
                        _verticalGridSnapToggle.SetIsCheckedWithoutNotify(s.SnapToPositionGrids);
                }).UnregisterWhenGameObjectDestroyed(this);

                // Stage

                _horizontalGridVisibleToggle.IsCheckedChanged += val => _stageManager.IsTimeGridsVisible = val;
                _verticalGridVisibleToggle.IsCheckedChanged += val => _stageManager.IsPositionGridsVisible = val;

                _stageManager.RegisterPropertyChangedAndInvoke((s, e) =>
                {
                    if (e.PropertyName == nameof(s.IsTimeGridsVisible)) {
                        _horizontalGridVisibleToggle.SetIsCheckedWithoutNotify(s.IsTimeGridsVisible);
                    }
                    if (e.PropertyName == nameof(s.IsPositionGridsVisible)) {
                        _verticalGridVisibleToggle.SetIsCheckedWithoutNotify(s.IsPositionGridsVisible);
                    }
                }).UnregisterWhenGameObjectDestroyed(this);
            }

            // Curves
            {
                _linearCurveRadio.Checked += () => _currentCurveKind = CurveKind.Linear;
                _cubicCurveRadio.Checked += () => _currentCurveKind = CurveKind.Cubic;
                _generateCurveButton.Clicked += () =>
                {
                    _editingManager.Grids.Curve.Initialize(_editingManager.NotesSelector.SelectedNotes, _currentCurveKind);
                    // Remove notes in between
                    _editingManager.ChartEditor.RemoveNotes(
                        _projectManager.CurrentChart!,
                        _editingManager.NotesSelector.SelectedNotes.Take(1..^1).ToImmutableArray());
                };
                _disableCurveButton.Clicked += () => _editingManager.Grids.Curve.Hide();

                _fillCurveAmountInput.EditSubmitted += val =>
                {
                    if (int.TryParse(val, out var ival)) {
                        _curveFillAmount = Mathf.Clamp(ival, MinCurveFillAmount, MaxCurveFillAmount);
                        if (_editingManager.Grids.Curve.IsEnabled) {
                            _fillCurveButton.IsInteractable = _curveFillAmount > 0;
                        }
                    }
                    _fillCurveAmountInput.SetValueWithoutNotify(_curveFillAmount.ToString());
                };
                _fillCurveButton.Clicked += () =>
                {
                    if (_projectManager.CurrentChart is null)
                        return;

                    Span<GridsManager.CurveApplyProperty> applyProps = stackalloc GridsManager.CurveApplyProperty[2];
                    int index = 0;
                    if (_curveAutoApplySize)
                        applyProps[index++] = GridsManager.CurveApplyProperty.Size;
                    if (_curveAutoApplySpeed)
                        applyProps[index++] = GridsManager.CurveApplyProperty.Speed;

                    _editingManager.ChartEditor.AddNotesSnappingToCurve(_projectManager.CurrentChart!, _editingManager.NotesPlacer.MetaPrototype, _curveFillAmount, applyProps[..index]);
                };

                _editingManager.Grids.Curve.RegisterPropertyChangedAndInvoke((s, e) =>
                {
                    if (e.Match(nameof(s.IsEnabled))) {
                        _disableCurveButton.IsInteractable = s.IsEnabled;
                        _fillCurveButton.IsInteractable = s.IsEnabled && _curveFillAmount > 0;
                    }
                }).UnregisterWhenGameObjectDestroyed(this);


                _curveAutoApplySizeToggle.IsCheckedChanged += val => _curveAutoApplySize = val;
                _curveAutoApplySpeedToggle.IsCheckedChanged += val => _curveAutoApplySpeed = val;
                _curveApplySizeButton.Clicked += () => _editingManager.ChartEditor.ApplyNotesWithCurveTransform(_projectManager.CurrentChart!, _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(), GridsManager.CurveApplyProperty.Size);
                _curveApplySpeedButton.Clicked += () => _editingManager.ChartEditor.ApplyNotesWithCurveTransform(_projectManager.CurrentChart!, _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(), GridsManager.CurveApplyProperty.Speed);

                _editingManager.NotesSelector.SelectedNotes.RegisterCollectionChangedAndInvoke((s, e) =>
                {
                    var generatable = s.Count >= 2;
                    _generateCurveButton.IsInteractable = generatable;
                    var appliable = s.Count > 2;
                    _curveApplySizeButton.IsInteractable = appliable;
                    _curveApplySpeedButton.IsInteractable = appliable;
                }).UnregisterWhenGameObjectDestroyed(this);

            }

            // BPM
            {
                void SyncFloatInput(TextBox input, float value) => input.SetValueWithoutNotify(value.ToString("F3"));

                _bpmStartTimeInput.EditSubmitted += val =>
                {
                    if (float.TryParse(val, out var fval))
                        _bpmStartTime = fval;
                    SyncFloatInput(_bpmStartTimeInput, _bpmStartTime);
                };
                _bpmEndTimeInput.EditSubmitted += val =>
                {
                    if (float.TryParse(val, out var fval)) {
                        _bpmEndTime = Mathf.Min(fval, App.GamePlayManager.GamePlayLength);
                    }
                    SyncFloatInput(_bpmEndTimeInput, _bpmEndTime);
                };
                _bpmValueInput.EditSubmitted += val =>
                {
                    if (float.TryParse(val, out var fval))
                        _bpmValue = fval;
                    SyncFloatInput(_bpmValueInput, _bpmValue);
                };
                _bpmFillButton.Clicked += () =>
                {
                    Asserts.NotNull(App.ProjectManager.CurrentProject2, "Project is not loaded");
                    var endTime = Mathf.Min(_bpmEndTime, App.GamePlayManager.GamePlayLength);
                    _editingManager.InsertTempo(new Entities.TempoRange(_bpmValue, _bpmStartTime, _bpmEndTime));
                };

                _editingManager.NotesSelector.SelectedNotes.RegisterCollectionChangedAndInvoke((s, e) =>
                {
                    var selectedNotes = s;
                    if (selectedNotes.Count == 0)
                        return;

                    float start = selectedNotes[0].Time;
                    float end = selectedNotes[^1].Time;
                    _bpmStartTime = start;
                    _bpmEndTime = end;
                    SyncFloatInput(_bpmStartTimeInput, _bpmStartTime);
                    SyncFloatInput(_bpmEndTimeInput, _bpmEndTime);

                    if (selectedNotes.Count == 1)
                        return;

                    float interval = end - start;
                    if (interval < Tempo.MinBeatLineInterval)
                        return;
                    _bpmValue = 60f / interval;
                    SyncFloatInput(_bpmValueInput, _bpmValue);
                }).UnregisterWhenGameObjectDestroyed(this);

                _projectManager.RegisterPropertyChangedAndInvoke((s, e) =>
                {
                    if (e.Match(nameof(s.CurrentChart))) {
                        _bpmFillButton.IsInteractable = s.CurrentChart is not null;
                    }
                }).UnregisterWhenGameObjectDestroyed(this);
            }
        }
    }
}