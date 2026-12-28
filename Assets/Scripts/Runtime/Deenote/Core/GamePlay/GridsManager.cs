#nullable enable

using Deenote.Core.Editing;
using Deenote.CoreB.Notification;
using Deenote.Editing.Grids;
using Deenote.Entities;
using Deenote.Library.Components;
using System;

namespace Deenote.Core.GamePlay
{
    /// <summary>Compatibility facade for legacy grid settings and snapping.</summary>
    public sealed partial class GridsManager : FlagNotifiable<GridsManager, GridsManager.NotificationFlag>, IDisposable
    {
        private readonly EditorGrids _grids;
        private readonly INotificationRegistration _timeRegistration;
        private readonly INotificationRegistration _positionRegistration;
        private readonly INotificationRegistration _curveRegistration;
        private readonly INotificationRegistration _stageRegistration;

        public GridsManager(GamePlayManager manager, StageChartEditor editor)
        {
            _grids = App.EditingManager.Grids;
            _timeRegistration = _grids.TimeGrid.RegisterPropertyChanged((s, e) =>
            {
                if (e.Match(nameof(s.SubBeatCount)))
                    NotifyFlag(NotificationFlag.TimeGridSubBeatCountChanged);
            });
            _positionRegistration = _grids.PositionGrid.RegisterPropertyChanged((s, e) =>
            {
                if (e.MatchAny(nameof(s.Count), nameof(s.Generation)) ||
                    e.MatchAny(nameof(s.LegacyCount), nameof(s.LegacyOffset)) ||
                    e.Match(nameof(s.IsLegacyBorderVisible)))
                    NotifyFlag(NotificationFlag.PositionGridChanged);
            });
            _curveRegistration = _grids.Curve.RegisterPropertyChanged((s, e) =>
            {
                if (e.Match(nameof(s.IsEnabled)))
                    NotifyFlag(NotificationFlag.IsCurveOnChanged);
            });
            _stageRegistration = App.GameStageManager.RegisterPropertyChanged((s, e) =>
            {
                if (e.Match(nameof(s.IsTimeGridsVisible)))
                    NotifyFlag(NotificationFlag.TimeGridVisible);
                if (e.Match(nameof(s.IsPositionGridsVisible)))
                    NotifyFlag(NotificationFlag.PositionGridVisible);
            });
        }

        public void Dispose()
        {
            _timeRegistration.Unregister();
            _positionRegistration.Unregister();
            _curveRegistration.Unregister();
            _stageRegistration.Unregister();
        }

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
