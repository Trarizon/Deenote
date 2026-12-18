using Cysharp.Threading.Tasks;
using Cysharp.Threading.Tasks.Triggers;
using Deenote.CoreB.Notification.Collections;
using System;
using System.Threading;
using UnityEngine;

namespace Deenote.CoreB.Notification
{
    public interface INotificationRegistration
    {
        void Unregister();
    }

    partial class InpcRegistration
    {
        sealed class Tpl<T1, T2> { public T1 Item1 = default!; public T2 Item2 = default!; }

        public static T UnregisterWhenGameObjectDestroyed<T>(this T registration, GameObject gameObject)
            where T : INotificationRegistration
        {
            var tuple = new Tpl<T, CancellationTokenRegistration>();
            tuple.Item1 = registration;
            tuple.Item2 = gameObject.GetAsyncDestroyTrigger().CancellationToken.RegisterWithoutCaptureExecutionContext((state) =>
            {
                var tuple = (Tpl<T, CancellationTokenRegistration>)state;
                tuple.Item1.Unregister();
                tuple.Item2.Dispose();
            }, tuple);

            return registration;
        }

        public static T UnregisterWhenGameObjectDestroyed<T>(this T registration, Component component)
            where T : INotificationRegistration
            => registration.UnregisterWhenGameObjectDestroyed(component.gameObject);

        public static INotificationRegistration RegisterPropertyChanged<T>(this T self, Action<T, PropertyChangedEventArgs, ObservableBindingToken> action)
            where T : class, INotifyPropertyChanged<T>
        {
#pragma warning disable CS8631 // The type cannot be used as type parameter in the generic type or method. Nullability of type argument doesn't match constraint type.
            var binding = new ObservableBinding<T>();
            binding.Update(self, action);
            return binding;
#pragma warning restore CS8631
        }

        public static INotificationRegistration RegisterPropertyChangedAndInvoke<T>(this T self, Action<T, PropertyChangedEventArgs, ObservableBindingToken> action)
            where T : class, INotifyPropertyChanged<T>
        {
#pragma warning disable CS8631 // The type cannot be used as type parameter in the generic type or method. Nullability of type argument doesn't match constraint type.
            var binding = new ObservableBinding<T>();
            binding.Update(self, action);
            action.Invoke(self, PropertyChangedEventArgs.All, new(binding));
            return binding;
#pragma warning restore CS8631
        }

        public delegate void BatchPropertyChangedRegEventHandler<TSender>(TSender sender, BatchPropertyChangedEventArgs e, ObservableBindingToken token);

        public static INotificationRegistration RegisterBatchItemPropertyChangedAndInvoke<T>(this BatchObservableList<T> self, BatchPropertyChangedRegEventHandler<BatchObservableList<T>> action)
            where T : class, INotifyPropertyChanged<T>
        {
            var binding = new BatchObservableListBinding<T>();
            binding.Update(self, action);
            self.CollectionChanged += (s, e) =>
            {
                if (!e.IsReorder) {
                    var sender = (BatchObservableList<T>)s;
                    var args = PropertyChangedEventArgs.All;
                    action.Invoke(sender, BatchPropertyChangedEventArgs.Reset(ref args), new(binding));
                }
            };
            var args = PropertyChangedEventArgs.All;
            action.Invoke(self, BatchPropertyChangedEventArgs.Reset(ref args), new(binding));
            return binding;
        }

        public static void AsNestedRegisterPropertyChangedAndInvoke<T>(this T self, string propertyName, PropertyChangedEventArgs e, ObservableBindingToken token, Action<T, PropertyChangedEventArgs, ObservableBindingToken> action)
            where T : INotifyPropertyChanged<T?>?
        {
            if (e.Match(propertyName)) {
                token.Binding.AddOrUpdate(propertyName, self, action);
                action.Invoke(self, PropertyChangedEventArgs.All, token);
            }
        }

        public static void AsNestedRegisterCollectionChangedAndInvoke<TCollection, TElement>(this INotifyCollectionChangedResettable<TCollection, TElement> collection, string propertyName, PropertyChangedEventArgs e, ObservableBindingToken token, CollectionChangedNestedEventHandler<TCollection, TElement> action)
            where TCollection : class, INotifyCollectionChanged<TCollection, TElement>
        {
            if (e.Match(propertyName)) {
                token.Binding.AddOrUpdate(propertyName, collection, action);
                action.Invoke((TCollection)collection, CollectionChangedEventArgs<TElement>.Reset(collection), token);
            }
        }

        public static void AsNestedRegisterCollectionChangedAndInvoke<TElement>(this ObservableList<TElement> collection, string propertyName, PropertyChangedEventArgs e, ObservableBindingToken token, ObservableListChangedEventHandler<TElement> action)
        {
            if (e.Match(propertyName)) {
                token.Binding.AddOrUpdate(propertyName, collection, action);
                action.Invoke(collection, ObservableListChangedEventArgs<TElement>.Reset(collection.AsSpan()));
            }
        }

        public static void AsNestedRegisterCollectionChangedAndInvoke<TElement>(this BatchObservableList<TElement> collection, string propertyName, PropertyChangedEventArgs e, ObservableBindingToken token, BatchPropertyChangedRegEventHandler<BatchObservableList<TElement>> action)
            where TElement : class, INotifyPropertyChanged<TElement>
        {
            if (e.Match(propertyName)) {
                token.Binding.AddOrUpdate(propertyName, collection, action);
                var args = PropertyChangedEventArgs.All;
                action.Invoke(collection, BatchPropertyChangedEventArgs.Reset(ref args), token);
            }
        }
    }
}
