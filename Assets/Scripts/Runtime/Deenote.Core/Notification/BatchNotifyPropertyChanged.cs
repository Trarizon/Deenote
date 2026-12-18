using Deenote.CoreB.Notification.Collections;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine.Pool;

namespace Deenote.CoreB.Notification
{
    public delegate void BatchPropertyChangedEventHandler<TSender>(TSender sender, BatchPropertyChangedEventArgs e);

    public readonly ref struct BatchPropertyChangedEventArgs
    {
        public readonly ReadOnlySpan<PropertyChangedEventArgs> Args;

        public BatchPropertyChangedEventArgs(ReadOnlySpan<PropertyChangedEventArgs> args)
        {
            Args = args;
        }

        public bool Match(string name)
        {
            foreach (var e in Args) {
                if (e.Match(name))
                    return true;
            }
            return false;
        }

        public bool MatchAny(string arg0, string arg1, string arg2)
        {
            foreach (var e in Args) {
                if (e.MatchAny(arg0, arg1, arg2))
                    return true;
            }
            return false;
        }

        internal static BatchPropertyChangedEventArgs Reset(ref PropertyChangedEventArgs e)
            => new BatchPropertyChangedEventArgs(MemoryMarshal.CreateReadOnlySpan(ref e, 1));
    }

    public delegate void BatchPropertyChangedEventScopeEndHandler<T>(BatchPropertyChangedEventScope<T> scope, BatchPropertyChangedEventArgs e) where T : INotifyPropertyChanged<T>;

    public readonly struct BatchPropertyChangedEventScope<T> : IDisposable where T : INotifyPropertyChanged<T>
    {
        private readonly BatchPropertyChangedEventScopeEndHandler<T>? _onDispose;
        private readonly List<T> _notes;
        private readonly List<PropertyChangedEventArgs> _args;

        public BatchPropertyChangedEventScope(BatchPropertyChangedEventScopeEndHandler<T> onDispose)
        {
            _onDispose = onDispose;
            _notes = ListPool<T>.Get();
            _args = ListPool<PropertyChangedEventArgs>.Get();
        }

        public void Add(T item, PropertyChangedEventArgs e, IEqualityComparer<T>? equalityComparer = null)
        {
            AddDistinct(_notes, item, equalityComparer);
            AddDistinct(_args, e);

            void AddDistinct<TItem>(List<TItem> list, TItem item, IEqualityComparer<TItem>? equalityComparer = null)
            {
                equalityComparer ??= EqualityComparer<TItem>.Default;
                foreach (var existing in list) {
                    if (equalityComparer.Equals(existing, item))
                        return;
                }
                list.Add(item);
            }
        }

        public void Dispose()
        {
            _onDispose?.Invoke(this, new BatchPropertyChangedEventArgs(_args.AsSpan()));
            ListPool<T>.Release(_notes);
            ListPool<PropertyChangedEventArgs>.Release(_args);
        }
    }

    public static class BatchNotifyPropertyChangedRegistrations
    {
    }
}