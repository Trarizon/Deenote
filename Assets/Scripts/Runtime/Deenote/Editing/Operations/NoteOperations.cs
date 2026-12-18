using Deenote.Core;
using Deenote.Editing.Operations.Components;
using Deenote.EditorModels;
using Deenote.Entities;
using Deenote.Entities.Models;
using System;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Deenote.Editing.Operations
{
    internal static partial class NoteOperations
    {
        /// <remarks>
        /// DO NOT use this method edit note Time / Position / Duration / Kind / Sounds
        /// </remarks>
        public static EditNotesPropertyOperation<T> GetEditNotesOperation<T>(this ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, T value,
            Func<NoteEditorModel, T> getter, Action<NoteEditorModel, T> setter)
            => new SimpleEditNotesPropertyOperation<T>(chart, notes, getter, setter, new(value));

        /// <remarks>
        /// DO NOT use this method edit note Time / Position / Duration / Kind / Sounds
        /// </remarks>
        public static EditNotesPropertyOperation<T> GetEditNotesOperation<T>(this ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, Func<T, T> valueSelector,
            Func<NoteEditorModel, T> getter, Action<NoteEditorModel, T> setter)
            => new SimpleEditNotesPropertyOperation<T>(chart, notes, getter, setter, new(valueSelector));

        // Time

        public static EditNotesPropertyOperation<float> GetEditNotesTimeOperation(this ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, float value)
            => new EditNotesTimePropertyOperation(chart, notes, new(value));

        public static EditNotesPropertyOperation<float> GetEditNotesTimeOperation(this ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, Func<float, float> valueSelector)
            => new EditNotesTimePropertyOperation(chart, notes, new(valueSelector));

        // Position

        public static EditNotesPropertyOperation<float> GetEditNotesPositionOperation(this ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, float value)
            => new EditNotesPositionPropertyOperation(chart, notes, new(value));

        public static EditNotesPropertyOperation<float> GetEditNotesPositionOperation(this ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, Func<float, float> valueSelector)
            => new EditNotesPositionPropertyOperation(chart, notes, new(valueSelector));

        // Coord

        public static EditNotesPropertyOperation<NoteCoord> GetEditNotesCoordOperation(this ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, NoteCoord value)
            => new EditNotesCoordPropertyOperation(chart, notes, new(value));

        public static EditNotesPropertyOperation<NoteCoord> GetEditNotesCoordOperation(this ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, Func<NoteCoord, NoteCoord> valueSelector)
            => new EditNotesCoordPropertyOperation(chart, notes, new(valueSelector));

        // Duration 

        public static EditNotesPropertyOperation<float> GetEditNotesDurationOperation(this ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, float value)
            => new EditNotesDurationPropertyOperation(chart, notes, new(value));

        public static EditNotesPropertyOperation<float> GetEditNotesDurationOperation(this ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, Func<float, float> valueSelector)
            => new EditNotesDurationPropertyOperation(chart, notes, new(valueSelector));

        // EndTime

        public static EditNotesPropertyOperation<float> GetEditNotesEndTimeOperation(this ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, float value)
            => new EditNotesEndTimePropertyOperation(chart, notes, new(value));

        public static EditNotesPropertyOperation<float> GetEditNotesEndTimeOperation(this ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, Func<float, float> valueSelector)
            => new EditNotesEndTimePropertyOperation(chart, notes, new(valueSelector));

        // Kind

        public static EditNotesPropertyOperation<NoteModel.NoteKind> GetEditNotesKindOperation(this ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, NoteModel.NoteKind value)
            => new EditNotesKindPropertyOperation(chart, notes, new(value));

        public static EditNotesPropertyOperation<NoteModel.NoteKind> GetEditNotesKindOperation(this ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, Func<NoteModel.NoteKind, NoteModel.NoteKind> valueSelector)
            => new EditNotesKindPropertyOperation(chart, notes, new(valueSelector));

        public static EditNotesPropertyOperation<NoteModel.NoteKind> GetLinkNotesOperation(this ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes)
            => new LinkNotesOperation(chart, notes);

        // Sounds

        public static EditNotesPropertyOperation<ImmutableArray<PianoSoundValueModel>> GetEditNotesSoundsOperation(this ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, ImmutableArray<PianoSoundValueModel> value)
            => new EditNotesSoundsPropertyOperation(chart, notes, new(value));

        public static EditNotesPropertyOperation<ImmutableArray<PianoSoundValueModel>> GetEditNotesSoundsOperation(this ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, Func<ImmutableArray<PianoSoundValueModel>, ImmutableArray<PianoSoundValueModel>> valueSelector)
            => new EditNotesSoundsPropertyOperation(chart, notes, new(valueSelector));


        internal readonly record struct ValueProvider<T>(Func<T, T>? Factory, T? Value)
        {
            public ValueProvider(T? value) : this(null, value) { }
            public ValueProvider(Func<T, T> factory) : this(factory, default) { }
        }

        // Implementations

        public abstract class EditNotesPropertyOperation<TNote, TProperty> : NotifiableChartOperation<ImmutableArray<TNote>>
        {
            protected ImmutableArray<TNote> Notes { get; }
            protected ImmutableArray<TProperty> OldValues { get; }
            private readonly Func<TProperty, TProperty>? _newValueSelector;
            private readonly TProperty? _newValue;

            private TProperty[]? _newValues;

            protected EditNotesPropertyOperation(ChartEditorModel chart, ImmutableArray<TNote> notes, Func<TNote, TProperty> valueGetter,
                ValueProvider<TProperty> newValueProvider) : base(chart)
            {
                Notes = notes;
                var oldValues = new TProperty[notes.Length];
                for (int i = 0; i < notes.Length; i++)
                    oldValues[i] = valueGetter(notes[i]);
                OldValues = ImmutableCollectionsMarshal.AsImmutableArray(oldValues);

                _newValueSelector = newValueProvider.Factory;
                _newValue = newValueProvider.Value;
            }

            protected override ImmutableArray<TNote> Redo()
            {
                bool firstTime = _newValues is null;
                if (firstTime) {
                    Initialize();
                }

                using (var batch = Chart.Notes.BeginBatch()) {
                    PreRedo();

                    if (_newValueSelector is not null) {
                        if (_newValues is null) {
                            _newValues = new TProperty[Notes.Length];
                            for (int i = 0; i < Notes.Length; i++) {
                                _newValues[i] = _newValueSelector(OldValues[i]);
                            }
                        }

                        for (int i = 0; i < Notes.Length; i++) {
                            SetValue(i, _newValues[i], false);
                        }
                    }
                    else {
                        Asserts.NotNull(_newValue);
                        _newValues ??= Array.Empty<TProperty>(); // Set empty array to mark as initialized
                        for (int i = 0; i < Notes.Length; i++) {
                            SetValue(i, _newValue, false);
                        }
                    }

                    PostRedo();
                    PostDo();
                }
                NoteHelpers.AssertValidChart(Chart);
                return Notes;
            }

            protected override ImmutableArray<TNote> Undo()
            {
                using (var batch = Chart.Notes.BeginBatch()) {
                    PreUndo();

                    if (_newValueSelector is not null) {
                        for (int i = Notes.Length - 1; i >= 0; i--) {
                            SetValue(i, OldValues[i], true);
                        }
                    }
                    else {
                        Asserts.NotNull(_newValue);
                        for (int i = Notes.Length - 1; i >= 0; i--) {
                            SetValue(i, _newValue, true);
                        }
                    }

                    PostUndo();
                    PostDo();
                }
                NoteHelpers.AssertValidChart(Chart);
                return Notes;
            }

            protected abstract void SetValue(int index, TProperty value, bool inUndoing);

            /// <summary>Invoke before redo the operation first time.</summary>
            protected virtual void Initialize() { }

            protected virtual void PreRedo() { }
            protected virtual void PostRedo() { }
            protected virtual void PreUndo() { }
            protected virtual void PostUndo() { }
            protected virtual void PostDo() { }
        }

        public abstract class EditNotesPropertyOperation<TProperty> : EditNotesPropertyOperation<NoteEditorModel, TProperty>
        {
            protected EditNotesPropertyOperation(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, Func<NoteEditorModel, TProperty> valueGetter,
                ValueProvider<TProperty> newValueProvider) : base(chart, notes, valueGetter, newValueProvider)
            { }
        }

        /// <summary>
        /// This operation is for properties that has no side-effects when editing.
        /// </summary>
        /// <typeparam name="TProperty"></typeparam>
        public sealed class SimpleEditNotesPropertyOperation<TProperty> : EditNotesPropertyOperation<TProperty>
        {
            private readonly Action<NoteEditorModel, TProperty> _setter;

            internal SimpleEditNotesPropertyOperation(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes,
                Func<NoteEditorModel, TProperty> getter, Action<NoteEditorModel, TProperty> setter,
                ValueProvider<TProperty> newValueProvider)
                : base(chart, notes, getter, newValueProvider)
            {
                _setter = setter;
            }

            protected override void SetValue(int index, TProperty value, bool inUndoing)
            {
                _setter(Notes[index], value);
            }
        }

        #region Coord

        public sealed class EditNotesTimePropertyOperation : EditNotesPropertyOperation<float>
        {
            internal EditNotesTimePropertyOperation(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, ValueProvider<float> newValueProvider)
                : base(chart, notes, n => n.Time, newValueProvider)
            { }

            protected override void SetValue(int index, float value, bool inUndoing)
            {
                var note = Notes[index];
                NoteHelpers.UpdateCollisionPreMoving(Chart, note);
                note.Time = value;
                NoteHelpers.ReorderLink(note);
                NoteHelpers.UpdateCollisionPostMoving(Chart, note);
            }
        }

        public sealed class EditNotesPositionPropertyOperation : EditNotesPropertyOperation<float>
        {
            internal EditNotesPositionPropertyOperation(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, ValueProvider<float> newValueProvider)
                : base(chart, notes, n => n.Position, newValueProvider)
            { }

            protected override void SetValue(int index, float value, bool inUndoing)
            {
                var note = Notes[index];
                NoteHelpers.UpdateCollisionPreMoving(Chart, note);
                note.Position = value;
                NoteHelpers.UpdateCollisionPostMoving(Chart, note);
            }
        }

        public sealed class EditNotesCoordPropertyOperation : EditNotesPropertyOperation<NoteCoord>
        {
            internal EditNotesCoordPropertyOperation(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, ValueProvider<NoteCoord> newValueProvider)
                : base(chart, notes, n => n.PositionCoord, newValueProvider)
            { }

            protected override void SetValue(int index, NoteCoord value, bool inUndoing)
            {
                var note = Notes[index];
                NoteHelpers.UpdateCollisionPreMoving(Chart, note);
                note.PositionCoord = value;
                NoteHelpers.ReorderLink(note);
                NoteHelpers.UpdateCollisionPostMoving(Chart, note);
            }
        }

        #endregion

        #region Duration

        public abstract class EditNotesDurationPropertyOperation<T> : EditNotesPropertyOperation<T>
        {
            protected EditNotesDurationPropertyOperation(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, Func<NoteEditorModel, T> valueGetter, ValueProvider<T> newValueProvider)
                : base(chart, notes, valueGetter, newValueProvider)
            { }

            protected override void SetValue(int index, T value, bool inUndoing)
            {
                var note = Notes[index];
                note.Duration = GetDurationValue(note, value);
            }

            protected abstract float GetDurationValue(NoteEditorModel note, T value);
        }

        private sealed class EditNotesDurationPropertyOperation : EditNotesDurationPropertyOperation<float>
        {
            internal EditNotesDurationPropertyOperation(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, ValueProvider<float> newValueProvider)
                : base(chart, notes, n => n.Duration, newValueProvider)
            { }

            protected override float GetDurationValue(NoteEditorModel note, float value)
                => value;
        }

        private sealed class EditNotesEndTimePropertyOperation : EditNotesDurationPropertyOperation<float>
        {
            internal EditNotesEndTimePropertyOperation(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, ValueProvider<float> newValueProvider)
                : base(chart, notes, n => n.EndTime, newValueProvider)
            { }

            protected override float GetDurationValue(NoteEditorModel note, float value)
                => value - note.Time;
        }

        #endregion

        #region Kind

        public abstract class EditNotesKindPropertyOperation<T> : EditNotesPropertyOperation<T>
        {
            private LinkInfo[] _linkInfos = default!;
            protected EditNotesKindPropertyOperation(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, Func<NoteEditorModel, T> valueGetter, ValueProvider<T> newValueProvider)
                : base(chart, notes, valueGetter, newValueProvider)
            { }

            [MemberNotNull(nameof(_linkInfos))]
            protected override void Initialize()
            {
                _linkInfos = new LinkInfo[Notes.Length];
                for (int i = 0; i < Notes.Length; i++) {
                    _linkInfos[i] = new LinkInfo(Notes[i].PrevLink, Notes[i].NextLink);
                }
            }

            protected override void PostUndo()
            {
                for (int i = 0; i < Notes.Length; i++) {
                    var note = Notes[i];
                    var (prev, next) = _linkInfos[i];

                    // if (note.IsSlide) {
                    NoteHelpers.Link(prev, note);
                    NoteHelpers.Link(note, next);
                    // }
                    // else {
                    //     // Maybe here is setting link to null, but I forgot why I've wrote such a complex segment
                    //     // Looks like useless
                    //     if (note.PrevLink != prev) {
                    //         note.PrevLink = prev;
                    //         if (prev is not null)
                    //             prev.NextLink = note;
                    //     }
                    //     if (note.NextLink != next) {
                    //         note.NextLink = next;
                    //         if (next is not null)
                    //             next.PrevLink = note;
                    //     }
                    // }
                }
            }

            private readonly record struct LinkInfo(
                NoteEditorModel? PrevLink,
                NoteEditorModel? NextLink
            );

        }

        public sealed class EditNotesKindPropertyOperation : EditNotesKindPropertyOperation<NoteModel.NoteKind>
        {
            internal EditNotesKindPropertyOperation(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, ValueProvider<NoteModel.NoteKind> newValueProvider)
                : base(chart, notes, n => n.Kind, newValueProvider)
            { }

            protected override void SetValue(int index, NoteModel.NoteKind value, bool inUndoing)
            {
                var note = Notes[index];

                if (note.Kind is NoteModel.NoteKind.Slide) {
                    NoteHelpers.Unlink(note, OriginalLinkHandling.Preserve);
                }

                note.Kind = value;
            }

            protected override void PostRedo()
            {
                // Link slides, here we don't cut the link between first slide and its prev
                NoteEditorModel? prev = null;
                for (int i = 1; i < Notes.Length; i++) {
                    var note = Notes[i];
                    if (note.IsSlide) {
                        if (prev is not null) {
                            NoteHelpers.Link(prev, note);
                        }
                        prev = note;
                    }
                }
            }
        }

        public sealed class LinkNotesOperation : EditNotesKindPropertyOperation<NoteModel.NoteKind>
        {
            internal LinkNotesOperation(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes)
                : base(chart, notes, n => n.Kind, new(NoteModel.NoteKind.Slide))
            { }

            protected override void SetValue(int index, NoteModel.NoteKind value, bool inUndoing)
            {
                var note = Notes[index];

                if (note.Kind is NoteModel.NoteKind.Slide) {
                    NoteHelpers.Unlink(note, OriginalLinkHandling.Preserve);
                }

                note.Kind = value;
            }

            protected override void PostRedo()
            {
                NoteHelpers.Link(Notes.AsSpan(), OriginalLinkHandling.Preserve);
            }
        }

        #endregion

        #region Sounds

        public sealed class EditNotesSoundsPropertyOperation : EditNotesKindPropertyOperation<ImmutableArray<PianoSoundValueModel>>
        {
            internal EditNotesSoundsPropertyOperation(ChartEditorModel chart, ImmutableArray<NoteEditorModel> notes, ValueProvider<ImmutableArray<PianoSoundValueModel>> newValueProvider)
                : base(chart, notes, n => n.Sounds.ToImmutableArray(), newValueProvider)
            { }

            protected override void SetValue(int index, ImmutableArray<PianoSoundValueModel> value, bool inUndoing)
            {
                var note = Notes[index];
                note.Sounds.Replace(value.AsSpan());
            }
        }

        #endregion
    }
}
