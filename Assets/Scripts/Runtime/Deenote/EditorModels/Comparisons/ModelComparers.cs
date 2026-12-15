using System.Collections.Generic;
using UnityEngine;

namespace Deenote.EditorModels.Comparisons
{
    public static class ModelComparers
    {
        public static IComparer<IStageLocatable> TimeUnique => NoteTimeUniqueComparer<IStageLocatable>.Instance;

        public static IComparer<IStageLocatable> NoteTime { get; } = new NoteTimeComparer<IStageLocatable>();

        private sealed class NoteTimeUniqueComparer<T> : IComparer<T>
            where T : IUniqueEditorModel, IStageLocatable
        {
            public static IComparer<T> Instance { get; } = new NoteTimeUniqueComparer<T>();

            private NoteTimeUniqueComparer() { }

            public int Compare(T x, T y)
            {
                var cmpA = x.Time.CompareTo(y.Time);
                if (cmpA != 0)
                    return cmpA;
                var cmpB = x.Uid.CompareTo(y.Uid);
                Debug.Assert(typeof(T).IsValueType || ReferenceEquals(x, y) || cmpB != 0);
                return cmpB;
            }
        }

        private sealed class NoteTimeComparer<T> : IComparer<T>
            where T : IStageLocatable
        {
            public int Compare(T x, T y)
            {
                return x.Time.CompareTo(y.Time);
            }
        }
    }
}