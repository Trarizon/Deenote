#nullable enable

using Deenote.Entities;
using Deenote.Entities.Models;
using System;

namespace Deenote.Editing.Grids
{
    public sealed class EditorGrids
    {
        public TimeGrid TimeGrid { get; }
        public PositionGrid PositionGrid { get; } = new();
        public EditorCurve Curve { get; } = new();

        public EditorGrids(Func<ProjectModel?> getProject)
        {
            TimeGrid = new TimeGrid(getProject);
        }

        public NoteCoord Quantize(NoteCoord coord, bool snapPosition, bool snapTime)
        {
            float snappedTime = snapTime ? TimeGrid.GetNearest(coord.Time) ?? coord.Time : coord.Time;
            float snappedPosition = snapPosition
                ? Curve.GetTransformedPosition(snappedTime) ?? PositionGrid.GetNearest(coord.Position)
                ?? coord.Position : coord.Position;
            return NoteCoord.ClampPosition(snappedPosition, snappedTime);
        }
    }
}
