namespace Deenote.Editing.Grids
{
    public enum PositionGridGenerationKind
    {
        ByCountAndOffset,
        ByKeyCount,
    }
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

    internal enum TimeGridLineKind
    {
        SubBeatLine,
        BeatLine,
        TempoLine,
    }
    internal enum PositionGridKind
    {
        Default,
        Border,
    }
    internal readonly record struct TimeGridLineData(float Time, TimeGridLineKind Kind);
    internal readonly record struct PositionGridLineData(float Position, PositionGridKind Kind);
}
