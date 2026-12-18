using Cysharp.Threading.Tasks;
using Deenote.Core.GameStage;
using Deenote.CoreB.Notification;
using Deenote.CoreB.Notification.Collections;
using Deenote.Editing;
using Deenote.Editing.Grids;
using Deenote.EditorModels;
using Deenote.Entities;
using Deenote.Entities.Models;
using Deenote.GamePlay;
using Deenote.GameStage.Grids;
using Deenote.GameStage.Themes;
using Deenote.GameStage.UI;
using Deenote.GameStage.World;
using Deenote.Project;
using System;

namespace Deenote.GameStage
{
    public sealed partial class GameStageManager
    {
        private readonly IGameStagePerspectiveViewPanel _foreground;

        private readonly ProjectManager2 _projectManager;
        private readonly GamePlayManager2 _gamePlayManager;
        private readonly StageNotesPlacer2 _notePlacer;
        private readonly EditorGrids _editorGrids;

        public IGameStagePerspectiveViewPanel ForegroundViewPanel => _foreground;
        public GameStageThemeManager ThemeManager { get; }
        public GameStageGridsManager GridsManager { get; }
        public GameStageNotesManager NotesManager { get; private set; }
        public GameStageWarningNotesManager WarningNotesManager { get; private set; } = default!;

        public GameStageConfig Config => GameStage!.Config;
        public IGameStageStrategy Strategy { get; } = new DeemoGameStageStrategy();
        private IGameStageNoteFactory? NoteFactory { get; set; }

        public GameStageController? GameStage => ThemeManager.CurrentStage;

        internal GameStageManager(IGameStagePerspectiveViewPanel foreground,
            ProjectManager2 projectManager, GamePlayManager2 gamePlayManager, StageNotesPlacer2 notePlacer, AppGlobalConfigs appConfig,
            EditorGrids editorGrids, Func<float> getPlacingSpeed)
        {
            _foreground = foreground;
            _projectManager = projectManager;
            _gamePlayManager = gamePlayManager;
            _notePlacer = notePlacer;
            _editorGrids = editorGrids;

            ThemeManager = new(appConfig.BuiltinStageThemes);
            GridsManager = new(this, gamePlayManager, editorGrids, getPlacingSpeed);
            _editorGrids.RegisterPropertyChanged((s, e) =>
            {
                if (e.Match(nameof(s.TimeGridVisible)))
                    PropertyChanged?.Invoke(this, nameof(IsTimeGridsVisible));
                if (e.Match(nameof(s.PositionGridVisible)))
                    PropertyChanged?.Invoke(this, nameof(IsPositionGridsVisible));
            });
            NotesManager = new(this, gamePlayManager, projectManager);


            ThemeManager.RegisterPropertyChanged((s, e) =>
            {
                if (e.Match(nameof(s.CurrentStage))) {
                    PropertyChanged?.Invoke(this, nameof(GameStage));

                    if (s.CurrentStage is { } stage) {
                        MainSystem.GamePlayManager.OnStageLoaded(stage);
                        OnGameStageLoaded(stage);

                        stage.OnInstantiate(this);
                    }
                }
                if (e.Match(nameof(s.CurrentTheme))) {
                    App.Logger.LogTrace($"Stage theme changed, sync foreground view");
                    _foreground.ApplyStageAsync(async parent =>
                    {
                        return await s.LoadCurrentThemeForegroundAsync(parent);
                    });
                }
            });
            _projectManager.RegisterPropertyChanged((s, e, t) =>
            {
                if (e.Match(nameof(s.CurrentChart))) {
                    if (s.CurrentChart is not null)
                        CheckCollision(s.CurrentChart);
                    NotesManager.RefreshActiveNotes();
                    WarningNotesManager.RefreshActiveNotes();

                    if (_cache_Chart is not null) {
                        _cache_Chart.Notes.ItemsBatchPropertyChanged -= OnChartNotesPropertyChanged;
                        _cache_Chart.WarningNotes.ItemsBatchPropertyChanged -= OnChartWarningNotesPropertyChanged;
                    }
                    _cache_Chart = s.CurrentChart;
                    if (_cache_Chart is not null) {
                        _cache_Chart.Notes.ItemsBatchPropertyChanged += OnChartNotesPropertyChanged;
                        _cache_Chart.WarningNotes.ItemsBatchPropertyChanged += OnChartWarningNotesPropertyChanged;
                    }
                }

                (s.CurrentChart?.StageNotes).AsNestedRegisterCollectionChangedAndInvoke(nameof(s.CurrentChart), e, t, (s, e) =>
                {
                    App.Logger.LogTrace($"Note collection changed, refresh active notes");
                    NotesManager.RefreshActiveNotes();
                });
                (s.CurrentChart?.WarningNotes).AsNestedRegisterCollectionChangedAndInvoke(nameof(s.CurrentChart), e, t, (s, e) =>
                {
                    App.Logger.LogTrace($"Warning note collection changed, refresh active notes");
                    WarningNotesManager.RefreshActiveNotes();
                });
            });

            App.Current.UnscaledTick += e =>
            {
                // chino added this to fix preview stutter, while this looks weird to call every frame
                foreach (var note in _activeNotes) {
                    note.RefreshStageDeltaTime();
                }
                WarningNotesManager.RefreshActiveNotes();
            };
        }

        private void OnChartNotesPropertyChanged(ObservableList<NoteEditorModel> s, BatchPropertyChangedEventArgs e)
        {
            App.Logger.LogTrace($"Chart notes property changed, refresh active notes");
            var n = default(NoteEditorModel);
            if (e.MatchAny(nameof(n.Time), nameof(n.Speed), nameof(n.ActualDuration))) {
                NotesManager.RefreshActiveNotes();
            }
            else {
                foreach (var note in _activeNotes) {
                    note.RefreshVisual();
                }
            }
        }

        private void OnChartWarningNotesPropertyChanged(ObservableList<WarningNoteEditorModel> s, BatchPropertyChangedEventArgs e)
        {
            var n = default(WarningNoteEditorModel);
            if (e.Match(nameof(n.Time))) {
                WarningNotesManager.RefreshActiveNotes();
            }
        }

        public void PostConstructor()
        {
            WarningNotesManager = new(this, _gamePlayManager, _projectManager);

            RegisterConfigurations();
            RegisterCustomPropertiesConfigurations();

            Ctor_Notes();
        }

        /// <summary>
        /// For a note that speed = 1, the duration from the note activated to the note reach the judge line
        /// </summary>
        public float StandardNoteActiveAheadTime
        {
            get {
                var fSpeed = Strategy.GetNoteFallSpeedInternal(this.ActualNoteFallSpeed);
                return Config.NoteAppearAheadTimeFactor / fSpeed;
            }
        }

        public float GetNoteActiveAheadTime(float noteSpeed) => StandardNoteActiveAheadTime / noteSpeed;

        private void OnGameStageLoaded(GameStageController stage)
        {
            if (NoteFactory is not null) {
                foreach (var note in _activeNotes)
                    NoteFactory.Release(note);
                foreach (var warningNote in _activeWarningNotes)
                    NoteFactory.Release(warningNote);
                foreach (var indicator in _activeIndicators)
                    NoteFactory.Release(indicator);
                _activeNotes.Clear();
                _activeWarningNotes.Clear();
                _activeIndicators.Clear();
                NoteFactory.Dispose();
            }
            NoteFactory = new DefaultGameStageNoteFactory(Config, stage);
            RefreshStageVisibleNotes(NotesManager.ActiveNotes);
            RefreshStageVisibleWarningNotes(WarningNotesManager.ActiveNotes);
        }

        private void RefreshStageVisibleNotes()
        {
            RefreshStageVisibleNotes(NotesManager.ActiveNotes);
            RefreshStageVisibleWarningNotes(WarningNotesManager.ActiveNotes);
        }

        private void CheckCollision(ChartEditorModel chart)
        {
            // for (int i = 0; i < chart.NoteNodes.Count; i++) {
            //     if (chart.NoteNodes[i] is not NoteModel note)
            //         continue;

            //     for (int j = i + 1; j < chart.NoteNodes.Count; j++) {
            //         if (chart.NoteNodes[j] is not NoteModel noteCmp)
            //             continue;

            //         if (!EntityArgs.IsTimeCollided(note, noteCmp))
            //             break;
            //         if (EntityArgs.IsPositionCollided(note, noteCmp)) {
            //             note.CollisionCount++;
            //             noteCmp.CollisionCount++;
            //         }
            //     }
            // }
        }
    }
}