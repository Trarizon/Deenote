using Deenote.Editing.Operations;
using Deenote.Editing.Operations.Components;
using Deenote.EditorModels;
using Deenote.Entities;
using Deenote.Entities.Models;
using System;
using System.Collections.Immutable;

namespace Deenote.Editing
{
    public sealed partial class ChartEditor
    {
        private static readonly ImmutableArray<PianoSoundValueModel> DefaultNoteSounds = ImmutableArray.Create(new PianoSoundValueModel(0f, 0f, 72, 0));

        private OperationMemento2 _operations;
        private ChartNotesSelector _notesSelector;

        internal ChartEditor(OperationMemento2 operations, ChartNotesSelector notesSelector)
        {
            _operations = operations;
            _notesSelector = notesSelector;
        }

        #region Add / Remove

        public void AddNote(ChartEditorModel chart, NoteEditorModel note)
        {
            var op = chart.GetAddNotesOperation(ImmutableArray.Create(note))
                .OnRedone(note =>
                {
                    _notesSelector.ClearSelection();
                });
            _operations.Do(op);
        }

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
                })
                .OnUndone(notes =>
                {
                    _notesSelector.SelectedNotes.RemoveAll(notes, (ns, n) => ns.Contains(n));
                });
            _operations.Do(op);
        }

        public void RemoveNote(ChartEditorModel chart, NoteEditorModel note) => RemoveNotes(chart, ImmutableArray.Create(note), ImmutableArray<WarningNoteEditorModel>.Empty);

        public void RemoveNotes(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, ImmutableArray<WarningNoteEditorModel> warningNotes)
        {
            if (notes.IsEmpty)
                return;

            var op = GetRemoveNotesOperation(chart, notes, warningNotes);
            _operations.Do(op);
        }

        public IOperation GetRemoveNotesOperation(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, ImmutableArray<WarningNoteEditorModel> warningNotes)
        {
            return chart.GetRemoveNotesOperation(notes, warningNotes)
                .OnRedone(notes =>
                {
                    _notesSelector.ClearSelection();
                })
                .OnUndone(notes =>
                {
                    _notesSelector.SelectedNotes.AddRange(notes.AsSpan());
                });
        }

        #endregion

        #region NoteProperty

        public void EditNotesCoord(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, Func<NoteCoord, NoteCoord> valueSelector)
        {
            if (notes.Length == 0)
                return;

            // TODO: Time需要clamp到AudioLength
            _operations.Do(chart.GetEditNotesCoordOperation(notes, valueSelector));
            // TODO: 本来应该有个OnNotePropertyEdited，然后手动触发一些东西
            // 不过这次尝试考虑一下用Chart和Note自带的通知来触发
        }

        public void EditNotesTime(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, ImmutableArray<WarningNoteEditorModel> warningNotes, Func<float, float> valueSelector)
        {
            var notesOp = notes.Length == 0 ? null : chart.GetEditNotesTimeOperation(notes, valueSelector);
            var warningsOp = warningNotes.Length == 0 ? null : chart.GetEditWarningNotesTimeOperation(warningNotes, valueSelector);

            if (notesOp is null && warningsOp is null)
                return;

            _operations.Do(Operation.Combine(notesOp, warningsOp));
        }

        public void EditNotesTime(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, ImmutableArray<WarningNoteEditorModel> warningNotes, float value)
        {
            var notesOp = notes.Length == 0 ? null : chart.GetEditNotesTimeOperation(notes, value);
            var warningsOp = warningNotes.Length == 0 ? null : chart.GetEditWarningNotesTimeOperation(warningNotes, value);

            if (notesOp is null && warningsOp is null)
                return;

            _operations.Do(Operation.Combine(notesOp, warningsOp));
        }

        public void EditNotesPosition(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, Func<float, float> valueSelector)
        {
            if (notes.Length == 0)
                return;

            var notesOp = chart.GetEditNotesPositionOperation(notes, valueSelector);
            _operations.Do(notesOp);
        }

        public void EditNotesPosition(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, float value)
        {
            if (notes.IsEmpty)
                return;

            var notesOp = chart.GetEditNotesPositionOperation(notes, value);
            _operations.Do(notesOp);
        }

        public void EditNotesSize(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, float value)
        {
            if (notes.IsEmpty)
                return;

            var notesOp = chart.GetEditNotesOperation(notes, value, n => n.Size, (n, v) => n.Size = v);
            _operations.Do(notesOp);
        }

        public void EditNotesSize(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, Func<float, float> valueSelector)
        {
            if (notes.IsEmpty)
                return;

            var notesOp = chart.GetEditNotesOperation(notes, valueSelector, n => n.Size, (n, v) => n.Size = v);
            _operations.Do(notesOp);
        }

        public void EditNotesShift(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, float value)
        {
            if (notes.IsEmpty)
                return;

            var notesOp = chart.GetEditNotesOperation(notes, value, n => n.Shift, (n, v) => n.Shift = v);
            _operations.Do(notesOp);
        }

        public void EditNotesShift(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, Func<float, float> valueSelector)
        {
            if (notes.IsEmpty)
                return;

            var notesOp = chart.GetEditNotesOperation(notes, valueSelector, n => n.Shift, (n, v) => n.Shift = v);
            _operations.Do(notesOp);
        }

        public void EditNotesSpeed(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, float value)
        {
            if (notes.IsEmpty)
                return;

            var notesOp = chart.GetEditNotesOperation(notes, value, n => n.Speed, (n, v) => n.Speed = v);
            _operations.Do(notesOp);
        }

        public void EditNotesSpeed(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, Func<float, float> valueSelector)
        {
            if (notes.IsEmpty)
                return;

            var notesOp = chart.GetEditNotesOperation(notes, valueSelector, n => n.Speed, (n, v) => n.Speed = v);
            _operations.Do(notesOp);
        }

        public void EditNotesDuration(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, float value)
        {
            if (notes.IsEmpty)
                return;

            var notesOp = chart.GetEditNotesDurationOperation(notes, value);
            _operations.Do(notesOp);
        }

        public void EditNotesDuration(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, Func<float, float> valueSelector)
        {
            if (notes.IsEmpty)
                return;

            var notesOp = chart.GetEditNotesDurationOperation(notes, valueSelector);
            _operations.Do(notesOp);
        }

        public void EditNotesEndTime(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, float value)
        {
            if (notes.IsEmpty)
                return;

            var notesOp = chart.GetEditNotesEndTimeOperation(notes, value);
            _operations.Do(notesOp);
        }

        public void EditNotesEndTime(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, Func<float, float> valueSelector)
        {
            if (notes.IsEmpty)
                return;

            var notesOp = chart.GetEditNotesEndTimeOperation(notes, valueSelector);
            _operations.Do(notesOp);
        }

        public void EditNotesVibrate(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, bool value)
        {
            if (notes.IsEmpty)
                return;

            var notesOp = chart.GetEditNotesOperation(notes, value, n => n.Vibrate, (n, v) => n.Vibrate = v);
            _operations.Do(notesOp);
        }

        public void EditNotesVibrate(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, Func<bool, bool> valueSelector)
        {
            if (notes.IsEmpty)
                return;

            var notesOp = chart.GetEditNotesOperation(notes, valueSelector, n => n.Vibrate, (n, v) => n.Vibrate = v);
            _operations.Do(notesOp);
        }

        public void EditNotesKind(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, NoteModel.NoteKind value)
        {
            if (notes.IsEmpty)
                return;

            var notesOp = chart.GetEditNotesKindOperation(notes, value);
            _operations.Do(notesOp);
        }

        public void EditNotesKind(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, Func<NoteModel.NoteKind, NoteModel.NoteKind> valueSelector)
        {
            if (notes.IsEmpty)
                return;

            var notesOp = chart.GetEditNotesKindOperation(notes, valueSelector);
            _operations.Do(notesOp);
        }

        public void EditSelectedNotesEventId(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, string value)
        {
            if (notes.IsEmpty)
                return;

            var notesOp = chart.GetEditNotesOperation(notes, value, n => n.EventId, (n, v) => n.EventId = v);
            _operations.Do(notesOp);
        }

        public void EditSelectedNotesEventId(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, Func<string, string> valueSelector)
        {
            if (notes.IsEmpty)
                return;

            var notesOp = chart.GetEditNotesOperation(notes, valueSelector, n => n.EventId, (n, v) => n.EventId = v);
            _operations.Do(notesOp);
        }

        public void EditNotesSounds(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, ImmutableArray<PianoSoundValueModel> values)
        {
            if (notes.IsEmpty)
                return;

            var notesOp = chart.GetEditNotesSoundsOperation(notes, values);
            _operations.Do(notesOp);
        }

        public void EditNotesSounds(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, Func<ImmutableArray<PianoSoundValueModel>, ImmutableArray<PianoSoundValueModel>> valueSelector)
        {
            if (notes.IsEmpty)
                return;

            var notesOp = chart.GetEditNotesSoundsOperation(notes, valueSelector);
            _operations.Do(notesOp);
        }

        public void EditNotesSounds(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, bool hasSound)
        {
            var builder = ImmutableArray.CreateBuilder<NoteEditorModel>(notes.Length);
            foreach (var note in notes) {
                if (note.HasSounds != hasSound)
                    builder.Add(note);
            }

            var notesOp = chart.GetEditNotesSoundsOperation(builder.ToImmutable(), hasSound ? DefaultNoteSounds : ImmutableArray<PianoSoundValueModel>.Empty);
            _operations.Do(notesOp);
        }

        #endregion

        #region MoreOperations

        public void CreateHoldBetween(ChartEditorModel chart, NoteEditorModel head, NoteEditorModel tail)
        {
            if (tail.Time == head.Time)
                return;

            if (tail.Time < head.Time)
                (head, tail) = (tail, head);

            var duration = tail.Time - head.Time;
            var rmv = GetRemoveNotesOperation(chart, ImmutableArray.Create(tail), ImmutableArray<WarningNoteEditorModel>.Empty);
            var dur = chart.GetEditNotesDurationOperation(ImmutableArray.Create(head), duration);
            _operations.Do(Operation.Combine(rmv, dur));
        }

        [Obsolete("Builtin for chart concatenation, this may be changed removed in the future")]
        public void ConcatNotes(ChartEditorModel chart, ChartEditorModel other, float offset, float multiplier)
        {

        }

        #endregion
    }
}