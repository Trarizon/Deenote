#nullable enable

using Deenote.Entities;
using Deenote.Library;
using System.Collections.Generic;
using UnityEngine;

namespace Deenote.Editing.Grids
{
    public sealed partial class EditorGrids
    {
        public const int PositionGridMaxCount = 41;
        private const float PositionGridMinEqualityThreshold = 1e-4f;

        public PositionGridGenerationKind PositionGridGeneration
        {
            get => State.PositionGridGenerationValue;
            set {
                if (Utils.SetField(ref State.PositionGridGenerationValue, value, out var oldValue)) {
                    if (value is PositionGridGenerationKind.ByCountAndOffset) {
                        Debug.Assert(oldValue is PositionGridGenerationKind.ByKeyCount);

                        switch (State.PositionGridCountValue) {
                            case < 2:
                                State.PositionGridBorderVisibleValue = false;
                                State.PositionGridOffsetValue = 0f;
                                break;
                            case 2:
                                State.PositionGridBorderVisibleValue = true;
                                State.PositionGridCountValue = 0;
                                State.PositionGridOffsetValue = 0f;
                                break;
                            case > 2:
                                State.PositionGridBorderVisibleValue = true;
                                State.PositionGridCountValue--;
                                State.PositionGridOffsetValue = 2f / State.PositionGridCountValue;
                                break;
                        }
                    }
                    else {
                        Debug.Assert(value is PositionGridGenerationKind.ByKeyCount);
                        Debug.Assert(oldValue is PositionGridGenerationKind.ByCountAndOffset);

                        if (State.PositionGridBorderVisibleValue)
                            State.PositionGridCountValue = Mathf.Clamp(State.PositionGridCountValue + 1, 2, PositionGridMaxCount);
                    }
                    NotifyChanged(nameof(PositionGridGeneration));
                }
            }
        }

        /// <summary>
        /// Range [0,41]
        /// </summary>
        public int PositionGridCount
        {
            get => State.PositionGridCountValue;
            set {
                value = Mathf.Clamp(value, 0, PositionGridMaxCount);
                if (Utils.SetField(ref State.PositionGridCountValue, value)) {
                    NotifyChanged(nameof(PositionGridCount));
                }
            }
        }

        public bool PositionGridVisible
        {
            get => State.PositionGridVisibleValue;
            set {
                if (Utils.SetField(ref State.PositionGridVisibleValue, value)) {
                    NotifyChanged(nameof(PositionGridVisible));
                }
            }
        }

        #region Legacy

        public bool IsPositionGridBorderVisible_Legacy
        {
            get {
                ValidateSettingKind(PositionGridGenerationKind.ByCountAndOffset);
                return State.PositionGridBorderVisibleValue;
            }
            set {
                ValidateSettingKind(PositionGridGenerationKind.ByCountAndOffset);
                if (Utils.SetField(ref State.PositionGridBorderVisibleValue, value))
                    NotifyChanged(nameof(IsPositionGridBorderVisible_Legacy));
            }
        }

        public int PositionGridCount_Legacy
        {
            get {
                ValidateSettingKind(PositionGridGenerationKind.ByCountAndOffset);
                return State.PositionGridCountValue;
            }
            set {
                ValidateSettingKind(PositionGridGenerationKind.ByCountAndOffset);

                value = Mathf.Clamp(value, 0, PositionGridMaxCount - 1);
                if (Utils.SetField(ref State.PositionGridCountValue, value)) {
                    NotifyChanged(nameof(PositionGridCount_Legacy));
                }
            }
        }

        public float PositionGridOffset_Legacy
        {
            get {
                ValidateSettingKind(PositionGridGenerationKind.ByCountAndOffset);
                return State.PositionGridOffsetValue;
            }
            set {
                ValidateSettingKind(PositionGridGenerationKind.ByCountAndOffset);

                value = Mathf.Clamp(value, -1f, 1f);
                if (Utils.SetField(ref State.PositionGridOffsetValue, value)) {
                    NotifyChanged(nameof(PositionGridOffset_Legacy));
                }
            }
        }

        #endregion

        internal void CollectPositionGridLines(List<PositionGridLineData> lines)
        {
            lines.Clear();

            if (!PositionGridVisible)
                return;

            switch (PositionGridGeneration) {
                case PositionGridGenerationKind.ByCountAndOffset:
                    for (int i = 0; i < PositionGridCount_Legacy; i++) {
                        var pos = GetPositionGridPosition_Legacy(i);
                        // An offset can put a grid line exactly on a border.
                        if (IsPositionGridBorderVisible_Legacy &&
                            Mathf.Approximately(Mathf.Abs(pos), EntityArgs.StageMaxPosition))
                            continue;
                        lines.Add(new(pos, PositionGridKind.Default));
                    }
                    if (IsPositionGridBorderVisible_Legacy) {
                        lines.Add(new(-EntityArgs.StageMaxPosition, PositionGridKind.Border));
                        lines.Add(new(EntityArgs.StageMaxPosition, PositionGridKind.Border));
                    }
                    break;
                case PositionGridGenerationKind.ByKeyCount:
                    ByKeyCount();
                    break;
                default:
                    Debug.Assert(false, "Unknown enum value");
                    break;
            }

            return;

            void ByKeyCount()
            {
                switch (PositionGridCount) {
                    case <= 0:
                        break;
                    case 1: {
                        lines.Add(new(0f, PositionGridKind.Default));
                        break;
                    }
                    default: {
                        lines.Add(new(-EntityArgs.StageMaxPosition, PositionGridKind.Border));
                        for (int i = 1; i < PositionGridCount - 1; i++) {
                            float pos = GetPositionGridPosition(i);
                            lines.Add(new(pos, PositionGridKind.Default));
                        }
                        lines.Add(new(EntityArgs.StageMaxPosition, PositionGridKind.Border));
                        break;
                    }
                }
            }
        }

        /// <returns><see langword="null"/> if grid count is 0</returns>
        public float? GetNearestPositionGridPosition(float position)
        {
            return PositionGridGeneration switch {
                PositionGridGenerationKind.ByCountAndOffset => ByLegacy(position),
                PositionGridGenerationKind.ByKeyCount => ByKeyCount(position),
                _ => throw new System.NotImplementedException(),
            };

            float? ByLegacy(float position)
            {
                if (PositionGridCount_Legacy == 0 && !IsPositionGridBorderVisible_Legacy)
                    return null;

                float minDist = float.MaxValue;
                float result = default;
                for (int i = 0; i < PositionGridCount_Legacy; i++) {
                    float gridPos = GetPositionGridPosition_Legacy(i);
                    float dist = Mathf.Abs(gridPos - position);
                    if (dist > minDist)
                        continue;
                    minDist = dist;
                    result = gridPos;
                }

                if (IsPositionGridBorderVisible_Legacy) {
                    float dist = Mathf.Abs(position + EntityArgs.StageMaxPosition);
                    if (dist < minDist) {
                        minDist = dist;
                        result = -EntityArgs.StageMaxPosition;
                    }
                    dist = Mathf.Abs(position - EntityArgs.StageMaxPosition);
                    if (dist < minDist) {
                        result = EntityArgs.StageMaxPosition;
                    }
                }
                return result;
            }

            float? ByKeyCount(float position)
            {
                if (PositionGridCount == 0)
                    return null;
                float minDist = float.MaxValue;
                float result = default;
                for (int i = 0; i < PositionGridCount; i++) {
                    float gridPos = GetPositionGridPosition(i);
                    float dist = Mathf.Abs(gridPos - position);
                    if (minDist <= dist)
                        break;
                    minDist = dist;
                    result = gridPos;
                }
                return result;
            }
        }

        public float? FloorToNearestNextPositionGridPosition(float position)
        {
            return PositionGridGeneration switch {
                PositionGridGenerationKind.ByCountAndOffset => ByLegacy(position),
                PositionGridGenerationKind.ByKeyCount => ByKeyCount(position),
                _ => throw new System.NotImplementedException(),
            };

            float? ByLegacy(float position)
            {
                if (PositionGridCount_Legacy == 0 && !IsPositionGridBorderVisible_Legacy)
                    return null;

                float? result = default;
                for (int i = 0; i < PositionGridCount_Legacy; i++) {
                    float gridPos = GetPositionGridPosition_Legacy(i);
                    if (position > gridPos + PositionGridMinEqualityThreshold &&
                        (result is null || gridPos > result.Value))
                        result = gridPos;
                }

                if (result is null && IsPositionGridBorderVisible_Legacy && position > -EntityArgs.StageMaxPosition)
                    result = -EntityArgs.StageMaxPosition;

                return result;
            }

            float? ByKeyCount(float position)
            {
                if (PositionGridCount == 0)
                    return null;
                else if (PositionGridCount == 1) {
                    var gridPos = GetPositionGridPosition(0);
                    return position > gridPos ? gridPos : null;
                }

                for (int i = PositionGridCount - 1; i >= 0; i--) {
                    float gridPos = GetPositionGridPosition(i);
                    if (gridPos + PositionGridMinEqualityThreshold < position)
                        return gridPos;
                }
                Debug.Assert(position <= -EntityArgs.StageMaxPosition + PositionGridMinEqualityThreshold);
                return position == -EntityArgs.StageMaxPosition ? null : -EntityArgs.StageMaxPosition;
            }
        }

        public float? CeilToNearestNextPositionGridPosition(float position)
        {
            return PositionGridGeneration switch {
                PositionGridGenerationKind.ByCountAndOffset => ByLegacy(position),
                PositionGridGenerationKind.ByKeyCount => ByKeyCount(position),
                _ => throw new System.NotImplementedException(),
            };

            float? ByLegacy(float position)
            {
                if (PositionGridCount_Legacy == 0 && !IsPositionGridBorderVisible_Legacy)
                    return null;

                float? result = default;
                for (int i = 0; i < PositionGridCount_Legacy; i++) {
                    float gridPos = GetPositionGridPosition_Legacy(i);
                    if (position < gridPos - PositionGridMinEqualityThreshold) {
                        if (result is { } res)
                            result = Mathf.Min(res, gridPos);
                        else
                            result = gridPos;
                    }
                }

                if (IsPositionGridBorderVisible_Legacy && position < EntityArgs.StageMaxPosition) {
                    if (result is { } res)
                        result = Mathf.Min(res, EntityArgs.StageMaxPosition);
                    else
                        result = EntityArgs.StageMaxPosition;
                }

                return result;
            }

            float? ByKeyCount(float position)
            {
                if (PositionGridCount == 0)
                    return null;
                else if (PositionGridCount == 1) {
                    var gridPos = GetPositionGridPosition(0);
                    return position < gridPos ? gridPos : null;
                }

                for (int i = 0; i < PositionGridCount; i++) {
                    float gridPos = GetPositionGridPosition(i);
                    if (gridPos - PositionGridMinEqualityThreshold > position)
                        return gridPos;
                }
                Debug.Assert(position >= EntityArgs.StageMaxPosition - PositionGridMinEqualityThreshold);
                return position == EntityArgs.StageMaxPosition ? null : EntityArgs.StageMaxPosition;
            }
        }

        private float GetPositionGridPosition(int index)
        {
            if (PositionGridCount == 1)
                return 0f;
            return EntityArgs.StageMaxPositionWidth * ((float)index / (PositionGridCount - 1)) - EntityArgs.StageMaxPosition;
        }

        private float GetPositionGridPosition_Legacy(int index)
        {
            float result = (index + 0.5f) / PositionGridCount_Legacy * 4 - 2;
            result += PositionGridOffset_Legacy;

            if (result < -EntityArgs.StageMaxPosition)
                result += EntityArgs.StageMaxPositionWidth;
            else if (result > EntityArgs.StageMaxPosition)
                result -= EntityArgs.StageMaxPositionWidth;
            return result;
        }

        private void ValidateSettingKind(PositionGridGenerationKind kind)
        {
            if (PositionGridGeneration != kind)
                throw new System.InvalidOperationException($"Invalid setting kind, required {kind}");
        }
    }
}
