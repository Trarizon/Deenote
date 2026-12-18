using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Deenote.CoreB;

public static class CollectionExtensions
{
    public static Span<T> AsSpan<T>(this List<T>? list)
        => list is null ? Span<T>.Empty : Utils<T>.GetUnderlyingArray(list).AsSpan(..list.Count);

    public static void Replace<T>(this List<T> list, ReadOnlySpan<T> items)
    {
        list.Clear();
        list.AddRange(items);
    }

    public static void Replace<T>(this List<T> list, IEnumerable<T> items)
    {
        list.Clear();
        list.AddRange(items);
    }

    public static void AddRange<T>(this List<T> list, ReadOnlySpan<T> collection)
    {
        list.EnsureCapacity(list.Count + collection.Length);
        foreach (var item in collection) {
            list.Add(item);
        }
    }

    public static void RemoveRange<T>(this List<T> list, Range range)
    {
        var (ofs, len) = range.GetOffsetAndLength(list.Count);
        list.RemoveRange(ofs, len);
    }

    public static void EnsureCapacity<T>(this List<T> list, int minCapacity)
    {
        if (minCapacity > list.Capacity)
            list.Capacity = minCapacity;
    }

    public static bool IsSameForAll<T, TValue>(this IReadOnlyList<T> list, Func<T, TValue> selector, out TValue? sameValue, IEqualityComparer<TValue>? comparer = null)
    {
        if (list.Count == 0) {
            sameValue = default;
            return true;
        }

        sameValue = selector(list[0]);
        comparer ??= EqualityComparer<TValue>.Default;
        for (int i = 1; i < list.Count; i++) {
            if (!comparer.Equals(selector(list[i]), sameValue)) {
                sameValue = default;
                return false;
            }
        }
        return true;
    }

    public static bool IsSameForAll<T, TValue>(this ReadOnlySpan<T> list, Func<T, TValue> selector, out TValue? sameValue, IEqualityComparer<TValue>? comparer = null)
    {
        if (list.Length == 0) {
            sameValue = default;
            return true;
        }

        sameValue = selector(list[0]);
        comparer ??= EqualityComparer<TValue>.Default;
        for (int i = 1; i < list.Length; i++) {
            if (!comparer.Equals(selector(list[i]), sameValue)) {
                sameValue = default;
                return false;
            }
        }
        return true;
    }

    private static class Utils<T>
    {
        public static ref T[] GetUnderlyingArray(List<T> list)
        {
            var arr = Unsafe.As<List<T>, StrongBox<T[]>>(ref list);
            Debug.Assert(arr.Value is T[]);
            return ref arr.Value;
        }
    }

}
