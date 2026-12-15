using Deenote.CoreB.Notification.Collections;
using Deenote.EditorModels.Comparisons;
using System;
using System.Collections.Generic;

namespace Deenote.EditorModels
{
    partial class ChartEditorModel
    {
        private static void AddWithOrder<T>(ObservableList<T> list, T item, IComparer<T> comparer)
        {
            var index = list.BinarySearch(item, comparer);
            if (index < 0)
                index = ~index;
            list.Insert(index, item);
        }

        private static bool RemoveWithOrder<T>(ObservableList<T> list, T item, IComparer<T> comparer)
        {
            var index = list.BinarySearch(item, comparer);
            if (index >= 0) {
                list.RemoveAt(index);
                return true;
            }
            return false;
        }

        internal void AddNoteEditorModel(NoteEditorModel note)
        {
            NoteHelpers.UpdateCollisionPreAdding(this, note);
            AddWithOrder(_notes, note, ModelComparers.TimeUnique);

            AddWithOrder(_stageNotes, note, ModelComparers.TimeUnique);
            if (note.IsHold) {
                AddWithOrder(_stageNotes, note.Tail, ModelComparers.TimeUnique);
            }
        }

        internal void RemoveNoteEditorModel(NoteEditorModel note)
        {
            RemoveWithOrder(_notes, note, ModelComparers.TimeUnique);
            NoteHelpers.UpdateCollisionsPostRemoving(this, note);

            var removed = RemoveWithOrder(_stageNotes, note, ModelComparers.TimeUnique);
            if (removed && note.IsHold) {
                RemoveWithOrder(_stageNotes, note.Tail, ModelComparers.TimeUnique);
            }
        }
    }
}
