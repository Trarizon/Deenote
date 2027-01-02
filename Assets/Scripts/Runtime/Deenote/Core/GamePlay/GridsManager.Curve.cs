#nullable enable

using Deenote.Entities.Models;
using System;

namespace Deenote.Core.GamePlay
{
    partial class GridsManager
    {
        [Obsolete("Use App.EditingManager.Grids.Curve instead.")]
        public bool IsCurveOn => _grids.Curve.IsEnabled;
        [Obsolete("Use App.EditingManager.Grids.Curve instead.")]
        public (float Start, float End)? CurveTimeInterval => _grids.Curve.TimeInterval;
        [Obsolete("Use App.EditingManager.Grids.Curve instead.")]
        public void InitializeCurve(ReadOnlySpan<NoteModel> interpolationNotes, CurveKind kind)
            => _grids.Curve.Initialize(default, (Deenote.Editing.Grids.CurveKind)kind);
        [Obsolete("Use App.EditingManager.Grids.Curve instead.")]
        public float? GetCurveTransformedValue(float time, CurveApplyProperty property)
            => _grids.Curve.GetTransformedValue(time, (Deenote.Editing.Grids.CurveApplyProperty)property);
        [Obsolete("Use App.EditingManager.Grids.Curve instead.")]
        public float? GetCurveTransformedPosition(float time) => _grids.Curve.GetTransformedPosition(time);
        [Obsolete("Use App.EditingManager.Grids.Curve instead.")]
        public void HideCurve() => _grids.Curve.Hide();

        public enum CurveKind
        {
            Cubic,
            Linear,
        }
        public enum CurveApplyProperty
        {
            Size,
            Speed,
        }
    }
}
