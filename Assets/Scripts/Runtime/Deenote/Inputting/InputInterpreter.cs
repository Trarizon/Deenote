using Deenote.CoreB;
using Deenote.CoreB.Notification;
using Deenote.Editing;
using Deenote.Entities.Models;
using Deenote.GamePlay;
using Deenote.GameStage;
using Deenote.GameStage.UI;
using Deenote.Project;
using Deenote.Systems;
using System;
using System.Collections.Immutable;
using UnityEngine;
using UnityEngine.UIElements;

namespace Deenote.Inputting
{
    public sealed class InputInterpreter
    {
        private KeyboardShortcutInputActions _shortcuts = default!;
        private PlacementCoordinator _placementCoordinator = default!;

        private GamePlayManager2 _gamePlayManager = default!;
        private GameStageManager _gameStageManager = default!;
        private ProjectManager2 _projectManager = default!;
        private EditingManager _editingManager = default!;
        private EnvironmentContext _environment = default!;

        private IMouseInputHandler _mouseInputHandler = default!;
        private IGameStagePerspectiveViewPanel _stagePanel = default!;

        public InputInterpreter(
            GamePlayManager2 gamePlayManager,
            GameStageManager gameStageManager,
            ProjectManager2 projectManager,
            EditingManager editingManager,
            EnvironmentContext environment,
            IMouseInputHandler mouseInputHandler,
            IGameStagePerspectiveViewPanel stagePanel)
        {
            _gamePlayManager = gamePlayManager;
            _gameStageManager = gameStageManager;
            _projectManager = projectManager;
            _editingManager = editingManager;
            _environment = environment;

            _mouseInputHandler = mouseInputHandler;
            _stagePanel = stagePanel;

            _shortcuts = new();
            _placementCoordinator = new(_gamePlayManager, _gameStageManager, _editingManager, stagePanel);

            RegisterGamePlayShortcuts();
            RegisterStageSettingsShortcuts();
            RegisterNoteEditShortcuts();
            RegisterEditorSettingsShortcuts();
            RegisterProjectManagementShortcuts();

            _mouseInputHandler.Pressed += e =>
            {
                if (e.LeftMouse) {
                    _placementCoordinator.LeftMouseDown(e.ScreenPoint);
                }
                if (e.RightMouse) {
                    _placementCoordinator.RightMouseDown(e.ScreenPoint);
                }
            };
            _mouseInputHandler.Released += e =>
            {
                if (e.LeftMouse) {
                    _placementCoordinator.LeftMouseUp(e.ScreenPoint);
                }
                if (e.RightMouse) {
                    _placementCoordinator.RightMouseUp(e.ScreenPoint);
                }
            };
            _mouseInputHandler.Moved += e =>
            {
                _placementCoordinator.MouseMove(e.ScreenPoint);
            };

            _projectManager.RegisterPropertyChangedAndInvoke((s, e) =>
            {
                if (e.Match(nameof(s.CurrentChart))) {
                    SetGamePlayEnabled();
                    SetCoordinatorEnabled();
                }
            });
            _gameStageManager.RegisterPropertyChangedAndInvoke((s, e) =>
            {
                if (e.Match(nameof(s.GameStage))) {
                    SetGamePlayEnabled();
                    SetCoordinatorEnabled();
                }
            });

            App.Current.UnscaledTick += e =>
            {
                _placementCoordinator.Tick();
            };
            App.Logger.LogTrace("InputInterpreter initialized");

            _shortcuts.Enable();
        }

        private void SetCoordinatorEnabled()
        {
            _placementCoordinator.SetEnabled(_projectManager.CurrentChart is not null && _gameStageManager.GameStage is not null);
        }

        #region GamePlay

        private void SetGamePlayEnabled()
        {
            if (_projectManager.CurrentChart is not null && _gameStageManager.GameStage is not null) {
                _shortcuts.StageGamePlay.Enable();
            }
            else {
                _shortcuts.StageGamePlay.Disable();
            }
        }

        private float? _musicResetTime;
        private float? _manualPlaySpeed;
        private bool _manualPlaySpeedUp;

        private void RegisterGamePlayShortcuts()
        {
            var actions = _shortcuts.StageGamePlay;

            actions.PauseResume.started += _ => _gamePlayManager.TogglePlayingState();
            actions.AutoResetPlay.started += _ =>
            {
                _musicResetTime = _gamePlayManager.CurrentTime;
                _gamePlayManager.Play();
            };
            actions.AutoResetPlay.canceled += _ =>
            {
                if (_musicResetTime is { } mrt) {
                    _gamePlayManager.Stop();
                    _gamePlayManager.CurrentTime = mrt;
                }
            };
            actions.ToMusicStart.started += _ => _gamePlayManager.CurrentTime = 0;
            actions.ToMusicEnd.started += _ => _gamePlayManager.CurrentTime = _gamePlayManager.GamePlayLength;
            actions.ManualPlay.started += ctx =>
            {
                _manualPlaySpeed = ctx.ReadValue<float>();
                PerformManualPlay();
            };
            actions.ManualPlay.canceled += ctx =>
            {
                _manualPlaySpeed = null;
                PerformManualPlay();
            };
            actions.ManualPlaySpeedUp.started += _ =>
            {
                _manualPlaySpeedUp = true;
                if (_manualPlaySpeed is not null)
                    PerformManualPlay();
            };
            actions.ManualPlaySpeedUp.canceled += _ =>
            {
                _manualPlaySpeedUp = false;
                if (_manualPlaySpeed is not null)
                    PerformManualPlay();
            };
            actions.ScrollPlay.performed += ctx =>
            {
                if (!_mouseInputHandler.IsHovering)
                    return;

                var delta = ctx.ReadValue<Vector2>().y;
                if (delta != 0f) {
                    var deltaTime = -delta * 0.001f * MainSystem.GlobalSettings.GameViewScrollSensitivity;
                    App.GamePlayManager.Nudge(deltaTime);
                }
            };

            void PerformManualPlay()
            {
                var multiplier = _manualPlaySpeedUp ? 5.0f : 2.5f;
                _gamePlayManager.SetManualPlaySpeed(multiplier * _manualPlaySpeed);
            }
        }

        #endregion

        #region StageSettings

        private void RegisterStageSettingsShortcuts()
        {
            const int NoteFallSpeedDelta = 5;
            const int MusicSpeedDelta = 1;

            var actions = _shortcuts.StageSettings;

            actions.EscapeFullScreen.started += _ => _stagePanel.IsFullScreen = false;
            actions.NoteFallSpeedUp.started += _ => _gameStageManager.NoteFallSpeed += NoteFallSpeedDelta;
            actions.NoteFallSpeedDown.started += _ => _gameStageManager.NoteFallSpeed -= NoteFallSpeedDelta;
            actions.MusicSpeedUp.started += _ => _gamePlayManager.MusicSpeed += MusicSpeedDelta;
            actions.MusicSpeedDown.started += _ => _gamePlayManager.MusicSpeed -= MusicSpeedDelta;
        }

        #endregion

        #region NoteEdit

        private void RegisterNoteEditShortcuts()
        {
            const float TimeDelta = 0.001f;
            const float TimeDeltaLarge = 0.01f;
            const float PositionDelta = 0.01f;
            const float PositionDeltaLarge = 0.1f;
            const float SizeDelta = 0.01f;
            const float SizeDeltaLarge = 0.1f;
            const float SpeedDelta = 0.01f;
            const float SpeedDeltaLarge = 0.1f;
            const float DurationDelta = 0.001f;
            const float DurationDeltaLarge = 0.01f;

            var actions = _shortcuts.NoteEdit;
            actions.SelectAllNotes.started += _ =>
            {
                if (_projectManager.CurrentChart is null)
                    return;
                _editingManager.NotesSelector.Reselect(_projectManager.CurrentChart.Notes);
            };
            actions.RemoveSelectedNotes.started += _ =>
            {
                App.Logger.LogTrace("RemoveSelectedNotes");
                if (_projectManager.CurrentChart is null)
                    return;
                _editingManager.ChartEditor.RemoveNotes(_projectManager.CurrentChart,
                    _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                    _editingManager.NotesSelector.SelectedWarningNotes.ToImmutableArray());
            };
            actions.Copy.started += _ =>
            {
                _editingManager.NotesClipBoard.SetClipBoard(
                    _editingManager.NotesSelector.SelectedNotes,
                    _editingManager.NotesSelector.SelectedWarningNotes);
            };
            actions.Cut.started += _ =>
            {
                if (_projectManager.CurrentChart is null)
                    return;

                _editingManager.NotesClipBoard.SetClipBoard(
                    _editingManager.NotesSelector.SelectedNotes,
                    _editingManager.NotesSelector.SelectedWarningNotes);
                _editingManager.ChartEditor.RemoveNotes(_projectManager.CurrentChart,
                    _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                    _editingManager.NotesSelector.SelectedWarningNotes.ToImmutableArray());
            };
            actions.Paste.started += _ => _placementCoordinator.PreparePaste();
            // TODO: memento的Chart检测
            actions.Redo.started += _ => _editingManager.OperationMemento.Redo();
            actions.Undo.started += _ => _editingManager.OperationMemento.Undo();
            actions.TimeDec.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesTime(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        _editingManager.NotesSelector.SelectedWarningNotes.ToImmutableArray(),
                        t => t - TimeDelta);
                }
            };
            actions.TimeInc.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesTime(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        _editingManager.NotesSelector.SelectedWarningNotes.ToImmutableArray(),
                        t => t + TimeDelta);
                }
            };
            actions.TimeDecLarge.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesTime(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        _editingManager.NotesSelector.SelectedWarningNotes.ToImmutableArray(),
                        t => t - TimeDeltaLarge);
                }
            };
            actions.TimeIncLarge.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesTime(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        _editingManager.NotesSelector.SelectedWarningNotes.ToImmutableArray(),
                        t => t + TimeDeltaLarge);
                }
            };
            actions.TimeDecByGrid.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesTime(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        _editingManager.NotesSelector.SelectedWarningNotes.ToImmutableArray(),
                        t => _editingManager.Grids.FloorToNearestNextTimeGridTime(t) ?? t);
                }
            };
            actions.TimeIncByGrid.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesTime(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        _editingManager.NotesSelector.SelectedWarningNotes.ToImmutableArray(),
                        t => _editingManager.Grids.CeilToNearestNextTimeGridTime(t) ?? t);
                }
            };
            actions.PositionLeft.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesPosition(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        p => p - PositionDelta);
                }
            };
            actions.PositionRight.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesPosition(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        p => p + PositionDelta);
                }
            };
            actions.PositionLeftLarge.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesPosition(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        p => p - PositionDeltaLarge);
                }
            };
            actions.PositionRightLarge.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesPosition(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        p => p + PositionDeltaLarge);
                }
            };
            actions.PositionLeftByGrid.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesPosition(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        p => _editingManager.Grids.FloorToNearestNextPositionGridPosition(p) ?? p);
                }
            };
            actions.PositionRightByGrid.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesPosition(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        p => _editingManager.Grids.CeilToNearestNextPositionGridPosition(p) ?? p);
                }
            };
            actions.PositionMirror.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesPosition(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        p => -p);
                }
            };
            actions.CoordQuantize.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesCoord(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        c => _editingManager.Grids.Quantize(c, true, true));
                }
            };
            actions.SizeDec.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesSize(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        s => s - SizeDelta);
                }
            };
            actions.SizeInc.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesSize(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        s => s + SizeDelta);
                }
            };
            actions.SizeDecLarge.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesSize(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        s => s - SizeDeltaLarge);
                }
            };
            actions.SizeIncLarge.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesSize(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        s => s + SizeDeltaLarge);
                }
            };
            actions.SpeedDec.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesSpeed(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        s => s - SpeedDelta);
                }
            };
            actions.SpeedInc.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesSpeed(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        s => s + SpeedDelta);
                }
            };
            actions.SpeedDecLarge.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesSpeed(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        s => s - SpeedDeltaLarge);
                }
            };
            actions.SpeedIncLarge.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesSpeed(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        s => s + SpeedDeltaLarge);
                }
            };
            actions.KindClick.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesKind(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        NoteModel.NoteKind.Click);
                }
            };
            actions.KindSlide.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesKind(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        NoteModel.NoteKind.Slide);
                }
            };
            actions.KindSwipe.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesKind(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        NoteModel.NoteKind.Swipe);
                }
            };
            actions.SoundAdd.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesSounds(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        true);
                }
            };
            actions.SoundRemove.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesSounds(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        false);
                }
            };
            actions.DurationDec.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesDuration(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        s => s - DurationDelta);
                }
            };
            actions.DurationInc.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesDuration(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        s => s + DurationDelta);
                }
            };
            actions.DurationDecLarge.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesDuration(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        s => s - DurationDeltaLarge);
                }
            };
            actions.DurationIncLarge.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesDuration(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        s => s + DurationDeltaLarge);
                }
            };
            actions.DurationDecByGrid.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesEndTime(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        s => _editingManager.Grids.FloorToNearestNextTimeGridTime(s) ?? s);
                }
            };
            actions.DurationIncByGrid.started += _ =>
            {
                if (_projectManager.CurrentChart is { } chart) {
                    _editingManager.ChartEditor.EditNotesEndTime(chart,
                        _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(),
                        s => _editingManager.Grids.CeilToNearestNextTimeGridTime(s) ?? s);
                }
            };
            actions.CreateHoldBetween.started += _ =>
            {
                if (_projectManager.CurrentChart is not { } chart)
                    return;

                var selector = _editingManager.NotesSelector;
                if (selector.SelectedNotes.Count != 2)
                    return;

                var prev = selector.SelectedNotes[0];
                var next = selector.SelectedNotes[1];

                _editingManager.ChartEditor.CreateHoldBetween(chart, prev, next);
            };
        }

        #endregion

        #region EditorSettings

        private void RegisterEditorSettingsShortcuts()
        {
            var actions = _shortcuts.EditorSettings;
            actions.SnapToGrids.started += _ =>
            {
                var placer = _editingManager.NotesPlacer;
                var val = !(placer.SnapToPositionGrids && placer.SnapToTimeGrids);
                placer.SnapToPositionGrids = val;
                placer.SnapToTimeGrids = val;
            };
            actions.PasteRememberPosition.started += _ => _editingManager.NotesPlacer.IsPastingRememberPosition = true;
            actions.PasteRememberPosition.canceled += _ => _editingManager.NotesPlacer.IsPastingRememberPosition = false;
            actions.PlaceNoteSlideFlag.started += _ => _editingManager.NotesPlacer.IsPlacingSlideRequested = true;
            actions.PlaceNoteSlideFlag.canceled += _ => _editingManager.NotesPlacer.IsPlacingSlideRequested = false;
            actions.PlaceSoundNote.started += _ => _editingManager.NotesPlacer.PlaceSpeedWarningNote = !_editingManager.NotesPlacer.PlaceSpeedWarningNote;
        }

        #endregion

        #region ProjectManagement

        private void RegisterProjectManagementShortcuts()
        {
            var actions = _shortcuts.ProjectManagement;
            // TODO:
            // actions.NewProject.started += _ => MainWindow.Views.MenuNavigationPageView.MenuCreateNewProjectAsync().Forget();
            // actions.OpenProject.started += _ => MainWindow.Views.MenuNavigationPageView.MenuOpenProjectAsync().Forget();
            // actions.SaveProject.started += _ => MainWindow.Views.MenuNavigationPageView.MenuSaveProjectAsync().Forget();
            // actions.SaveProjectAs.started += _ => MainWindow.Views.MenuNavigationPageView.MenuSaveProjectAsAsync().Forget();
            // TODO: ExportChartJsons Impl
        }

        #endregion
    }
}