using Deenote.CoreB;
using Deenote.CoreB.Notification;
using Deenote.CoreB.Notification.Collections;
using Deenote.Entities;
using Deenote.Entities.Models;
using System;
using System.Diagnostics.CodeAnalysis;
using TriInspector;
using UnityEngine;

namespace Deenote.EditorModels
{
    [Serializable]
    public sealed class NoteEditorModel : UniqueEditorModel, INotifyPropertyChanged<NoteEditorModel>,
        IStageSelectable, IStageLocatable, INoteLink, INoteLinkMutable<NoteEditorModel>
    {
        public event Action<NoteEditorModel, PropertyChangedEventArgs>? PropertyChanged;

        private bool _isSelected_bf;
        [ShowInInspector]
        public bool IsSelected
        {
            get => _isSelected_bf;
            set {
                if (_isSelected_bf != value) {
                    _isSelected_bf = value;
                    PropertyChanged?.Invoke(this, new(nameof(IsSelected)));
                }
            }
        }

        private int _collisionCount_bf;
        [ShowInInspector]
        public int CollisionCount
        {
            get => _collisionCount_bf;
            set {
                var oldValue = _collisionCount_bf;
                if (_collisionCount_bf != value) {
                    _collisionCount_bf = value;

                    if (PropertyChanged is not null) {
                        PropertyChanged.Invoke(this, new(nameof(CollisionCount)));
                        if (!(oldValue > 0 && value > 0)) {
                            PropertyChanged.Invoke(this, new(nameof(IsCollided)));
                        }
                    }
                }
            }
        }

        public bool IsCollided => CollisionCount > 0;

        bool IStageLocatable.IsComboNote => !IsHold;

        private NoteTailModel? _tail;
        internal NoteTailModel? Tail => IsHold ? _tail ??= new(this) : null;

        internal NoteTailModel? GetBackingTailModel() => _tail;

        #region properties

        private float _position_bf;
        [ShowInInspector]
        public float Position
        {
            get => _position_bf;
            set {
                if (_position_bf != value) {
                    _position_bf = value;
                    PropertyChanged?.Invoke(this, new(nameof(Position)));
                    PropertyChanged?.Invoke(this, new(nameof(PositionCoord)));
                }
            }
        }

        private float _time_bf;
        private float _shift_bf;

        public float RawTime
        {
            get => _time_bf;
            set {
                if (_time_bf != value) {
                    _time_bf = value;
                    PropertyChanged?.Invoke(this, new(nameof(RawTime)));
                    PropertyChanged?.Invoke(this, new(nameof(Time)));
                    PropertyChanged?.Invoke(this, new(nameof(PositionCoord)));
                    PropertyChanged?.Invoke(this, new(nameof(EndTime)));
                }
            }
        }

        public float Shift
        {
            get => _shift_bf;
            set {
                if (_shift_bf != value) {
                    _shift_bf = value;
                    PropertyChanged?.Invoke(this, new(nameof(Shift)));
                    PropertyChanged?.Invoke(this, new(nameof(Time)));
                    PropertyChanged?.Invoke(this, new(nameof(PositionCoord)));
                    PropertyChanged?.Invoke(this, new(nameof(EndTime)));
                }
            }
        }

        [ShowInInspector]
        public float Time
        {
            get => RawTime + Shift;
            set {
                var oldValue = Time;
                if (_time_bf != value) {
                    _time_bf = value;
                    PropertyChanged?.Invoke(this, new(nameof(RawTime)));
                }
                if (_shift_bf != 0) {
                    _shift_bf = 0;
                    PropertyChanged?.Invoke(this, new(nameof(Shift)));
                }
                if (oldValue != value) {
                    PropertyChanged?.Invoke(this, new(nameof(Time)));
                    PropertyChanged?.Invoke(this, new(nameof(PositionCoord)));
                    PropertyChanged?.Invoke(this, new(nameof(EndTime)));
                }
            }
        }

        public NoteCoord PositionCoord
        {
            get => new(Position, Time);
            set {
                var oldValue = PositionCoord;
                if (_position_bf != value.Position) {
                    _position_bf = value.Position;
                    PropertyChanged?.Invoke(this, new(nameof(Position)));
                }
                if (_time_bf != value.Time) {
                    _time_bf = value.Time;
                    PropertyChanged?.Invoke(this, new(nameof(RawTime)));
                }
                if (_shift_bf != 0) {
                    _shift_bf = 0;
                    PropertyChanged?.Invoke(this, new(nameof(Shift)));
                }
                if (oldValue.Time != value.Time) {
                    PropertyChanged?.Invoke(this, new(nameof(Time)));
                    PropertyChanged?.Invoke(this, new(nameof(EndTime)));
                }
                if (oldValue != value) {
                    PropertyChanged?.Invoke(this, new(nameof(PositionCoord)));
                }
            }
        }

        private const float MinSize = 0.01f;

        private float _size_bf;
        [ShowInInspector]
        public float Size
        {
            get => _size_bf;
            set {
                value = Mathf.Max(value, MinSize);
                if (_size_bf != value) {
                    _size_bf = value;
                    PropertyChanged?.Invoke(this, new(nameof(Size)));
                }
            }
        }

        private float _duration_bf;
        [ShowInInspector]
        public float Duration
        {
            get => _duration_bf;
            set {
                value = Mathf.Max(value, 0);
                var oldValue = _duration_bf;
                if (oldValue != value) {
                    _duration_bf = value;

                    if (PropertyChanged is not null) {
                        PropertyChanged.Invoke(this, new(nameof(Duration)));

                        if (Kind is not NoteModel.NoteKind.Swipe) {
                            PropertyChanged.Invoke(this, new(nameof(ActualDuration)));
                            PropertyChanged.Invoke(this, new(nameof(EndTime)));
                            if (oldValue is 0 || value is 0) {
                                PropertyChanged.Invoke(this, new(nameof(IsHold)));
                            }
                        }
                    }
                }
            }
        }

        public float ActualDuration => Kind is NoteModel.NoteKind.Swipe ? 0 : Duration;

        public float EndTime => Time + ActualDuration;

        [MemberNotNullWhen(true, nameof(Tail))]
        public bool IsHold => Kind is not NoteModel.NoteKind.Swipe && Duration > 0;

        private NoteModel.NoteKind _kind_bf;
        [ShowInInspector]
        public NoteModel.NoteKind Kind
        {
            get => _kind_bf;
            set {
                var oldValue = _kind_bf;
                if (oldValue != value) {
                    _kind_bf = value;

                    if (PropertyChanged is not null) {
                        PropertyChanged?.Invoke(this, new(nameof(Kind)));
                        if (Duration > 0 && oldValue is NoteModel.NoteKind.Swipe || value is NoteModel.NoteKind.Swipe) {
                            PropertyChanged?.Invoke(this, new(nameof(ActualDuration)));
                            PropertyChanged?.Invoke(this, new(nameof(EndTime)));
                            PropertyChanged?.Invoke(this, new(nameof(IsHold)));
                        }
                    }
                }
            }
        }

        public bool IsSlide => Kind is NoteModel.NoteKind.Slide;
        public bool IsSwipe => Kind is NoteModel.NoteKind.Swipe;

        private float _speed_bf;
        [ShowInInspector]
        public float Speed
        {
            get => _speed_bf;
            set {
                if (_speed_bf != value) {
                    _speed_bf = value;
                    PropertyChanged?.Invoke(this, new(nameof(Speed)));
                }
            }
        }

        // Notify HasSounds
        public ObservableList<PianoSoundValueModel> Sounds { get; } = new();

        public bool HasSounds => Sounds.Count > 0;

        private string _eventId_bf = "";
        public string EventId
        {
            get => _eventId_bf;
            set {
                if (_eventId_bf != value) {
                    _eventId_bf = value;
                    PropertyChanged?.Invoke(this, new(nameof(EventId)));
                }
            }
        }

        private WarningType _warningType_bf;
        [ShowInInspector]
        public WarningType WarningType
        {
            get => _warningType_bf;
            set {
                if (_warningType_bf != value) {
                    _warningType_bf = value;
                    PropertyChanged?.Invoke(this, new(nameof(WarningType)));
                }
            }
        }

        private bool _vibrate_bf;
        public bool Vibrate
        {
            get => _vibrate_bf;
            set {
                if (_vibrate_bf != value) {
                    _vibrate_bf = value;
                    PropertyChanged?.Invoke(this, new(nameof(Vibrate)));
                }
            }
        }

        #endregion

        #region Link

        private NoteEditorModel? _prevLink;
        private NoteEditorModel? _nextLink;

        public NoteEditorModel? PrevLink
        {
            get {
                return _prevLink;
            }
        }

        public NoteEditorModel? NextLink
        {
            get {
                return _nextLink;
            }
        }

        INoteLink? INoteLink.PrevLink => PrevLink;
        INoteLink? INoteLink.NextLink => NextLink;
        NoteEditorModel? INoteLinkMutable<NoteEditorModel>.PrevLink { get => PrevLink; set => _prevLink = value; }
        NoteEditorModel? INoteLinkMutable<NoteEditorModel>.NextLink { get => NextLink; set => _nextLink = value; }

        #endregion

        public NoteEditorModel()
        {
            Sounds.RegisterPropertyChanged((s, e) =>
            {
                if (e.Match(nameof(s.Count))) {
                    PropertyChanged?.Invoke(this, new(nameof(HasSounds)));
                }
            });
        }

        public static NoteEditorModel FromData(NoteModel model)
        {
            var note = new NoteEditorModel {
                Position = model.Position,
                RawTime = model.Time,
                Shift = model.Shift,
                Size = model.Size,
                Duration = model.Duration,
                Kind = model.Kind,
                Speed = model.Speed,
                EventId = model.EventId,
                WarningType = model.WarningType,
                Vibrate = model.Vibrate
            };
            note.Sounds.AddRange(model.Sounds.AsSpan());
            return note;
        }

        public NoteModel ToData()
        {
            var note = new NoteModel {
                Position = Position,
                Time = RawTime,
                Shift = Shift,
                Size = Size,
                Duration = Duration,
                Kind = Kind,
                Speed = Speed,
                EventId = EventId,
                WarningType = WarningType,
                Vibrate = Vibrate,
            };
            note.Sounds.AddRange(Sounds.AsSpan());
            return note;
        }

        public NoteEditorModel Clone()
        {
            var note = new NoteEditorModel();
            CloneTo(note);
            return note;
        }

        public void CloneTo(NoteEditorModel other)
        {
            other.Position = Position;
            other.RawTime = RawTime;
            other.Shift = Shift;
            other.Size = Size;
            other.Duration = Duration;
            other.Kind = Kind;
            other.Speed = Speed;
            other.EventId = EventId;
            other.WarningType = WarningType;
            other.Vibrate = Vibrate;
            other.Sounds.Replace(Sounds);
        }
    }
}
