#nullable enable

using Deenote.Entities;
using Deenote.Library;
using System.Collections.Generic;
using UnityEngine;

namespace Deenote.Editing.Grids
{
    public sealed partial class EditorGrids
    {
        private const int TimeGridMaxSubBeatCount = 64;
        private const float TimeGridMinEqualityThreshold = 1e-4f;

        /// <summary>
        /// Range [0,64]
        /// </summary>
        public int TimeGridSubBeatCount
        {
            get => State.TimeGridSubBeatCountValue;
            set {
                value = Mathf.Clamp(value, 0, TimeGridMaxSubBeatCount);
                if (Utils.SetField(ref State.TimeGridSubBeatCountValue, value)) {
                    NotifyChanged(nameof(TimeGridSubBeatCount));
                }
            }
        }

        public bool TimeGridVisible
        {
            get => State.TimeGridVisibleValue;
            set {
                if (Utils.SetField(ref State.TimeGridVisibleValue, value)) {
                    NotifyChanged(nameof(TimeGridVisible));
                }
            }
        }

        internal void CollectTimeGridLines(float currentTime, float appearTime, List<TimeGridLineData> lines)
        {
            lines.Clear();
            var project = _getProject();
            if (project is null || !TimeGridVisible)
                return;

            var tempoIndex = project.GetTempoIndex(currentTime);
            if (tempoIndex < 0)
                tempoIndex = 0;
            float minSubBeatInterval = Tempo.MinBeatLineInterval / Mathf.Max(1, TimeGridSubBeatCount);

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
                    for (int i = 1; i < TimeGridSubBeatCount; i++) {
                        var subBeatTime = tempo.GetSubBeatTime(beatIndex + (float)i / TimeGridSubBeatCount);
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
        public float? GetNearestTimeGridTime(float time)
        {
            if (TimeGridSubBeatCount == 0)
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
            int subBeatIndex = Mathf.FloorToInt(prevBeatDelta * TimeGridSubBeatCount / tempo.BeatInterval);

            float prevSubBeatTime = GetPrevSubBeatTime();
            float nextSubBeatTime = GetNextSubBeatTime();

            // The final segment ends at its last drawn line, not at the audio boundary.
            if (tempoIndex == project.Tempos.Length - 1) {
                float beatLimit = nextTempoTime - Tempo.MinBeatLineInterval;
                float subBeatLimit = nextTempoTime - Tempo.MinBeatLineInterval / TimeGridSubBeatCount;
                if (prevBeatTime >= beatLimit || prevSubBeatTime >= subBeatLimit)
                    return null;

                float nextLimit = subBeatIndex + 1 >= TimeGridSubBeatCount ? beatLimit : subBeatLimit;
                if (time > prevSubBeatTime && nextSubBeatTime >= nextLimit)
                    return null;
            }

            float GetPrevSubBeatTime()
            {
                float prevSubBeatTime = tempo.GetSubBeatTime(beatIndex + (float)subBeatIndex / TimeGridSubBeatCount);
                if (prevSubBeatTime > nextTempoTime - (Tempo.MinBeatLineInterval / TimeGridSubBeatCount)) {
                    subBeatIndex--;
                    return tempo.GetSubBeatTime(beatIndex + (float)subBeatIndex / TimeGridSubBeatCount);
                }
                return prevSubBeatTime;
            }

            float GetNextSubBeatTime()
            {
                float nextSubBeatTime =
                    tempo.GetSubBeatTime(beatIndex + (float)(subBeatIndex + 1) / TimeGridSubBeatCount);
                if (nextSubBeatTime > nextTempoTime - (Tempo.MinBeatLineInterval / TimeGridSubBeatCount)) {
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
        public float? FloorToNearestNextTimeGridTime(float time)
        {
            if (TimeGridSubBeatCount == 0)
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

            if (time - tempo.StartTime <= TimeGridMinEqualityThreshold)
                return FloorToNearestNextTimeGridTime(tempo.StartTime);

            Debug.Assert(tempo.GetCeilingBeatIndex(time) > 0);

            float nextTempoTime = project.GetNonOverflowTempoTime(tempoIndex + 1);
            int prevBeatIndex = tempo.GetCeilingBeatIndex(time) - 1;
            float prevBeatTime = tempo.GetBeatTime(prevBeatIndex);

            // Floating-point error handling
            if (Mathf.Approximately(prevBeatTime, time)) {
                prevBeatIndex--;
                prevBeatTime = tempo.GetBeatTime(prevBeatIndex);
            }

            if (time - prevBeatTime <= TimeGridMinEqualityThreshold)
                return FloorToNearestNextTimeGridTime(prevBeatTime);

            float prevBeatDelta = time - prevBeatTime;
            int prevSubBeatIndex = Mathf.CeilToInt(prevBeatDelta * TimeGridSubBeatCount / tempo.BeatInterval) - 1;
            float prevSubBeatTime = tempo.GetSubBeatTime(prevBeatIndex + (float)prevSubBeatIndex / TimeGridSubBeatCount);

            // Floating-point error handling
            if (Mathf.Approximately(prevSubBeatTime, time)) {
                prevSubBeatIndex--;
                prevSubBeatTime = tempo.GetSubBeatTime(prevBeatIndex + (float)prevSubBeatIndex / TimeGridSubBeatCount);
            }

            if (time - prevSubBeatTime <= TimeGridMinEqualityThreshold)
                return FloorToNearestNextTimeGridTime(prevSubBeatTime);

            if (prevSubBeatTime > nextTempoTime - Tempo.MinBeatLineInterval / TimeGridSubBeatCount) {
                // the diff of old and new prevSubBeatIndex should be minSubBeatLineInterval,
                // so here we needn't while, maybe.
                prevSubBeatIndex--;
                prevSubBeatTime = tempo.GetSubBeatTime(prevBeatIndex + (float)prevSubBeatIndex / TimeGridSubBeatCount);
            }

            return prevSubBeatTime;
        }

        /// <returns><see langword="null"/> if given time is later than last line</returns>
        public float? CeilToNearestNextTimeGridTime(float time)
        {
            if (TimeGridSubBeatCount == 0)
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
            if (time >= nextTempoTime - TimeGridMinEqualityThreshold) {
                if (tempoIndex + 1 == project.Tempos.Length)
                    return null;
                return CeilToNearestNextTimeGridTime(nextTempoTime);
            }

            int prevBeatIndex = tempo.GetBeatIndex(time);
            float nextBeatTime = tempo.GetBeatTime(prevBeatIndex + 1);

            // Floating-point error handling
            if (Mathf.Approximately(nextBeatTime, time)) {
                prevBeatIndex++;
                nextBeatTime = tempo.GetBeatTime(prevBeatIndex + 1);
            }

            // Skip the current beat within floating-point tolerance.
            if (time >= nextBeatTime - TimeGridMinEqualityThreshold)
                return CeilToNearestNextTimeGridTime(nextBeatTime);
            float prevBeatTime = tempo.GetBeatTime(prevBeatIndex);

            float prevBeatDelta = time - prevBeatTime;
            int nextSubBeatIndex = Mathf.FloorToInt(prevBeatDelta * TimeGridSubBeatCount / tempo.BeatInterval) + 1;
            float nextSubBeatTime = tempo.GetSubBeatTime(prevBeatIndex + (float)nextSubBeatIndex / TimeGridSubBeatCount);

            // Floating-point error handling
            if (Mathf.Approximately(nextSubBeatTime, time)) {
                nextSubBeatIndex++;
                nextSubBeatTime = tempo.GetSubBeatTime(prevBeatIndex + (float)nextSubBeatIndex / TimeGridSubBeatCount);
            }

            if (time >= nextSubBeatTime - TimeGridMinEqualityThreshold)
                return CeilToNearestNextTimeGridTime(nextSubBeatTime);

            if (nextSubBeatTime > nextTempoTime - (Tempo.MinBeatLineInterval / TimeGridSubBeatCount)) {
                // `time` is between an unrendered beatTime and nextTempoTime,
                // so the next nearest grid is next Tempo
                return nextTempoTime;
            }

            return nextSubBeatTime;
        }
    }
}
