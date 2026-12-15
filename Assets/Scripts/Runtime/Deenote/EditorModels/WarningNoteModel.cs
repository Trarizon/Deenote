using Deenote.CoreB.Notification;
using System;
using UnityEngine;

namespace Deenote.EditorModels
{
    public sealed class WarningNoteModel : UniqueEditorModel, INotifyPropertyChanged<WarningNoteModel>,
        IStageSelectable
    {
        public event Action<WarningNoteModel, PropertyChangedEventArgs>? PropertyChanged;

        private readonly NoteEditorModel _backing;

        public float Time
        {
            get => _backing.Time;
            set => _backing.Time = value;
        }

        public bool IsSelected
        {
            get => _backing.IsSelected;
            set => _backing.IsSelected = value;
        }

        internal WarningNoteModel(NoteEditorModel backing)
        {
            Debug.Assert(backing.WarningType is Entities.WarningType.SpeedChange);

            _backing = backing;
            _backing.PropertyChanged += (s, e) =>
            {
                if (e.Match(nameof(s.Time)))
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Time)));
            };
        }

        public WarningNoteModel(float time)
            : this(new NoteEditorModel() { Time = time, Position = 4f, WarningType = Entities.WarningType.SpeedChange })
        { }
    }
}
