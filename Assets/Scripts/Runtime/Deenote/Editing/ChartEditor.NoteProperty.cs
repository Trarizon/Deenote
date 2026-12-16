using Deenote.Editing.Operations;
using Deenote.EditorModels;
using Deenote.Entities;
using System;
using System.Collections.Immutable;

namespace Deenote.Editing
{
    partial class ChartEditor
    {
        public void EditNotesCoord(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, Func<NoteCoord, NoteCoord> valueSelector)
        {
            _operations.Do(chart.GetEditNotesCoordOperation(notes, valueSelector));
            // TODO: 本来应该有个OnNotePropertyEdited，然后手动触发一些东西
            // 不过这次尝试考虑一下用Chart和Note自带的通知来触发
        }
    }
}
