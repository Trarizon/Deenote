using Deenote.Editing.Operations.Components;
using Deenote.EditorModels;
using Deenote.Entities.Models;
using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices;

namespace Deenote.Editing.Operations
{
    internal static class ChartOperations
    {
        public static AddNotesOperation GetAddNotesOperation(this ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, ImmutableArray<WarningNoteEditorModel> warningNotes)
            => new AddNotesOperation(chart, notes, warningNotes);

        public static AddNotesOperation GetAddNotesOperation(this ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes)
            => new AddNotesOperation(chart, notes, ImmutableArray<WarningNoteEditorModel>.Empty);

        public static RemoveNotesOperation GetRemoveNotesOperation(this ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, ImmutableArray<WarningNoteEditorModel> warningNotes)
            => new RemoveNotesOperation(chart, notes, warningNotes);

        public static RemoveNotesOperation GetRemoveNotesOperation(this ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes)
            => new RemoveNotesOperation(chart, notes, ImmutableArray<WarningNoteEditorModel>.Empty);

        public sealed class AddNotesOperation : NotifiableChartOperation<ImmutableArray<NoteEditorModel>>
        {
            private readonly NoteEditorModel[] _notes;
            private readonly WarningNoteEditorModel[] _warningNotes;

            public AddNotesOperation(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, ImmutableArray<WarningNoteEditorModel> warningNotes)
                : base(chart)
            {
                _notes = ImmutableCollectionsMarshal.AsArray(notes) ?? Array.Empty<NoteEditorModel>();
                _warningNotes = ImmutableCollectionsMarshal.AsArray(warningNotes) ?? Array.Empty<WarningNoteEditorModel>();
            }

            protected override ImmutableArray<NoteEditorModel> Redo()
            {
                App.Logger.LogInfo("AddNotesOperation Redo");

                foreach (var note in _notes)
                    Chart.AddNoteEditorModel(note);
                foreach (var warningNote in _warningNotes)
                    Chart.AddWarningNoteEditorModel(warningNote);

                NoteHelpers.AssertValidChart(Chart);

                return ImmutableArray<NoteEditorModel>.Empty;
            }

            protected override ImmutableArray<NoteEditorModel> Undo()
            {
                App.Logger.LogInfo("AddNotesOperation Undo");

                foreach (var note in _notes)
                    Chart.RemoveNoteEditorModel(note);
                foreach (var warningNote in _warningNotes)
                    Chart.RemoveWarningNoteEditorModel(warningNote);

                NoteHelpers.AssertValidChart(Chart);

                return ImmutableArray<NoteEditorModel>.Empty;
            }
        }

        public sealed class RemoveNotesOperation : NotifiableChartOperation<ImmutableArray<NoteEditorModel>>
        {
            private readonly NoteEditorModel[] _notes;
            private readonly WarningNoteEditorModel[] _warningNotes;
            private readonly IOperation? _unlinkOperation;

            public RemoveNotesOperation(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, ImmutableArray<WarningNoteEditorModel> warningNotes)
                : base(chart)
            {
                _unlinkOperation = notes.Length == 0 ? null : chart.GetEditNotesKindOperation(notes, NoteModel.NoteKind.Click);
                _notes = ImmutableCollectionsMarshal.AsArray(notes) ?? Array.Empty<NoteEditorModel>();
                _warningNotes = ImmutableCollectionsMarshal.AsArray(warningNotes) ?? Array.Empty<WarningNoteEditorModel>();
            }

            protected override ImmutableArray<NoteEditorModel> Redo()
            {
                App.Logger.LogInfo("RemoveNotesOperation Redo");

                _unlinkOperation?.Redo();
                foreach (var note in _notes)
                    Chart.RemoveNoteEditorModel(note);
                foreach (var warningNote in _warningNotes)
                    Chart.RemoveWarningNoteEditorModel(warningNote);

                NoteHelpers.AssertValidChart(Chart);

                return ImmutableArray<NoteEditorModel>.Empty;
            }

            protected override ImmutableArray<NoteEditorModel> Undo()
            {
                App.Logger.LogInfo("RemoveNotesOperation Undo");

                _unlinkOperation?.Undo();
                foreach (var note in _notes)
                    Chart.AddNoteEditorModel(note);
                foreach (var warningNote in _warningNotes)
                    Chart.AddWarningNoteEditorModel(warningNote);

                NoteHelpers.AssertValidChart(Chart);

                return ImmutableArray<NoteEditorModel>.Empty;
            }
        }
    }
}
