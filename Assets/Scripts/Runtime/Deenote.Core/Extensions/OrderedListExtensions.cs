using Deenote.CoreB;
using Deenote.CoreB.Notification.Collections;
using System;

namespace Deenote.Core.Extensions
{
    public static class OrderedListExtensions
    {
        public static int FindLowerBoundIndex<T, TComparable>(this ObservableList<T> list, TComparable key)
            where TComparable : IComparable<T>
        {
            var index = list.BinarySearch(new ComparisonUtils.GreaterOrNotComparable<T, TComparable>(key));
            return index < 0 ? ~index : index;
        }

        public static int FindUpperBoundIndex<T, TComparable>(this ObservableList<T> list, TComparable key)
            where TComparable : IComparable<T>
        {
            var index = list.BinarySearch(new ComparisonUtils.LessOrNotComparable<T, TComparable>(key));
            return index < 0 ? ~index : index;
        }
    }
}