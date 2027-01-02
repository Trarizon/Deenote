using CommunityToolkit.Diagnostics;
using CommunityToolkit.HighPerformance.Buffers;
using Deenote.Core.GamePlay;
using Deenote.Editing.Grids;
using Deenote.Editing.Operations;
using Deenote.Editing.Operations.Components;
using Deenote.EditorModels;
using Deenote.Entities;
using Deenote.Entities.Models;
using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Deenote.Editing
{
    public sealed partial class ChartEditor
    {
        private static readonly ImmutableArray<PianoSoundValueModel> DefaultNoteSounds = ImmutableArray.Create(new PianoSoundValueModel(0f, 0f, 72, 0));

        private OperationMemento2 _operations;
        private ChartNotesSelector _notesSelector;
        private EditorGrids _grids;

        internal ChartEditor(OperationMemento2 operations, ChartNotesSelector notesSelector, EditorGrids grids)
        {
            _operations = operations;
            _notesSelector = notesSelector;
            _grids = grids;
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

        }

        public void AddNotes(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes)
        {
            if (notes.IsEmpty)
                return;

            if (notes.Length == 1) {
                AddNote(chart, notes[0]);
                return;
            }

            var op = chart.GetAddNotesOperation(notes)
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

        public void RemoveNotes(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes)
            => RemoveNotes(chart, notes, ImmutableArray<WarningNoteEditorModel>.Empty);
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

        public void EditNotesEventId(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, string value)
        {
            if (notes.IsEmpty)
                return;

            var notesOp = chart.GetEditNotesOperation(notes, value, n => n.EventId, (n, v) => n.EventId = v);
            _operations.Do(notesOp);
        }

        public void EditNotesEventId(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, Func<string, string> valueSelector)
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

        public void ApplyNotesWithCurveTransform(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, GridsManager.CurveApplyProperty property)
        {
            // TODO: 这里实现有问题，委托不能直接调用_grid.GetCurve，需要缓存当前curve状态，否则会始终根据**当前**格线的curve状态而不是调用时的状态设置值
            // 另外需要迁移到新的Grids实现
            switch (property) {
                case GridsManager.CurveApplyProperty.Size:
                    EditNotesSize(chart, notes, v => _grids.Curve.GetTransformedValue(v, CurveApplyProperty.Size) ?? v);
                    break;
                case GridsManager.CurveApplyProperty.Speed:
                    EditNotesSpeed(chart, notes, v => _grids.Curve.GetTransformedValue(v, CurveApplyProperty.Speed) ?? v);
                    break;
                default:
                    ThrowHelper.ThrowInvalidOperationException("Unknown curve apply property");
                    break;
            }
        }

        public void AddNotesSnappingToCurve(ChartEditorModel chart, NotePrototypeModel template, int count, ReadOnlySpan<GridsManager.CurveApplyProperty> applyProperties = default)
        {
            if (_grids.Curve.TimeInterval is not (var start, var end))
                return;

            bool applySize = false, applySpeed = false;
            foreach (var apply in applyProperties) {
                if (apply is GridsManager.CurveApplyProperty.Size)
                    applySize = true;
                if (apply is GridsManager.CurveApplyProperty.Speed)
                    applySpeed = true;
            }

            var notes = new NoteEditorModel[count];
            for (int i = 0; i < count; i++) {
                var time = Mathf.Lerp(start, end, (float)(i + 1) / (count + 1));
                var pos = _grids.Curve.GetTransformedPosition(time)!.Value; // Wont be null as CurveTimeInterval is not null
                var note = notes[i] = template.CreateAt(default);
                note.PositionCoord = new(pos, time);
                if (applySize)
                    note.Size = _grids.Curve.GetTransformedValue(time, CurveApplyProperty.Size)!.Value;
                if (applySpeed)
                    note.Speed = _grids.Curve.GetTransformedValue(time, CurveApplyProperty.Speed)!.Value;
            }
            AddNotes(chart, ImmutableCollectionsMarshal.AsImmutableArray(notes));
        }

        #endregion
    }
}