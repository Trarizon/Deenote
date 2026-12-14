#nullable enable

using CommunityToolkit.HighPerformance.Buffers;
using Deenote.Entities;
using Deenote.Entities.Comparisons;
using Deenote.Entities.Models;
using Deenote.Library;
using System;

namespace Deenote.Editing.Grids
{
    public sealed partial class EditorGrids
    {
        public bool IsCurveOn
        {
            get => State.IsCurveOnValue;
            private set {
                if (Utils.SetField(ref State.IsCurveOnValue, value)) {
                    NotifyChanged(nameof(IsCurveOn));
                    NotifyChanged(nameof(CurveTimeInterval));
                }
            }
        }

        public (float Start, float End)? CurveTimeInterval => State.CurveTimeInterval;

        public void InitializeCurve(ReadOnlySpan<NoteModel> interpolationNotes, CurveKind kind)
        {
            NodeTimeComparer.AssertInOrder(interpolationNotes);
            if (interpolationNotes.Length < 2) {
                HideCurve();
                return;
            }

            // A curve must have a single value at each time. Chords cannot form a segment.
            for (int i = 1; i < interpolationNotes.Length; i++) {
                if (interpolationNotes[i].Time <= interpolationNotes[i - 1].Time) {
                    HideCurve();
                    return;
                }
            }

            // Capture all three properties before edits can move or remove the control notes.
            State.PositionCurveData = CreateCurve(interpolationNotes, n => n.Position);
            State.SizeCurveData = CreateCurve(interpolationNotes, n => n.Size);
            State.SpeedCurveData = CreateCurve(interpolationNotes, n => n.Speed);
            State.CurveKind = kind;
            if (IsCurveOn)
                NotifyChanged(nameof(CurveTimeInterval));
            else
                IsCurveOn = true;

            CurveLineData CreateCurve(ReadOnlySpan<NoteModel> notes, Func<NoteModel, float> selector)
                => kind switch {
                    CurveKind.Cubic => CurveLineData.Cubic(notes, selector),
                    CurveKind.Linear => CurveLineData.Linear(notes, selector),
                    _ => throw new InvalidOperationException("Unknown curve kind"),
                };
        }

        public float? GetCurveTransformedValue(float time, CurveApplyProperty property)
            => property switch {
                CurveApplyProperty.Size => State.SizeCurveData?.GetValue(time),
                CurveApplyProperty.Speed => State.SpeedCurveData?.GetValue(time),
                _ => throw new InvalidOperationException("Unsupported property"),
            };

        public float? GetCurveTransformedPosition(float time) => State.PositionCurveData?.GetValue(time);

        public void HideCurve()
        {
            State.PositionCurveData = null;
            State.SizeCurveData = null;
            State.SpeedCurveData = null;
            IsCurveOn = false;
        }

        internal SpanOwner<NoteCoord> SampleCurve(float minTime, float maxTime)
            => IsCurveOn ? State.PositionCurveData!.GetRenderValues(minTime, maxTime)
                : SpanOwner<NoteCoord>.Empty;
    }
}
