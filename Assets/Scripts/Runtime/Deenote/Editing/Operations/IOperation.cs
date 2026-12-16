using Deenote.Editing.Operations.Components;
using Deenote.Entities.Operations;

namespace Deenote.Editing.Operations
{
    public interface IOperation : IUndoableOperation
    {
        new void Redo();
        new void Undo();
        void IUndoableOperation.Redo() => Redo();
        void IUndoableOperation.Undo() => Undo();
    }

    public sealed class NopOperation : IOperation
    {
        public static readonly NopOperation Instance = new NopOperation();

        public void Redo() { }
        public void Undo() { }
    }

    public static class Operation
    {
        public static IOperation? Combine(IOperation? a, IOperation? b)
        {
            if (a is null || a == NopOperation.Instance) return b;
            if (b is null || b == NopOperation.Instance) return a;
            return new CombinedOperation(a, b);
        }
    }
}