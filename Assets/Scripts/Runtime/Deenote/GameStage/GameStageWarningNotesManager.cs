#nullable enable

using Deenote.Core.Extensions;
using Deenote.CoreB;
using Deenote.EditorModels;
using Deenote.EditorModels.Comparisons;
using Deenote.GamePlay;
using Deenote.Project;
using System;
using System.Collections.Generic;

namespace Deenote.GameStage
{
    /// <summary>
    /// Maintains the warning notes that are currently on stage. Warnings are not combo nodes
    /// and have no hit effect, so their time window is intentionally independent from
    /// <see cref="GameStageNotesManager"/>.
    /// </summary>
    public sealed class GameStageWarningNotesManager
    {
        private readonly GameStageManager _stage;
        private readonly GamePlayManager2 _gamePlay;
        private readonly ProjectManager2 _project;
        private readonly List<WarningNoteEditorModel> _trackingWarnings = new();

        internal GameStageWarningNotesManager(GameStageManager stage, GamePlayManager2 gamePlay, ProjectManager2 project)
        {
            _stage = stage;
            _gamePlay = gamePlay;
            _project = project;
        }

        public event Action<GameStageWarningNotesManager, ActiveNotesChangedEventArgs>? ActiveNotesChanged;

        internal ReadOnlySpan<WarningNoteEditorModel> ActiveNotes => _trackingWarnings.AsSpan();

        private void RefreshActiveVisibleNotes(float currentTime)
        {
            var chart = _project.CurrentChart;
            if (chart is null)
                return;

            _trackingWarnings.Clear();

            var activateTime = currentTime + _stage.GetNoteActiveAheadTime(_stage.PlacementNoteSpeed);
            var warnings = chart.WarningNotes;

            var idx = warnings.FindLowerBoundIndex(new NoteTimeComparable(currentTime));

            for (; idx < warnings.Count; idx++) {
                var warning = warnings[idx];
                if (warning.Time > activateTime)
                    break;

                _trackingWarnings.Add(warning);
            }

            ActiveNotesChanged?.Invoke(this, new(_trackingWarnings));
        }

        public void RefreshActiveNotes()
        {
            RefreshActiveVisibleNotes(_gamePlay.CurrentTime);
        }

        internal void ShiftActiveNotes()
        {
            RefreshActiveNotes();
        }

        public readonly struct ActiveNotesChangedEventArgs
        {
            private readonly List<WarningNoteEditorModel> _notes;
            public ReadOnlySpan<WarningNoteEditorModel> ActiveNotes => _notes.AsSpan();

            internal ActiveNotesChangedEventArgs(List<WarningNoteEditorModel> activeNotes)
            {
                _notes = activeNotes;
            }
        }
    }
}
