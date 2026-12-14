#nullable enable

using Deenote.Core.Editing;
using Deenote.CoreB.Notification;
using Deenote.Editing.Grids;
using Deenote.Entities;
using Deenote.Library.Components;
using System;

namespace Deenote.Core.GamePlay
{
    /// <summary>Compatibility facade for callers that have not migrated to App.EditingManager.Grids.</summary>
    public sealed partial class GridsManager : FlagNotifiable<GridsManager, GridsManager.NotificationFlag>, IDisposable
    {
        private readonly EditorGrids _grids;
        private readonly IPropertyChangedRegistration _registration;

        public GridsManager(GamePlayManager manager, StageChartEditor editor)
        {
            _grids = App.EditingManager.Grids;
            _registration = _grids.RegisterPropertyChanged((s, e) =>
            {
                if (e.Match(nameof(s.TimeGridSubBeatCount)))
                    NotifyFlag(NotificationFlag.TimeGridSubBeatCountChanged);
                if (e.Match(nameof(s.TimeGridVisible)))
                    NotifyFlag(NotificationFlag.TimeGridVisible);
                if (e.MatchAny(nameof(s.PositionGridCount), nameof(s.PositionGridGeneration)) ||
                    e.MatchAny(nameof(s.PositionGridCount_Legacy), nameof(s.PositionGridOffset_Legacy)) ||
                    e.Match(nameof(s.IsPositionGridBorderVisible_Legacy)))
                    NotifyFlag(NotificationFlag.PositionGridChanged);
                if (e.Match(nameof(s.PositionGridVisible)))
                    NotifyFlag(NotificationFlag.PositionGridVisible);
                if (e.Match(nameof(s.IsCurveOn)))
                    NotifyFlag(NotificationFlag.IsCurveOnChanged);
            });
        }

        public void Dispose() => _registration.Unregister();

        [Obsolete("Use App.EditingManager.Grids.Quantize instead.")]
        public NoteCoord Quantize(NoteCoord coord, bool snapPosition, bool snapTime)
            => _grids.Quantize(coord, snapPosition, snapTime);

        public enum NotificationFlag
        {
            TimeGridSubBeatCountChanged,
            TimeGridVisible,
            PositionGridChanged,
            PositionGridVisible,
            IsCurveOnChanged,
        }
    }
}
