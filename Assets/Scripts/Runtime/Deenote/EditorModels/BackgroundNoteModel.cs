using Deenote.CoreB.Notification;
using Deenote.CoreB.Notification.Collections;
using Deenote.Entities.Models;
using System;

namespace Deenote.EditorModels
{
    public sealed class BackgroundNoteModel : UniqueEditorModel, INotifyPropertyChanged<BackgroundNoteModel>
    {
        public event Action<BackgroundNoteModel, PropertyChangedEventArgs>? PropertyChanged;

        private readonly NoteEditorModel _backing;

        public float Time
        {
            get => _backing.Time;
            set {
                _backing.Time = value;
            }
        }

        public ObservableList<PianoSoundValueModel> Sounds => _backing.Sounds;

        internal BackgroundNoteModel(NoteEditorModel backing)
        {
            _backing = backing;
            _backing.PropertyChanged += (s, e) =>
            {
                if (e.Match(nameof(s.Time)))
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Time)));
            };
        }
    }
}
