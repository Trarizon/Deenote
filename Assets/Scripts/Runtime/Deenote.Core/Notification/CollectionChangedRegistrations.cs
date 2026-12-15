using Deenote.CoreB.Notification.Collections;
using System;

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
    }
}