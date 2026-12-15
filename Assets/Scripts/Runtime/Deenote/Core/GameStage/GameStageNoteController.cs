using Deenote.CoreB.Unity;
using Deenote.EditorModels;
using Deenote.EditorModels.Comparisons;
using Deenote.Entities;
using Deenote.Entities.Models;
using Deenote.GamePlay;
using Deenote.GameStage;
using Deenote.Library;
using Deenote.Library.Mathematics;
using System;
using TriInspector;
using UnityEngine;

namespace Deenote.Core.GameStage
{
    [DeclareFoldoutGroup("Note", Expanded = true)]
    internal abstract class GameStageNoteController : MonoBehaviour
    {
        protected GameStageController _stage = default!;
        private GamePlayManager2 _gamePlayManager = default!;

        [ShowInInspector]
        public NoteEditorModel Model { get; private set; } = default!;

        [Obsolete("Deprecated")]
        public NoteModel NoteModel { get; private set; } = default!;

        private (Vector2, Vector2)? _linkLine;
        private float _noteColorAlpha;

        [SerializeField]
        private NoteDisplayState _state;

        // Appear ahead time of note when sudden+ is 0,
        // The value may be affected if the note is following a high-speed note
        [ShowInInspector] private float _appearAheadTime0SuddenPlus;
        [ShowInInspector] private float _stageDeltaTime;

        // The actual appear ahead time, the value 
        [ShowInInspector]
        private float AppearAheadTime
        {
            get {
#if UNITY_EDITOR
                if (_stage is null) return 0;
#endif

                var suddenPlusAheadTime = _stage.StageManager.GetStageNoteAppearAheadTime(Model.Speed, true);
                float aheadTime;
                if (App.GameStageManager.IsEarlyDisplaySlowNotes) {
                    aheadTime = suddenPlusAheadTime;
                }
                else {
                    aheadTime = Mathf.Min(suddenPlusAheadTime, _appearAheadTime0SuddenPlus);
                }
                return aheadTime;
            }
        }

        internal void OnInstantiate(GameStageController stage)
        {
            _stage = stage;
            _stage.PerspectiveLinesRenderer.LineCollecting += _OnPerspectiveLineCollecting;
            _gamePlayManager = App.GamePlayManager;
        }

        internal void Initialize(NoteEditorModel noteModel)
        {
            Model = noteModel;
        }

        internal void PostInitialize(GameStageNoteController? previousStageNote)
        {
            SetAppearAheadTime0SuddenPlus(previousStageNote);
            RefreshVisual();
            RefreshStageDeltaTime();
        }

        private void OnDestroy()
        {
            _stage.PerspectiveLinesRenderer.LineCollecting -= _OnPerspectiveLineCollecting;
        }

        private void OnDisable()
        {
            _state = NoteDisplayState.Inactive;
            SetLinkLine();
        }

        private void _OnPerspectiveLineCollecting(PerspectiveLinesRenderer.LineCollector collector)
        {
            if (_linkLine is var (start, end)) {
                collector.AddLine(start, end,
                    _stage.GridLineConfig.LinkLineData.ColorWithAlpha(_noteColorAlpha),
                    _stage.GridLineConfig.LinkLineData.Width);
            }
        }

        #region Refresh

        /// <summary>
        /// Called when music time updated
        /// </summary>
        private void RefreshTimeDisplayState()
        {
            SetState();
            switch (_state) {
                case NoteDisplayState.Invisible:
                    SetLinkLine();
                    break;
                case NoteDisplayState.Fall:
                    SetNotePositionZ(_stageDeltaTime);
                    SetNoteSpriteAlpha();
                    SetLinkLine();
                    SetHoldBodyDisplayLength();
                    break;
                case NoteDisplayState.Holding:
                    SetNotePositionZ(0f);
                    SetLinkLine();
                    SetHoldBodyDisplayLength();
                    SetHoldingHitEffect();
                    break;
                case NoteDisplayState.HitEffect:
                    SetNotePositionZ(0f);
                    SetLinkLine();
                    SetHitEffect(-_stageDeltaTime - Model.ActualDuration);
                    break;
            }
        }

        private NoteDisplayState GetState()
        {
            if (IsInvisible())
                return NoteDisplayState.Invisible;
            if (_stageDeltaTime >= 0)
                return NoteDisplayState.Fall;
            if (_stageDeltaTime > -Model.ActualDuration)
                return NoteDisplayState.Holding;
            return NoteDisplayState.HitEffect;

            bool IsInvisible()
            {
                if (_stageDeltaTime >= AppearAheadTime)
                    return true;

                if (!App.GameStageManager.IsEarlyDisplaySlowNotes) {
                    // In TimeOrder mode, the note should display only after its previous note displayed
                    if (App.GameStageManager.NotesManager.GetNextActiveNodeInTimeOrderDisplayMode() is { } next) {
                        if (ModelComparers.TimeUnique.Compare(Model, next) >= 0) {
                            return true;
                        }
                    }
                }

                return false;
            }
        }

        public void RefreshHoldLength()
        {
            SetHoldBodyDisplayLength();
        }

        public void RefreshStageDeltaTime()
        {
            _stageDeltaTime = Model.Time - _gamePlayManager.CurrentTime;
            RefreshTimeDisplayState();
        }

        public void RefreshLinkLine()
        {
            SetLinkLine();
        }

        /// <summary>
        /// Set note's properties according to <see cref="Model"/>, except time
        /// </summary>
        public void RefreshVisual()
        {
            // _game.AssertStageLoaded();

            SetNotePositionX();
            SetNoteSprite();
            SetNoteSize();
            RefreshColoring();
            SetLinkLine();
            RefreshHoldLength();
        }

        public void RefreshColorAlpha()
        {
            if (_state is NoteDisplayState.Invisible or NoteDisplayState.Fall) {
                SetState();
                if (_state is NoteDisplayState.Invisible)
                    SetLinkLine();
                if (_state is NoteDisplayState.Fall)
                    SetNoteSpriteAlpha();
            }
        }

        public void RefreshColoring()
        {
            if (_state is NoteDisplayState.Fall) {
                SetNoteSpriteColor();
            }
        }

        #endregion

        #region Setters

        protected abstract void SetHoldingHitEffect();

        protected abstract void SetHitEffect(float timeAfterHit);

        private void SetNotePositionX()
        {
            transform.WithLocalPositionX(_stage.StageManager.ConvertCoordPositionToWorldX(Model.Position));
        }

        protected abstract void SetNoteSprite();

        protected abstract void SetNoteSize();

        private void SetNotePositionZ(float time)
        {
            float z = _stage.StageManager.ConvertCoordTimeToWorldZ(time, Model.Speed, true);
            transform.WithLocalPositionZ(z);
        }

        protected void SetNoteSpriteAlpha()
        {
            Debug.Assert(_state is NoteDisplayState.Fall);

            var appearAheadTime = AppearAheadTime;
            var noteFadeInEndTime = appearAheadTime * (1 - _stage.Config.NoteFadeInRatio);

            var maxAlpha = _stage.StageManager.HighlightedNoteSpeed is { } hlSpeed && !Mathf.Approximately(Model.Speed, hlSpeed)
                ? ((DeemoGameStageNoteController)this)._config.DownplayAlpha
                : 1f;
            _noteColorAlpha = MathUtils.MapTo(_stageDeltaTime, appearAheadTime, noteFadeInEndTime, 0, maxAlpha);

            SetNoteSpriteRendererAlpha(_noteColorAlpha);
        }

        protected abstract void SetNoteSpriteRendererAlpha(float alpha);

        private void SetLinkLine()
        {
            if (_state is NoteDisplayState.Fall && _stage.StageManager.IsShowLinkLines && Model.NextLink is not null) {
                var currentTime = _gamePlayManager.CurrentTime;

                var to = Model.NextLink;
                var from = Model;

                var (fromX, fromZ) = _stage.StageManager.ConvertCoordToWorld(from.PositionCoord - new NoteCoord(0f, currentTime), from.Speed, true);
                var (toX, toZ) = _stage.StageManager.ConvertCoordToWorld(to.PositionCoord - new NoteCoord(0f, currentTime), to.Speed, true);
                _linkLine = (new Vector2(fromX, fromZ), new Vector2(toX, toZ));
            }
            else {
                _linkLine = null;
            }
        }

        private void SetHoldBodyDisplayLength()
        {
            float time;
            bool isHolding;
            if (_state is NoteDisplayState.Fall) {
                time = Model.ActualDuration;
                isHolding = false;
            }
            else if (_state is NoteDisplayState.Holding) {
                time = _stageDeltaTime + Model.ActualDuration;
                isHolding = true;
            }
            else {
                time = 0f;
                isHolding = false;
            }

            var scaleY = _stage.StageManager.ConvertCoordTimeToWorldScaleY(time, Model.Speed, true);
            SetHoldScaleY(scaleY, isHolding);
        }

        protected abstract void SetHoldScaleY(float scaleY, bool isHolding);

        private void SetNoteSpriteColor()
        {
            SetNoteSpriteEditorStatus(Model.IsSelected, Model.IsCollided);
        }

        protected abstract void SetNoteSpriteEditorStatus(bool selected, bool collided);

        private void SetAppearAheadTime0SuddenPlus(GameStageNoteController? previousStageNote)
        {
            if (previousStageNote is null) {
                _appearAheadTime0SuddenPlus = _stage.StageManager.GetStageNoteActiveAheadTime(Model.Speed, true);
                return;
            }

            var prevNoteAppearAheadTime = previousStageNote._appearAheadTime0SuddenPlus;
            var prevNoteAppearTime = previousStageNote.Model.Time - prevNoteAppearAheadTime;
            var noteAppearTime = _stage.StageManager.GetStageNoteActiveTime(Model, true);
            if (prevNoteAppearTime <= noteAppearTime) {
                _appearAheadTime0SuddenPlus = _stage.StageManager.GetStageNoteActiveAheadTime(Model.Speed, true);
                return;
            }

            _appearAheadTime0SuddenPlus = Model.Time - prevNoteAppearTime;
        }

        private void SetState()
        {
            var state = GetState();
            if (Utils.SetField(ref _state, state)) {
                OnStateChanged(state);
            }
        }

        protected abstract void OnStateChanged(NoteDisplayState state);

        #endregion

        protected enum NoteDisplayState
        {
            Inactive,
            Invisible,
            Fall,
            Holding,
            HitEffect,
        }
    }
}