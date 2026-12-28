#nullable enable

using Deenote.CoreB.Notification;
using System;
using Deenote.Entities;
using Deenote.Library;
using System.Collections.Generic;
using UnityEngine;

namespace Deenote.Editing.Grids
{
    public sealed class PositionGrid : INotifyPropertyChanged<PositionGrid>
    {
        private PositionGridGenerationKind _generation_bf = PositionGridGenerationKind.ByKeyCount;
        private int _count_bf;
        private float _legacyOffset_bf;
        private bool _legacyBorderVisible_bf;

        public event Action<PositionGrid, PropertyChangedEventArgs>? PropertyChanged;

        public const int MaxCount = 41;
        private const float MinEqualityThreshold = 1e-4f;

        public PositionGridGenerationKind Generation
        {
            get => _generation_bf;
            set {
                if (Utils.SetField(ref _generation_bf, value, out var oldValue)) {
                    if (value is PositionGridGenerationKind.ByCountAndOffset) {
                        Debug.Assert(oldValue is PositionGridGenerationKind.ByKeyCount);

                        switch (_count_bf) {
                            case < 2:
                                _legacyBorderVisible_bf = false;
                                _legacyOffset_bf = 0f;
                                break;
                            case 2:
                                _legacyBorderVisible_bf = true;
                                _count_bf = 0;
                                _legacyOffset_bf = 0f;
                                break;
                            case > 2:
                                _legacyBorderVisible_bf = true;
                                _count_bf--;
                                _legacyOffset_bf = 2f / _count_bf;
                                break;
                        }
                    }
                    else {
                        Debug.Assert(value is PositionGridGenerationKind.ByKeyCount);
                        Debug.Assert(oldValue is PositionGridGenerationKind.ByCountAndOffset);

                        if (_legacyBorderVisible_bf)
                            _count_bf = Mathf.Clamp(_count_bf + 1, 2, MaxCount);
                    }
                    PropertyChanged?.Invoke(this, nameof(Generation));
                }
            }
        }

        /// <summary>
        /// Range [0,41]
        /// </summary>
        public int Count
        {
            get => _count_bf;
            set {
                value = Mathf.Clamp(value, 0, MaxCount);
                if (Utils.SetField(ref _count_bf, value)) {
                    PropertyChanged?.Invoke(this, nameof(Count));
                }
            }
        }

        #region Legacy

        public bool IsLegacyBorderVisible
        {
            get {
                ValidateSettingKind(PositionGridGenerationKind.ByCountAndOffset);
                return _legacyBorderVisible_bf;
            }
            set {
                ValidateSettingKind(PositionGridGenerationKind.ByCountAndOffset);
                if (Utils.SetField(ref _legacyBorderVisible_bf, value))
                    PropertyChanged?.Invoke(this, nameof(IsLegacyBorderVisible));
            }
        }

        public int LegacyCount
        {
            get {
                ValidateSettingKind(PositionGridGenerationKind.ByCountAndOffset);
                return _count_bf;
            }
            set {
                ValidateSettingKind(PositionGridGenerationKind.ByCountAndOffset);

                value = Mathf.Clamp(value, 0, MaxCount - 1);
                if (Utils.SetField(ref _count_bf, value)) {
                    PropertyChanged?.Invoke(this, nameof(LegacyCount));
                }
            }
        }

        public float LegacyOffset
        {
            get {
                ValidateSettingKind(PositionGridGenerationKind.ByCountAndOffset);
                return _legacyOffset_bf;
            }
            set {
                ValidateSettingKind(PositionGridGenerationKind.ByCountAndOffset);

                value = Mathf.Clamp(value, -1f, 1f);
                if (Utils.SetField(ref _legacyOffset_bf, value)) {
                    PropertyChanged?.Invoke(this, nameof(LegacyOffset));
                }
            }
        }

        #endregion

        internal void CollectLines(List<PositionGridLineData> lines)
        {
            lines.Clear();

            switch (Generation) {
                case PositionGridGenerationKind.ByCountAndOffset:
                    for (int i = 0; i < LegacyCount; i++) {
                        var pos = GetLegacyPosition(i);
                        // An offset can put a grid line exactly on a border.
                        if (IsLegacyBorderVisible &&
                            Mathf.Approximately(Mathf.Abs(pos), EntityArgs.StageMaxPosition))
                            continue;
                        lines.Add(new(pos, PositionGridKind.Default));
                    }
                    if (IsLegacyBorderVisible) {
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
                switch (Count) {
                    case <= 0:
                        break;
                    case 1: {
                        lines.Add(new(0f, PositionGridKind.Default));
                        break;
                    }
                    default: {
                        lines.Add(new(-EntityArgs.StageMaxPosition, PositionGridKind.Border));
                        for (int i = 1; i < Count - 1; i++) {
                            float pos = GetPosition(i);
                            lines.Add(new(pos, PositionGridKind.Default));
                        }
                        lines.Add(new(EntityArgs.StageMaxPosition, PositionGridKind.Border));
                        break;
                    }
                }
            }
        }

        /// <returns><see langword="null"/> if grid count is 0</returns>
        public float? GetNearest(float position)
        {
            return Generation switch {
                PositionGridGenerationKind.ByCountAndOffset => ByLegacy(position),
                PositionGridGenerationKind.ByKeyCount => ByKeyCount(position),
                _ => throw new System.NotImplementedException(),
            };

            float? ByLegacy(float position)
            {
                if (LegacyCount == 0 && !IsLegacyBorderVisible)
                    return null;

                float minDist = float.MaxValue;
                float result = default;
                for (int i = 0; i < LegacyCount; i++) {
                    float gridPos = GetLegacyPosition(i);
                    float dist = Mathf.Abs(gridPos - position);
                    if (dist > minDist)
                        continue;
                    minDist = dist;
                    result = gridPos;
                }

                if (IsLegacyBorderVisible) {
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
                if (Count == 0)
                    return null;
                float minDist = float.MaxValue;
                float result = default;
                for (int i = 0; i < Count; i++) {
                    float gridPos = GetPosition(i);
                    float dist = Mathf.Abs(gridPos - position);
                    if (minDist <= dist)
                        break;
                    minDist = dist;
                    result = gridPos;
                }
                return result;
            }
        }

        public float? GetPrevious(float position)
        {
            return Generation switch {
                PositionGridGenerationKind.ByCountAndOffset => ByLegacy(position),
                PositionGridGenerationKind.ByKeyCount => ByKeyCount(position),
                _ => throw new System.NotImplementedException(),
            };

            float? ByLegacy(float position)
            {
                if (LegacyCount == 0 && !IsLegacyBorderVisible)
                    return null;

                float? result = default;
                for (int i = 0; i < LegacyCount; i++) {
                    float gridPos = GetLegacyPosition(i);
                    if (position > gridPos + MinEqualityThreshold &&
                        (result is null || gridPos > result.Value))
                        result = gridPos;
                }

                if (result is null && IsLegacyBorderVisible && position > -EntityArgs.StageMaxPosition)
                    result = -EntityArgs.StageMaxPosition;

                return result;
            }

            float? ByKeyCount(float position)
            {
                if (Count == 0)
                    return null;
                else if (Count == 1) {
                    var gridPos = GetPosition(0);
                    return position > gridPos ? gridPos : null;
                }

                for (int i = Count - 1; i >= 0; i--) {
                    float gridPos = GetPosition(i);
                    if (gridPos + MinEqualityThreshold < position)
                        return gridPos;
                }
                Debug.Assert(position <= -EntityArgs.StageMaxPosition + MinEqualityThreshold);
                return position == -EntityArgs.StageMaxPosition ? null : -EntityArgs.StageMaxPosition;
            }
        }

        public float? GetNext(float position)
        {
            return Generation switch {
                PositionGridGenerationKind.ByCountAndOffset => ByLegacy(position),
                PositionGridGenerationKind.ByKeyCount => ByKeyCount(position),
                _ => throw new System.NotImplementedException(),
            };

            float? ByLegacy(float position)
            {
                if (LegacyCount == 0 && !IsLegacyBorderVisible)
                    return null;

                float? result = default;
                for (int i = 0; i < LegacyCount; i++) {
                    float gridPos = GetLegacyPosition(i);
                    if (position < gridPos - MinEqualityThreshold) {
                        if (result is { } res)
                            result = Mathf.Min(res, gridPos);
                        else
                            result = gridPos;
                    }
                }

                if (IsLegacyBorderVisible && position < EntityArgs.StageMaxPosition) {
                    if (result is { } res)
                        result = Mathf.Min(res, EntityArgs.StageMaxPosition);
                    else
                        result = EntityArgs.StageMaxPosition;
                }

                return result;
            }

            float? ByKeyCount(float position)
            {
                if (Count == 0)
                    return null;
                else if (Count == 1) {
                    var gridPos = GetPosition(0);
                    return position < gridPos ? gridPos : null;
                }

                for (int i = 0; i < Count; i++) {
                    float gridPos = GetPosition(i);
                    if (gridPos - MinEqualityThreshold > position)
                        return gridPos;
                }
                Debug.Assert(position >= EntityArgs.StageMaxPosition - MinEqualityThreshold);
                return position == EntityArgs.StageMaxPosition ? null : EntityArgs.StageMaxPosition;
            }
        }

        private float GetPosition(int index)
        {
            if (Count == 1)
                return 0f;
            return EntityArgs.StageMaxPositionWidth * ((float)index / (Count - 1)) - EntityArgs.StageMaxPosition;
        }

        private float GetLegacyPosition(int index)
        {
            float result = (index + 0.5f) / LegacyCount * 4 - 2;
            result += LegacyOffset;

            if (result < -EntityArgs.StageMaxPosition)
                result += EntityArgs.StageMaxPositionWidth;
            else if (result > EntityArgs.StageMaxPosition)
                result -= EntityArgs.StageMaxPositionWidth;
            return result;
        }

        private void ValidateSettingKind(PositionGridGenerationKind kind)
        {
            if (Generation != kind)
                throw new System.InvalidOperationException($"Invalid setting kind, required {kind}");
        }
    }
}
