#nullable enable

using Deenote.Entities.Models;
using System;

namespace Deenote.Core.GamePlay
{
    partial class GridsManager
    {
        [Obsolete("Use App.EditingManager.Grids instead.")]
        public bool IsCurveOn => _grids.IsCurveOn;
        [Obsolete("Use App.EditingManager.Grids instead.")]
        public (float Start, float End)? CurveTimeInterval => _grids.CurveTimeInterval;
        [Obsolete("Use App.EditingManager.Grids instead.")]
        public void InitializeCurve(ReadOnlySpan<NoteModel> interpolationNotes, CurveKind kind)
            => _grids.InitializeCurve(interpolationNotes, (Deenote.Editing.Grids.CurveKind)kind);
        [Obsolete("Use App.EditingManager.Grids instead.")]
        public float? GetCurveTransformedValue(float time, CurveApplyProperty property)
            => _grids.GetCurveTransformedValue(time, (Deenote.Editing.Grids.CurveApplyProperty)property);
        [Obsolete("Use App.EditingManager.Grids instead.")]
        public float? GetCurveTransformedPosition(float time) => _grids.GetCurveTransformedPosition(time);
        [Obsolete("Use App.EditingManager.Grids instead.")]
        public void HideCurve() => _grids.HideCurve();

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
