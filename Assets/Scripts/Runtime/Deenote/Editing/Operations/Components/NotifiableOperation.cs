using Deenote.Entities.Operations;
using System;

namespace Deenote.Editing.Operations.Components
{
    internal abstract class NotifiableOperation : IOperation
    {
        private OperationGuard _guard;

        public event Action? Redone;
        public event Action? Undone;

        protected NotifiableOperation(bool enableGuard = true)
        {
            _guard = new OperationGuard(enableGuard);
        }

        public NotifiableOperation OnRedone(Action action)
        {
            Redone += action;
            return this;
        }

        public NotifiableOperation OnUndone(Action action)
        {
            Undone += action;
            return this;
        }

        public NotifiableOperation OnDone(Action action)
        {
            Redone += action;
            Undone += action;
            return this;
        }

        void IOperation.Redo()
        {
            OperationGuard.OnRedoing(_guard);

            Redo();
            Redone?.Invoke();

            OperationGuard.OnRedone(ref _guard);
        }

        void IOperation.Undo()
        {
            OperationGuard.OnUndoing(_guard);

            Undo();
            Undone?.Invoke();

            OperationGuard.OnUndone(ref _guard);
        }

        protected abstract void Redo();
        protected abstract void Undo();
    }

    internal abstract class NotifiableOperation<TArgs> : IOperation
    {
        private OperationGuard _guard;

        public event Action<TArgs>? Redone;
        public event Action<TArgs>? Undone;

        protected NotifiableOperation(bool enableGuard = true)
        {
            _guard = new OperationGuard(enableGuard);
        }

        public NotifiableOperation<TArgs> OnRedone(Action<TArgs> action)
        {
            Redone += action;
            return this;
        }

        public NotifiableOperation<TArgs> OnUndone(Action<TArgs> action)
        {
            Undone += action;
            return this;
        }

        public NotifiableOperation<TArgs> OnDone(Action<TArgs> action)
        {
            Redone += action;
            Undone += action;
            return this;
        }

        void IOperation.Redo()
        {
            OperationGuard.OnRedoing(_guard);

            var args = Redo();
            Redone?.Invoke(args);

            OperationGuard.OnRedone(ref _guard);
        }

        void IOperation.Undo()
        {
            OperationGuard.OnUndoing(_guard);

            var args = Undo();
            Undone?.Invoke(args);

            OperationGuard.OnUndone(ref _guard);
        }

        protected abstract TArgs Redo();
        protected abstract TArgs Undo();
    }
}