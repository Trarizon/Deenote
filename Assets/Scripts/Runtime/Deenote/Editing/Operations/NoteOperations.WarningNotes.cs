using Deenote.EditorModels;
using System;
using System.Collections.Immutable;

namespace Deenote.Editing.Operations
{
    partial class NoteOperations
    {
        public static EditNotesPropertyOperation<WarningNoteEditorModel, float> GetEditWarningNotesTimeOperation(this ChartEditorModel chart, ImmutableArray<WarningNoteEditorModel> notes, float value)
            => new EditWarningNoteTimePropertyOperation(chart, notes, new(value));

        public static EditNotesPropertyOperation<WarningNoteEditorModel, float> GetEditWarningNotesTimeOperation(this ChartEditorModel chart, ImmutableArray<WarningNoteEditorModel> notes, Func<float, float> valueSelector)
            => new EditWarningNoteTimePropertyOperation(chart, notes, new(valueSelector));

        private sealed class EditWarningNoteTimePropertyOperation : EditNotesPropertyOperation<WarningNoteEditorModel, float>
        {
            internal EditWarningNoteTimePropertyOperation(ChartEditorModel chart, ImmutableArray<WarningNoteEditorModel> notes, ValueProvider<float> newValueProvider)
                : base(chart, notes, note => note.Time, newValueProvider)
            { }

            protected override void SetValue(int index, float value, bool inUndoing)
            {
                Notes[index].Time = value;
            }
        }
    }
}