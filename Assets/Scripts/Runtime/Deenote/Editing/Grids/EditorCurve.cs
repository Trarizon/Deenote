#nullable enable

using Deenote.CoreB.Notification;
using CommunityToolkit.HighPerformance.Buffers;
using Deenote.Entities;
using Deenote.Entities.Comparisons;
using Deenote.Entities.Models;
using System;
using Deenote.EditorModels;
using Deenote.Core;
using Deenote.EditorModels.Comparisons;
using System.Collections.Generic;

namespace Deenote.Editing.Grids
{
    public sealed class EditorCurve : INotifyPropertyChanged<EditorCurve>
    {
        private CurveLineData? _positionCurveData;
        private CurveLineData? _sizeCurveData;
        private CurveLineData? _speedCurveData;

        public event Action<EditorCurve, PropertyChangedEventArgs>? PropertyChanged;

        public bool IsEnabled => _positionCurveData is not null;
        public (float Start, float End)? TimeInterval => _positionCurveData is { } curve
            ? (curve.MinX, curve.MaxX) : null;

        public void Initialize(IReadOnlyList<NoteEditorModel> interpolationNotes, CurveKind kind)
        {
            Asserts.InOrder(interpolationNotes, ModelComparers.TimeUnique);
            if (interpolationNotes.Count < 2) {
                Hide();
                return;
            }

            // A curve must have a single value at each time. Chords cannot form a segment.
            for (int i = 1; i < interpolationNotes.Count; i++) {
                if (interpolationNotes[i].Time <= interpolationNotes[i - 1].Time) {
                    Hide();
                    return;
                }
            }

            // Capture all three properties before edits can move or remove the control notes.
            bool wasEnabled = IsEnabled;
            _positionCurveData = CreateCurve(interpolationNotes, n => n.Position);
            _sizeCurveData = CreateCurve(interpolationNotes, n => n.Size);
            _speedCurveData = CreateCurve(interpolationNotes, n => n.Speed);
            if (!wasEnabled)
                PropertyChanged?.Invoke(this, nameof(IsEnabled));
            PropertyChanged?.Invoke(this, nameof(TimeInterval));

            CurveLineData CreateCurve(IReadOnlyList<NoteEditorModel> notes, Func<NoteEditorModel, float> selector)
                => kind switch {
                    CurveKind.Cubic => CurveLineData.Cubic(notes, selector),
                    CurveKind.Linear => CurveLineData.Linear(notes, selector),
                    _ => throw new InvalidOperationException("Unknown curve kind"),
                };
        }

        public float? GetTransformedValue(float time, CurveApplyProperty property)
            => property switch {
                CurveApplyProperty.Size => _sizeCurveData?.GetValue(time),
                CurveApplyProperty.Speed => _speedCurveData?.GetValue(time),
                _ => throw new InvalidOperationException("Unsupported property"),
            };

        public float? GetTransformedPosition(float time) => _positionCurveData?.GetValue(time);

        public void Hide()
        {
            if (!IsEnabled)
                return;

            _positionCurveData = null;
            _sizeCurveData = null;
            _speedCurveData = null;
            PropertyChanged?.Invoke(this, nameof(IsEnabled), nameof(TimeInterval));
        }

        internal SpanOwner<NoteCoord> Sample(float minTime, float maxTime)
            => _positionCurveData is { } curve ? curve.GetRenderValues(minTime, maxTime)
                : SpanOwner<NoteCoord>.Empty;
    }
}
