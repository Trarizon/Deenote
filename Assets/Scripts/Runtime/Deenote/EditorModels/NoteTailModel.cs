using Deenote.CoreB.Notification;
using System;

namespace Deenote.EditorModels
{
    public sealed class NoteTailModel : UniqueEditorModel, INotifyPropertyChanged<NoteTailModel>,
        IStageLocatable
    {
        public event Action<NoteTailModel, PropertyChangedEventArgs>? PropertyChanged;

        private readonly NoteEditorModel _head;

        public NoteEditorModel Head => _head;

        public float Time => _head.EndTime;
        public float Position => _head.Position;
        public float Speed => _head.Speed;
        public bool IsComboNote => true;

        public NoteTailModel(NoteEditorModel head)
        {
            _head = head;
            _head.PropertyChanged += (s, e) =>
            {
                if (e.Match(nameof(s.EndTime))) {
                    PropertyChanged?.Invoke(this, nameof(Time));
                }
                if (e.Match(nameof(s.Position))) {
                    PropertyChanged?.Invoke(this, nameof(Position));
                }
                if (e.Match(nameof(s.Speed))) {
                    PropertyChanged?.Invoke(this, nameof(Speed));
                }
            };
        }
    }
}
