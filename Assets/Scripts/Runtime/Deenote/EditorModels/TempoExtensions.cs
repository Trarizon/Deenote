using Deenote.Entities;
using System.Collections.Generic;

namespace Deenote.EditorModels
{
    public static class TempoExtensions
    {
        /// <returns>
        /// if <paramref name="index"/> less than 0, return a <see cref="Tempo"/>
        /// with 0 bpm and 0 start time
        /// </returns>
        public static Tempo GetActualTempo(this IReadOnlyList<Tempo> tempos, int index)
        {
            if (index < 0)
                return new Tempo(0f, 0f);
            return tempos[index];
        }

        /// <returns>Range: [-1, Count)</returns>
        public static int GetTempoIndex(this IReadOnlyList<Tempo> tempos, float time)
        {
            int i = 0;
            for (; i < tempos.Count; i++) {
                if (time < tempos[i].StartTime)
                    break;
            }
            return i - 1;
        }

        /// <returns>Range: [0, Count]</returns>
        public static int GetCeilingTempoIndex(this IReadOnlyList<Tempo> tempos, float time)
        {
            int i = 0;
            for (; i < tempos.Count; i++) {
                if (time <= tempos[i].StartTime)
                    break;
            }
            return i;
        }

        /// <returns>
        /// if <paramref name="index"/> is out of range,
        /// returns 0 or the max time
        /// </returns>
        public static float GetNonOverflowTempoTime(this IReadOnlyList<Tempo> tempos, int index, float maxTime)
        {
            if (index >= tempos.Count) {
                return maxTime;
            }
            if (index < 0)
                return 0f;
            return tempos[index].StartTime;
        }
    }
}
