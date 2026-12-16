namespace Deenote.Editing.Operations.Components
{
    public sealed class CombinedOperation : IOperation
    {
        private readonly IOperation _left;
        private readonly IOperation _right;

        public CombinedOperation(IOperation left, IOperation right)
        {
            _left = left;
            _right = right;
        }

        public void Redo()
        {
            _left.Redo();
            _right.Redo();
        }
        
        public void Undo()
        {
            _right.Undo();
            _left.Undo();
        }
    }
}