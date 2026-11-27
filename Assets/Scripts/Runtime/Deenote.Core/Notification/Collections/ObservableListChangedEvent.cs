using System;
using System.Runtime.InteropServices;

namespace Deenote.CoreB.Notification.Collections
{
    public delegate void ObservableListChangedEventHandler<T>(ObservableList<T> sender, ObservableListChangedEventArgs<T> e);

    public readonly ref struct ObservableListChangedEventArgs<T>
    {
        public readonly CollectionChangedAction Action { get; }
        public readonly ReadOnlySpan<T> OldItems { get; }
        public readonly ReadOnlySpan<T> NewItems { get; }
        public readonly int OldIndex { get; }
        public readonly int NewIndex { get; }

        public ReadOnlySpan<T> AddedItems => Action.IsReorder() ? ReadOnlySpan<T>.Empty : NewItems;
        public ReadOnlySpan<T> RemovedItems => Action.IsReorder() ? ReadOnlySpan<T>.Empty : OldItems;

        public bool IsReorder => Action.IsReorder();

        private ObservableListChangedEventArgs(CollectionChangedAction action, int oldIndex, int newIndex, ReadOnlySpan<T> oldItems, ReadOnlySpan<T> newItems)
        {
            Action = action;
            OldIndex = oldIndex;
            NewIndex = newIndex;
            OldItems = oldItems;
            NewItems = newItems;
        }

        public static ObservableListChangedEventArgs<T> Replace(int index, ReadOnlySpan<T> oldItems, ReadOnlySpan<T> newItems)
            => new(CollectionChangedAction.Replace, index, index, oldItems, newItems);

        public static ObservableListChangedEventArgs<T> Replace(int index, ref T oldItem, ref T newItem)
            => Replace(index, MemoryMarshal.CreateReadOnlySpan(ref oldItem, 1), MemoryMarshal.CreateReadOnlySpan(ref newItem, 1));

        public static ObservableListChangedEventArgs<T> Add(int index, ReadOnlySpan<T> items)
            => new(CollectionChangedAction.Replace, index, index, ReadOnlySpan<T>.Empty, items);

        public static ObservableListChangedEventArgs<T> Add(int index, ref T item)
            => Add(index, MemoryMarshal.CreateReadOnlySpan(ref item!, 1));

        public static ObservableListChangedEventArgs<T> Remove(int index, ReadOnlySpan<T> items)
            => new(CollectionChangedAction.Replace, index, index, items, ReadOnlySpan<T>.Empty);

        public static ObservableListChangedEventArgs<T> Remove(int index, ref T item)
            => Remove(index, MemoryMarshal.CreateReadOnlySpan(ref item!, 1));

        public static ObservableListChangedEventArgs<T> Move(int oldIndex, int newIndex, ReadOnlySpan<T> items)
            => new(CollectionChangedAction.Move, oldIndex, newIndex, items, items);

        public static ObservableListChangedEventArgs<T> Reset(ReadOnlySpan<T> items)
            => new(CollectionChangedAction.Reset, 0, 0, ReadOnlySpan<T>.Empty, items);

        public static ObservableListChangedEventArgs<T> Sort(int index, ReadOnlySpan<T> items)
            => new(CollectionChangedAction.Sort, index, index, items, items);
    }
}
