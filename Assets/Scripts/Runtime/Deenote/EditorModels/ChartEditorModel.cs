using Deenote.CoreB;
using Deenote.CoreB.Notification;
using Deenote.CoreB.Notification.Collections;
using Deenote.EditorModels.Comparisons;
using Deenote.Entities;
using Deenote.Entities.Models;
using Deenote.Library.Collections.Generic;
using System;
using System.Collections;
using System.Linq;

namespace Deenote.EditorModels
{
    public sealed partial class ChartEditorModel : INotifyPropertyChanged<ChartEditorModel>
    {
        internal ChartModel _model;
        public event Action<ChartEditorModel, PropertyChangedEventArgs>? PropertyChanged;

        private string _name_bf = "";
        public string Name
        {
            get => _name_bf;
            set {
                if (_name_bf != value) {
                    _name_bf = value;
                    _model.Name = value;
                    PropertyChanged?.Invoke(this, nameof(Name));
                }
            }
        }

        private Difficulty _difficulty_bf;
        public Difficulty Difficulty
        {
            get => _difficulty_bf;
            set {
                if (_difficulty_bf != value) {
                    _difficulty_bf = value;
                    _model.Difficulty = value;
                    PropertyChanged?.Invoke(this, nameof(Difficulty));
                }
            }
        }

        private string _level_bf = "";
        public string Level
        {
            get => _level_bf;
            set {
                if (_level_bf != value) {
                    _level_bf = value;
                    _model.Level = value;
                    PropertyChanged?.Invoke(this, nameof(Level));
                }
            }
        }

        private float _speed_bf;
        public float Speed
        {
            get => _speed_bf;
            set {
                if (_speed_bf != value) {
                    _speed_bf = value;
                    _model.Speed = value;
                    PropertyChanged?.Invoke(this, nameof(Speed));
                }
            }
        }

        private int _remapVMin_bf;
        public int RemapMinVolume
        {
            get => _remapVMin_bf;
            set {
                if (_remapVMin_bf != value) {
                    _remapVMin_bf = value;
                    _model.RemapMinVolume = value;
                    PropertyChanged?.Invoke(this, nameof(RemapMinVolume));
                }
            }
        }

        private int _remapVMax_bf;
        public int RemapMaxVolume
        {
            get => _remapVMax_bf;
            set {
                if (_remapVMax_bf != value) {
                    _remapVMax_bf = value;
                    _model.RemapMaxVolume = value;
                    PropertyChanged?.Invoke(this, nameof(RemapMaxVolume));
                }
            }
        }

        private BatchObservableList<NoteEditorModel> _notes;
        private ObservableList<IStageLocatable> _stageNotes;
        public BatchObservableList<NoteEditorModel> Notes => _notes;
        /// <summary><see cref="Notes"/> and their tails (for hold notes)</summary>
        public ObservableList<IStageLocatable> StageNotes => _stageNotes;

        private BatchObservableList<WarningNoteEditorModel> _warningNotes;
        public BatchObservableList<WarningNoteEditorModel> WarningNotes => _warningNotes;

        public SortedList<SoundNoteModel> BackgroundSoundNotes => _model.BackgroundSoundNotes;
        public SortedList<SpeedLineValueModel> SpeedLines => _model.SpeedLines;

        public int MaxCombo => _model.NoteCount;

        public ChartEditorModel(ChartModel model)
        {
            _model = model;
            Name = model.Name;
            Difficulty = model.Difficulty;
            Level = model.Level;
            Speed = model.Speed;
            RemapMinVolume = model.RemapMinVolume;
            RemapMaxVolume = model.RemapMaxVolume;

            _notes = new(_model.NoteNodes.OfType<NoteModel>().Select(NoteEditorModel.FromData));
            _stageNotes = new(_notes);
            foreach (var note in _notes) {
                if (note.IsHold) {
                    _stageNotes.Add(note.Tail);
                }
            }
            _stageNotes.Sort(ModelComparers.TimeUnique);
            NoteHelpers.InitializeCollision(this);

            _warningNotes = new(_model.SpeedChangeWarnings.Select(WarningNoteEditorModel.FromData));

            Initialize_Notes();

            NoteHelpers.AssertValidChart(this);
        }

        public ChartEditorModel() : this(new ChartModel()) { }

        public ChartModel ToModel() => _model;

        public ChartEditorModel Clone()
        {
            var chart = new ChartEditorModel();
            CloneTo(chart);
            return chart;
        }

        public void CloneTo(ChartEditorModel other)
        {
            other.Name = Name;
            other.Difficulty = Difficulty;
            other.Level = Level;
            other.Speed = Speed;
            other.RemapMinVolume = RemapMinVolume;
            other.RemapMaxVolume = RemapMaxVolume;
            other._notes.Replace(Notes.Select(x => x.Clone()));
            other._warningNotes.Replace(WarningNotes.Select(x => x.Clone()));
            // TODO:
            // other._model.BackgroundSoundNotes.Replace(BackgroundSoundNotes);
            // other._model.SpeedLines.Replace(SpeedLines);
        }
    }
}

