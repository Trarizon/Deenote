#nullable enable

using Deenote.Editing.Grids;
using System;

namespace Deenote.Core.GamePlay
{
    partial class GridsManager
    {
        public const int PositionGridMaxCount = EditorGrids.PositionGridMaxCount;
        [Obsolete("Use App.EditingManager.Grids instead.")]
        public PositionGridGenerationKind PositionGridGeneration
        {
            get => (PositionGridGenerationKind)_grids.PositionGridGeneration;
            set => _grids.PositionGridGeneration = (Deenote.Editing.Grids.PositionGridGenerationKind)value;
        }

        [Obsolete("Use App.EditingManager.Grids instead.")]
        public int PositionGridCount
        {
            get => _grids.PositionGridCount;
            set => _grids.PositionGridCount = value;
        }

        [Obsolete("Use App.EditingManager.Grids instead.")]
        public bool PositionGridVisible
        {
            get => _grids.PositionGridVisible;
            set => _grids.PositionGridVisible = value;
        }

        [Obsolete("Use App.EditingManager.Grids instead.")]
        public bool IsPositionGridBorderVisible_Legacy
        {
            get => _grids.IsPositionGridBorderVisible_Legacy;
            set => _grids.IsPositionGridBorderVisible_Legacy = value;
        }

        [Obsolete("Use App.EditingManager.Grids instead.")]
        public int PositionGridCount_Legacy
        {
            get => _grids.PositionGridCount_Legacy;
            set => _grids.PositionGridCount_Legacy = value;
        }

        [Obsolete("Use App.EditingManager.Grids instead.")]
        public float PositionGridOffset_Legacy
        {
            get => _grids.PositionGridOffset_Legacy;
            set => _grids.PositionGridOffset_Legacy = value;
        }

        [Obsolete("Use App.EditingManager.Grids instead.")]
        public float? GetNearestPositionGridPosition(float position) => _grids.GetNearestPositionGridPosition(position);
        [Obsolete("Use App.EditingManager.Grids instead.")]
        public float? FloorToNearestNextPositionGridPosition(float position) => _grids.FloorToNearestNextPositionGridPosition(position);
        [Obsolete("Use App.EditingManager.Grids instead.")]
        public float? CeilToNearestNextPositionGridPosition(float position) => _grids.CeilToNearestNextPositionGridPosition(position);

        public enum PositionGridGenerationKind
        {
            ByCountAndOffset,
            ByKeyCount,
        }
    }
}
