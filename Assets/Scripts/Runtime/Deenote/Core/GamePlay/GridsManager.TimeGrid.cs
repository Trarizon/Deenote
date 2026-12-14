#nullable enable

using System;

namespace Deenote.Core.GamePlay
{
    partial class GridsManager
    {
        [Obsolete("Use App.EditingManager.Grids instead.")]
        public int TimeGridSubBeatCount
        {
            get => _grids.TimeGridSubBeatCount;
            set => _grids.TimeGridSubBeatCount = value;
        }

        [Obsolete("Use App.EditingManager.Grids instead.")]
        public bool TimeGridVisible
        {
            get => _grids.TimeGridVisible;
            set => _grids.TimeGridVisible = value;
        }

        [Obsolete("Use App.EditingManager.Grids instead.")]
        public float? GetNearestTimeGridTime(float time) => _grids.GetNearestTimeGridTime(time);
        [Obsolete("Use App.EditingManager.Grids instead.")]
        public float? FloorToNearestNextTimeGridTime(float time) => _grids.FloorToNearestNextTimeGridTime(time);
        [Obsolete("Use App.EditingManager.Grids instead.")]
        public float? CeilToNearestNextTimeGridTime(float time) => _grids.CeilToNearestNextTimeGridTime(time);
    }
}
