using Deenote;
using Deenote.Core.Helpers;
using System;
using System.Buffers;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;

namespace Deenote.CoreB.Notification.Collections
{
    public sealed class ObservableList<T> : IList<T>, IReadOnlyList<T>,
        INotifyPropertyChanged<ObservableList<T>>
    {
        public event ObservableListChangedEventHandler<T>? CollectionChanged;
        public event Action<ObservableList<T>, PropertyChangedEventArgs>? PropertyChanged;

        // |---------------|
        // the items are:
        // [.._skip) [_skip + _skipLength.._count)

        private T[] _array;
        private int _count;
        private int _skip;
        private int _skipLength;

        private int _blockReentry;

        public ObservableList()
        {
            _array = Array.Empty<T>();
            _count = 0;
        }

        public ObservableList(int capacity)
        {
            _array = new T[capacity];
            _count = 0;
        }

        public ObservableList(IEnumerable<T> items) : this()
        {
            AddRange(items);
        }

        public ObservableList(ReadOnlySpan<T> values) : this()
        {
            AddRange(values);
        }

        public int Count => _count - _skipLength;

        public T this[int index]
        {
            get {
                if ((uint)index >= (uint)Count)
                    ThrowArgumentOutOfRangeException(nameof(index));

                if (_skipLength == 0)
                    return _array[index];

                if (index < _skip)
                    return _array[index];
                return _array[index + _skipLength];
            }
            set {
                AssertSequential();
                ValidateReentry();

                if ((uint)index >= (uint)Count)
                    ThrowArgumentOutOfRangeException(nameof(index));

                var oldItem = _array[index];
                _array[index] = value;

                RaiseCollectionChanged(ObservableListChangedEventArgs<T>.Replace(index, ref oldItem, ref _array[index]));
            }
        }

        /// <summary>
        /// This may throw if called in <see cref="CollectionChanged"/> callback
        /// </summary>
        /// <returns></returns>
        public ReadOnlySpan<T> AsSpan()
        {
            if (_skipLength != 0)
                ThrowNonSequentialStatus();
            return _array.AsSpan(0, _count);
        }

        public void Add(T item)
        {
            AssertSequential();
            ValidateReentry();

            var index = _count;
            AddNonNotify(item);

            RaiseCollectionChanged(ObservableListChangedEventArgs<T>.Add(index, ref _array[index]));
            RaisePropertyChanged(nameof(Count));
        }

        private void AddNonNotify(T item)
        {
            AssertSequential();

            if (_count == _array.Length)
                ArrayHelpers.Grow(ref _array, _count, _count + 1);

            _array[_count++] = item;
        }

        public void AddRange(IEnumerable<T> items)
        {
            AssertSequential();
            ValidateReentry();

            var index = _count;
            if (items.TryGetNonEnumeratedCount(out var count)) {
                if (count == 0)
                    return;

                if (_count + count > _array.Length)
                    ArrayHelpers.Grow(ref _array, _count, _count + count);
                if (items is ICollection<T> gc) {
                    gc.CopyTo(_array, _count);
                    _count += count;
                }
                else {
                    foreach (var item in items)
                        _array[_count++] = item;
                }
                RaiseCollectionChanged(ObservableListChangedEventArgs<T>.Add(index, _array.AsSpan(index, count)));
                RaisePropertyChanged(nameof(Count));
                return;
            }

            foreach (var item in items)
                AddNonNotify(item);

            if (_count > index) {
                RaiseCollectionChanged(ObservableListChangedEventArgs<T>.Add(index, _array.AsSpan(index, _count - index)));
                RaisePropertyChanged(nameof(Count));
            }
        }

        public void AddRange(ReadOnlySpan<T> items)
        {
            AssertSequential();
            ValidateReentry();

            if (items.IsEmpty)
                return;
            var index = _count;
            if (_count + items.Length > _array.Length)
                ArrayHelpers.Grow(ref _array, _count, _count + items.Length);
            items.CopyTo(_array.AsSpan(_count, items.Length));
            _count += items.Length;

            RaiseCollectionChanged(ObservableListChangedEventArgs<T>.Add(index, items));
            RaisePropertyChanged(nameof(Count));
        }

        public void Insert(int index, T item)
        {
            if ((uint)index > (uint)Count)
                ThrowArgumentOutOfRangeException(nameof(index));

            AssertSequential();
            ValidateReentry();

            InsertNonNotify(index, item);

            RaiseCollectionChanged(ObservableListChangedEventArgs<T>.Add(index, ref _array[index]));
            RaisePropertyChanged(nameof(Count));
        }

        private void InsertNonNotify(int index, T item)
        {
            Debug.Assert((uint)index <= (uint)Count);
            AssertSequential();

            if (_count == _array.Length)
                ArrayHelpers.GrowForInsertion(ref _array, index, 1, _count);
            else
                Array.Copy(_array, index, _array, index + 1, _count - index);
            _array[index] = item;
            _count++;
        }

        public void InsertRange(int index, IEnumerable<T> items)
        {
            AssertSequential();
            ValidateReentry();

            if (ReferenceEquals(items, this)) {
                InsertRange(index, _array.AsSpan(0, _count));
                return;
            }

            if ((uint)index > (uint)Count)
                ThrowArgumentOutOfRangeException(nameof(index));

            var inserted = InsertRangeNonSelfNonNotify(index, items);

            if (inserted > 0) {
                RaiseCollectionChanged(ObservableListChangedEventArgs<T>.Add(index, _array.AsSpan(index, inserted)));
                RaisePropertyChanged(nameof(Count));
            }
        }

        /// <returns>The number of items inserted.</returns>
        private int InsertRangeNonSelfNonNotify(int index, IEnumerable<T> items)
        {
            Debug.Assert((uint)index <= (uint)Count);
            Debug.Assert(!ReferenceEquals(items, this));

            if (items.TryGetNonEnumeratedCount(out var count)) {
                if (count == 0)
                    return 0;

                if (_count + count > _array.Length)
                    ArrayHelpers.GrowForInsertion(ref _array, index, count, _count);
                else
                    Array.Copy(_array, index, _array, index + count, _count - index);

                if (items is ICollection<T> gc) {
                    gc.CopyTo(_array, index);
                    _count += count;
                }
                else {
                    var idx = index;
                    foreach (var item in items)
                        _array[idx++] = item;
                    _count += count;
                }

                return count;
            }
            else {
                var idx = index;
                foreach (var item in items)
                    InsertNonNotify(idx++, item);

                return idx - index;
            }
        }

        public void InsertRange(int index, ReadOnlySpan<T> items)
        {
            if ((uint)index > (uint)Count)
                ThrowArgumentOutOfRangeException(nameof(index));

            AssertSequential();
            ValidateReentry();

            if (items.IsEmpty)
                return;

            InsertRangeNonNotify(index, items);

            RaiseCollectionChanged(ObservableListChangedEventArgs<T>.Add(index, _array.AsSpan(index, items.Length)));
            RaisePropertyChanged(nameof(Count));
        }

        private void InsertRangeNonNotify(int index, ReadOnlySpan<T> items)
        {
            Debug.Assert((uint)index <= (uint)Count);
            Debug.Assert(items.Length > 0);

            T[]? rented = null;
            try {
                if (_count + items.Length > _array.Length) {
                    ArrayHelpers.GrowForInsertion(ref _array, index, items.Length, _count);
                }
                else {
                    // if 'items' is part of current _array, moving items in array later may change the content of 'items', so we need to cache it
                    // if grow triggered, items' won't be part of the new _array, so we needn't do this check
                    if (_array.AsSpan(index, _count - index).Overlaps(items)) {
                        rented = ArrayPool<T>.Shared.Rent(items.Length);
                        items.CopyTo(rented);
                        items = rented.AsSpan(0, items.Length);
                    }

                    Array.Copy(_array, index, _array, index + items.Length, _count - index);
                }

                items.CopyTo(_array.AsSpan(index, items.Length));
                _count += items.Length;
            } finally {
                if (rented != null) {
                    if (RuntimeHelpers.IsReferenceOrContainsReferences<T>()) {
                        Array.Clear(rented, 0, items.Length);
                    }
                    ArrayPool<T>.Shared.Return(rented);
                }
            }
        }

        public void InsertRange(int index, T[] array) => InsertRange(index, array.AsSpan());

        public void RemoveAt(int index)
        {
            if ((uint)index >= (uint)Count)
                ThrowArgumentOutOfRangeException(nameof(index));

            AssertSequential();
            ValidateReentry();

            RemoveAtInternal(index);
        }

        private void RemoveAtInternal(int index)
        {
            Debug.Assert((uint)index < (uint)Count);


            _skip = index;
            _skipLength = 1;
            try {
                RaiseCollectionChanged(ObservableListChangedEventArgs<T>.Remove(index, ref _array[index]));
                RaisePropertyChanged(nameof(Count));
            } finally {
                var restore = _skip + _skipLength;
                Array.Copy(_array, restore, _array, _skip, _count - restore);
                _skip = 0;
                _skipLength = 0;
                _count--;
                if (RuntimeHelpers.IsReferenceOrContainsReferences<T>()) {
                    _array[_count] = default!;
                }
            }
        }

        public bool Remove(T item)
        {
            AssertSequential();
            ValidateReentry();

            var index = IndexOf(item);
            if (index >= 0) {
                RemoveAtInternal(index);
                return true;
            }
            return false;
        }

        public void RemoveRange(int start, int length)
        {
            if (start < 0 || length < 0 || (uint)start + (uint)length > (uint)Count)
                ThrowArgumentOutOfRangeException(nameof(start));

            AssertSequential();
            ValidateReentry();

            if (length == 0)
                return;

            _skip = start;
            _skipLength = length;
            try {
                RaiseCollectionChanged(ObservableListChangedEventArgs<T>.Remove(start, _array.AsSpan(start, length)));
                RaisePropertyChanged(nameof(Count));
            } finally {
                var restore = _skip + _skipLength;
                Array.Copy(_array, restore, _array, _skip, _count - restore);
                _skip = 0;
                _skipLength = 0;
                _count -= length;
                if (RuntimeHelpers.IsReferenceOrContainsReferences<T>()) {
                    Array.Clear(_array, _count, length);
                }
            }
        }

        /// <summary>
        /// NOTE: This method may invoke CollectionChanged multiple times.
        /// if one listener throws exception, CollectionChanged won't be invoked later, but the remove operation will continue.
        /// </summary>
        /// <param name="predicate">If predicate throws, the collection may be left in an undefined state</param>
        public void RemoveAll<TState>(TState state, Func<TState, T, bool> predicate)
        {
            AssertSequential();
            ValidateReentry();

            var count = 0;

            while (count < _count && !predicate(state, _array[count]))
                count++;

            if (count == _count)
                return;

            var ptr = count + 1;
            var notify = 1;

            ExceptionDispatchInfo? ex = null;

            while (ptr < _count) {
                if (predicate(state, _array[ptr])) {
                    ptr++;
                    notify++;
                    continue;
                }

                _skip = count;
                _skipLength = ptr - count;
                if (ex is null) {
                    try {
                        RaiseCollectionChanged(ObservableListChangedEventArgs<T>.Remove(count, _array.AsSpan(ptr - notify, notify)));
                    } catch (Exception e) {
                        ex = ExceptionDispatchInfo.Capture(e);
                    }
                }
                _array[count++] = _array[ptr++];
                _skipLength = 0;
                notify = 0;
            }

            _count = count;
            _skip = 0;
            _skipLength = 0;

            try {
                ex?.Throw();

                if (notify > 0)
                    RaiseCollectionChanged(ObservableListChangedEventArgs<T>.Remove(count, _array.AsSpan(ptr - notify, notify)));
                RaisePropertyChanged(nameof(Count));
            } finally {
                if (RuntimeHelpers.IsReferenceOrContainsReferences<T>()) {
                    Array.Clear(_array, count, ptr - count);
                }
            }
        }

        /// <inheritdoc cref="RemoveAll{TState}(TState, Func{TState, T, bool})"/>
        public void RemoveAll(Func<T, bool> predicate)
            => RemoveAll(predicate, static (s, v) => s(v));

        public void Clear()
        {
            AssertSequential();
            ValidateReentry();

            if (_count == 0)
                return;

            var count = _count;
            _count = 0;

            try {
                RaiseCollectionChanged(ObservableListChangedEventArgs<T>.Remove(0, _array.AsSpan(0, count)));
                RaisePropertyChanged(nameof(Count));
            } finally {
                if (RuntimeHelpers.IsReferenceOrContainsReferences<T>()) {
                    Array.Clear(_array, 0, count);
                }
            }
        }

        public void Replace(int index, int length, IEnumerable<T> items)
        {
            AssertSequential();
            ValidateReentry();

            if (ReferenceEquals(items, this)) {
                Replace(index, length, AsSpan());
                return;
            }

            if (index < 0 || length < 0 || (uint)index + (uint)length > (uint)Count)
                ThrowArgumentOutOfRangeException(nameof(index));

            if (length == 0) {
                InsertRange(index, items);
                return;
            }

            int extendedLength;
            int itemsCount;
            if (index + length == _count) {
                itemsCount = InsertRangeNonSelfNonNotify(index, items);
                extendedLength = _count;
                _count -= length;
            }
            else {
                (extendedLength, itemsCount) = ReplaceMiddleNonNotify(index, length, items);
            }

            try {
                RaiseCollectionChanged(ObservableListChangedEventArgs<T>.Replace(index, _array.AsSpan(extendedLength - length, length), _array.AsSpan(index, itemsCount)));
                if (length != itemsCount)
                    RaisePropertyChanged(nameof(Count));
            } finally {
                if (RuntimeHelpers.IsReferenceOrContainsReferences<T>()) {
                    Array.Clear(_array, _count, extendedLength - _count);
                }
            }
        }

        private (int ExtendedLength, int ItemsCount) ReplaceMiddleNonNotify(int index, int length, IEnumerable<T> items)
        {
            Debug.Assert(index + length < _count);
            Debug.Assert(!ReferenceEquals(items, this));

            if (items.TryGetNonEnumeratedCount(out var count)) {
                var requiredCount = _count + Math.Max(length, count);

                // | before | old | after |  expand  |    | before |   old   | after | expand  |
                // | before |          | after | old |    | before |       | after |x|   old   |
                // | before |  items   | after | old |    | before | items | after |x|   old   |
                T[] original;
                if (requiredCount > _array.Length) {
                    original = ArrayHelpers.GrowArray(ref _array, requiredCount);
                    Array.Copy(original, 0, _array, 0, index); // before
                }
                else {
                    original = _array;
                }
                Array.Copy(original, index, _array, requiredCount - length, length); // old
                if (original != _array || length != count)
                    Array.Copy(original, index + length, _array, index + count, _count - index - length); // after

                if (items is ICollection<T> gc) {
                    gc.CopyTo(_array, index);
                }
                else {
                    var idx = index;
                    foreach (var item in items)
                        _array[idx++] = item;
                }
                _count = _count + count - length;
                return (requiredCount, count);
            }
            else {
                // move 'old' to end, then fill items in original 'old' position
                // then insert before 'after' or move 'after' forward

                var requiredCount = _count + length;
                T[] original;
                if (requiredCount > _array.Length) {
                    original = ArrayHelpers.GrowArray(ref _array, requiredCount);
                    Array.Copy(original, 0, _array, 0, index); // before
                }
                else {
                    original = _array;
                }
                Array.Copy(original, index, _array, requiredCount - length, length); // old
                // | before | empty | after | old |

                using var enumerator = items.GetEnumerator();
                var afterLength = _count - index - length;
                for (var i = 0; i < length; i++) {
                    if (enumerator.MoveNext())
                        _array[index + i] = enumerator.Current;
                    else {
                        Array.Copy(original, index + length, _array, index + i, afterLength); // after
                        _count = _count + i - length;
                        return (requiredCount, i);
                    }
                }

                var afterStart = index + length;
                if (original != _array)
                    Array.Copy(original, afterStart, _array, afterStart, afterLength); // after
                // | before | items A | after | old |

                _count = requiredCount; // set _count so that InsertNonNotify wont overwrite old items at the end
                while (enumerator.MoveNext()) {
                    InsertNonNotify(afterStart, enumerator.Current);
                    afterStart++;
                }
                _count = afterStart + afterLength;
                return (_count + length, afterStart - index);
            }
        }

        public void Replace(int index, int length, ReadOnlySpan<T> items)
        {
            if (index < 0 || length < 0 || (uint)index + (uint)length > (uint)Count)
                ThrowArgumentOutOfRangeException(nameof(index));

            AssertSequential();
            ValidateReentry();

            if (length == 0 && items.IsEmpty)
                return;

            int extendedLength;
            if (index + length == _count) {
                if (items.Length > 0)
                    InsertRangeNonNotify(index, items);
                extendedLength = _count;
                _count -= length;
            }
            else {
                extendedLength = ReplaceMiddleNonNotify(index, length, items);
            }

            try {
                RaiseCollectionChanged(ObservableListChangedEventArgs<T>.Replace(index, _array.AsSpan(extendedLength - length, length), _array.AsSpan(index, items.Length)));
                if (length != items.Length)
                    RaisePropertyChanged(nameof(Count));
            } finally {
                if (RuntimeHelpers.IsReferenceOrContainsReferences<T>()) {
                    Array.Clear(_array, _count, extendedLength - _count);
                }
            }
        }

        private int ReplaceMiddleNonNotify(int index, int length, ReadOnlySpan<T> items)
        {
            Debug.Assert(index + length < _count);

            var requiredCount = _count + Math.Max(length, items.Length);

            T[]? rented = null;

            try {
                // | before | old | after |  expand  |    | before |   old   | after | expand  |
                // | before |          | after | old |    | before |       | after |x|   old   |
                // | before |  items   | after | old |    | before | items | after |x|   old   |
                T[] original;
                if (requiredCount > _array.Length) {
                    original = ArrayHelpers.GrowArray(ref _array, requiredCount);
                    Array.Copy(original, 0, _array, 0, index); // before
                }
                else {
                    // if 'items' is part of current _array, moving items in array later may change the content of 'items', so we need to cache it
                    // if grow triggered, items' won't be part of the new _array, so we needn't do this check
                    if (_array.AsSpan(index, _count - index).Overlaps(items)) {
                        rented = ArrayPool<T>.Shared.Rent(items.Length);
                        items.CopyTo(rented);
                        items = rented.AsSpan(0, items.Length);
                    }
                    original = _array;
                }
                Array.Copy(original, index, _array, requiredCount - length, length); // old
                                                                                     // if array is not grown, 'after' items are already in place when length == items.Length
                if (original != _array || length != items.Length)
                    Array.Copy(original, index + length, _array, index + items.Length, _count - index - length); // after
                items.CopyTo(_array.AsSpan(index, items.Length)); // items
                _count = _count + items.Length - length;
                return requiredCount;
            } finally {
                if (rented != null) {
                    if (RuntimeHelpers.IsReferenceOrContainsReferences<T>()) {
                        Array.Clear(rented, 0, items.Length);
                    }
                    ArrayPool<T>.Shared.Return(rented);
                }
            }
        }

        /// <summary>
        /// Replace all items in the list with items
        /// </summary>
        public void Replace(IEnumerable<T> items)
        {
            AssertSequential();
            ValidateReentry();

            if (ReferenceEquals(items, this))
                return;

            var oldCount = _count;

            var count = InsertRangeNonSelfNonNotify(0, items);

            _skip = count;
            _skipLength = _count - count;
            try {
                RaiseCollectionChanged(ObservableListChangedEventArgs<T>.Replace(0, _array.AsSpan(_skip, _skipLength), _array.AsSpan(0, count)));
                if (oldCount != _count)
                    RaisePropertyChanged(nameof(Count));
            } finally {
                if (RuntimeHelpers.IsReferenceOrContainsReferences<T>()) {
                    Array.Clear(_array, count, _skipLength);
                }
                _count = count;
                _skip = 0;
                _skipLength = 0;
            }
        }

        /// <inheritdoc cref="Replace(IEnumerable{T})""/>
        public void Replace(ReadOnlySpan<T> items)
        {
            AssertSequential();
            ValidateReentry();

            var oldCount = _count;

            if (!items.IsEmpty)
                InsertRangeNonNotify(0, items);

            _skip = items.Length;
            _skipLength = _count - items.Length;
            try {
                RaiseCollectionChanged(ObservableListChangedEventArgs<T>.Replace(0, _array.AsSpan(_skip, _skipLength), _array.AsSpan(0, _skip)));
                if (oldCount != _count)
                    RaisePropertyChanged(nameof(Count));
            } finally {
                if (RuntimeHelpers.IsReferenceOrContainsReferences<T>()) {
                    Array.Clear(_array, items.Length, _skipLength);
                }
                _count = items.Length;
                _skip = 0;
                _skipLength = 0;
            }
        }

        public void Move(int from, int to)
            => Move(from, to, 1);

        public void Move(int from, int to, int length)
        {
            if (from < 0 || to < 0 || length < 0 || (uint)from + (uint)length > (uint)Count || (uint)to + (uint)length > (uint)Count)
                ThrowArgumentOutOfRangeException(nameof(from));

            AssertSequential();
            ValidateReentry();

            if (length == 0 || from == to)
                return;

            MoveTo(_array.AsSpan(0, _count), from, to, length);

            RaiseCollectionChanged(ObservableListChangedEventArgs<T>.Move(from, to, _array.AsSpan(to, length)));
        }

        private static void MoveTo(Span<T> span, int fromIndex, int toIndex, int length)
        {
            // Throws.ThrowIfNegative(fromIndex);
            // Throws.ThrowIfNegative(toIndex);

            if (fromIndex > toIndex) {
                // Throws.ThrowIfGreaterThan(fromIndex + length, span.Length);
                Core(span, toIndex, toIndex + length, length, fromIndex - toIndex);
            }
            else {
                // Throws.ThrowIfGreaterThan(toIndex + length, span.Length);
                Core(span, fromIndex, toIndex, toIndex - fromIndex, length);
            }

            static void Core(Span<T> span, int from, int to, int dist, int length)
            {
                Debug.Assert(to - from == dist);
                Debug.Assert(dist > 0);

                if (dist < length) {
                    var array = ArrayPool<T>.Shared.Rent(dist);
                    try {
                        var buffer = array.AsSpan(..dist);
                        span.Slice(from + length, dist).CopyTo(buffer);
                        span.Slice(from, length).CopyTo(span.Slice(to, length));
                        buffer.CopyTo(span.Slice(from, dist));
                    } finally {
                        if (RuntimeHelpers.IsReferenceOrContainsReferences<T>())
                            Array.Clear(array, 0, dist);
                        ArrayPool<T>.Shared.Return(array);
                    }
                }
                else {
                    var array = ArrayPool<T>.Shared.Rent(length);
                    try {
                        var buffer = array.AsSpan(..length);
                        span.Slice(from, length).CopyTo(buffer);
                        span.Slice(from + length, dist).CopyTo(span.Slice(from, dist));
                        buffer.CopyTo(span.Slice(to, length));
                    } finally {
                        if (RuntimeHelpers.IsReferenceOrContainsReferences<T>())
                            Array.Clear(array, 0, length);
                        ArrayPool<T>.Shared.Return(array);
                    }
                }
            }
        }

        public void Sort(IComparer<T>? comparer = null)
            => Sort(0, _count, comparer);

        public void Sort(int start, int count, IComparer<T>? comparer = null)
        {
            AssertSequential();
            ValidateReentry();

            if (start < 0 || count < 0 || (uint)start + (uint)count > (uint)Count)
                ThrowArgumentOutOfRangeException(nameof(start));

            if ((uint)count <= 1)
                return;

            Array.Sort(_array, start, count, comparer);

            RaiseCollectionChanged(ObservableListChangedEventArgs<T>.Sort(start, _array.AsSpan(start, count)));
        }

        private void RaiseCollectionChanged(ObservableListChangedEventArgs<T> e)
        {
            if (CollectionChanged is null)
                return;

            _blockReentry++;
            try {
                CollectionChanged.Invoke(this, e);
            } finally {
                _blockReentry--;
            }
        }

        private void RaisePropertyChanged(string propertyName)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        [Conditional("DEBUG")]
        private void AssertSequential()
        {
            Debug.Assert(_skipLength == 0);
        }

        private void ValidateReentry()
        {
            if (_blockReentry > 0)
                throw new InvalidOperationException("Reentry is not allowed while collection is being modified.");
        }

        [DoesNotReturn, MethodImpl(MethodImplOptions.NoInlining)]
        private void ThrowArgumentOutOfRangeException(string parameterName)
            => throw new ArgumentOutOfRangeException(parameterName);

        public int IndexOf(T item)
        {
            if (_skipLength == 0)
                return Array.IndexOf(_array, item, 0, _count);

            for (int i = 0; i < _skip; i++) {
                if (EqualityComparer<T>.Default.Equals(_array[i], item))
                    return i;
            }
            for (int i = _skip + _skipLength; i < _count; i++) {
                if (EqualityComparer<T>.Default.Equals(_array[i], item))
                    return i - _skipLength;
            }
            return -1;
        }

        public int IndexOf<TItem>(TItem item) where TItem : IEquatable<T>
        {
            for (int i = 0; i < _skip; i++) {
                if (item.Equals(_array[i]))
                    return i;
            }
            for (int i = _skip + _skipLength; i < _count; i++) {
                if (item.Equals(_array[i]))
                    return i - _skipLength;
            }
            return -1;
        }

        public bool Contains(T item)
            => IndexOf(item) >= 0;

        public bool Contains<TItem>(TItem item) where TItem : IEquatable<T>
            => IndexOf(item) >= 0;

        public int BinarySearch<TComparer>(T item, TComparer comparer) where TComparer : IComparer<T>
        {
            if (_skipLength == 0)
                return Array.BinarySearch(_array, 0, _count, item, comparer);

            var skipped = _skip + _skipLength;
            var sep = comparer.Compare(item, _array[skipped]);
            if (sep < 0)
                return Array.BinarySearch(_array, 0, _skip, item, comparer);
            else if (sep == 0)
                return sep;
            else {
                var s = Array.BinarySearch(_array, skipped, _count - skipped, item, comparer);
                if (s < 0)
                    return s + _skipLength;
                else
                    return s - _skipLength;
            }
        }

        public int BinarySearch<TItem>(TItem item) where TItem : IComparable<T>
        {
            if (_skipLength == 0)
                return _array.AsSpan(0, _count).BinarySearch(item);

            var skipped = _skip + _skipLength;
            var sep = item.CompareTo(_array[skipped]);
            if (sep < 0)
                return _array.AsSpan(0, _skip).BinarySearch(item);
            else if (sep == 0)
                return sep;
            else {
                var s = _array.AsSpan(skipped, _count - skipped).BinarySearch(item);
                if (s < 0)
                    return s + _skipLength;
                else
                    return s - _skipLength;
            }
        }

        public void CopyTo(T[] array, int arrayIndex)
        {
            if (_skipLength == 0) {
                Array.Copy(_array, 0, array, arrayIndex, _count);
            }
            else {
                var restore = _skip + _skipLength;
                Array.Copy(_array, restore, array, arrayIndex + _skip, _count - restore);
                Array.Copy(_array, 0, array, arrayIndex, _skip);
            }
        }

        public Enumerator GetEnumerator() => new(this);

        bool ICollection<T>.IsReadOnly => false;

        IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        private static void ThrowNonSequentialStatus()
            => throw new InvalidOperationException($"The operation can only be performed after CollectionChanged Invoked");

        public struct Enumerator : IEnumerator<T>
        {
            private readonly ObservableList<T> _list;
            private int _index;
            private T? _current;

            internal Enumerator(ObservableList<T> list)
            {
                _list = list;
                _index = 0;
                _current = default;
            }

            public readonly T Current => _current!;

            readonly object? IEnumerator.Current => _current;

            public bool MoveNext()
            {
                // _skip may be 0, so the skipped range has to be resolved before reading
                var index = _index;
                if (index == _list._skip)
                    index = _list._skip + _list._skipLength;

                if (index < _list._count) {
                    _current = _list._array[index];
                    _index = index + 1;
                    return true;
                }

                _current = default;
                return false;
            }

            void IEnumerator.Reset() { _index = 0; }
            readonly void IDisposable.Dispose() { }
        }
    }
}
