#nullable enable

using Deenote.Editing.Grids;
using System;

namespace Deenote.Core.GamePlay
{
    partial class GridsManager
    {
        public const int PositionGridMaxCount = PositionGrid.MaxCount;
        [Obsolete("Use App.EditingManager.Grids.PositionGrid instead.")]
        public PositionGridGenerationKind PositionGridGeneration
        {
            get => (PositionGridGenerationKind)_grids.PositionGrid.Generation;
            set => _grids.PositionGrid.Generation = (Deenote.Editing.Grids.PositionGridGenerationKind)value;
        }

        [Obsolete("Use App.EditingManager.Grids.PositionGrid instead.")]
        public int PositionGridCount
        {
            get => _grids.PositionGrid.Count;
            set => _grids.PositionGrid.Count = value;
        }

        [Obsolete("Use App.GameStageManager.IsPositionGridsVisible instead.")]
        public bool PositionGridVisible
        {
            get => App.GameStageManager.IsPositionGridsVisible;
            set => App.GameStageManager.IsPositionGridsVisible = value;
        }

        [Obsolete("Use App.EditingManager.Grids.PositionGrid instead.")]
        public bool IsPositionGridBorderVisible_Legacy
        {
            get => _grids.PositionGrid.IsLegacyBorderVisible;
            set => _grids.PositionGrid.IsLegacyBorderVisible = value;
        }

        [Obsolete("Use App.EditingManager.Grids.PositionGrid instead.")]
        public int PositionGridCount_Legacy
        {
            get => _grids.PositionGrid.LegacyCount;
            set => _grids.PositionGrid.LegacyCount = value;
        }

        [Obsolete("Use App.EditingManager.Grids.PositionGrid instead.")]
        public float PositionGridOffset_Legacy
        {
            get => _grids.PositionGrid.LegacyOffset;
            set => _grids.PositionGrid.LegacyOffset = value;
        }

        [Obsolete("Use App.EditingManager.Grids.PositionGrid instead.")]
        public float? GetNearestPositionGridPosition(float position) => _grids.PositionGrid.GetNearest(position);
        [Obsolete("Use App.EditingManager.Grids.PositionGrid instead.")]
        public float? FloorToNearestNextPositionGridPosition(float position) => _grids.PositionGrid.GetPrevious(position);
        [Obsolete("Use App.EditingManager.Grids.PositionGrid instead.")]
        public float? CeilToNearestNextPositionGridPosition(float position) => _grids.PositionGrid.GetNext(position);

        public enum PositionGridGenerationKind
        {
            ByCountAndOffset,
            ByKeyCount,
        }
    }
}
