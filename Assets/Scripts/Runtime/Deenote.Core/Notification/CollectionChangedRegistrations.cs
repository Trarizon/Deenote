using Deenote.CoreB.Notification.Collections;
using System;
using System.Runtime.InteropServices;

namespace Deenote.CoreB.Notification
{
    public readonly struct CollectionChangedRegistration<T> : INotificationRegistration
    {
        internal readonly ObservableList<T> _self;
        internal readonly ObservableListChangedEventHandler<T> _action;
        internal CollectionChangedRegistration(ObservableList<T> self, ObservableListChangedEventHandler<T> action)
        {
            _self = self;
            _action = action;
        }

        public void Unregister() => _self.CollectionChanged -= _action;
    }

    public readonly struct BatchItemsPropertyChangedRegistration<T> : INotificationRegistration
        where T : INotifyPropertyChanged<T>
    {
        internal readonly BatchObservableList<T> _self;
        internal readonly BatchPropertyChangedEventHandler<BatchObservableList<T>> _action;
        internal BatchItemsPropertyChangedRegistration(BatchObservableList<T> self, BatchPropertyChangedEventHandler<BatchObservableList<T>> action)
        {
            _self = self;
            _action = action;
        }

        public void Unregister() => _self.ItemsBatchPropertyChanged -= _action;
    }

    public static partial class CollectionChangedRegistrations
    {
        public static CollectionChangedRegistration<T> RegisterCollectionChanged<T>(this ObservableList<T> self, ObservableListChangedEventHandler<T> action)
        {
            self.CollectionChanged += action;
            return new CollectionChangedRegistration<T>(self, action);
        }

        public static CollectionChangedRegistration<T> RegisterCollectionChangedAndInvoke<T>(this ObservableList<T> self, ObservableListChangedEventHandler<T> action)
        {
            self.CollectionChanged += action;
            action(self, ObservableListChangedEventArgs<T>.Reset(self.AsSpan()));
            return new CollectionChangedRegistration<T>(self, action);
        }

        public static BatchItemsPropertyChangedRegistration<T> RegisterBatchItemPropertyChangedAndInvoke<T>(this BatchObservableList<T> self, BatchPropertyChangedEventHandler<BatchObservableList<T>> action)
            where T : INotifyPropertyChanged<T>
        {
            self.ItemsBatchPropertyChanged += action;
            var e = PropertyChangedEventArgs.All;
            action(self, new BatchPropertyChangedEventArgs(MemoryMarshal.CreateReadOnlySpan(ref e, 1)));
            return new BatchItemsPropertyChangedRegistration<T>(self, action);
        }
    }
}