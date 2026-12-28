#nullable enable

using System;

namespace Deenote.Core.GamePlay
{
    partial class GridsManager
    {
        [Obsolete("Use App.EditingManager.Grids.TimeGrid instead.")]
        public int TimeGridSubBeatCount
        {
            get => _grids.TimeGrid.SubBeatCount;
            set => _grids.TimeGrid.SubBeatCount = value;
        }

        [Obsolete("Use App.GameStageManager.IsTimeGridsVisible instead.")]
        public bool TimeGridVisible
        {
            get => App.GameStageManager.IsTimeGridsVisible;
            set => App.GameStageManager.IsTimeGridsVisible = value;
        }

        [Obsolete("Use App.EditingManager.Grids.TimeGrid instead.")]
        public float? GetNearestTimeGridTime(float time) => _grids.TimeGrid.GetNearest(time);
        [Obsolete("Use App.EditingManager.Grids.TimeGrid instead.")]
        public float? FloorToNearestNextTimeGridTime(float time) => _grids.TimeGrid.GetPrevious(time);
        [Obsolete("Use App.EditingManager.Grids.TimeGrid instead.")]
        public float? CeilToNearestNextTimeGridTime(float time) => _grids.TimeGrid.GetNext(time);
    }
}
