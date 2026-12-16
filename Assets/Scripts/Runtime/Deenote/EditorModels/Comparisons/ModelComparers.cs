using System.Collections.Generic;
using UnityEngine;

namespace Deenote.EditorModels.Comparisons
{
    public static class ModelComparers
    {
        public static IComparer<ITimeLocatable> TimeUnique => NoteTimeUniqueComparer<ITimeLocatable>.Instance;

        public static IComparer<ITimeLocatable> NoteTime { get; } = new NoteTimeComparer<ITimeLocatable>();

        private sealed class NoteTimeUniqueComparer<T> : IComparer<T>
            where T : IUniqueEditorModel, ITimeLocatable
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
            where T : ITimeLocatable
        {
            public int Compare(T x, T y)
            {
                return x.Time.CompareTo(y.Time);
            }
        }
    }
}