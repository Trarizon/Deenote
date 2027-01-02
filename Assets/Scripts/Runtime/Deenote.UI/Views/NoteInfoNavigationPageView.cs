#nullable enable

using CommunityToolkit.Diagnostics;
using Deenote.Core.Editing;
using Deenote.Entities;
using Deenote.Entities.Models;
using Deenote.Library.Components;
using Deenote.CoreB.Localization;
using Deenote.UI.Views.Panels;
using Deenote.UIFramework.Controls;
using System;
using UnityEngine;
using Deenote.GameStage;
using Deenote.Editing;
using Deenote.Project;
using Deenote.CoreB.Notification;
using Deenote.EditorModels;
using System.Collections.Generic;
using Deenote.CoreB;
using System.Collections.Immutable;
using System.Collections.ObjectModel;
using Deenote.CoreB.Notification.Collections;
using System.Linq;

namespace Deenote.UI.Views
{
    public sealed class NoteInfoNavigationPageView : MonoBehaviour
    {
        [SerializeField] TextBlock _noteHeaderText = default!;
        [SerializeField] TextBox _positionInput = default!;
        [SerializeField] TextBox _timeInput = default!;
        [SerializeField] TextBox _sizeInput = default!;
        [SerializeField] TextBox _durationInput = default!;
        [SerializeField] Button _linkAsHoldButton = default!;
        [SerializeField] ToggleButtonGroup _noteKindToggleGroup = default!;
        [SerializeField] ToggleButton _clickNoteKindToggle = default!;
        [SerializeField] ToggleButton _slideNoteKindToggle = default!;
        [SerializeField] ToggleButton _swipeNoteKindToggle = default!;
        [SerializeField] TextBox _speedInput = default!;
        [SerializeField] Button _speedToPlaceSpeedButton = default!;
        [SerializeField] Button _soundsButton = default!;
        [SerializeField] Button _soundsQuickAddRemoveButton = default!;
        [SerializeField] NoteInfoPianoSoundEditPanel _soundEditPanel = default!;
        [SerializeField] TextBox _shiftInput = default!;
        [SerializeField] TextBox _eventIdInput = default!;
        [SerializeField] CheckBox _vibrateCheckBox = default!;

        [SerializeField] GameObject[] _ineffectivePropertyGameObjects = default!;
        private IInteractableControl[] _interactableControls = default!;

        #region Localization Keys

        private const string NoteNonSelectedHeader = "NavPanel_Note_Header";
        private const string NoteSelectedHeader = "NavPanel_NoteSelected_Header";
        private const string MultipleValuesPlaceHolderKey = "NavPanel_NotePropertyMultipleValue_PlaceHolder";

        #endregion

        private const string NoSoundButtonText = "-";

        private float? _selectedNotesSpeed;
        private bool _isSoundQuickAdd;

        private ProjectManager2 _projectManager;
        private GameStageManager _stageManager;
        private EditingManager _editingManager;

        private void Awake()
        {
            _interactableControls = new IInteractableControl[] {
                _positionInput, _timeInput, _sizeInput, _durationInput,
                _clickNoteKindToggle, _slideNoteKindToggle, _swipeNoteKindToggle,
                _speedInput, _shiftInput, _eventIdInput,
                _vibrateCheckBox,
            };

            _projectManager = App.ProjectManager;
            _stageManager = App.GameStageManager;
            _editingManager = App.EditingManager;
        }

        private void Start()
        {
            MainSystem.GlobalSettings.RegisterNotificationAndInvoke(
                GlobalSettings.NotificationFlag.IneffectivePropertiesVisible,
                settings =>
                {
                    var visible = settings.IsIneffectivePropertiesVisible;
                    foreach (var go in _ineffectivePropertyGameObjects) {
                        go.SetActive(visible);
                    }
                });

            // Properties

            _editingManager.NotesSelector.SelectedNotes.RegisterBatchItemPropertyChangedAndInvoke((s, e, t) =>
            {
                var n = default(NoteEditorModel);
                if (e.Match(nameof(n.Position))) {
                    NotifyMultiFloatValueChanged(_positionInput, s, n => n.Position);
                }
                if (e.Match(nameof(n.Time))) {
                    NotifyMultiFloatValueChanged<ITimeLocatable>(_timeInput, s, _editingManager.NotesSelector.SelectedWarningNotes, n => n.Time);
                }
                if (e.Match(nameof(n.Size))) {
                    NotifyMultiFloatValueChanged(_sizeInput, s, n => n.Size);
                }
                if (e.Match(nameof(n.Duration))) {
                    NotifyMultiFloatValueChanged(_durationInput, s, n => n.Duration);
                }
                if (e.Match(nameof(n.Kind))) {
                    NotifyMultiKindChanged(s);
                }
                if (e.Match(nameof(n.Speed))) {
                    NotifyMultiSpeedValueChanged(s);
                }
                // TODO: Sounds又要新加一层Notification结构，感觉是不是该调整一下ObservableBindings架构了
                if (e.Match(nameof(n.Shift))) {
                    NotifyMultiFloatValueChanged(_shiftInput, s, n => n.Shift);
                }
                if (e.Match(nameof(n.EventId))) {
                    NotifyMultiEventIdChanged(s);
                }
                if (e.Match(nameof(n.Vibrate))) {
                    NotifyMultiBoolValueChanged(_vibrateCheckBox, s, n => n.Vibrate);
                }
            }).UnregisterWhenGameObjectDestroyed(this);

            _editingManager.NotesSelector.SelectedNotes.RegisterCollectionChangedAndInvoke(_SelectedNotesChanged).UnregisterWhenGameObjectDestroyed(this);
            _editingManager.NotesSelector.SelectedWarningNotes.RegisterCollectionChangedAndInvoke(_SelectedNotesChanged).UnregisterWhenGameObjectDestroyed(this);

            void _SelectedNotesChanged<T>(ObservableList<T> s, ObservableListChangedEventArgs<T> e)
            {
                // TODO: 这个东西还没写完，两种note需要显示的控件不一样有点复杂
                var notes = _editingManager.NotesSelector.SelectedNotes;
                var warnings = _editingManager.NotesSelector.SelectedWarningNotes;
                switch (notes.Count + warnings.Count) {
                    case 0:
                        _noteHeaderText.SetLocalizedText(NoteNonSelectedHeader);
                        SetControlsActive(false);
                        break;
                    case var c:
                        _noteHeaderText.SetLocalizedText(NoteSelectedHeader, c.ToString());
                        SetControlsActive(true);
                        break;
                }
            }

            #region Position Time Size Duration

            _positionInput.EditSubmitted += text =>
            {
                var notes = _editingManager.NotesSelector.SelectedNotes;
                if (float.TryParse(text, out var value))
                    _editingManager.ChartEditor.EditNotesPosition(_projectManager.CurrentChart!, notes.ToImmutableArray(), value);
                // Re-sync value, as StageChartEditor may clamp value
                NotifyMultiFloatValueChanged(_positionInput, notes, n => n.Position);
            };
            _timeInput.EditSubmitted += text =>
            {
                var notes = _editingManager.NotesSelector.SelectedNotes;
                var wNotes = _editingManager.NotesSelector.SelectedWarningNotes;
                if (float.TryParse(text, out var value))
                    _editingManager.ChartEditor.EditNotesTime(_projectManager.CurrentChart!, notes.ToImmutableArray(), wNotes.ToImmutableArray(), value);
                NotifyMultiFloatValueChanged<ITimeLocatable>(_timeInput, notes, wNotes, n => n.Time);
            };

            _sizeInput.EditSubmitted += text =>
            {
                var notes = _editingManager.NotesSelector.SelectedNotes;
                if (float.TryParse(text, out var value))
                    _editingManager.ChartEditor.EditNotesSize(_projectManager.CurrentChart!, notes.ToImmutableArray(), value);
                NotifyMultiFloatValueChanged(_sizeInput, notes, n => n.Size);
            };

            _durationInput.EditSubmitted += text =>
            {
                var notes = _editingManager.NotesSelector.SelectedNotes;
                if (float.TryParse(text, out var value))
                    _editingManager.ChartEditor.EditNotesDuration(_projectManager.CurrentChart!, notes.ToImmutableArray(), value);
                NotifyMultiFloatValueChanged(_durationInput, notes, n => n.Duration);
            };
            _linkAsHoldButton.Clicked += () =>
            {
                if (_projectManager.CurrentChart is not { } chart)
                    return;

                var selector = _editingManager.NotesSelector;
                if (selector.SelectedNotes.Count != 2)
                    return;

                var prev = selector.SelectedNotes[0];
                var next = selector.SelectedNotes[1];

                _editingManager.ChartEditor.CreateHoldBetween(chart, prev, next);
            };

            #endregion

            #region Kind Speed Sounds

            _clickNoteKindToggle.IsCheckedChanged += check =>
            {
                if (check)
                    _editingManager.ChartEditor.EditNotesKind(_projectManager.CurrentChart!, _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(), NoteModel.NoteKind.Click);
            };
            _slideNoteKindToggle.IsCheckedChanged += check =>
            {
                if (check)
                    _editingManager.ChartEditor.EditNotesKind(_projectManager.CurrentChart!, _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(), NoteModel.NoteKind.Slide);
            };
            _swipeNoteKindToggle.IsCheckedChanged += check =>
            {
                if (check)
                    _editingManager.ChartEditor.EditNotesKind(_projectManager.CurrentChart!, _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(), NoteModel.NoteKind.Swipe);
            };

            _speedInput.EditSubmitted += text =>
            {
                var notes = _editingManager.NotesSelector.SelectedNotes;
                if (float.TryParse(text, out var value))
                    _editingManager.ChartEditor.EditNotesSpeed(_projectManager.CurrentChart!, notes.ToImmutableArray(), value);
                NotifyMultiSpeedValueChanged(notes);
            };
            _speedToPlaceSpeedButton.Clicked += () =>
            {
                if (_selectedNotesSpeed is { } speed)
                    _stageManager.PlacementNoteSpeed = speed;
            };


            _soundsButton.Clicked += () =>
            {
                _soundEditPanel.IsPanelActive = !_soundEditPanel.IsPanelActive;
                _soundsButton.Image.sprite = _soundEditPanel.IsPanelActive
                    ? MainWindow.Args.UIIcons.NoteInfoSoundsCollapseSprite
                    : MainWindow.Args.UIIcons.NoteInfoSoundsEditSprite;
            };
            _soundsButton.Image.sprite = MainWindow.Args.UIIcons.NoteInfoSoundsEditSprite;
            _soundsQuickAddRemoveButton.Clicked += () =>
            {
                _editingManager.ChartEditor.EditNotesSounds(_projectManager.CurrentChart!, _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(), _isSoundQuickAdd);
            };
            _soundEditPanel.IsDirtyChanged += dirty =>
            {
                _soundsButton.Image.sprite = dirty
                    ? MainWindow.Args.UIIcons.NoteInfoSoundsAcceptSprite
                    : MainWindow.Args.UIIcons.NoteInfoSoundsCollapseSprite;
            };

            MainSystem.StageChartEditor.RegisterNotificationAndInvoke(
                StageChartEditor.NotificationFlag.NoteSounds,
                editor => NotifyMultiSoundsChanged(editor.Selector.SelectedNotes.ToArray().Select(NoteEditorModel.FromData).ToArray()));

            #endregion

            #region Shift Event WarningType Vibrate

            _shiftInput.EditSubmitted += text =>
            {
                var notes = _editingManager.NotesSelector.SelectedNotes;
                if (float.TryParse(text, out var value))
                    _editingManager.ChartEditor.EditNotesShift(_projectManager.CurrentChart!, notes.ToImmutableArray(), value);
                NotifyMultiFloatValueChanged(_shiftInput, notes, n => n.Shift);
            };
            _eventIdInput.EditSubmitted += text =>
            {
                _editingManager.ChartEditor.EditNotesEventId(_projectManager.CurrentChart!, _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(), text);
                // Avoid display place holder
                _eventIdInput.SetPlaceHolderText(LocalizableText.Raw(""));
            };

            _vibrateCheckBox.IsCheckedChanged += check =>
            {
                if (check is { } c) {
                    _editingManager.ChartEditor.EditNotesVibrate(_projectManager.CurrentChart!, _editingManager.NotesSelector.SelectedNotes.ToImmutableArray(), c);
                }
            };

            #endregion

            [Obsolete("留着当参考")]
            void _OnSelectedNotesChanged(StageNoteSelector selector)
            {
                var notes = selector.SelectedNotes;

                if (notes.Length == 0 && selector.SelectedWarnings.Length > 0)
                    return;

                _linkAsHoldButton.IsInteractable = notes.Length == 2;

                switch (notes.Length) {
                    case 0:
                        _noteHeaderText.SetLocalizedText(NoteNonSelectedHeader);
                        SetControlsActive(false);
                        _speedToPlaceSpeedButton.IsInteractable = false;
                        NotifyMultiSoundsChanged(notes.ToArray().Select(NoteEditorModel.FromData).ToArray());
                        break;
                    case 1:
                        _noteHeaderText.SetLocalizedText(NoteSelectedHeader, "1");
                        SetControlsActive(true);
                        var note = notes[0];
                        SyncFloatInput(_positionInput, note.Position);
                        SyncFloatInput(_timeInput, note.Time);
                        SyncFloatInput(_sizeInput, note.Size);
                        SyncFloatInput(_durationInput, note.Duration);
                        switch (note.Kind) {
                            case NoteModel.NoteKind.Click:
                                _clickNoteKindToggle.SetIsCheckedWithoutNotify(true);
                                break;
                            case NoteModel.NoteKind.Slide:
                                _slideNoteKindToggle.SetIsCheckedWithoutNotify(true);
                                break;
                            case NoteModel.NoteKind.Swipe:
                                _swipeNoteKindToggle.SetIsCheckedWithoutNotify(true);
                                break;
                            default:
                                break;
                        }
                        SyncFloatInput(_speedInput, note.Speed);
                        _selectedNotesSpeed = note.Speed;
                        _speedToPlaceSpeedButton.IsInteractable = true;
                        NotifyMultiSoundsChanged(notes.ToArray().Select(NoteEditorModel.FromData).ToArray());
                        SyncFloatInput(_shiftInput, note.Shift);
                        _eventIdInput.SetValueWithoutNotify(note.EventId);
                        _vibrateCheckBox.SetValueWithoutNotify(note.Vibrate);
                        _editingManager.NotesPlacer.PlaceSpeedWarningNote=false;
                        break;
                    default:
                        _noteHeaderText.SetLocalizedText(NoteSelectedHeader, notes.Length.ToString());
                        SetControlsActive(true);
                        NotifyMultiFloatValueChanged(_positionInput, notes, n => n.Position);
                        NotifyMultiFloatValueChanged(_timeInput, notes, n => n.Time);
                        NotifyMultiFloatValueChanged(_sizeInput, notes, n => n.Size);
                        NotifyMultiFloatValueChanged(_durationInput, notes, n => n.Duration);
                        NotifyMultiKindChanged(notes);
                        // NotifyMultiSpeedValueChanged(notes);
                        NotifyMultiSoundsChanged(notes.ToArray().Select(NoteEditorModel.FromData).ToArray());
                        NotifyMultiFloatValueChanged(_shiftInput, notes, n => n.Shift);
                        // NotifyMultiEventIdChanged(notes);
                        // NotifyMultiBoolValueChanged(_vibrateCheckBox, notes, n => n.Vibrate);
                        _editingManager.NotesPlacer.PlaceSpeedWarningNote=false;
                        break;
                }
            }

            [Obsolete("留着当参考")]
            void _OnSelectedWarningsChanged(StageNoteSelector selector)
            {
                var warnings = selector.SelectedWarnings;
                if (warnings.Length == 0) return;

                _linkAsHoldButton.IsInteractable = false;
                _speedToPlaceSpeedButton.IsInteractable = false;
                SetControlsActive(false);
                _editingManager.NotesPlacer.PlaceSpeedWarningNote=true;
            }

            void SetControlsActive(bool active)
            {
                if (active) {
                    if (_interactableControls[0].IsInteractable == false) {
                        var textBoxes = ((ReadOnlySpan<IInteractableControl>)_interactableControls.AsSpan()).OfType<IInteractableControl, TextBox>();
                        foreach (var textBox in textBoxes) {
                            textBox.SetPlaceHolderText(LocalizableText.Localized(MultipleValuesPlaceHolderKey));
                        }
                        foreach (var ctrl in _interactableControls)
                            ctrl.IsInteractable = true;
                    }
                }
                else {
                    if (_interactableControls[0].IsInteractable) {
                        var textBoxes = ((ReadOnlySpan<IInteractableControl>)_interactableControls.AsSpan()).OfType<IInteractableControl, TextBox>();
                        foreach (var textBox in textBoxes) {
                            textBox.SetValueWithoutNotify("");
                            textBox.SetPlaceHolderText(LocalizableText.Raw(""));
                        }

                        _noteKindToggleGroup.ForceToggleOff();
                        _soundsButton.Text.SetRawText(NoSoundButtonText);
                        _vibrateCheckBox.SetValueWithoutNotify(null);

                        foreach (var ctrl in _interactableControls)
                            ctrl.IsInteractable = false;
                    }
                }
            }
        }

        private void SyncFloatInput(TextBox textBox, float value)
            => textBox.SetValueWithoutNotify(value.ToString("F3"));

        private void NotifyMultiFloatValueChanged(TextBox textBox, ReadOnlySpan<NoteModel> notes, Func<NoteModel, float> selector)
            => textBox.SetValueWithoutNotify(notes.IsSameForAll(selector, out var value) ? value.ToString("F3") : "");

        private void NotifyMultiFloatValueChanged<T>(TextBox textBox, IReadOnlyList<T> notes, Func<T, float> selector)
            => textBox.SetValueWithoutNotify(notes.IsSameForAll(selector, out var value) ? value.ToString("F3") : "");

        private void NotifyMultiFloatValueChanged<T>(TextBox textBox, IReadOnlyList<T> notes, IReadOnlyList<T> warningNotes, Func<T, float> selector)
        {
            if (notes.Count == 0) {
                NotifyMultiFloatValueChanged(textBox, warningNotes, selector);
            }
            else if (warningNotes.Count == 0)
                NotifyMultiFloatValueChanged(textBox, notes, selector);
            else
                textBox.SetValueWithoutNotify(notes.IsSameForAll(selector, out var value) && warningNotes.IsSameForAll(selector, out var wValue) && value == wValue ? value.ToString("F3") : "");
        }
        private bool NotifyMultiFloatValueChanged(TextBox textBox, IReadOnlyList<NoteEditorModel> notes, Func<NoteEditorModel, float> selector, out float sameValue)
        {
            bool ret;
            if (notes.IsSameForAll(selector, out sameValue)) {
                ret = true;
                textBox.SetValueWithoutNotify(sameValue.ToString("F3"));
            }
            else {
                ret = false;
                textBox.SetValueWithoutNotify("");
            }
            return ret;
        }

        private void NotifyMultiBoolValueChanged(CheckBox checkBox, IReadOnlyList<NoteEditorModel> notes, Func<NoteEditorModel, bool> selector)
        {
            if (notes.IsSameForAll(selector, out var value))
                checkBox.SetValueWithoutNotify(value);
            else
                checkBox.SetValueWithoutNotify(null);
        }

        private void NotifyMultiKindChanged(ReadOnlySpan<NoteModel> notes)
        {
            if (notes.IsSameForAll(n => n.Kind, out var kind)) {
                var toggle = kind switch {
                    NoteModel.NoteKind.Click => _clickNoteKindToggle,
                    NoteModel.NoteKind.Slide => _slideNoteKindToggle,
                    NoteModel.NoteKind.Swipe => _swipeNoteKindToggle,
                    _ => ThrowHelper.ThrowInvalidOperationException<ToggleButton>("Unknown note kind"),
                };
                toggle.SetIsCheckedWithoutNotify(true);
            }
            else {
                _noteKindToggleGroup.ForceToggleOff();
            }
        }

        private void NotifyMultiKindChanged(IReadOnlyList<NoteEditorModel> notes)
        {
            if (notes.IsSameForAll(n => n.Kind, out var kind)) {
                var toggle = kind switch {
                    NoteModel.NoteKind.Click => _clickNoteKindToggle,
                    NoteModel.NoteKind.Slide => _slideNoteKindToggle,
                    NoteModel.NoteKind.Swipe => _swipeNoteKindToggle,
                    _ => ThrowHelper.ThrowInvalidOperationException<ToggleButton>("Unknown note kind"),
                };
                toggle.SetIsCheckedWithoutNotify(true);
            }
            else {
                _noteKindToggleGroup.ForceToggleOff();
            }
        }

        private void NotifyMultiSpeedValueChanged(IReadOnlyList<NoteEditorModel> notes)
        {
            if (NotifyMultiFloatValueChanged(_speedInput, notes, n => n.Speed, out var speed)) {
                _selectedNotesSpeed = speed;
                _speedToPlaceSpeedButton.IsInteractable = true;
            }
            else {
                _selectedNotesSpeed = null;
                _speedToPlaceSpeedButton.IsInteractable = false;
            }
        }

        private void NotifyMultiSoundsChanged(IReadOnlyList<NoteEditorModel> notes)
        {
            switch (notes.Count) {
                case 0:
                    _soundsButton.Text.SetRawText(NoSoundButtonText);
                    _soundsQuickAddRemoveButton.IsInteractable = false;
                    break;
                case 1: {
                    var sounds = notes[0].Sounds.AsSpan();
                    _soundsButton.Text.SetRawText(GetSoundsDisplayText(sounds));
                    _soundsQuickAddRemoveButton.IsInteractable = true;
                    SetSoundsQuickActionButton(sounds.Length > 0);
                    break;
                }
                default: {
                    _soundsQuickAddRemoveButton.IsInteractable = true;
                    if (NoteHelpers.HasSameSounds(notes)) {
                        var sounds = notes[0].Sounds.AsSpan();
                        _soundsButton.Text.SetRawText(GetSoundsDisplayText(sounds));
                        SetSoundsQuickActionButton(sounds.Length > 0);
                    }
                    else {
                        _soundsButton.Text.SetRawText(NoSoundButtonText);
                        SetSoundsQuickActionButton(true);
                    }
                    break;
                }

                void SetSoundsQuickActionButton(bool hasSounds)
                {
                    _isSoundQuickAdd = !hasSounds;
                    _soundsQuickAddRemoveButton.Image.sprite = _isSoundQuickAdd
                        ? MainWindow.Args.UIIcons.NoteInfoSoundsQuickAddSprite
                        : MainWindow.Args.UIIcons.NoteInfoSoundsQuickRemoveSprite;
                }
            }

            static string GetSoundsDisplayText(ReadOnlySpan<PianoSoundValueModel> sounds)
            {
                return sounds.Length switch {
                    0 => NoSoundButtonText,
                    1 => sounds[0].ToPitchDisplayString(),
                    2 => $"{sounds[0].ToPitchDisplayString()}, {sounds[1].ToPitchDisplayString()}",
                    _ => sounds.Length.ToString(),
                };
            }
        }

        private void NotifyMultiEventIdChanged(IReadOnlyList<NoteEditorModel> notes)
        {
            if (notes.IsSameForAll(n => n.EventId, out var eventId)) {
                _eventIdInput.SetValueWithoutNotify(eventId);
                if (eventId is "")
                    // Avoid display place holder
                    _eventIdInput.SetPlaceHolderText(LocalizableText.Raw(""));
            }
            else {
                _eventIdInput.SetValueWithoutNotify("");
                _eventIdInput.SetPlaceHolderText(LocalizableText.Localized(MultipleValuesPlaceHolderKey));
            }
        }
    }
}