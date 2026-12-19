#nullable enable

using Deenote.Core.GameStage;
using Deenote.CoreB.Notification;
using Deenote.Editing.Grids;
using Deenote.Entities;
using Deenote.GamePlay;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deenote.GameStage.Grids
{
    public sealed partial class GameStageGridsManager
    {
        private readonly GameStageManager _stage;
        private readonly GamePlayManager2 _player;
        private readonly List<TimeGridLineData> _timeLines = new();
        private readonly List<PositionGridLineData> _positionLines = new();
        private readonly EditorGrids _grids;
        private readonly Func<float> _getPlacingSpeed;
        private PerspectiveLinesRenderer? _renderer;

        internal GameStageGridsManager(GameStageManager stage, GamePlayManager2 player,
            EditorGrids grids, Func<float> getPlacingSpeed)
        {
            _stage = stage;
            _player = player;
            _grids = grids;
            _getPlacingSpeed = getPlacingSpeed;
            _stage.ThemeManager.RegisterPropertyChangedAndInvoke((s, e) =>
            {
                if (e.Match(nameof(s.CurrentStage)))
                    SetRenderer(s.CurrentStage?.PerspectiveLinesRenderer);
            });
        }

        private void SetRenderer(PerspectiveLinesRenderer? renderer)
        {
            if (_renderer != null)
                _renderer.LineCollecting -= CollectLines;
            _renderer = renderer;
            if (_renderer != null)
                _renderer.LineCollecting += CollectLines;
        }

        private void CollectLines(PerspectiveLinesRenderer.LineCollector collector)
        {
            if (_stage.GameStage is not { } stage)
                return;

            var currentTime = _player.CurrentTime;
            var speed = _getPlacingSpeed();

            // Recalculate visible grids every frame, even when playback is paused.
            if (_stage.IsTimeGridsVisible) {
                var appearAhead = _stage.GetStageNoteAppearAheadTime(speed, applySpeedDiffSetting: true);
                _grids.TimeGrid.CollectLines(currentTime, currentTime + appearAhead, _timeLines);
                SubmitTimeLines(collector, stage.GridLineConfig, speed);
            }
            if (_stage.IsPositionGridsVisible) {
                _grids.PositionGrid.CollectLines(_positionLines);
                SubmitPositionLines(collector, stage.GridLineConfig);
            }

            var activeAhead = _stage.GetStageNoteActiveAheadTime(speed, applySpeedDiffSetting: true);
            SubmitCurve(collector, stage.GridLineConfig, currentTime, activeAhead, speed);
        }

        private void SubmitTimeLines(PerspectiveLinesRenderer.LineCollector collector, GridLineConfig config, float speed)
        {
            float minX = _stage.ConvertCoordPositionToWorldX(-EntityArgs.StageMaxPosition);
            float maxX = _stage.ConvertCoordPositionToWorldX(EntityArgs.StageMaxPosition);
            foreach (var (time, kind) in _timeLines) {
                var (color, width) = kind switch {
                    TimeGridLineKind.SubBeatLine => (_stage.CustomSubdivisionLineColor ?? config.SubBeatLineData.Color, config.SubBeatLineData.Width),
                    TimeGridLineKind.BeatLine => (_stage.CustomBeatLineColor ?? config.BeatLineData.Color, config.BeatLineData.Width),
                    TimeGridLineKind.TempoLine => (_stage.CustomTempoLineColor ?? config.TempoLineData.Color, config.TempoLineData.Width),
                    _ => throw new InvalidOperationException("Unknown time grid line kind"),
                };
                float z = _stage.ConvertCoordTimeToWorldZ(time, speed, applySpeedDiffSetting: true);
                collector.AddLine(new Vector2(minX, z), new Vector2(maxX, z), color, width);
            }
        }

        private void SubmitPositionLines(PerspectiveLinesRenderer.LineCollector collector, GridLineConfig config)
        {
            float minZ = _stage.ConvertCoordTimeToWorldZ(0f);
            float maxZ = _stage.ConvertCoordTimeToWorldZ(_stage.StandardNoteAppearAheadTime);
            foreach (var (position, kind) in _positionLines) {
                float x = _stage.ConvertCoordPositionToWorldX(position);
                var data = kind == PositionGridKind.Border ? config.PositionGridBorderData : config.PositionGridLineData;
                collector.AddLine(new Vector2(x, minZ), new Vector2(x, maxZ),
                    _stage.CustomSubdivisionLineColor ?? data.Color, data.Width);
            }
        }

        private void SubmitCurve(PerspectiveLinesRenderer.LineCollector collector, GridLineConfig config,
            float currentTime, float activeAhead, float speed)
        {
            using var samples = _grids.Curve.Sample(currentTime, currentTime + activeAhead);
            if (samples.Span.IsEmpty)
                return;

            var points = samples.Span;
            Span<Vector2> strip = stackalloc Vector2[points.Length];
            for (int i = 0; i < strip.Length; i++) {
                float x = _stage.ConvertCoordPositionToWorldX(points[i].Position);
                float z = _stage.ConvertCoordTimeToWorldZ(points[i].Time - currentTime, speed, applySpeedDiffSetting: true);
                strip[i] = new Vector2(x, z);
            }
            collector.AddLineStrip(strip, config.CurveLineData.Color, config.CurveLineData.Width);
        }
    }
}
