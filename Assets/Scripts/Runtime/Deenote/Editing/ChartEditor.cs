using Deenote.Core;
using Deenote.Editing.Operations;
using Deenote.EditorModels;
using Deenote.EditorModels.Comparisons;
using Deenote.Entities.Operations;
using Deenote.Project;
using System;
using System.Collections.Immutable;

namespace Deenote.Editing
{
    public sealed partial class ChartEditor
    {
        private OperationMemento2 _operations;
        private ProjectManager2 _projectManager;
        private ChartNotesSelector _notesSelector;

        internal ChartEditor(OperationMemento2 operations, ProjectManager2 projectManager, ChartNotesSelector notesSelector)
        {
            _operations = operations;
            _projectManager = projectManager;
            _notesSelector = notesSelector;
        }

        private void OnNoteCollectionChanged()
        {
            Asserts.InOrder(_projectManager.CurrentChart!.StageNotes, ModelComparers.TimeUnique);
            App.GameStageManager.ForEditorUpdateNotes(true, false);
            App.GamePlayManager.ForEditorUpdateAudio(true, false);
        }

        public void AddNote(NoteEditorModel note) => AddNote(_projectManager.CurrentChart!, note);

        public void AddNote(ChartEditorModel chart, NoteEditorModel note)
        {
            var op = chart.GetAddNoteOperation(note)
                .OnRedone(note =>
                {
                    _notesSelector.ClearSelection();
                    OnNoteCollectionChanged();
                })
                .OnUndone(note => OnNoteCollectionChanged());
            _operations.Do(op);
        }

        public void AddNotes(ReadOnlySpan<NoteEditorModel> notes) => AddNotes(_projectManager.CurrentChart!, notes);

        public void AddNotes(ChartEditorModel chart, ReadOnlySpan<NoteEditorModel> notes)
        {
            if (notes.IsEmpty)
                return;

            if (notes.Length == 1) {
                AddNote(chart, notes[0]);
                return;
            }

            var op = chart.GetAddNotesOperation(notes.ToImmutableArray())
                .OnRedone(notes =>
                {
                    _notesSelector.Reselect(notes.AsSpan());
                    OnNoteCollectionChanged();
                })
                .OnUndone(notes =>
                {
                    _notesSelector.SelectedNotes.RemoveAll(notes, (ns, n) => ns.Contains(n));
                    OnNoteCollectionChanged();
                    Asserts.InOrder(chart.StageNotes, ModelComparers.TimeUnique);
                });
            _operations.Do(op);
        }

        public void RemoveNotes(ChartEditorModel chart, ReadOnlySpan<NoteEditorModel> notes)
        {
            if (notes.IsEmpty)
                return;

            var op = GetRemoveNotesOperation(chart, notes);
            _operations.Do(op);
        }

        public IUndoableOperation GetRemoveNotesOperation(ChartEditorModel chart, ReadOnlySpan<NoteEditorModel> notes)
        {
            return chart.GetRemoveNotesOperation(notes.ToImmutableArray())
                .OnRedone(notes =>
                {
                    _notesSelector.ClearSelection();
                    OnNoteCollectionChanged();
                })
                .OnUndone(notes =>
                {
                    _notesSelector.SelectedNotes.AddRange(notes.AsSpan());
                    OnNoteCollectionChanged();
                    Asserts.InOrder(chart.StageNotes, ModelComparers.TimeUnique);
                });
        }
    }
}