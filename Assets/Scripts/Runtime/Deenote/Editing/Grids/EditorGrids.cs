#nullable enable

using Deenote.CoreB.Notification;
using Deenote.Entities;
using Deenote.Entities.Models;
using System;

namespace Deenote.Editing.Grids
{
    public sealed partial class EditorGrids : INotifyPropertyChanged<EditorGrids>
    {
        private readonly Func<ProjectModel?> _getProject;

        public GridState State { get; } = new();
        public event Action<EditorGrids, PropertyChangedEventArgs>? PropertyChanged;

        public EditorGrids(Func<ProjectModel?> getProject)
        {
            _getProject = getProject ?? throw new ArgumentNullException(nameof(getProject));
        }

        private void NotifyChanged(string propertyName)
            => PropertyChanged?.Invoke(this, propertyName);

        public NoteCoord Quantize(NoteCoord coord, bool snapPosition, bool snapTime)
        {
            float snappedTime = snapTime ? GetNearestTimeGridTime(coord.Time) ?? coord.Time : coord.Time;
            float snappedPosition = snapPosition
                ? GetCurveTransformedPosition(snappedTime) ?? GetNearestPositionGridPosition(coord.Position)
                ?? coord.Position : coord.Position;
            return NoteCoord.ClampPosition(snappedPosition, snappedTime);
        }
    }
}
