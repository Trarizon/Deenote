using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace Deenote
{
    public static class Polyfills
    {
        public static bool TryGetNonEnumeratedCount<T>(this IEnumerable<T> source, out int count)
        {
            if (source is ICollection<T> gc) {
                count = gc.Count;
                return true;
            }
            if (source is ICollection c) {
                count = c.Count;
                return true;
            }
            count = 0;
            return false;
        }

        public static IEnumerable<T> Take<T>(this IEnumerable<T> source, Range range)
        {
            var start = range.Start;
            if (start.IsFromEnd)
                source = source.TakeLast(start.Value);
            else
                source = source.Skip(start.Value);

            var end = range.End;
            if (end.IsFromEnd)
                source = source.SkipLast(end.Value);
            else
                source = source.Take(end.Value);
            return source;
        }
    }
}