using Deenote.Core.Helpers;
using Deenote.CoreB.Notification;
using Deenote.EditorModels;
using Deenote.Entities.Models;
using Deenote.Library;
using System;
using UnityEngine;

namespace Deenote.GameStage
{
    partial class GameStageManager : INotifyPropertyChanged<GameStageManager>
    {
        public event Action<GameStageManager, PropertyChangedEventArgs>? PropertyChanged;

        private const int MinNotFallSpeed = 5;
        private const int MaxNotFallSpeed = 95;

        private int _noteSpeed_bf;
        /// <summary>
        /// Range [5, 95], display [0.5, 9.5]
        /// </summary>
        public int NoteFallSpeed
        {
            get => _noteSpeed_bf;
            set {
                value = Math.Clamp(value, MinNotFallSpeed, MaxNotFallSpeed);
                if (Utils.SetField(ref _noteSpeed_bf, value)) {
                    NotesManager.RefreshActiveNotes();
                    WarningNotesManager.RefreshActiveNotes();
                    PropertyChanged?.Invoke(this, nameof(NoteFallSpeed));
                }
            }
        }

        public float ActualNoteFallSpeed => ConvertToActualNoteSpeed(NoteFallSpeed);

        private bool _showLinks_bf;
        public bool IsShowLinkLines
        {
            get => _showLinks_bf;
            set {
                if (Utils.SetField(ref _showLinks_bf, value)) {
                    foreach (var note in _activeNotes) {
                        note.RefreshLinkLine();
                    }
                    PropertyChanged?.Invoke(this, nameof(IsShowLinkLines));
                }
            }
        }

        private bool _distinguishPianoNotes_bf;
        public bool IsPianoNotesDistinguished
        {
            get => _distinguishPianoNotes_bf;
            set {
                if (Utils.SetField(ref _distinguishPianoNotes_bf, value)) {
                    foreach (var note in _activeNotes) {
                        note.RefreshVisual();
                    }
                    PropertyChanged?.Invoke(this, nameof(IsPianoNotesDistinguished));
                }
            }
        }

        private bool _stageEffect_bf;
        public bool IsStageEffectOn
        {
            get => _stageEffect_bf;
            set {
                if (Utils.SetField(ref _stageEffect_bf, value)) {
                    PropertyChanged?.Invoke(this, nameof(IsStageEffectOn));
                }
            }
        }

        private float _suddenPlus_bf;
        /// <summary>
        /// Range [0, 1]
        /// </summary>
        public float SuddenPlus
        {
            get => _suddenPlus_bf;
            set {
                value = Math.Clamp(value, 0, 1);
                if (Utils.SetField(ref _suddenPlus_bf, value)) {
                    // NotesManager.RefreshActiveNotes(); // Why I added this line? seems useless.
                    WarningNotesManager.RefreshActiveNotes();
                    foreach (var note in _activeNotes) {
                        note.RefreshColorAlpha();
                    }
                    PropertyChanged?.Invoke(this, nameof(SuddenPlus));
                }
            }
        }

        private bool _earlyDisplaySlowNotes_bf;
        /// <remarks>
        /// In DEEMO II, if a low-speed notes is following a high-speed note, 
        /// the slow note will appear only when the fast one appeared.
        /// That means, the slow note will appear from the center of note panel.
        /// </remarks>
        public bool IsEarlyDisplaySlowNotes
        {
            get => _earlyDisplaySlowNotes_bf;
            set {
                if (Utils.SetField(ref _earlyDisplaySlowNotes_bf, value)) {
                    foreach (var note in _activeNotes) {
                        note.RefreshColorAlpha();
                    }
                    PropertyChanged?.Invoke(this, nameof(IsEarlyDisplaySlowNotes));
                }
            }
        }

        private const float ZeroAvoidHighlightedSpeed = 0.1f;

        private float? _highlightedNoteSpeed_bf;
        /// <summary>
        /// Highlighted note
        /// </summary>
        /// <remarks>
        /// This controls whether notes are highlighted/downplayed.<br/>
        /// If null, no note downplayed. If have value, the notes has different speed will be downplayed<br/>
        /// Downplayed notes are not selectable.
        /// </remarks>
        public float? HighlightedNoteSpeed
        {
            get => _highlightedNoteSpeed_bf;
            set {
                if (value <= 0f)
                    value = ZeroAvoidHighlightedSpeed;
                if (Utils.SetField(ref _highlightedNoteSpeed_bf, value)) {
                    foreach (var note in _activeNotes) {
                        note.RefreshColorAlpha();
                    }
                    PropertyChanged?.Invoke(this, nameof(HighlightedNoteSpeed));
                }
            }
        }

        public bool IsNoteHighlighted(NoteEditorModel note)
            => HighlightedNoteSpeed is not { } speed || Mathf.Approximately(note.Speed, speed);

        private float _placementNoteSpeed_bf;
        /// <summary>
        /// Placement note speed
        /// </summary>
        /// <remarks>
        /// This controls the grids on stage.<br/>
        /// Most of time this is same with HighlightedNoteSpeed.
        /// </remarks>
        public float PlacementNoteSpeed
        {
            get => _placementNoteSpeed_bf;
            set {
                if (value <= 0)
                    value = ZeroAvoidHighlightedSpeed;
                if (Utils.SetField(ref _placementNoteSpeed_bf, value)) {
                    if (HighlightedNoteSpeed is not null)
                        HighlightedNoteSpeed = value;
                    PropertyChanged?.Invoke(this, nameof(PlacementNoteSpeed));
                }
            }
        }

        private bool _applySpeedDiff_bf;
        public bool IsApplySpeedDifference
        {
            get => _applySpeedDiff_bf;
            set {
                if (Utils.SetField(ref _applySpeedDiff_bf, value)) {
                    NotesManager.RefreshActiveNotes();
                    WarningNotesManager.RefreshActiveNotes();
                    PropertyChanged?.Invoke(this, nameof(IsApplySpeedDifference));
                }
            }
        }

        private static float ConvertToActualNoteSpeed(int noteSpeed) => noteSpeed / 10f;

        #region Indicator Properties

        private bool _indicatorsVisible_bf;
        public bool IsIndicatorsVisible
        {
            get => _indicatorsVisible_bf;
            set {
                if (Utils.SetField(ref _indicatorsVisible_bf, value)) {
                    PropertyChanged?.Invoke(this, nameof(IsIndicatorsVisible));
                }
            }
        }

        private GameStageWarningNoteVisibility _warningNoteVisibility_bf;
        public GameStageWarningNoteVisibility WarningNoteVisibility
        {
            get => _warningNoteVisibility_bf;
            set {
                if (Utils.SetField(ref _warningNoteVisibility_bf, value)) {
                    WarningNotesManager.RefreshActiveNotes();
                    PropertyChanged?.Invoke(this, nameof(WarningNoteVisibility));
                }
            }
        }

        #endregion

        private void RegisterConfigurations()
        {
            MainSystem.SaveSystem.SavingConfigurations += configs =>
            {
                configs.Set("stage/highlight_note_speed", PlacementNoteSpeed);
                configs.Set("stage/apply_speed_diff", IsApplySpeedDifference);
                configs.Set("stage/filter_note_speed", HighlightedNoteSpeed is not null);

                configs.Set("stage/note_speed", NoteFallSpeed);
                configs.Set("stage/show_link_lines", IsShowLinkLines);
                configs.Set("stage/piano_note_distinguish", IsPianoNotesDistinguished);
                configs.Set("stage/effect", IsStageEffectOn);
                configs.Set("stage/sudden_plus", SuddenPlus);
                configs.Set("stage/early_display_slow_notes", IsEarlyDisplaySlowNotes);
                configs.Set("stage/warning_note_display", (int)WarningNoteVisibility);

                configs.Set("stage/grids/time_grid_visible", IsTimeGridsVisible);
                configs.Set("stage/grids/pos_grid_visible", IsPositionGridsVisible);
                configs.Set("editor/indicator", IsIndicatorsVisible);
            };
            MainSystem.SaveSystem.LoadedConfigurations += configs =>
            {
                PlacementNoteSpeed = configs.GetSingle("stage/highlight_note_speed", 1f);
                IsApplySpeedDifference = configs.GetBoolean("stage/apply_speed_diff", true);
                HighlightedNoteSpeed = configs.GetBoolean("stage/filter_note_speed", false) ? PlacementNoteSpeed : null;

                NoteFallSpeed = configs.GetInt32("stage/note_speed", 40);
                IsShowLinkLines = configs.GetBoolean("stage/show_link_lines", true);
                IsPianoNotesDistinguished = configs.GetBoolean("stage/piano_note_distinguish", true);
                IsStageEffectOn = configs.GetBoolean("stage/effect", true);
                SuddenPlus = configs.GetSingle("stage/sudden_plus", 0f);
                IsEarlyDisplaySlowNotes = configs.GetBoolean("stage/early_display_slow_notes", false);
                WarningNoteVisibility = (GameStageWarningNoteVisibility)configs.GetInt32("stage/warning_note_display", (int)GameStageWarningNoteVisibility.ShowNoteAndLine);

                IsTimeGridsVisible = configs.GetBoolean("stage/grids/time_grid_visible", true);
                IsPositionGridsVisible = configs.GetBoolean("stage/grids/pos_grid_visible", true);
                IsIndicatorsVisible = configs.GetBoolean("editor/indicator", true);
            };
        }

        #region Grid Properties

        private bool _timeGridsVisible_bf;
        public bool IsTimeGridsVisible
        {
            get => _timeGridsVisible_bf;
            set {
                if (Utils.SetField(ref _timeGridsVisible_bf, value))
                    PropertyChanged?.Invoke(this, nameof(IsTimeGridsVisible));
            }
        }

        private bool _positionGridsVisible_bf;
        public bool IsPositionGridsVisible
        {
            get => _positionGridsVisible_bf;
            set {
                if (Utils.SetField(ref _positionGridsVisible_bf, value))
                    PropertyChanged?.Invoke(this, nameof(IsPositionGridsVisible));
            }
        }

        #endregion

        #region Customization Properties

        private Color? _customSubdivisionLineColor_bf;
        public Color? CustomSubdivisionLineColor
        {
            get => _customSubdivisionLineColor_bf;
            set {
                if (Utils.SetField(ref _customSubdivisionLineColor_bf, value)) {
                    PropertyChanged?.Invoke(this, nameof(CustomSubdivisionLineColor));
                }
            }
        }

        private Color? _customBeatLineColor_bf;
        public Color? CustomBeatLineColor
        {
            get => _customBeatLineColor_bf;
            set {
                if (Utils.SetField(ref _customBeatLineColor_bf, value)) {
                    PropertyChanged?.Invoke(this, nameof(CustomBeatLineColor));
                }
            }
        }

        private Color? _customTempoLineColor_bf;
        public Color? CustomTempoLineColor
        {
            get => _customTempoLineColor_bf;
            set {
                if (Utils.SetField(ref _customTempoLineColor_bf, value)) {
                    PropertyChanged?.Invoke(this, nameof(CustomTempoLineColor));
                }
            }
        }

        private void RegisterCustomPropertiesConfigurations()
        {
            MainSystem.SaveSystem.SavingConfigurations += configs =>
            {
                configs.Set("stage/line-color-subbeat", CustomSubdivisionLineColor?.ToRGBAString());
                configs.Set("stage/line-color-beat", CustomBeatLineColor?.ToRGBAString());
                configs.Set("stage/line-color-tempo", CustomTempoLineColor?.ToRGBAString());
            };
            MainSystem.SaveSystem.LoadedConfigurations += configs =>
            {
                if (ColorUtils.TryParse(configs.GetString("stage/line-color-subbeat"), out var sbc)) {
                    CustomSubdivisionLineColor = sbc;
                }
                if (ColorUtils.TryParse(configs.GetString("stage/line-color-beat"), out var bc)) {
                    CustomBeatLineColor = bc;
                }
                if (ColorUtils.TryParse(configs.GetString("stage/line-color-tempo"), out var tc)) {
                    CustomTempoLineColor = tc;
                }
            };
        }

        #endregion
    }
}