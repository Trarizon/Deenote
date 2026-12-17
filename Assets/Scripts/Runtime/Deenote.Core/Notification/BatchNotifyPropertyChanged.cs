using Deenote.CoreB.Notification.Collections;
using System;
using System.Collections.Generic;
using UnityEngine.Pool;

namespace Deenote.CoreB.Notification
{
    public delegate void BatchPropertyChangedEventHandler<TSender, TItem>(TSender sender, BatchPropertyChangedEventArgs<TItem> e);

    public readonly ref struct BatchPropertyChangedEventArgs<T>
    {
        public readonly ReadOnlySpan<T> Items;
        public readonly ReadOnlySpan<PropertyChangedEventArgs> Args;

        public BatchPropertyChangedEventArgs(ReadOnlySpan<T> items, ReadOnlySpan<PropertyChangedEventArgs> args)
        {
            Items = items;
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
    }

    public delegate void BatchPropertyChangedEventScopeEndHandler<T>(BatchPropertyChangedEventScope<T> scope, BatchPropertyChangedEventArgs<T> e);

    public readonly struct BatchPropertyChangedEventScope<T> : IDisposable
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

        public void AddItem(T item, IEqualityComparer<T>? equalityComparer = null)
        {
            equalityComparer ??= EqualityComparer<T>.Default;
            foreach (var note in _notes) {
                if (equalityComparer.Equals(note, item))
                    return;
            }
            _notes.Add(item);
        }

        public void AddEventArgs(PropertyChangedEventArgs e)
        {
            foreach (var arg in _args) {
                if (arg == e)
                    return;
            }
            _args.Add(e);
        }

        public void Dispose()
        {
            _onDispose?.Invoke(this, new BatchPropertyChangedEventArgs<T>(_notes.AsSpan(), _args.AsSpan()));
            ListPool<T>.Release(_notes);
            ListPool<PropertyChangedEventArgs>.Release(_args);
        }
    }

    public static class BatchNotifyPropertyChangedRegistrations
    {
    }
}