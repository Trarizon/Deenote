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
        public static AddNotesOperation GetAddNoteOperation(this ChartEditorModel chart, NoteEditorModel note)
            => new AddNotesOperation(chart, ImmutableArray.Create(note));

        public static AddNotesOperation GetAddNotesOperation(this ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes)
            => new AddNotesOperation(chart, notes);

        public static RemoveNotesOperation GetRemoveNotesOperation(this ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes)
            => new RemoveNotesOperation(chart, notes);

        public sealed class AddNotesOperation : NotifiableChartOperation<ImmutableArray<NoteEditorModel>>
        {
            private readonly NoteEditorModel[] _notes;

            public AddNotesOperation(ChartEditorModel chart, ImmutableArray<NoteEditorModel> args)
                : base(chart)
            {
                _notes = ImmutableCollectionsMarshal.AsArray(args) ?? Array.Empty<NoteEditorModel>();
            }

            protected override ImmutableArray<NoteEditorModel> Redo()
            {
                App.Logger.LogInfo("AddNotesOperation Redo");

                foreach (var note in _notes)
                    Chart.AddNoteEditorModel(note);

                NoteHelpers.AssertValidChart(Chart);

                return ImmutableArray<NoteEditorModel>.Empty;
            }

            protected override ImmutableArray<NoteEditorModel> Undo()
            {
                App.Logger.LogInfo("AddNotesOperation Undo");

                foreach (var note in _notes)
                    Chart.RemoveNoteEditorModel(note);

                NoteHelpers.AssertValidChart(Chart);

                return ImmutableArray<NoteEditorModel>.Empty;
            }
        }

        public sealed class RemoveNotesOperation : NotifiableChartOperation<ImmutableArray<NoteEditorModel>>
        {
            private readonly NoteEditorModel[] _notes;
            private readonly IOperation _unlinkOperation;

            public RemoveNotesOperation(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes)
                : base(chart)
            {
                _unlinkOperation = chart.GetEditNotesKindOperation(notes, NoteModel.NoteKind.Click);
                _notes = ImmutableCollectionsMarshal.AsArray(notes) ?? Array.Empty<NoteEditorModel>();
            }

            protected override ImmutableArray<NoteEditorModel> Redo()
            {
                App.Logger.LogInfo("RemoveNotesOperation Redo");

                _unlinkOperation.Redo();
                foreach (var note in _notes)
                    Chart.RemoveNoteEditorModel(note);

                NoteHelpers.AssertValidChart(Chart);

                return ImmutableArray<NoteEditorModel>.Empty;
            }

            protected override ImmutableArray<NoteEditorModel> Undo()
            {
                App.Logger.LogInfo("RemoveNotesOperation Undo");

                _unlinkOperation.Undo();
                foreach (var note in _notes)
                    Chart.AddNoteEditorModel(note);

                NoteHelpers.AssertValidChart(Chart);

                return ImmutableArray<NoteEditorModel>.Empty;
            }
        }
    }
}
