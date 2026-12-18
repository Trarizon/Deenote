using Deenote.CoreB.Notification;
using Deenote.EditorModels.Comparisons;
using System;

namespace Deenote.EditorModels
{
    partial class ChartEditorModel
    {
        private Action<NoteEditorModel, PropertyChangedEventArgs> _notesPropertyChanged = default!;

        private void Initialize_Notes()
        {
            _notesPropertyChanged = _Note_PropertyChanged;

            _notes.RegisterCollectionChangedAndInvoke((s, e) =>
            {
                foreach (var n in e.AddedItems) {
                    n.PropertyChanged += _notesPropertyChanged;
                }
                foreach (var n in e.RemovedItems) {
                    n.PropertyChanged -= _notesPropertyChanged;
                }
            });
        }

        private void _Note_PropertyChanged(NoteEditorModel note, PropertyChangedEventArgs e)
        {
            // Tail handling
            
            if (e.Match(nameof(note.ActualDuration))) {
                if (note.ActualDuration > 0) {
                    var tail = note.Tail!;
                    var idx = _stageNotes.BinarySearch(tail, ModelComparers.TimeUnique);
                    if (idx >= 0) {
                        MoveWithOrder(_stageNotes, idx, new NoteTimeUniqueComparable(tail.Uid, tail.Time));
                    }
                    else {
                        AddWithOrder(_stageNotes, tail, ModelComparers.TimeUnique);
                    }
                }
                else {
                    var tail = note.GetBackingTailModel();
                    if (tail is not null) {
                        var idx = _stageNotes.BinarySearch(tail, ModelComparers.TimeUnique);
                        if (idx >= 0) {
                            _stageNotes.RemoveAt(idx);
                        }
                    }
                }
            }

            // Time handling

            bool stageSortRequired = false;
            if (e.Match(nameof(note.Time))) {
                _notes.Sort(ModelComparers.TimeUnique);
                stageSortRequired = true;
            }
            if (e.Match(nameof(note.EndTime))) {
                stageSortRequired = true;
            }

            if (stageSortRequired) {
                _stageNotes.Sort(ModelComparers.TimeUnique);
            }
        }
    }
}