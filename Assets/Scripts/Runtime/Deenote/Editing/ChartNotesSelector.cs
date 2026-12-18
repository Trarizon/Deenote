using Deenote.CoreB.Notification;
using Deenote.CoreB.Notification.Collections;
using Deenote.EditorModels;
using Deenote.Entities.Models;
using Deenote.Project;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Deenote.Editing
{
    public class ChartNotesSelector
    {
        private readonly BatchObservableList<NoteEditorModel> _selectedNotes = new();
        private readonly BatchObservableList<WarningNoteEditorModel> _selectedWarningNotes = new();

        public BatchObservableList<NoteEditorModel> SelectedNotes => _selectedNotes;
        public BatchObservableList<WarningNoteEditorModel> SelectedWarningNotes => _selectedWarningNotes;

        public ChartNotesSelector(ProjectManager2 projectManager)
        {
            projectManager.RegisterPropertyChangedAndInvoke((s, e) =>
            {
                if (e.Match(nameof(s.CurrentChart))) {
                    _selectedNotes.Clear();
                    _selectedWarningNotes.Clear();
                }
            });

            SelectedNotes.CollectionChanged += (s, e) =>
            {
                foreach (var rmv in e.RemovedItems) {
                    rmv.IsSelected = false;
                }
                foreach (var add in e.AddedItems) {
                    add.IsSelected = true;
                }
            };
            SelectedWarningNotes.CollectionChanged += (s, e) =>
            {
                foreach (var rmv in e.RemovedItems) {
                    rmv.IsSelected = false;
                }
                foreach (var add in e.AddedItems) {
                    add.IsSelected = true;
                }
            };
        }

        public void ClearSelection()
        {
            _selectedNotes.Clear();
            _selectedWarningNotes.Clear();
        }

        public void Reselect(ReadOnlySpan<NoteEditorModel> notes, ReadOnlySpan<WarningNoteEditorModel> warningNotes)
        {
            SelectedNotes.Replace(notes);
            SelectedWarningNotes.Replace(warningNotes);
        }

        public void Reselect(IEnumerable<NoteEditorModel> notes)
        {
            SelectedNotes.Replace(notes);
            SelectedWarningNotes.Clear();
        }

        public void Reselect(ReadOnlySpan<NoteEditorModel> notes) => Reselect(notes, ReadOnlySpan<WarningNoteEditorModel>.Empty);
        public void Reselect(NoteEditorModel note) => Reselect(MemoryMarshal.CreateReadOnlySpan(ref note, 1));
        public void Reselect(ReadOnlySpan<WarningNoteEditorModel> notes) => Reselect(ReadOnlySpan<NoteEditorModel>.Empty, notes);
        public void Reselect(WarningNoteEditorModel note) => Reselect(MemoryMarshal.CreateReadOnlySpan(ref note, 1));
    }
}