#nullable enable

using Deenote.CoreB.Notification;
using Deenote.Entities.Models;
using System;
using Deenote.Entities;
using Deenote.Library;
using System.Collections.Generic;
using UnityEngine;

namespace Deenote.Editing.Grids
{
    public sealed class TimeGrid : INotifyPropertyChanged<TimeGrid>
    {
        private readonly Func<ProjectModel?> _getProject;
        private int _subBeatCount_bf;

        internal TimeGrid(Func<ProjectModel?> getProject)
        {
            _getProject = getProject ?? throw new ArgumentNullException(nameof(getProject));
        }

        public event Action<TimeGrid, PropertyChangedEventArgs>? PropertyChanged;

        private const int MaxSubBeatCount = 64;
        private const float MinEqualityThreshold = 1e-4f;

        /// <summary>
        /// Range [0,64]
        /// </summary>
        public int SubBeatCount
        {
            get => _subBeatCount_bf;
            set {
                value = Mathf.Clamp(value, 0, MaxSubBeatCount);
                if (Utils.SetField(ref _subBeatCount_bf, value)) {
                    PropertyChanged?.Invoke(this, nameof(SubBeatCount));
                }
            }
        }

        internal void CollectLines(float currentTime, float appearTime, List<TimeGridLineData> lines)
        {
            lines.Clear();
            var project = _getProject();
            if (project is null)
                return;

            var tempoIndex = project.GetTempoIndex(currentTime);
            if (tempoIndex < 0)
                tempoIndex = 0;
            float minSubBeatInterval = Tempo.MinBeatLineInterval / Mathf.Max(1, SubBeatCount);

            for (; tempoIndex < project.Tempos.Length; tempoIndex++) {
                if (!ProcessTempoAt(tempoIndex))
                    return;
            }

            bool ProcessTempoAt(int tempoIndex)
            {
                Tempo tempo = project.Tempos[tempoIndex];
                float nextTime = project.GetNonOverflowTempoTime(tempoIndex + 1);

                int beatIndex = Mathf.Max(0, tempo.GetBeatIndex(currentTime));

                for (; ; beatIndex++) {
                    float beatTime = tempo.GetBeatTime(beatIndex);
                    if (beatTime > currentTime) {
                        if (beatTime >= nextTime - Tempo.MinBeatLineInterval)
                            return true;
                        if (beatTime >= appearTime)
                            return false;
                        var kind = beatIndex == 0 ? TimeGridLineKind.TempoLine : TimeGridLineKind.BeatLine;
                        lines.Add(new TimeGridLineData(beatTime - currentTime, kind));
                    }
                    for (int i = 1; i < SubBeatCount; i++) {
                        var subBeatTime = tempo.GetSubBeatTime(beatIndex + (float)i / SubBeatCount);
                        if (subBeatTime <= currentTime)
                            continue;
                        if (subBeatTime >= nextTime - minSubBeatInterval)
                            return true;
                        if (subBeatTime >= appearTime)
                            return false;
                        lines.Add(new TimeGridLineData(subBeatTime - currentTime, TimeGridLineKind.SubBeatLine));
                    }
                }
            }
        }

        /// <returns><see langword="null"/> outside the grid or in a zero-BPM gap.</returns>
        public float? GetNearest(float time)
        {
            if (SubBeatCount == 0)
                return null;

            var project = _getProject();
            if (project is null)
                return null;
            var tempoIndex = project.GetTempoIndex(time);
            if (tempoIndex < 0)
                return null;

            Tempo tempo = project.Tempos[tempoIndex];
            // A zero-BPM segment suspends snapping until the next tempo starts.
            if (tempo.Bpm == 0f)
                return null;

            float nextTempoTime = project.GetNonOverflowTempoTime(tempoIndex + 1);
            int beatIndex = tempo.GetBeatIndex(time);
            float prevBeatTime = tempo.GetBeatTime(beatIndex);

            float prevBeatDelta = time - prevBeatTime;
            int subBeatIndex = Mathf.FloorToInt(prevBeatDelta * SubBeatCount / tempo.BeatInterval);

            float prevSubBeatTime = GetPrevSubBeatTime();
            float nextSubBeatTime = GetNextSubBeatTime();

            // The final segment ends at its last drawn line, not at the audio boundary.
            if (tempoIndex == project.Tempos.Length - 1) {
                float beatLimit = nextTempoTime - Tempo.MinBeatLineInterval;
                float subBeatLimit = nextTempoTime - Tempo.MinBeatLineInterval / SubBeatCount;
                if (prevBeatTime >= beatLimit || prevSubBeatTime >= subBeatLimit)
                    return null;

                float nextLimit = subBeatIndex + 1 >= SubBeatCount ? beatLimit : subBeatLimit;
                if (time > prevSubBeatTime && nextSubBeatTime >= nextLimit)
                    return null;
            }

            float GetPrevSubBeatTime()
            {
                float prevSubBeatTime = tempo.GetSubBeatTime(beatIndex + (float)subBeatIndex / SubBeatCount);
                if (prevSubBeatTime > nextTempoTime - (Tempo.MinBeatLineInterval / SubBeatCount)) {
                    subBeatIndex--;
                    return tempo.GetSubBeatTime(beatIndex + (float)subBeatIndex / SubBeatCount);
                }
                return prevSubBeatTime;
            }

            float GetNextSubBeatTime()
            {
                float nextSubBeatTime =
                    tempo.GetSubBeatTime(beatIndex + (float)(subBeatIndex + 1) / SubBeatCount);
                if (nextSubBeatTime > nextTempoTime - (Tempo.MinBeatLineInterval / SubBeatCount)) {
                    // Here next subBeatTime not rendered, so we use nextTempoTime
                    return nextTempoTime;
                }
                return nextSubBeatTime;
            }

            float prevDelta = time - prevSubBeatTime;
            float nextDelta = nextSubBeatTime - time;
            return prevDelta <= nextDelta ? prevSubBeatTime : nextSubBeatTime;
        }

        // Optimize: Floor/CeilToNext...里有几个处理note与格线过近时的递归调用，疑似可以写成非递归，建议后续看看

        /// <returns><see langword="null"/> if given time is earlier than first tempo</returns>
        public float? GetPrevious(float time)
        {
            if (SubBeatCount == 0)
                return null;

            var project = _getProject();
            if (project is null)
                return null;
            var tempoIndex = project.GetCeilingTempoIndex(time) - 1;
            if (tempoIndex < 0)
                return null;

            Tempo tempo = project.Tempos[tempoIndex];
            if (tempoIndex == project.Tempos.Length - 1 && tempo.Bpm == 0f)
                return null;

            if (time - tempo.StartTime <= MinEqualityThreshold)
                return GetPrevious(tempo.StartTime);

            Debug.Assert(tempo.GetCeilingBeatIndex(time) > 0);

            float nextTempoTime = project.GetNonOverflowTempoTime(tempoIndex + 1);
            int prevBeatIndex = tempo.GetCeilingBeatIndex(time) - 1;
            float prevBeatTime = tempo.GetBeatTime(prevBeatIndex);

            // Floating-point error handling
            if (Mathf.Approximately(prevBeatTime, time)) {
                prevBeatIndex--;
                prevBeatTime = tempo.GetBeatTime(prevBeatIndex);
            }

            if (time - prevBeatTime <= MinEqualityThreshold)
                return GetPrevious(prevBeatTime);

            float prevBeatDelta = time - prevBeatTime;
            int prevSubBeatIndex = Mathf.CeilToInt(prevBeatDelta * SubBeatCount / tempo.BeatInterval) - 1;
            float prevSubBeatTime = tempo.GetSubBeatTime(prevBeatIndex + (float)prevSubBeatIndex / SubBeatCount);

            // Floating-point error handling
            if (Mathf.Approximately(prevSubBeatTime, time)) {
                prevSubBeatIndex--;
                prevSubBeatTime = tempo.GetSubBeatTime(prevBeatIndex + (float)prevSubBeatIndex / SubBeatCount);
            }

            if (time - prevSubBeatTime <= MinEqualityThreshold)
                return GetPrevious(prevSubBeatTime);

            if (prevSubBeatTime > nextTempoTime - Tempo.MinBeatLineInterval / SubBeatCount) {
                // the diff of old and new prevSubBeatIndex should be minSubBeatLineInterval,
                // so here we needn't while, maybe.
                prevSubBeatIndex--;
                prevSubBeatTime = tempo.GetSubBeatTime(prevBeatIndex + (float)prevSubBeatIndex / SubBeatCount);
            }

            return prevSubBeatTime;
        }

        /// <returns><see langword="null"/> if given time is later than last line</returns>
        public float? GetNext(float time)
        {
            if (SubBeatCount == 0)
                return null;

            var project = _getProject();
            if (project is null)
                return null;
            var tempoIndex = project.GetTempoIndex(time);
            if (tempoIndex < 0)
                return project.Tempos.Length > 0 ? project.Tempos[0].StartTime : null;

            Tempo tempo = project.Tempos[tempoIndex];
            // Is last tempo and last tempo is Bpm 0, there's no beatline
            if (tempoIndex == project.Tempos.Length - 1 && tempo.Bpm == 0f)
                return null;

            float nextTempoTime = project.GetNonOverflowTempoTime(tempoIndex + 1);
            // The final boundary is the audio end, not another tempo to search.
            if (time >= nextTempoTime - MinEqualityThreshold) {
                if (tempoIndex + 1 == project.Tempos.Length)
                    return null;
                return GetNext(nextTempoTime);
            }

            int prevBeatIndex = tempo.GetBeatIndex(time);
            float nextBeatTime = tempo.GetBeatTime(prevBeatIndex + 1);

            // Floating-point error handling
            if (Mathf.Approximately(nextBeatTime, time)) {
                prevBeatIndex++;
                nextBeatTime = tempo.GetBeatTime(prevBeatIndex + 1);
            }

            // Skip the current beat within floating-point tolerance.
            if (time >= nextBeatTime - MinEqualityThreshold)
                return GetNext(nextBeatTime);
            float prevBeatTime = tempo.GetBeatTime(prevBeatIndex);

            float prevBeatDelta = time - prevBeatTime;
            int nextSubBeatIndex = Mathf.FloorToInt(prevBeatDelta * SubBeatCount / tempo.BeatInterval) + 1;
            float nextSubBeatTime = tempo.GetSubBeatTime(prevBeatIndex + (float)nextSubBeatIndex / SubBeatCount);

            // Floating-point error handling
            if (Mathf.Approximately(nextSubBeatTime, time)) {
                nextSubBeatIndex++;
                nextSubBeatTime = tempo.GetSubBeatTime(prevBeatIndex + (float)nextSubBeatIndex / SubBeatCount);
            }

            if (time >= nextSubBeatTime - MinEqualityThreshold)
                return GetNext(nextSubBeatTime);

            if (nextSubBeatTime > nextTempoTime - (Tempo.MinBeatLineInterval / SubBeatCount)) {
                // `time` is between an unrendered beatTime and nextTempoTime,
                // so the next nearest grid is next Tempo
                return nextTempoTime;
            }

            return nextSubBeatTime;
        }
    }
}
