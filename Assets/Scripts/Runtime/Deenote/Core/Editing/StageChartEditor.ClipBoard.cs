#nullable enable

using Deenote.EditorModels;
using System;
using System.Linq;

namespace Deenote.Core.Editing
{
    // Deprecated
    partial class StageChartEditor
    {
        private NotesClipBoard _noteClipBoard_bf = default!;
        // public NotesClipBoard ClipBoard => _noteClipBoard_bf;

        // private void Awake_ClipBoard()
        // {
        //     _noteClipBoard_bf = new();
        // }

        // [Obsolete("Use NotesClipBoard instead")]
        // public void CopySelectedNotes()
        // {
        //     App.EditingManager.NotesClipBoard.SetClipBoard(Selector.SelectedNotes.ToArray().Select(NoteEditorModel.FromData).ToArray(), Array.Empty<WarningNoteEditorModel>());
        //     return;
            
        //     if (Selector.SelectedNotes.IsEmpty)
        //         return;

        //     Placer.CancelPlaceNote();
        //     ClipBoard.SetNotes(Selector.SelectedNotes);
        // }

        // [Obsolete("Use NotesClipBoard instead")]
        // public void CutSelectedNotes()
        // {
        //     CopySelectedNotes();
        //     RemoveNotes(Selector.SelectedNotes);
        // }

        // [Obsolete("Use NotesClipBoard instead")]
        // public void PasteNotes()
        // {
        //     if (ClipBoard.Notes.IsEmpty)
        //         return;

        //     Placer.PreparePasteClipBoard();
        // }
    }
}