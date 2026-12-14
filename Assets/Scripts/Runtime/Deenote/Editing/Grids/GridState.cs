#nullable enable

namespace Deenote.Editing.Grids
{
    /// <summary>
    /// Grid settings and curve data. EditorGrids owns mutations and notifications.
    /// Rendered line lists belong to the stage; tempo segments belong to the project.
    /// </summary>
    public sealed class GridState
    {
        internal int TimeGridSubBeatCountValue;
        internal bool TimeGridVisibleValue;
        internal PositionGridGenerationKind PositionGridGenerationValue = PositionGridGenerationKind.ByKeyCount;
        internal int PositionGridCountValue;
        internal bool PositionGridVisibleValue;
        internal float PositionGridOffsetValue;
        internal bool PositionGridBorderVisibleValue;
        internal bool IsCurveOnValue;
        internal CurveLineData? PositionCurveData;
        internal CurveLineData? SizeCurveData;
        internal CurveLineData? SpeedCurveData;

        public int TimeGridSubBeatCount => TimeGridSubBeatCountValue;
        public bool TimeGridVisible => TimeGridVisibleValue;
        public PositionGridGenerationKind PositionGridGeneration => PositionGridGenerationValue;
        public int PositionGridCount => PositionGridCountValue;
        public bool PositionGridVisible => PositionGridVisibleValue;
        public float PositionGridOffset => PositionGridOffsetValue;
        public bool IsPositionGridBorderVisible => PositionGridBorderVisibleValue;
        public bool IsCurveOn => IsCurveOnValue;
        public CurveKind CurveKind { get; internal set; }
        public (float Start, float End)? CurveTimeInterval => IsCurveOn
            ? (PositionCurveData!.MinX, PositionCurveData.MaxX) : null;
    }
}
