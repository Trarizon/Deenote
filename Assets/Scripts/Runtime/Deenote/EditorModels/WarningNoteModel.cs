using Deenote.CoreB.Notification;
using Deenote.Entities.Models;
using System;
using UnityEngine;

namespace Deenote.EditorModels
{
    public sealed class WarningNoteEditorModel : UniqueEditorModel, INotifyPropertyChanged<WarningNoteEditorModel>,
        IStageSelectable, ITimeLocatable
    {
        public event Action<WarningNoteEditorModel, PropertyChangedEventArgs>? PropertyChanged;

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

        internal WarningNoteEditorModel(NoteEditorModel backing)
        {
            Debug.Assert(backing.WarningType is Entities.WarningType.SpeedChange);

            _backing = backing;
            _backing.PropertyChanged += (s, e) =>
            {
                if (e.Match(nameof(s.Time)))
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Time)));
            };
        }

        public WarningNoteEditorModel(float time)
            : this(new NoteEditorModel() { Time = time, Position = 4f, WarningType = Entities.WarningType.SpeedChange })
        { }

        // TODO: 这个应该参数用NoteData直接从Json反序列化的值里读取，然后传NoteEditorModel，这样尽量保留原来的值
        public static WarningNoteEditorModel FromData(SpeedChangeWarningModel data)
        {
            return new WarningNoteEditorModel(data.Time);
        }

        public SpeedChangeWarningModel ToData()
        {
            return new SpeedChangeWarningModel(Time);
        }

        public WarningNoteEditorModel Clone()
        {
            return new WarningNoteEditorModel(Time);
        }

        public void CloneTo(WarningNoteEditorModel other)
        {
            other.Time = Time;
        }
    }
}
