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
        public void Redo() { }
        public void Undo() { }
    }
}