using Deenote.CoreB.Notification.Collections;
using Deenote.EditorModels;
using Deenote.Entities;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Runtime.InteropServices;

namespace Deenote.Editing
{
    public sealed class NotesClipBoard2
    {
        private const int Capacity = 1;

        private readonly ObservableList<ClipBoardRecord> _records;

        public ClipBoardRecord? Current => _records.Count > 0 ? _records[^1] : null;

        public NotesClipBoard2()
        {
            _records = new(Capacity);
        }

        public void SetClipBoard(ClipBoardRecord record)
        {
            if (_records.Count == Capacity)
                _records.RemoveAt(0);
            _records.Add(record);
        }

        public void SetClipBoard(IReadOnlyList<NoteEditorModel> notes, IReadOnlyList<WarningNoteEditorModel> warningNotes)
        {
            NoteCoord coord;
            if (notes.Count > 0) coord = notes[0].PositionCoord;
            else if (warningNotes.Count > 0) coord = new NoteCoord(0, warningNotes[0].Time);
            else return;
            SetClipBoard(notes, warningNotes, coord);
        }

        public void SetClipBoard(IReadOnlyList<NoteEditorModel> notes, IReadOnlyList<WarningNoteEditorModel> warningNotes, NoteCoord baseCoord)
        {
            if (notes.Count == 0 && warningNotes.Count == 0)
                return;

            var notePrototypes = notes.Count > 0 ? new NotePrototypeModel[notes.Count] : Array.Empty<NotePrototypeModel>();
            for (int i = 0; i < notes.Count; i++) {
                var prototype = new NotePrototypeModel();
                prototype.FromModelNonLinkInfo(notes[i], baseCoord);
                notePrototypes[i] = prototype;
            }
            NoteHelpers.CloneLinkInfos(notes, notePrototypes);

            var warningsPrototypes = warningNotes.Count > 0 ? new WarningNotePrototypeModel[warningNotes.Count] : Array.Empty<WarningNotePrototypeModel>();
            for (int i = 0; i < warningNotes.Count; i++) {
                var prototype = new WarningNotePrototypeModel();
                prototype.FromModel(warningNotes[i], baseCoord);
                warningsPrototypes[i] = prototype;
            }

            SetClipBoard(new ClipBoardRecord {
                BaseCoord = baseCoord,
                Notes = ImmutableCollectionsMarshal.AsImmutableArray(notePrototypes),
                WarningNotes = ImmutableCollectionsMarshal.AsImmutableArray(warningsPrototypes),
            });
        }

        public struct ClipBoardRecord
        {
            public NoteCoord BaseCoord;
            public ImmutableArray<NotePrototypeModel> Notes;
            public ImmutableArray<WarningNotePrototypeModel> WarningNotes;
        }
    }
}
