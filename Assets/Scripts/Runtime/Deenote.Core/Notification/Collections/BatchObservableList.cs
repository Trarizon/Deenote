using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Deenote.CoreB.Notification.Collections
{
    public class BatchObservableList<T> : ObservableList<T>
        where T : INotifyPropertyChanged<T>
    {
        private readonly List<BatchPropertyChangedEventScope<T>> _batches = new();

        public event Action<T, PropertyChangedEventArgs>? ItemPropertyChanged;
        public event BatchPropertyChangedEventHandler<BatchObservableList<T>>? ItemsBatchPropertyChanged;

        private Action<T, PropertyChangedEventArgs> _item_PropertyChanged;

        public BatchObservableList() : base()
        {
            OnConstructed();
        }

        public BatchObservableList(IEnumerable<T> collection) : base(collection)
        {
            OnConstructed();
        }

        [MemberNotNull(nameof(_item_PropertyChanged))]
        private void OnConstructed()
        {
            _item_PropertyChanged = _Item_PropertyChanged;
            this.CollectionChanged += (s, e) =>
            {
                foreach (var item in e.AddedItems) {
                    item.PropertyChanged += _item_PropertyChanged;
                }
                foreach (var item in e.RemovedItems) {
                    item.PropertyChanged -= _item_PropertyChanged;
                }
            };
        }

        private void _Item_PropertyChanged(T sender, PropertyChangedEventArgs e)
        {
            ItemPropertyChanged?.Invoke(sender, e);

            if (_batches.Count == 0) {
                ItemsBatchPropertyChanged?.Invoke(this, new(
                    MemoryMarshal.CreateReadOnlySpan(ref e, 1)
                ));
                return;
            }

            foreach (var batch in _batches) {
                batch.Add(sender,e);
            }
        }

        public BatchPropertyChangedEventScope<T> BeginBatch()
        {
            var batch = new BatchPropertyChangedEventScope<T>((s, e) =>
            {
                ItemsBatchPropertyChanged?.Invoke(this, e);
                _batches.Remove(s);
            });
            _batches.Add(batch);
            return batch;
        }
    }
}
